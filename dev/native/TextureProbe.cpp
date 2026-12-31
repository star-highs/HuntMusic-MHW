// CPU-side timing of SPL's unmodified texture manager. No game or swap chain.
// The only queues, textures, buffers and fences here belong to this process.
#include "TextureManager.h"
#include <dxgi1_4.h>
#include <d3d11_4.h>
#include <wincodec.h>
#include <array>
#include <chrono>
#include <filesystem>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <stdexcept>
#include <thread>

using Microsoft::WRL::ComPtr;
using Clock = std::chrono::steady_clock;
using Time = Clock::time_point;

static void check(HRESULT hr) {
    if (FAILED(hr)) throw std::runtime_error("DirectX or WIC error " + std::to_string(hr));
}
static double ms(Time a, Time b) {
    return std::chrono::duration<double, std::milli>(b-a).count();
}

// Private, one-shot timer. Do not change the system timer period, driver
// configuration, or any external process. CSVs record the actual wake times.
static void waitUntil(Time deadline) {
    HANDLE timer = CreateWaitableTimerExW(nullptr,nullptr,CREATE_WAITABLE_TIMER_HIGH_RESOLUTION,
                                          TIMER_MODIFY_STATE | SYNCHRONIZE);
    bool completed = false;
    if (timer) {
        LARGE_INTEGER delay{};
        delay.QuadPart = -std::chrono::duration_cast<std::chrono::nanoseconds>(deadline-Clock::now()).count()/100;
        if (delay.QuadPart<0 && SetWaitableTimer(timer,&delay,0,nullptr,nullptr,FALSE))
            completed = WaitForSingleObject(timer,3000)==WAIT_OBJECT_0;
        CloseHandle(timer);
    }
    if (!completed) std::this_thread::sleep_until(deadline);
}

struct Asset {
    const char* tag;
    const char* file;
    UINT w, h;
    bool jpeg;
};
static constexpr Asset samples[] = {
    {"menu", "menu.jpg", 1920, 1080, true},
    {"small", "small.jpg", 1616, 909, true},
    {"wide", "wide.jpg", 2520, 1080, true},
    {"cover", "cover.png", 96, 96, false},
    {"atlas", "atlas.png", 1536, 192, false}
};

// Sized like 1440p, 1080p, and ultrawide menus, a HUD cover and 32 glyph cells. All content is a
// fixed pixel pattern; no screen capture, application files or user images.
static void makeAsset(const Asset& a) {
    ComPtr<IWICImagingFactory> factory;
    check(CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&factory)));
    ComPtr<IWICStream> stream;
    check(factory->CreateStream(&stream));
    if (std::filesystem::exists(a.file)) throw std::runtime_error("Use an empty working directory");
    check(stream->InitializeFromFilename(std::filesystem::path(a.file).c_str(), GENERIC_WRITE));
    ComPtr<IWICBitmapEncoder> encoder;
    check(factory->CreateEncoder(a.jpeg?GUID_ContainerFormatJpeg:GUID_ContainerFormatPng, nullptr, &encoder));
    check(encoder->Initialize(stream.Get(), WICBitmapEncoderNoCache));
    ComPtr<IWICBitmapFrameEncode> frame;
    ComPtr<IPropertyBag2> props;
    check(encoder->CreateNewFrame(&frame, &props));
    check(frame->Initialize(props.Get()));
    check(frame->SetSize(a.w, a.h));
    const auto expected = a.jpeg?GUID_WICPixelFormat24bppBGR:GUID_WICPixelFormat32bppBGRA;
    auto format = expected;
    check(frame->SetPixelFormat(&format));
    if (format!=expected) throw std::runtime_error("Unexpected WIC pixel format");
    const UINT bytes = a.jpeg?3:4;
    std::vector<BYTE> pixels(bytes*a.w*a.h);
    for (UINT y=0; y<a.h; ++y) for (UINT x=0; x<a.w; ++x) {
        BYTE* p = &pixels[bytes*(y*a.w+x)];
        bool bar = (y%48>=16 && y%48<28 && x%400<240 && ((x/7+y/11)%4!=2));
        p[0] = BYTE(20 + (x*100/a.w) + 84*bar);
        p[1] = BYTE(30 + (y*85/a.h) + 110*bar);
        p[2] = BYTE(30 + ((x/160+y/120)%3)*18 + 95*bar);
        if (!a.jpeg) p[3] = (a.w==96 || ((x+y)%27<6 && (x%96)<80) || bar)?255:0;
    }
    check(frame->WritePixels(a.h, a.w*bytes, UINT(pixels.size()), pixels.data()));
    check(frame->Commit());
    check(encoder->Commit());
}

static ComPtr<ID3D12CommandQueue> makeQueue(ID3D12Device* d) {
    ComPtr<ID3D12CommandQueue> queue;
    D3D12_COMMAND_QUEUE_DESC desc{};
    desc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;
    check(d->CreateCommandQueue(&desc, IID_PPV_ARGS(&queue)));
    return queue;
}

static ComPtr<ID3D12Fence> makeFence(ID3D12Device* d) {
    ComPtr<ID3D12Fence> fence;
    check(d->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&fence)));
    return fence;
}
static void drain(ID3D12Device* d, ID3D12CommandQueue* q) {
    auto fence = makeFence(d);
    check(q->Signal(fence.Get(), 1));
    if (fence->GetCompletedValue()==0) {
        HANDLE ready = CreateEventW(nullptr, FALSE, FALSE, nullptr);
        if (!ready) throw std::runtime_error("CreateEvent failed");
        HRESULT hr = fence->SetEventOnCompletion(1, ready);
        DWORD result = SUCCEEDED(hr)?WaitForSingleObject(ready, 5000):WAIT_FAILED;
        CloseHandle(ready);
        if (result!=WAIT_OBJECT_0) throw std::runtime_error("Private queue timed out");
    }
    check(d->GetDeviceRemovedReason());
}

// Fixed real GPU work, without a CPU sleep. The list is reused only after
// the previous submission has completed. Read back only the two timestamps.
struct Work {
    static constexpr UINT size = 8*1024*1024;
    static constexpr int copies = 64;
    ComPtr<ID3D12Resource> source, dest, readback;
    ComPtr<ID3D12CommandAllocator> allocator;
    ComPtr<ID3D12GraphicsCommandList> list;
    ComPtr<ID3D12QueryHeap> times;
    UINT64 freq=0;
    Work(ID3D12Device* d, ID3D12CommandQueue* q) {
        auto buffer = [&](ComPtr<ID3D12Resource>& result, D3D12_HEAP_TYPE type,
                          UINT64 width, D3D12_RESOURCE_STATES state) {
            D3D12_HEAP_PROPERTIES props{};
            props.Type = type;
            props.CreationNodeMask = props.VisibleNodeMask = 1;
            D3D12_RESOURCE_DESC rd{};
            rd.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
            rd.Width = width;
            rd.Height = rd.DepthOrArraySize = rd.MipLevels = rd.SampleDesc.Count = 1;
            rd.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
            check(d->CreateCommittedResource(&props, D3D12_HEAP_FLAG_NONE, &rd, state,
                                            nullptr, IID_PPV_ARGS(&result)));
        };
        buffer(source,D3D12_HEAP_TYPE_DEFAULT,size,D3D12_RESOURCE_STATE_COPY_SOURCE);
        buffer(dest,D3D12_HEAP_TYPE_DEFAULT,size,D3D12_RESOURCE_STATE_COPY_DEST);
        buffer(readback,D3D12_HEAP_TYPE_READBACK,16,D3D12_RESOURCE_STATE_COPY_DEST);
        check(q->GetTimestampFrequency(&freq));
        D3D12_QUERY_HEAP_DESC hd{D3D12_QUERY_HEAP_TYPE_TIMESTAMP,2,0};
        check(d->CreateQueryHeap(&hd, IID_PPV_ARGS(&times)));
        check(d->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT, IID_PPV_ARGS(&allocator)));
        check(d->CreateCommandList(0,D3D12_COMMAND_LIST_TYPE_DIRECT,allocator.Get(),nullptr,IID_PPV_ARGS(&list)));
        list->EndQuery(times.Get(), D3D12_QUERY_TYPE_TIMESTAMP, 0);
        for (int i=0; i<copies; ++i) list->CopyBufferRegion(dest.Get(),0,source.Get(),0,size);
        list->EndQuery(times.Get(), D3D12_QUERY_TYPE_TIMESTAMP, 1);
        list->ResolveQueryData(times.Get(),D3D12_QUERY_TYPE_TIMESTAMP,0,2,readback.Get(),0);
        check(list->Close());
    }
    void submit(ID3D12CommandQueue* q) {
        ID3D12CommandList* items[] = {list.Get()};
        q->ExecuteCommandLists(1,items);
    }
    double elapsed() {
        UINT64* t = nullptr;
        D3D12_RANGE read{0,16}, written{0,0};
        check(readback->Map(0,&read,reinterpret_cast<void**>(&t)));
        auto a=t[0], b=t[1];
        readback->Unmap(0,&written);
        if (b<=a || !freq) throw std::runtime_error("GPU timestamps unavailable");
        return 1000.0*(b-a)/freq;
    }
};

// Use the same hardware and a separate immediate context. A shared fence
// allows the CPU timer thread to release a DX11 wait without extra GPU work.
struct Context11 {
    ComPtr<ID3D11Device5> device;
    ComPtr<ID3D11DeviceContext4> ctx;
    ComPtr<ID3D11Fence> finished;
    ComPtr<ID3D11Buffer> src, dst;
    ComPtr<ID3D11Query> before, after, timer;
    UINT64 counter=0;

    Context11(ID3D11Device* d, ID3D11DeviceContext* c) {
        check(d->QueryInterface(IID_PPV_ARGS(&device)));
        check(c->QueryInterface(IID_PPV_ARGS(&ctx)));
        check(device->CreateFence(0,D3D11_FENCE_FLAG_NONE,IID_PPV_ARGS(&finished)));
        D3D11_BUFFER_DESC bd{};
        bd.ByteWidth = Work::size;
        bd.Usage = D3D11_USAGE_DEFAULT;
        bd.BindFlags = D3D11_BIND_VERTEX_BUFFER;
        check(d->CreateBuffer(&bd,nullptr,&src));
        check(d->CreateBuffer(&bd,nullptr,&dst));
        D3D11_QUERY_DESC desc{D3D11_QUERY_TIMESTAMP,0};
        check(d->CreateQuery(&desc,&before));
        check(d->CreateQuery(&desc,&after));
        desc.Query = D3D11_QUERY_TIMESTAMP_DISJOINT;
        check(d->CreateQuery(&desc,&timer));
    }
    void idle() {
        check(ctx->Signal(finished.Get(), ++counter));
        ctx->Flush();
        if (finished->GetCompletedValue()<counter) {
            HANDLE ready=CreateEventW(nullptr,FALSE,FALSE,nullptr);
            if (!ready) throw std::runtime_error("No DX11 completion event");
            HRESULT hr=finished->SetEventOnCompletion(counter,ready);
            DWORD result=SUCCEEDED(hr)?WaitForSingleObject(ready,5000):WAIT_FAILED;
            CloseHandle(ready);
            if (result!=WAIT_OBJECT_0) throw std::runtime_error("Private DX11 context timed out");
        }
        check(device->GetDeviceRemovedReason());
    }
    ComPtr<ID3D11Fence> open(ID3D12Device* d,ID3D12Fence* shared) {
        HANDLE h=nullptr;
        check(d->CreateSharedHandle(shared,nullptr,GENERIC_ALL,nullptr,&h));
        ComPtr<ID3D11Fence> gate;
        HRESULT hr=device->OpenSharedFence(h,IID_PPV_ARGS(&gate));
        CloseHandle(h);
        check(hr);
        return gate;
    }
    void submit() {
        ctx->Begin(timer.Get());
        ctx->End(before.Get());
        for (int i=0;i<Work::copies;++i) ctx->CopyResource(dst.Get(),src.Get());
        ctx->End(after.Get());
        ctx->End(timer.Get());
        ctx->Flush();
    }
    template<typename T> T read(ID3D11Query* q) {
        T data{};
        for (int i=0;i<100;++i) {
            HRESULT hr=ctx->GetData(q,&data,sizeof(data),D3D11_ASYNC_GETDATA_DONOTFLUSH);
            if (hr==S_OK) return data;
            check(hr);
            Sleep(1);
        }
        throw std::runtime_error("DX11 timestamp unavailable");
    }
    double elapsed() {
        auto a=read<UINT64>(before.Get()),b=read<UINT64>(after.Get());
        auto duration=read<D3D11_QUERY_DATA_TIMESTAMP_DISJOINT>(timer.Get());
        if (duration.Disjoint || !duration.Frequency || a>=b)
            throw std::runtime_error("Inconsistent DX11 timestamps");
        return 1000.0*(b-a)/duration.Frequency;
    }
};

static UINT64 memory(IDXGIAdapter3* adapter, UINT64* budget=nullptr) {
    DXGI_QUERY_VIDEO_MEMORY_INFO info{};
    check(adapter->QueryVideoMemoryInfo(0,DXGI_MEMORY_SEGMENT_GROUP_LOCAL,&info));
    if (budget) *budget=info.Budget;
    return info.CurrentUsage;
}

static D3D11_TEXTURE2D_DESC describe(TextureHandle handle) {
    // For D3D11 the stock manager returns its shader resource view as the handle.
    ComPtr<ID3D11Resource> resource;
    static_cast<ID3D11ShaderResourceView*>(handle)->GetResource(&resource);
    ComPtr<ID3D11Texture2D> texture;
    check(resource.As(&texture));
    D3D11_TEXTURE2D_DESC desc{};
    texture->GetDesc(&desc);
    return desc;
}

// Mirror the existing Screen22 lifetime under a worst-case sequence of
// different frame ids. Only the load and retirement calls are reproduced.
static void retain(Context11& pipe, TextureManager& dx11, IDXGIAdapter1* adapter) {
    ComPtr<IDXGIAdapter3> local;
    check(adapter->QueryInterface(IID_PPV_ARGS(&local)));
    std::ofstream out("retention.csv");
    out.exceptions(std::ios::badbit|std::ios::failbit);
    std::ofstream post("cooldown.csv");
    post.exceptions(std::ios::badbit|std::ios::failbit);
    post << "asset,goal_ms,actual_ms,local_bytes\n" << std::fixed << std::setprecision(6);
    out << "asset,frame,loaded,active,width,height,mips,format,load_ms,drop_ms,local_bytes,base_bytes,start_ms\n"
        << std::fixed << std::setprecision(6);
    for (const auto& a:samples) {
        if (!a.jpeg) continue;
        pipe.idle();
        UINT64 budget=0;
        auto base=memory(local.Get(),&budget);
        if (base+UINT64(400)*1024*1024>budget)
            throw std::runtime_error("Insufficient process memory budget for retention test");
        std::queue<std::pair<int,TextureHandle>> old;
        TextureHandle current=nullptr;
        D3D11_TEXTURE2D_DESC desc{};
        const auto origin=Clock::now();
        Time released{};
        // Keep one id, issue one per frame, then stop changing the id.
        // Finally close this isolated test surface and let all ids retire.
        for (int i=0;i<108;++i) {
            const auto start=Clock::now();
            bool update=(i==0 || (i>=15 && i<75));
            if (i==90) {
                old.push({i+12,current});
                current=nullptr;
            }
            while (!old.empty() && old.front().first<=i) {
                dx11.unload_texture(old.front().second);
                old.pop();
            }
            auto dropped=Clock::now();
            if (i==102) released=dropped;
            double load=0;
            if (update) {
                u32 w=0,h=0;
                auto tex=dx11.load_texture(a.file,&w,&h);
                load=ms(dropped,Clock::now());
                if (!tex || w!=a.w || h!=a.h) throw std::runtime_error("Bad retained texture");
                if (current) old.push({i+12,current});
                current=tex;
                desc=describe(tex);
            }
            size_t active=old.size()+(current?1:0);
            if (active>13) throw std::runtime_error("Too many retained textures");
            pipe.ctx->Flush();
            auto usage=memory(local.Get());
            out << a.tag << ',' << i << ',' << int(update) << ',' << active << ','
                << desc.Width << ',' << desc.Height << ',' << desc.MipLevels << ',' << int(desc.Format)
                << ',' << load << ',' << ms(start,dropped) << ',' << usage << ',' << base
                << ',' << ms(origin,start) << '\n';
            waitUntil(origin+std::chrono::microseconds(16667*(i+1)));
        }
        if (current || !old.empty()) throw std::runtime_error("Leftover texture");
        pipe.idle();
        for (int target : {250,500,1000,2000}) {
            waitUntil(released+std::chrono::milliseconds(target));
            auto usage=memory(local.Get());
            post << a.tag << ',' << target << ',' << ms(released,Clock::now()) << ',' << usage << '\n';
        }
    }
}

static void measure(int repeat) {
    for (const auto output: {"texture.csv","retention.csv","cooldown.csv","device.txt","summary.json"})
        if (std::filesystem::exists(output)) throw std::runtime_error("Use an empty output directory");
    for (const auto& asset:samples) makeAsset(asset);
    ComPtr<IDXGIFactory1> factory;
    check(CreateDXGIFactory1(IID_PPV_ARGS(&factory)));
    ComPtr<IDXGIAdapter1> gpu;
    ComPtr<ID3D12Device> d12;
    for (UINT i=0; ; ++i) {
        HRESULT hr = factory->EnumAdapters1(i, gpu.ReleaseAndGetAddressOf());
        if (hr==DXGI_ERROR_NOT_FOUND) throw std::runtime_error("No DX12 hardware adapter");
        check(hr);
        DXGI_ADAPTER_DESC1 info{};
        check(gpu->GetDesc1(&info));
        if (info.Flags & DXGI_ADAPTER_FLAG_SOFTWARE) continue;
        if (SUCCEEDED(D3D12CreateDevice(gpu.Get(), D3D_FEATURE_LEVEL_11_0, IID_PPV_ARGS(&d12)))) {
            char label[512]{};
            if (!WideCharToMultiByte(CP_UTF8,0,info.Description,-1,label,sizeof(label),nullptr,nullptr))
                throw std::runtime_error("Unavailable DXGI description");
            std::ofstream device("device.txt");
            device.exceptions(std::ios::badbit|std::ios::failbit);
            device << label << '\n' << info.VendorId << ' ' << info.DeviceId << ' '
                   << info.DedicatedVideoMemory << '\n';
            std::cout << "Hardware adapter vendor=" << info.VendorId << " device=" << info.DeviceId << '\n';
            break;
        }
    }
    ComPtr<ID3D11Device> d11;
    ComPtr<ID3D11DeviceContext> context;
    check(D3D11CreateDevice(gpu.Get(),D3D_DRIVER_TYPE_UNKNOWN,nullptr,0,nullptr,0,D3D11_SDK_VERSION,
                            &d11,nullptr,&context));
    auto q=makeQueue(d12.Get()), other=makeQueue(d12.Get());
    D3D12_DESCRIPTOR_HEAP_DESC hd{};
    hd.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
    hd.NumDescriptors = TextureManager::DESCRIPTOR_HEAP_SIZE;
    hd.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;
    ComPtr<ID3D12DescriptorHeap> heap;
    check(d12->CreateDescriptorHeap(&hd, IID_PPV_ARGS(&heap)));
    TextureManager dx11(d11.Get(),context.Get()), dx12(d12.Get(),q.Get(),heap);
    Work work(d12.Get(),q.Get());
    Context11 pipe(d11.Get(),context.Get());
    std::ofstream out("texture.csv");
    out.exceptions(std::ios::failbit|std::ios::badbit);
    out << "round,asset,case,width,height,bytes,load_ms,release_ms,gate_ms,gpu_work_ms,drained_ms\n"
        << std::fixed << std::setprecision(6);
    enum Path { Plain, Same8, Same40, Other40, Copy, Count };
    constexpr const char* names[Count] = {"idle","same8","same40","other40","copy512"};
    constexpr int n=static_cast<int>(std::size(samples));
    constexpr int modes=Count*2;
    for (int cycle=-1;cycle<repeat;++cycle) {
        for (int m=0;m<modes;++m) {
            int index=(m+cycle+modes)%modes;
            const bool mode11=index%2==0;
            auto path=Path(index/2);
            for (int j=0;j<n;++j) {
                const auto& a=samples[(j+cycle+n)%n];
                auto& manager=mode11?dx11:dx12;
                auto queue=path==Other40?other:q;
                int delay=(path==Same40 || path==Other40)?40:path==Same8?8:0;
                // The CPU timer always signals even if a test assertion fails.
                // Only gate controls sleep. Never include join time in load_ms.
                Time signal{};
                HRESULT released=S_OK;
                std::jthread thread;
                ComPtr<ID3D11Fence> wait11;
                if (delay) {
                    ComPtr<ID3D12Fence> gate;
                    bool shared=mode11 && path!=Other40;
                    check(d12->CreateFence(0, shared?D3D12_FENCE_FLAG_SHARED:D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&gate)));
                    if (shared) wait11=pipe.open(d12.Get(),gate.Get());
                    Time until=Clock::now()+std::chrono::milliseconds(delay);
                    thread=std::jthread([&,gate,until] {
                        waitUntil(until);
                        signal=Clock::now();
                        released=gate->Signal(1);
                    });
                    if (shared) {
                        check(pipe.ctx->Wait(wait11.Get(),1));
                        pipe.ctx->Flush();
                    } else check(queue->Wait(gate.Get(),1));
                }
                if (path==Copy) {
                    if (mode11) pipe.submit();
                    else work.submit(q.Get());
                }
                u32 w=0,h=0;
                Time begin=Clock::now();
                auto texture=manager.load_texture(a.file,&w,&h);
                Time loaded=Clock::now();
                if (!texture || w!=a.w || h!=a.h) throw std::runtime_error("Texture dimensions or handle");
                // This extra timing fence is part of the lab only. It lets us
                // separate the API return from completion on the GPU timeline.
                if (mode11) pipe.idle(); else drain(d12.Get(),q.Get());
                Time complete=Clock::now();
                if (thread.joinable()) thread.join();
                check(released);
                if (path==Other40) drain(d12.Get(),other.Get());
                double gpuTime=path==Copy?(mode11?pipe.elapsed():work.elapsed()):0.0;
                Time dropping=Clock::now();
                manager.unload_texture(texture);
                Time done=Clock::now();
                if (cycle>=0)
                    out << cycle << ',' << a.tag << ',' << (mode11?"dx11-":"dx12-") << names[path]
                        << ',' << w << ',' << h << ',' << std::filesystem::file_size(a.file)
                        << ',' << ms(begin,loaded) << ',' << ms(dropping,done)
                        << ',' << (delay?ms(begin,signal):0.0) << ',' << gpuTime << ',' << ms(begin,complete) << '\n';
            }
        }
        out.flush();
    }
    retain(pipe,dx11,gpu.Get());
    check(d11->GetDeviceRemovedReason());
    check(d12->GetDeviceRemovedReason());
    std::cout << "PASS " << n*modes*repeat << " measured loads and releases, warm-up excluded\n";
}

int main(int argc,char** argv) {
    try {
        int repeat=argc==2?std::stoi(argv[1]):20;
        if (repeat<1 || repeat>40) throw std::runtime_error("Use 1 to 40 repetitions");
        check(CoInitializeEx(nullptr,COINIT_MULTITHREADED));
        measure(repeat);
        CoUninitialize();
        return 0;
    } catch (const std::exception& ex) {
        std::cerr << ex.what() << '\n';
        return 1;
    }
}

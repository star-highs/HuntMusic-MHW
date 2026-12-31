#include "Startup.h"

#include <windows.h>
#include <bcrypt.h>
#include <cstdio>
#include <cwchar>
#include <string>
#include <vector>
#include <wil/resource.h>

// In a separate translation unit compiled without LTCG. The generator only
// relinks this value, it never writes to a finished executable or DLL.
extern const char hm_checker_pin[];

namespace hm_boot {
namespace {
constexpr auto checker = L"弦月听风-启动检查.exe";
#ifdef HM_BOOT_TEST
// The isolated host must not be seen as a running game by the updater.
constexpr auto game = L"HuntMusicBootFixture.exe";
#else
constexpr auto game = L"MonsterHunterWorld.exe";
#endif
constexpr auto player = L"nativePC\\HuntMusicMod\\HuntMusicPlayer.dll";
constexpr auto main_plugin = L"nativePC\\plugins\\HuntMusicMain.dll";

const wchar_t* stage(Phase phase) noexcept {
    switch (phase) {
        case Phase::path:  return L"path";
        case Phase::load:  return L"load";
        case Phase::init:  return L"init";
        case Phase::entry: return L"delegate";
        default:           return nullptr;
    }
}

bool file_exists(const std::wstring& path) {
    const DWORD attributes = GetFileAttributesW(path.c_str());
    return attributes != INVALID_FILE_ATTRIBUTES && !(attributes & FILE_ATTRIBUTE_DIRECTORY);
}

// Use the system copy only and only after a fault. Keep the original startup
// DLL dependencies, and never look for an executable on PATH or in the CWD.
bool verified(HANDLE file) {
    BY_HANDLE_FILE_INFORMATION info{};
    if (GetFileType(file) != FILE_TYPE_DISK || !GetFileInformationByHandle(file, &info) ||
        (info.dwFileAttributes & (FILE_ATTRIBUTE_DIRECTORY | FILE_ATTRIBUTE_REPARSE_POINT)) ||
        info.nFileSizeHigh || info.nFileSizeLow < 1024 || info.nFileSizeLow > 4 * 1024 * 1024)
        return false;
    wil::unique_hmodule bcrypt{LoadLibraryExW(L"bcrypt.dll", nullptr, LOAD_LIBRARY_SEARCH_SYSTEM32)};
    if (!bcrypt) return false;
    auto sha = reinterpret_cast<decltype(&BCryptHash)>(GetProcAddress(bcrypt.get(), "BCryptHash"));
    if (!sha) return false;
    std::string binary(info.nFileSizeLow, '\0');
    DWORD read = 0;
    if (!ReadFile(file, binary.data(), info.nFileSizeLow, &read, nullptr) || read != info.nFileSizeLow) return false;
    UCHAR hash[32]{};
    if (sha(BCRYPT_SHA256_ALG_HANDLE, nullptr, 0, reinterpret_cast<PUCHAR>(binary.data()), read, hash, sizeof hash) != 0)
        return false;
    const auto pin = hm_checker_pin + sizeof("HMCheckerPin1/") - 1;
    constexpr auto hex = "0123456789abcdef";
    for (size_t i = 0; i < sizeof hash; ++i) {
        if (pin[i * 2] != hex[hash[i] >> 4] || pin[i * 2 + 1] != hex[hash[i] & 15]) return false;
    }
    return true;
}

bool launch(const std::wstring& folder, Status status) {
    // Pin the directory chain before opening the helper. A read-only file
    // handle alone does not prevent renaming one of its parent directories.
    std::vector<wil::unique_hfile> directories;
    for (auto slash = folder.find(L'\\', 3); slash != std::wstring::npos;
         slash = folder.find(L'\\', slash+1)) {
        const auto directory = folder.substr(0, slash);
        auto& handle = directories.emplace_back(CreateFileW(directory.c_str(),
            FILE_READ_ATTRIBUTES | FILE_TRAVERSE, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr, OPEN_EXISTING,
            FILE_FLAG_OPEN_REPARSE_POINT | FILE_FLAG_BACKUP_SEMANTICS, nullptr));
        BY_HANDLE_FILE_INFORMATION info{};
        if (!handle || !GetFileInformationByHandle(handle.get(), &info) ||
            !(info.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) ||
            (info.dwFileAttributes & FILE_ATTRIBUTE_REPARSE_POINT)) return false;
    }
    const auto exe = folder + checker;
    wil::unique_hfile file{CreateFileW(exe.c_str(), GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING,
                                        FILE_FLAG_OPEN_REPARSE_POINT | FILE_FLAG_SEQUENTIAL_SCAN, nullptr)};
    // Keep write/delete sharing disabled until Windows has opened the image.
    if (!file || !verified(file.get())) return false;
    wchar_t code[9]{};
    if (swprintf_s(code, L"%08X", status.code) != 8) return false;
    auto command = L"\"" + exe + L"\" --startup " + stage(status.phase) + L" " + code;
    STARTUPINFOW si{sizeof si};
    PROCESS_INFORMATION pi{};
    // No inherited handles or console, no wait or Steam shutdown.
    if (!CreateProcessW(exe.c_str(), command.data(), nullptr, nullptr, FALSE,
                        CREATE_NEW_PROCESS_GROUP | CREATE_DEFAULT_ERROR_MODE, nullptr, folder.c_str(), &si, &pi))
        return false;
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return true;
}

void manual(Status status) noexcept {
    wchar_t note[384]{};
    swprintf_s(note, L"本次游戏启动已停止（%s · 0x%08X）。\n\n未能打开匹配的「弦月听风-启动检查.exe」。"
                     L"请核对游戏根目录的检查器和 winmm.dll 是否来自同一份完整安装包。"
                     L"备份共享前置后重新解压整包，再双击检查器查看详细诊断。", stage(status.phase), status.code);
#ifdef HM_BOOT_TEST
    // Exercise the same error path without showing a dialog during CI.
    std::fputs("manual\n", stdout);
#else
    MessageBoxW(nullptr, note, L"弦月听风 · 启动检查", MB_OK | MB_ICONWARNING | MB_SETFOREGROUND);
#endif
}
} // namespace

Result diagnose(Status status) noexcept {
    if (!stage(status.phase) || !status.code) return Result::unrelated;
    static LONG shown = 0;
    bool found = false;
    try {
        std::wstring path(32768, L'\0');
        DWORD count = GetModuleFileNameW(nullptr, path.data(), static_cast<DWORD>(path.size()));
        if (!count || count >= path.size()) return Result::unrelated;
        path.resize(count);
        auto split = path.find_last_of(L'\\');
        if (split == std::wstring::npos || _wcsicmp(path.c_str()+split+1, game) != 0 ||
            path.size()<4 || path[1]!=L':' || path[2]!=L'\\') return Result::unrelated;
        const auto drive = GetDriveTypeW(path.substr(0, 3).c_str());
        if (drive != DRIVE_FIXED && drive != DRIVE_REMOVABLE && drive != DRIVE_RAMDISK) return Result::unrelated;
        path.resize(split + 1);
        if (!file_exists(path + main_plugin) || !file_exists(path + player)) return Result::unrelated;
        if (InterlockedCompareExchange(&shown, 1, 0)) return Result::duplicate;
        found = true;
        if (launch(path, status)) return Result::launched;
    } catch (...) {
        if (!found) return Result::unrelated;
    }
    manual(status);
    return Result::fallback;
}
} // namespace hm_boot

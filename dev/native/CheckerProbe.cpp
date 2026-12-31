// Test helper. The parent must exit before a receipt can be written.
#include <windows.h>
#include <cstdio>

int WINAPI wWinMain(HINSTANCE, HINSTANCE, LPWSTR command, int) {
    for (int i = 0; i < 500; i++) {
        if (GetFileAttributesW(L"probe-returned") != INVALID_FILE_ATTRIBUTES) {
            wchar_t path[64]{};
            swprintf_s(path, L"receipt-%lu.txt", GetCurrentProcessId());
            HANDLE f = CreateFileW(path, GENERIC_WRITE, 0, nullptr, CREATE_NEW, 0, nullptr);
            if (f == INVALID_HANDLE_VALUE) return 2;
            DWORD done;
            WriteFile(f, command, static_cast<DWORD>(sizeof(wchar_t)*wcslen(command)), &done, nullptr);
            CloseHandle(f);
            return 0;
        }
        Sleep(10);
    }
    return 3;
}

// This isolated test links CoreClr.cpp and the failure handler only.
// No DllMain, game image, address repository or graphics hooks.
#include "Config.h"
#include "CoreClr.h"
#include <cstdio>

int main() {
    CoreClr clr;
    auto status = clr.status();
    if (!status.ready()) {
        auto first = hm_boot::diagnose(status);
        auto again = hm_boot::diagnose(status);
        std::printf("stop %d %08X %d %d\n", static_cast<int>(status.phase), status.code,
                    static_cast<int>(first), static_cast<int>(again));
        return EXIT_FAILURE;
    }
    if (!clr.get_method<void(float)>(config::SPL_CORE_ASSEMBLY_NAME,
            L"SharpPluginLoader.Core.NativeInterface", L"OnUpdate")) return 5;
    if (hm_boot::diagnose(status) != hm_boot::Result::unrelated) return 6;
    std::puts("ready");
    return 0;
}

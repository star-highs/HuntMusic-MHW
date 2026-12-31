#pragma once
#include <cstdint>

namespace hm_boot {
    enum class Phase { path, load, init, entry, ready };

    // Fail closed, including the Bootstrapper path where a void managed
    // callback can log an error and return without populating the table.
    struct Status {
        Phase phase{Phase::entry};
        std::uint32_t code{0x80004005u};
        bool ready() const noexcept { return phase == Phase::ready; }
    };
    enum class Result { unrelated, launched, fallback, duplicate };
    Result diagnose(Status failure) noexcept;
}

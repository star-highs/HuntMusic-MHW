"""Exercise a pinned SPL winmm DLL under python.exe (the game entry is never used)."""
from pathlib import Path
import ctypes as ct
import os
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[2]
CONF = ROOT/"vendor/runtime/nativePC/plugins/CSharp/Loader/SharpPluginLoader.runtimeconfig.json"


def require(condition, reason):
    if not condition:
        raise RuntimeError(reason)


def child(library, root, expect, core=0):
    require(ct.sizeof(ct.c_void_p) == 8 and "monsterhunterworld.exe" not in sys.executable.lower(), "x64 Python only")
    spl = ct.WinDLL(str(library))
    path = ct.create_unicode_buffer(1024)
    n = ct.c_size_t(len(path))
    get = spl.get_hostfxr_path
    get.argtypes = [ct.c_wchar_p, ct.POINTER(ct.c_size_t), ct.c_void_p]
    get.restype = ct.c_int32
    hr = get(path, ct.byref(n), None) & 0xffffffff
    if hr != 0:
        require(hr == expect and expect == 0x80008083, f"unexpected resolution 0x{hr:08X}")
        print(f"PASS missing x64 host 0x{hr:08X}")
        return
    fxr = Path(path.value).resolve()
    require(fxr.name.lower() == "hostfxr.dll" and fxr.parent.parent == (root/"host/fxr").resolve(),
            "Unexpected .NET host origin")
    host = ct.CDLL(str(fxr))
    init = host.hostfxr_initialize_for_runtime_config
    init.argtypes = [ct.c_wchar_p, ct.c_void_p, ct.POINTER(ct.c_void_p)]
    init.restype = ct.c_int32
    handle = ct.c_void_p()
    hr = init(str(CONF), None, ct.byref(handle)) & 0xffffffff
    require(hr == expect and bool(handle) == (expect == 0), f"unexpected framework resolution 0x{hr:08X}")
    if handle:
        if core:
            prop = host.hostfxr_get_runtime_property_value
            prop.argtypes = [ct.c_void_p,ct.c_wchar_p,ct.POINTER(ct.c_wchar_p)]
            out = ct.c_wchar_p()
            require(prop(handle,"FX_DEPS_FILE",ct.byref(out)) == 0 and out.value, "Missing selected Core")
            selected = Path(out.value).resolve()
            require(selected.is_relative_to(root.resolve()) and selected.parent.name.startswith(str(core)+"."),
                    "Wrong Core framework selection")
        require(host.hostfxr_close(handle) == 0, "close context")
    print(f"PASS x64 host {fxr.parent.name} init 0x{hr:08X}")


def probe(library, dotnet_roots):
    with tempfile.TemporaryDirectory(dir=ROOT/"dev/bin") as temp:
        empty = Path(temp)
        def run(generic, x64, expected_root, code):
            env = os.environ.copy()
            for key, value in (("DOTNET_ROOT", generic), ("DOTNET_ROOT_X64", x64)):
                env.pop(key, None)
                if value is not None:
                    env[key] = str(value)
            subprocess.run([sys.executable, "-I", __file__, "--probe", str(library.resolve()),
                            str(expected_root), str(code)], cwd=empty, env=env, check=True, timeout=20)
        for dotnet in dotnet_roots:
            dotnet = dotnet.resolve(strict=True)
            run(empty, dotnet, dotnet, 0)
            run(dotnet, None, dotnet, 0)
        run(dotnet_roots[0], empty, empty, 0x80008083)
        (empty/"host/fxr/8.0.0").mkdir(parents=True)
        run(empty, None, empty, 0x80008083)


if __name__ == "__main__":
    if sys.argv[1:2] == ["--probe"]:
        child(Path(sys.argv[2]), Path(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]) if len(sys.argv)>5 else 0)
    elif len(sys.argv) >= 3:
        probe(Path(sys.argv[1]), [Path(p).resolve() for p in sys.argv[2:]])
    else:
        raise SystemExit("python probe_host.py <trusted-winmm.dll> <isolated-x64-root> [...]")

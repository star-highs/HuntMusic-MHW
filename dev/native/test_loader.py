"""Isolated x64 loader→checker integration with a dedicated test process name."""
from pathlib import Path
import os
import shutil
import subprocess
import time
from hashlib import sha256
from build import ROOT, HERE, call, compiler_options, require
from probe_host import probe
from native.identity import TAG, describe


GAME = "HuntMusicBootFixture.exe"
CHECKER = "弦月听风-启动检查.exe"
LOADER = Path("nativePC/plugins/CSharp/Loader")
MAIN = Path("nativePC/plugins/HuntMusicMain.dll")
PLAYER = Path("nativePC/HuntMusicMod/HuntMusicPlayer.dll")


def harness(base, dest):
    tests = base/"probe"
    tests.mkdir()
    call(tests, "cl", "/nologo", "/MD", "/O2", "/DUNICODE", HERE/"CheckerProbe.cpp",
         "/link", "/subsystem:windows", "/out:mock.exe")
    pin = sha256((tests/"mock.exe").read_bytes()).hexdigest()
    (tests/"MockPin.cpp").write_text('extern const char hm_checker_pin[] = "'+TAG.decode()+pin+'";\n', encoding="ascii")
    call(tests, "cl", *compiler_options(base), "/DHM_BOOT_TEST", HERE/"Startup.cpp",
         HERE/"CoreProbe.cpp", "MockPin.cpp")
    call(tests, "link", "/nologo", "/LTCG", "/subsystem:console", "/out:Harness.exe",
         "CoreProbe.obj", "MockPin.obj", "Startup.obj", dest/"CoreClr.obj", dest/"LoaderConfig.obj",
         dest/"Log.obj", base/"nethost.lib", "kernel32.lib", "user32.lib", "advapi32.lib", "ole32.lib",
         "shell32.lib", "uuid.lib")
    return tests


def exercise(base, original, stock, dest, roots):
    require(bool(roots), "Supply at least one x64 .NET root")
    shipped = (dest/"winmm.dll").read_bytes()
    require("MonsterHunterWorld.exe".encode("utf-16le") in shipped and
            GAME.encode("utf-16le") not in shipped, "Unexpected release host name")
    for loader in (original, stock/"winmm.dll", dest/"winmm.dll"):
        probe(loader, roots)
    tests = harness(base, dest)
    require(describe((dest/"winmm.dll").read_bytes())[2] == sha256((dest/CHECKER).read_bytes()).hexdigest(),
            "Wrong checker pin")
    empty = tests/"empty"
    empty.mkdir()
    broken = tests/"broken"
    fxr = broken/"host/fxr/8.0.0"
    fxr.mkdir(parents=True)
    (fxr/"hostfxr.dll").write_bytes(b"broken")
    # Copy only the private host, muxer and base framework for this test.
    nod = tests/"no-desktop"
    for name in ("host", "shared/Microsoft.NETCore.App"):
        shutil.copytree(roots[0]/name, nod/name)
    if (roots[0]/"dotnet.exe").is_file():
        shutil.copyfile(roots[0]/"dotnet.exe", nod/"dotnet.exe")

    def sample(name, dotnet, event="", result=1, *, omit=None, replace=False, exe=GAME, no_core=False):
        folder = tests/("中文 路径 "+name)
        folder.mkdir()
        shutil.copyfile(tests/"Harness.exe", folder/exe)
        shutil.copytree(ROOT/"vendor/runtime"/LOADER, folder/LOADER)
        (folder/"loader-config.json").write_text('{"logcmd":false}', encoding="ascii")
        if no_core:
            (folder/LOADER/"SharpPluginLoader.Core.dll").rename(folder/"unused.dll")
        for f in (MAIN, PLAYER):
            if omit == f:
                continue
            (folder/f).parent.mkdir(exist_ok=True, parents=True)
            (folder/f).write_bytes(b"mock marker")
        if omit != CHECKER:
            shutil.copyfile(tests/"mock.exe", folder/CHECKER)
            if replace:
                with (folder/CHECKER).open("ab") as stream:
                    stream.write(b"changed")
        env = dict(os.environ, DOTNET_ROOT_X64=str(dotnet), DOTNET_ROOT=str(roots[0]))
        app = subprocess.run([folder/exe], cwd=folder, env=env, timeout=25, capture_output=True)
        log = (folder/LOADER/"SharpPluginLoader.log").read_text(encoding="utf-8", errors="replace")
        if not event:
            require(app.returncode == 0 and b"ready" in app.stdout and "SharpPluginLoader.Core loaded" in log, name)
            print("PASS", name, "ready, AR3 Bootstrapper, Core loaded, OnUpdate resolved, no helper")
        else:
            again = 0 if result == 0 else 3
            phase, code = event.split()
            phase_id = ["path", "load", "init", "delegate"].index(phase)
            expected = f"stop {phase_id} {code} {result} {again}"
            require(app.returncode == 1 and expected.encode() in app.stdout, (name, expected, app.stdout, app.stderr[:80]))
            require((app.stdout.count(b"manual") == 1) == (result == 2), name+" fallback")
            require("SharpPluginLoader.Core loaded" not in log, name+" invalid managed entry")
            print("PASS", name, expected)
        (folder/"probe-returned").touch()
        if event and result == 1:
            end = time.monotonic()+6
            while time.monotonic() < end and not list(folder.glob("receipt-*.txt")):
                time.sleep(.01)
            time.sleep(.08)
            receipts = list(folder.glob("receipt-*.txt"))
            require(len(receipts) == 1 and receipts[0].read_text(encoding="utf-16le") == "--startup "+event,
                    name+" expected one independent child after the parent returned")
        else:
            require(not list(folder.glob("receipt-*.txt")), name+" unexpected launch")

    for n, root in enumerate(roots):
        sample("healthy-"+str(n), root)
    sample("empty", empty, "path 80008083")
    sample("load", broken, "load 000000C1")
    sample("missing-desktop", nod, "init 80008096")
    sample("no-Core", roots[0], "delegate 80004003", no_core=True)
    sample("old-or-changed", empty, "path 80008083", 2, replace=True)
    sample("missing-checker", empty, "path 80008083", 2, omit=CHECKER)
    sample("SPL-only", empty, "path 80008083", 0, omit=MAIN)
    sample("partial-install", empty, "path 80008083", 0, omit=PLAYER)
    sample("different-process", empty, "path 80008083", 0, exe="Other.exe")
    print("PASS startup guard, duplicate attempts, independent helper lifetime and exact arguments")
    from test_mixed import exercise_mixed
    exercise_mixed(dest/"winmm.dll",roots)

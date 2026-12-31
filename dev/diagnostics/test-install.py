"""Run the actual Full archive's offline checker against disposable game trees."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
from zipfile import ZipFile

work = Path(__file__).resolve().parents[1]/"bin/diagnostics"
candidate = Path(sys.argv[1])
manifest = json.loads((candidate/"manifest.json").read_text(encoding="utf8"))
count = 0


def files(folder):
    return {p.relative_to(folder):hashlib.sha256(p.read_bytes()).digest()
            for p in folder.rglob("*") if p.is_file()}


def probe(*want, skip=(), expected=0, overrides=None):
    global count
    before = files(game)
    p = subprocess.run([str(app), "--report", str(game)], env={**os.environ, **(overrides or {})},
                       cwd=work, capture_output=True, timeout=15)
    if before != files(game):
        raise AssertionError("Checker changed installation files")
    report = p.stdout.decode("utf8")
    banned = ["never-print", "S-1-5-", str(game), "private_fixture", "secret_note", "sample_account", *skip]
    if any(s in report for s in banned):
        raise AssertionError("Unexpected diagnostic text in case "+str(count+1))
    if p.returncode != expected or any(s not in report for s in want):
        raise AssertionError((count+1, p.returncode, want, report))
    count += 1


def reject_start(*args):
    global count
    before = files(game)
    p = subprocess.run([str(app), "--startup", *args], cwd=game, capture_output=True, timeout=10)
    if p.returncode != 2 or p.stdout or p.stderr or files(game) != before:
        raise AssertionError("Unexpected automatic-start behavior in case "+str(count+1))
    count += 1


with tempfile.TemporaryDirectory(dir=work) as temp:
    base = Path(temp)
    game = base/"中文 [测试] never-print"
    game.mkdir()
    app = base/"弦月听风-启动检查.exe"
    with ZipFile(candidate/manifest["full"]["archive"]) as z:
        app.write_bytes(z.read(app.name))
        probe(expected=2)
        (game/"MonsterHunterWorld.exe").write_bytes(b"not an executable")
        probe("一致 0/23", "未找到 SharpPluginLoader.log", "star-highs")
        reject_start("path", "80008083")  # CWD is not the executable's directory.
        app = game/app.name
        app.write_bytes(z.read(app.name))
        reject_start("path", "80008083")  # no mod
        z.extractall(game)
    app = game/app.name
    reject_start("path","80008083",str(game))
    reject_start("path","0x80008083")
    reject_start("unknown","80008083")
    reject_start("init","80008096\n")
    reject_start("init","00000000")
    plugins = game/"nativePC/plugins"
    loader = plugins/"CSharp/Loader"
    log = loader/"SharpPluginLoader.log"
    config = loader/"SharpPluginLoader.runtimeconfig.json"
    assert json.loads(config.read_bytes())["runtimeOptions"]["rollForward"] == "Major"
    probe("一致 23/23", "已安装版本  "+manifest["version"], "rollForward=Major", "Stracker", "未见标准入口")
    # Only the controls in a matching Full may enable automatic recovery.
    winmm = game/"winmm.dll"
    trusted = winmm.read_bytes()
    pin = hashlib.sha256(app.read_bytes()).hexdigest().encode()
    assert trusted.count(pin) == 1
    pe = int.from_bytes(trusted[60:64], "little")
    for index in (trusted.index(pin), pe+8, 0x1000, len(trusted)-1):
        altered = bytearray(trusted)
        altered[index] ^= 1
        winmm.write_bytes(altered)
        probe("暂勿改名或替换", "一致 22/23")
    winmm.write_bytes(trusted)
    probe("一致 23/23")
    entry = plugins/"LuaEngine.dll"
    entry.write_bytes(b"private_fixture")
    warning = "存在启动冲突的可能"
    probe(warning, "暂时停用", "依赖", "仓库作者", "issues/new")
    log.write_text("[ 05:37:44.3338205 | SPL ] [AddressRepo] Game revision: 421810\n"
                   "[ 05:37:45.3027234 | SPL ] [Preloader] Initializing CLR / NativePluginFramework\n"
                   "[ 05:37:45.3030627 | SPL ] Failed to get hostfxr path: -2147450749\n"
                   "[ 05:37:45.4030627 | SPL ] secret_note sample_account S-1-5-011\n", encoding="utf8")
    probe(warning, "0x80008083", "-2147450749", "421810", "SharpPluginLoader.Core loaded")
    os.utime(log,(1_000_000_000,1_000_000_000))
    probe("历史记录","0x80008083",skip=("SPL 未找到 .NET 宿主",))
    os.utime(log,None)
    wrong = base/"private_fixture"
    (wrong/"host/fxr/11.2.3").mkdir(parents=True)
    probe("最高版本", "11.2.3", "DOTNET_ROOT_X64", "0x80008083", overrides={"DOTNET_ROOT_X64":str(wrong)})
    probe("位置无法核实或读取","DOTNET_ROOT_X64",overrides={"DOTNET_ROOT_X64":r"\\never-print\runtime"})
    log.write_text("[ 05:37:45.3030627 | SPL ] Failed to initialize hostfxr: 0x80008096\n", encoding="utf8")
    probe(warning, "未解析到所需框架", "0x80008096")
    entry.rename(plugins/"LuaEngine.dll.disabled")
    log.write_text("[ 05:40:02.1105892 | SPL ] [Bootstrapper] SharpPluginLoader.Core loaded\n"
                   "[ 05:40:02.1105893 | SPL ] Loading plugin HuntMusicWorld\n", encoding="utf8")
    probe("一致 23/23", "启动记录  SharpPluginLoader.Core loaded", "HuntMusicWorld", "停用或备份", skip=(warning,))
    (plugins/"LuaEngineUI.dll").write_bytes(b"private_fixture")
    probe("停用或备份", skip=(warning, "LuaEngineUI"))
    (plugins/"LuaEngine.old.dll").write_bytes(b"private_fixture")
    probe(warning, "仍以 .dll 结尾")
    original = config.read_bytes()
    config.write_bytes(b"{}")
    probe("一致 22/23", "配置缺失或与整包不同", skip=("rollForward=Major",))
    config.write_bytes(original)
    (game/"winmm.dll").rename(game/"winmm.disabled")
    probe("缺少 winmm.dll", "一致 22/23")
    (game/"winmm.dll").write_bytes(b"not our entry")
    probe("暂勿改名或替换", "一致 22/23")
    (game/"HuntMusicStart.exe").write_bytes(b"fixture")
    probe("旧版启动前检查器")
    (game/"nativePC/nativePC/plugins").mkdir(parents=True)
    (game/"nativePC/nativePC/plugins/HuntMusicMain.dll").write_bytes(b"dummy")
    probe("多套了一层")
    (game/"loader-config.json").write_text('{"enablePluginLoader":false}', encoding="utf8")
    probe("enablePluginLoader 为 false")
    (game/".HuntMusicUpdates").mkdir()
    (game/".HuntMusicUpdates/pending.txt").write_text("private_fixture")
    probe("待恢复记录")
    version_path = game/"nativePC/HuntMusicMod/version.txt"
    version_path.write_bytes(b"private_fixture")
    probe("已安装版本  未能确认")
    version_path.write_bytes(b"9.9.9")
    probe("已装 v9.9.9", "版本差异可能由更新产生")
print("PASS", count, "read-only scans using packaged WinExe, release checks, privacy, mixed installations")

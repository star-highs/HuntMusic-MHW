"""Offline upgrade checks for the v1.4.0 Full. Never use a real game folder."""
import argparse
import io
from pathlib import Path
import runpy
import subprocess
import tempfile
from zipfile import ZipFile

base = Path(__file__).resolve().parent
api = runpy.run_path(str(base/"package-release.py"))
check, digest, inspect = (api[n] for n in ("require","digest","inspect"))
mod, checker = api["MOD"], api["CHECKER"]
original = "804fdde6d6a8b1f7655be492e0d9e9516079769587ff4578e0c49bc5bacd4036"
cli = argparse.ArgumentParser(description=__doc__)
cli.add_argument("--full140", type=Path, default=base.parent/"release/v1.4.0/HuntMusic-MHW-v1.4.0-Full.zip")
cli.add_argument("--stable-fixture", type=Path, help="Optional local seven-file stable-version fixture")
cli.add_argument("--fixture-only", action="store_true", help="Test a fixture before packaging the current RC")
opt = cli.parse_args()
old = opt.full140.read_bytes()
check(digest(old) == original, "Unexpected v1.4.0 Full")
inventory = inspect(old,api["FULL"])
version = api["version_number"]()
check(not opt.fixture_only or opt.stable_fixture, "Missing stable fixture")
csc = base/"bin/deps/microsoft.net.compilers.toolset.4.12.0/tasks/net472/csc.exe"


def archive(data):
    with ZipFile(io.BytesIO(data)) as z:
        return {n:z.read(n) for n in z.namelist()}


def check_content(folder, files):
    for name, value in files.items():
        check((folder/name).read_bytes() == value, "Unexpected installed bytes: "+name)


def manual_full(payload):
    # Both versions have the same 24 files. Model a player backing up only the
    # files to replace, keeping the rest of nativePC and all their saved data.
    old_full, new_full = archive(old), archive(payload)
    keep = {"MonsterHunterWorld.exe":b"offline placeholder",
            "HuntMusicData/user/Hotkeys.ini":b"Menu=Ctrl+M",
            "HuntMusicData/user/smooth37.txt":b"1",
            "HuntMusicData/user/WebView/Cookies":b"fixture",
            "HuntMusicData/user/lists.json":b"[]",
            "nativePC/plugins/OtherMod.dll":b"fixture"}
    check(old_full.keys() == new_full.keys() and not keep.keys() & new_full.keys(), "Unexpected Full paths")
    with tempfile.TemporaryDirectory(prefix="full-",dir=base/"bin") as temp:
        root = Path(temp)
        game, backup = root/"测试 game", root/"同名文件备份"
        def merge(folder, files):
            for name, data in files.items():
                item = folder/name
                item.parent.mkdir(parents=True,exist_ok=True)
                item.write_bytes(data)
        def confirm(files, name):
            expected = {**files,**keep}
            result = subprocess.run([game/checker,"--report",game],capture_output=True,timeout=30,
                                    cwd=root,check=True).stdout.decode("utf8")
            check("一致 23/23" in result and "已安装版本  "+name in result and str(game) not in result,
                  "Full checker failed for "+name)
            check_content(game,expected)
            check({p.relative_to(game).as_posix() for p in game.rglob("*") if p.is_file()} == expected.keys(),
                  "Unexpected changes after checking "+name)
        merge(game,{**old_full,**keep})
        confirm(old_full,"1.4.0")
        merge(backup,{n:(game/n).read_bytes() for n in new_full})
        merge(game,new_full)
        confirm(new_full,version)
        merge(game,{n:(backup/n).read_bytes() for n in new_full})
        confirm(old_full,"1.4.0")
        check_content(backup,old_full)
        print("PASS manual Full 1.4.0 ->",version,"-> 1.4.0, three 23/23 reports, profile and other Mod intact")


def exercise(payload, apply):
    inspect(payload,api["UPDATE"])
    patch = archive(payload)
    target = patch[mod+"version.txt"].decode("ascii").strip()
    check(api["VERSION"].fullmatch(target) and apply == ("-rc." not in target), "Wrong test version")
    with tempfile.TemporaryDirectory(prefix="upgrade-",dir=base/"bin") as temp:
        test = Path(temp)
        game = test/"游戏 folder"
        game.mkdir()
        initial = archive(old)
        initial.update({"MonsterHunterWorld.exe":b"disposable placeholder","test-only.fixture":b"test",
                        "HuntMusicData/user/Hotkeys.ini":b"Menu=Ctrl+M","HuntMusicData/user/smooth37.txt":b"2",
                        "HuntMusicData/user/hud5.txt":b"custom","HuntMusicData/user/WebView/Cookies":b"fixture",
                        "HuntMusicData/user/lists.json":b"[]","nativePC/plugins/OtherMod.dll":b"other",
                        mod+"quest-diagnostics.txt":b"perf"})
        for name, value in initial.items():
            item = game/name
            item.parent.mkdir(parents=True,exist_ok=True)
            item.write_bytes(value)
        probe = test/"upgrade.exe"
        subprocess.run([csc,"/nologo","/platform:x64","/codepage:65001","/out:"+str(probe),base/"test-release-mix.cs"],
                       cwd=test,check=True,timeout=30)
        local = test/"patch.zip"
        local.write_bytes(payload)
        subprocess.run([probe,local,target,"apply" if apply else "reject"],cwd=test,check=True,timeout=45)
        if not apply:
            check_content(game, initial)
            check(not (game/".HuntMusicUpdates").exists(), "A rejected RC left a pending job")
            # Explicit manual overlay of the same seven paths for mixed-version users.
            for name, data in patch.items():
                (game/name).write_bytes(data)
        check_content(game,{**initial,**patch})
        scan = subprocess.run([game/checker,"--report",game],capture_output=True,timeout=25,cwd=test,check=True)
        text = scan.stdout.decode("utf8")
        check(target in text and "版本差异" in text and str(game) not in text, "Old checker version handling")
        check_content(game,{**initial,**patch})
        if not apply:
            for name in patch:
                (game/name).write_bytes(initial[name])
            check_content(game,initial)
        print("PASS old Full +",target,"seven files, old checker, loader, AR3, profile, custom mode and other mods")


if opt.stable_fixture:
    exercise(opt.stable_fixture.read_bytes(),True)
if not opt.fixture_only:
    folder = base.parent/"release"/("v"+version)
    files = {kind:(folder/("HuntMusic-MHW-v"+version+"-"+kind+".zip")).read_bytes() for kind in ("Full","Update")}
    full = inspect(files["Full"],api["FULL"])
    update = inspect(files["Update"],api["UPDATE"])
    check(all(full[n]==v for n,v in update.items()), "Full and Update disagree")
    check(all(full[n]==inventory[n] for n in api["RUNTIME"]-{"winmm.dll"}), "Unexpected shared file replacement")
    check(full["winmm.dll"]!=inventory["winmm.dll"] and full[checker]!=inventory[checker],"Missing matched rescue pair")
    check(archive(files["Update"])==api["update"](version), "Rebuild the release before testing")
    exercise(files["Update"],"-rc." not in version)
    manual_full(files["Full"])

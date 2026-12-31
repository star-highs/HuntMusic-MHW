"""Build SPL from pinned sources in a fresh x64 MSVC v143 developer shell.

Only --adopt replaces the tracked, verified loader. Normal Player/World builds
do not require C++ tools. See dev/native/README.md for exact prerequisites.
"""
import argparse
import importlib.util
import json
import os
import re
import shutil
import subprocess
import sys
import tarfile
import tempfile
import xml.etree.ElementTree as ET
from hashlib import sha256
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile

import pefile
from verify_loader import IMGUI, ORIGINAL, require, verify

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BIN = ROOT/"dev/bin"
CACHE = BIN/"native-inputs"
sys.path.insert(0, str(ROOT/"dev"))
from native.identity import describe, TAG

ZLIB = "adler32 compress crc32 deflate gzclose gzlib gzread gzwrite infback inffast inflate inftrees trees uncompr zutil".split()
HOST = ("nethost/nethost", "fxr_resolver", "hostmisc/trace", "hostmisc/utils", "fxr/fx_ver",
        "hostmisc/pal.windows", "hostmisc/longfile.windows")
FLAGS = ("/nologo /c /MD /O2 /Gy /Oi /MP5 /sdl /permissive- /std:c++latest /EHsc /utf-8 "
         "/GL /DNDEBUG /D_CONSOLE /D_WINDOWS /D_UNICODE /DUNICODE /DWIN32_LEAN_AND_MEAN "
         "/DIMGUI_DISABLE_OBSOLETE_KEYIO /DIMGUI_DISABLE_OBSOLETE_FUNCTIONS "
         "/DIMGUI_DEFINE_MATH_OPERATORS /DZYDIS_STATIC_BUILD /DNETHOST_USE_AS_STATIC").split()
LIBS = ("kernel32 user32 gdi32 winspool comdlg32 advapi32 shell32 ole32 oleaut32 uuid "
        "odbc32 odbccp32 delayimp ntdll d3d12 d3dcompiler").split()


def package_api():
    spec = importlib.util.spec_from_file_location("package_release", HERE.parent/"package-release.py")
    api = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(api)
    return api


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def call(cwd, *args):
    # MSVC embeds __FILE__ in WIL and SPL diagnostics. Avoid disclosing the
    # build machine's source tree or baking random temporary paths into /Brepro.
    def relative(arg):
        if isinstance(arg, Path):
            return os.path.relpath(arg, cwd)
        if arg.startswith("/I") and os.path.isabs(arg[2:]):
            return "/I"+os.path.relpath(arg[2:], cwd)
        return arg
    command = [relative(arg) for arg in args]
    if command[0] == "cl":
        tree = cwd if cwd.parent == BIN else cwd.parent
        command[1:1] = ["/experimental:deterministic", "/pathmap:"+str(tree)+"=SPL"]
    subprocess.run(command, check=True, cwd=cwd)


def extract(inputs, base):
    # Only regular sources and x64 release libraries. Do not inherit archive
    # links, permissions, generated .obj files or executable build scripts.
    cache = json.loads((HERE/"deps.json").read_text(encoding="utf8"))
    for name, spec in cache.items():
        path = inputs/name
        if not path.is_file():
            print("Downloading", name, flush=True)
            with urlopen(spec["url"], timeout=300) as r:
                data = r.read(128*1024*1024)
            require(sha256(data).hexdigest() == spec["sha256"], name+" digest")
            inputs.mkdir(exist_ok=True, parents=True)
            with path.open("xb") as f:
                f.write(data)
        require(digest(path) == spec["sha256"], "Unexpected cached input: "+name)
        if name.endswith(".nupkg"):
            lib = "DirectXTK12.lib" if "12_" in name else "DirectXTK.lib"
            with ZipFile(path) as z:
                (base/lib).write_bytes(z.read("native/lib/x64/Release/"+lib))
        elif name == "d3dx12.h":
            shutil.copyfile(path, base/name)
        else:
            with tarfile.open(path, "r:gz") as tar:
                for m in tar:
                    if not m.isfile():
                        continue
                    relative = m.name.split("/", 1)[-1]
                    if name == "net8" and not relative.startswith(("src/native/corehost/", "src/native/minipal/",
                                                                   "eng/native/version/")):
                        continue
                    if name == "spl2" and not relative.startswith(("mhw-cs-plugin-loader/", "dependencies/")):
                        continue
                    if name == "imgui" and "/" in relative:
                        continue
                    if not relative.lower().endswith((".cpp",".h",".hpp",".hxx",".cc",".c",".inl",".vcxproj")):
                        continue
                    target = (base/name/relative).resolve()
                    require(target.is_relative_to((base/name).resolve()), "Archive path outside source")
                    target.parent.mkdir(parents=True, exist_ok=True)
                    with tar.extractfile(m) as r:
                        target.write_bytes(r.read())


def libraries(base):
    cimgui = BIN/"refs/cimgui.dll"
    require(digest(cimgui) == IMGUI, "Unexpected ImGui in Default.bin")
    with pefile.PE(str(cimgui), fast_load=True) as pe:
        pe.parse_data_directories(directories=[0])
        symbols = [s.name.decode("ascii") for s in pe.DIRECTORY_ENTRY_EXPORT.symbols if s.name]
    require(len(symbols) == 1395, "cimgui import library")
    (base/"cimgui.def").write_text("LIBRARY cimgui.dll\nEXPORTS\n"+"\n".join(symbols)+"\n", encoding="ascii")
    call(base, "lib", "/nologo", "/machine:x64", "/def:cimgui.def", "/out:cimgui.lib")
    for name in ("directxtk", "directxtk12", "directxmath"):
        shutil.copytree(base/name/"Inc", base/"headers"/name)
    shutil.copyfile(base/"d3dx12.h", base/"headers/d3dx12.h")
    call(base, "cl", "/nologo", "/c", "/MD", "/O2", "/Gy", "/MP4", "/DNDEBUG", "/D_CRT_SECURE_NO_WARNINGS",
         *[base/"zlib"/(n+".c") for n in ZLIB])
    call(base, "cl", "/nologo", "/c", "/MD", "/O2", "/Gy", "/EHsc", "/DNDEBUG", base/"tinyobjloader/tiny_obj_loader.cc")
    call(base, "lib", "/nologo", "/out:compression.lib", *[n+".obj" for n in ZLIB], "tiny_obj_loader.obj")

    # Reproduce the static-md vcpkg nethost 8 port. The prebuilt NuGet
    # libnethost uses /MT, incompatible with the loader's /MD libraries.
    net = base/"net8"
    co = net/"src/native/corehost"
    includes = [co, co/"hostmisc", co/"fxr", co/"nethost", co.parent, net/"eng/native/version"]
    defines = ["NDEBUG", "WIN32", "_WINDOWS", "_UNICODE", "UNICODE", "TARGET_WINDOWS", "TARGET_AMD64",
               "HOST_AMD64", "NETHOST_EXPORT", "FEATURE_LIBHOST=1", "_NO_ASYNCRTIMP", "_NO_PPLXIMP",
               "EXPORT_SHARED_API=1", "_CRT_SECURE_NO_WARNINGS", 'CURRENT_ARCH_NAME="x64"',
               'CURRENT_OS_NAME="win"', 'FALLBACK_HOST_OS="win"', 'REPO_COMMIT_HASH="v8.0.0"']
    call(base, "cl", "/nologo", "/c", "/MD", "/O2", "/Gy", "/EHsc", "/MP4", "/std:c++17",
         *["/D"+d for d in defines], *["/I"+str(p) for p in includes], *[co/(s+".cpp") for s in HOST])
    call(base, "lib", "/nologo", "/out:nethost.lib", *[Path(s).name+".obj" for s in HOST])


def compiler_options(base):
    dep = base/"spl2/dependencies"
    includes = [dep/n for n in ("safetyhook/include", "generic/include", "imgui", "imgui-notify",
                                  "loader/include", "zydis/include")]
    includes += [base/n for n in ("imgui", "headers", "wil/include", "nlohmann-json/include",
                                   "zlib", "tinyobjloader", "net8/src/native/corehost/nethost")]
    includes += [HERE, base/"spl2/mhw-cs-plugin-loader"]
    return [*FLAGS, *["/I"+str(p) for p in includes]]


def compile_spl(base, dest, modified):
    src = base/"spl2/mhw-cs-plugin-loader"
    project = ET.parse(src/"mhw-cs-plugin-loader.vcxproj")
    files = [(src/e.attrib["Include"]).resolve() for e in project.findall(".//{*}ItemGroup/{*}ClCompile")]
    require(len(files) == 26 and all(f.is_relative_to(base/"spl2") for f in files), "Unexpected SPL sources")
    if modified:
        files.append(HERE/"Startup.cpp")
    dest.mkdir()
    call(dest, "cl", *compiler_options(base), *files)
    return [f.stem+".obj" for f in files]


def link(base, dest, objects, pin=None):
    if pin is not None:
        require(re.fullmatch("[0-9a-f]{64}", pin), "Invalid checker digest")
        (dest/"CheckerPin.cpp").write_text('extern const char hm_checker_pin[] = "'+TAG.decode()+pin+'";\n', encoding="ascii")
        call(dest, "cl", "/nologo", "/O2", "/MD", "/c", "/GL-", "CheckerPin.cpp")
        objects = objects+["CheckerPin.obj"]
    libs = [base/(n+".lib") for n in ("cimgui", "compression", "nethost", "DirectXTK12", "DirectXTK")]
    call(dest, "link", "/nologo", "/machine:x64", "/DLL", "/LTCG", "/incremental:no", "/opt:ref,icf",
         "/subsystem:console", "/DYNAMICBASE", "/NXCOMPAT", "/Brepro", "/DELAYLOAD:cimgui.dll",
         "/out:winmm.dll", *objects, *libs, *[n+".lib" for n in LIBS])
    return dest/"winmm.dll"


def build_pair(base, dest, original, objects):
    api = package_api()
    version = api.version_number()
    files = {**api.runtime(), **api.update(version)}
    files["winmm.dll"] = link(base, dest, objects, "0"*64).read_bytes()
    expected = describe(files["winmm.dll"])[:2]
    checker = api.checker(version, files)
    pin = sha256(checker).hexdigest()
    result = link(base, dest, objects, pin)
    require(describe(result.read_bytes()) == (*expected, pin), "Re-link changed executable code or loader layout")
    verify(original, result, modified=True)
    image = result.read_bytes().lower()
    for token in (str(ROOT).lower(), base.name.lower()):
        for enc in ("utf-8", "utf-16-le"):
            pos = image.find(token.encode(enc))
            require(pos < 0, "Absolute or temporary build path in loader: " +
                    repr(image[pos:pos+240]))
    (dest/api.CHECKER).write_bytes(checker)
    print("PASS checker", pin)
    return result


def adopt(loader):
    vendor = ROOT/"vendor"
    manifest = vendor/"manifest.json"
    table = json.loads(manifest.read_text(encoding="utf-8"))
    target = vendor/"runtime/winmm.dll"
    previous = digest(target)
    require(table["files"]["runtime/winmm.dll"] == previous, "Modified input, refusing to adopt")
    if previous == digest(loader):
        return
    backup = ROOT/"local/native-backups"/previous
    backup.mkdir(exist_ok=True, parents=True)
    for path in (target, manifest):
        if not (backup/path.name).exists():
            shutil.copyfile(path, backup/path.name)
    require(digest(backup/target.name) == previous, "Invalid backup")
    table["files"]["runtime/winmm.dll"] = digest(loader)
    try:
        shutil.copyfile(loader, target)
        manifest.write_text(json.dumps(table, ensure_ascii=False, indent=2)+"\n", encoding="utf8", newline="\n")
    except BaseException:
        shutil.copyfile(backup/target.name, target)
        shutil.copyfile(backup/manifest.name, manifest)
        raise
    print("Previous loader retained in", backup.relative_to(ROOT))


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--original", type=Path, required=True, help="SPL 2.0.0 Windows winmm.dll")
    cli.add_argument("--inputs", type=Path, default=CACHE, help="Directory of pinned source archives")
    cli.add_argument("--adopt", action="store_true", help="Back up and refresh the fixed loader in vendor")
    cli.add_argument("--test", type=Path, nargs="+", help="Real x64 .NET roots for isolated smoke tests")
    opt = cli.parse_args()
    original = opt.original.resolve(strict=True)
    require(digest(original) == ORIGINAL, "Unrecognized SPL 2.0.0")
    require(all(shutil.which(t) for t in ["cl", "lib", "link", "git"]), "Use an x64 MSVC developer prompt")
    require(not opt.adopt or opt.test, "Verify startup before adopting a loader")
    for var in ("CL", "_CL_", "LINK", "_LINK_"):
        os.environ.pop(var, None)
    BIN.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="spl-", dir=BIN) as folder:
        base = Path(folder)
        extract(opt.inputs.resolve(), base)
        libraries(base)
        stock = base/"stock"
        verify(original, link(base, stock, compile_spl(base, stock, False)))
        # Apply only to this private extraction. Never patch the published DLL.
        env = dict(os.environ, GIT_CEILING_DIRECTORIES=str(base))
        subprocess.run(["git", "apply", "--whitespace=error", str(HERE/"spl-startup.patch")],
                       cwd=base/"spl2", check=True, env=env)
        require("hm_boot::diagnose" in (base/"spl2/mhw-cs-plugin-loader/Preloader.cpp").read_text(encoding="utf8"),
                "Patch was not applied")
        dest = base/"candidate"
        objects = compile_spl(base, dest, True)
        loader = build_pair(base, dest, original, objects)
        if opt.test:
            from test_loader import exercise
            exercise(base, original, stock, dest, [p.resolve(strict=True) for p in opt.test])
        result = BIN/"native"
        result.mkdir(exist_ok=True)
        for f in (loader, *dest.glob("*.exe")):
            shutil.copyfile(f, result/f.name)
        if opt.adopt:
            adopt(loader)


if __name__ == "__main__":
    main()

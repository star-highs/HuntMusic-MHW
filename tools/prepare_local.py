"""Verify vendored files, install pinned build tools and stage AR3 test references."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile
import json
import zlib

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / "dev/bin"
VENDOR = ROOT / "vendor"
PACKAGES = {
    ("microsoft.net.compilers.toolset", "4.12.0"): "fe24ef31a6ffcb7c49383d2fd362763dee291ad9b9d98cc0c19ef80203b99ebc",
    ("mono.cecil", "0.11.6"): "d2a23832aaa948ba9a01acc42b5726e34c5f995958f1b30d45c0e7c70b3a72d5",
}


def stage(target, data):
    if not target.resolve().is_relative_to(CACHE.resolve()):
        raise ValueError(target)
    if target.exists():
        if target.read_bytes() != data:
            raise SystemExit(f"Unexpected build cache entry: {target}")
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_bytes(data)


def prepare_tool(package, version, digest):
    name = f"{package}.{version}"
    cached = CACHE / "packages" / (name + ".nupkg")
    local = ROOT / "local/inputs"
    source = next((f for f in (local/(name+".zip"), local/(name+".nupkg"), cached) if f.is_file()), None)
    if source:
        data = source.read_bytes()
    else:
        print(f"Downloading {name} from NuGet")
        url = f"https://api.nuget.org/v3-flatcontainer/{package}/{version}/{name}.nupkg"
        with urlopen(url, timeout=90) as response:
            data = response.read(64 * 1024 * 1024)
    if sha256(data).hexdigest() != digest:
        raise SystemExit(f"SHA-256 mismatch: {source or name}")
    if not source:
        stage(cached, data)
    with ZipFile(BytesIO(data)) as z:
        for member in z.infolist():
            if member.is_dir():
                continue
            if not member.filename.startswith("tasks/net472/") and member.filename != "lib/netstandard2.0/Mono.Cecil.dll":
                continue
            stage(CACHE / "deps" / name / member.filename, z.read(member))


def prepare_inputs():
    spec = json.loads((VENDOR/"manifest.json").read_text(encoding="utf8"))
    files = {f.relative_to(VENDOR).as_posix() for f in VENDOR.rglob("*") if f.is_file()}
    if files != set(spec["files"]) | {"manifest.json", ".gitattributes"}:
        raise SystemExit("Vendor inventory differs from manifest.json")
    for name, digest in spec["files"].items():
        f = VENDOR / name
        if not f.resolve().is_relative_to(VENDOR.resolve()) or sha256(f.read_bytes()).hexdigest() != digest:
            raise SystemExit(f"Unexpected vendor input: {name}")
    # Keep review/coop8 for bridge tests and assembly verification. No historical
    # Git checkout, user data or full distribution archive is used here.
    for name in spec["files"]:
        prefix, relative = name.split("/", 1)
        if prefix == "coop8" or (prefix == "runtime" and relative.startswith("nativePC/") and "/Loader/" not in relative and relative.endswith(".dll")):
            stage(CACHE/"review/coop8"/relative, (VENDOR/name).read_bytes())
    loader = VENDOR / "runtime/nativePC/plugins/CSharp/Loader"
    core = loader / "SharpPluginLoader.Core.dll"
    for folder in ("refs", "ar3"):
        stage(CACHE/folder/core.name, core.read_bytes())
    blob = (loader/"Default.bin").read_bytes()
    for component in ("ImGui.NET", "Reloaded.Memory", "Reloaded.Hooks", "Reloaded.Hooks.Definitions", "Reloaded.Assembler", "cimgui"):
        key = (component+".dll").encode()
        data = zlib.decompress(blob[blob.index(key)+len(key):])
        if not data.startswith(b"MZ"):
            raise ValueError(component)
        if component == "cimgui":
            if sha256(data).hexdigest() != "afdbadeb0503e65f3e0883770eb51a10054957b731a73d84484248ef763b2036":
                raise ValueError(component)
            stage(CACHE/"refs/cimgui.dll", data)
        else:
            stage(CACHE/"compat-enter/refs"/key.decode(), data)


if __name__ == "__main__":
    prepare_inputs()
    for args, digest in PACKAGES.items():
        prepare_tool(*args, digest)

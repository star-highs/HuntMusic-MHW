"""Create deterministic Full and Update ZIPs from a verified, explicit file set."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
import stat
import struct
import subprocess
import tempfile
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[1]
MOD = "nativePC/HuntMusicMod/"
CS = "nativePC/plugins/CSharp/"
LOADER = CS + "Loader/"
RUNTIME = {
    "winmm.dll", "nativePC/plugins/HuntMusicMain.dll", CS+"HuntMusicLevel.dll",
    MOD+"ARPHICPL.TXT", MOD+"HuntMusicCleanup.exe", MOD+"HuntMusicLink.dll",
    MOD+"LICENSE.txt", MOD+"Microsoft.Web.WebView2.Core.dll",
    MOD+"Microsoft.Web.WebView2.WinForms.dll", MOD+"quest-diagnostics.txt",
    MOD+"runtimes/win-x64/native/WebView2Loader.dll", LOADER+"Default.bin",
    LOADER+"SharpPluginLoader-LICENSE.txt", LOADER+"SharpPluginLoader.Bootstrapper.dll",
    LOADER+"SharpPluginLoader.Core.dll", LOADER+"SharpPluginLoader.runtimeconfig.json",
}
BINARIES = {
    MOD+"HuntMusicPlayer.dll", MOD+"HuntMusicDesktop.exe",
    MOD+"HuntMusicUpdater.exe", CS+"HuntMusicWorld.dll",
}
UPDATE = BINARIES | {MOD+"README.txt", MOD+"联机说明.txt", MOD+"version.txt"}
NUMBER = r"(?:0|[1-9][0-9]{0,8})"
VERSION = re.compile(rf"{NUMBER}\.{NUMBER}\.{NUMBER}(?:-rc\.{NUMBER})?")
PROJECT = "https://github.com/star-highs/HuntMusic-MHW"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def version_number():
    version = (ROOT/"VERSION").read_text(encoding="ascii").strip()
    require(VERSION.fullmatch(version), "VERSION must contain X.Y.Z or X.Y.Z-rc.N")
    return version


def runtime():
    vendor = ROOT/"vendor"
    spec = json.loads((vendor/"manifest.json").read_text(encoding="utf-8"))
    fixed = {name[8:]: value for name, value in spec["files"].items() if name.startswith("runtime/")}
    require(set(fixed) == RUNTIME and not RUNTIME & UPDATE, "Unexpected runtime allowlist")
    files = {}
    for name, value in fixed.items():
        data = (vendor/"runtime"/name).read_bytes()
        require(digest(data) == value, "Runtime SHA-256 mismatch: "+name)
        files[name] = data
    return files


def document(path):
    value = path.read_text(encoding="utf-8-sig").strip()
    require(value and "\0" not in value, "Missing or invalid document: "+path.name)
    return value


def windows_text(text):
    return (text.rstrip()+"\n").replace("\n", "\r\n").encode("utf-8-sig")


def guide(version):
    docs = ROOT/"docs"
    source = docs/"README.md"
    text = document(source if source.is_file() else ROOT/"README.md")

    def link(m):
        caption, url = m.groups()
        if not url.startswith("https://"):
            url = f"{PROJECT}/blob/v{version}/"+url.removeprefix("./")
        return caption+"（"+url+"）"

    lines = []
    for raw in text.splitlines():
        line = re.sub(r"\[([^\]]+)\]\(([^)]+)\)", link, raw).replace("**", "").replace(chr(96), "")
        if line.startswith("# "):
            line = line[2:]+"  v"+version
        elif line.startswith("##"):
            line = "【"+line.lstrip("# ")+"】"
        elif line.startswith("|"):
            if re.fullmatch(r"[| :\-]+", line):
                continue
            line = "　".join(cell.strip() for cell in line.strip("|").split("|"))
        elif line.startswith("- "):
            line = "• "+line[2:]
        lines.append(line.rstrip())
    return windows_text("\n".join(lines)+"\n\n【操作指南】\n\n"+document(docs/"操作指南.txt")+
                        "\n\n一起听和混响的设置见同目录的《联机说明.txt》。\n\n【致谢与许可】\n\n"+document(docs/"NOTICE.txt"))


def check_assemblies(files, version):
    # Mirror UpdateInstall.Stage's metadata checks without loading any executable code.
    script = r"""
    $ErrorActionPreference='Stop'
    $names = [Console]::In.ReadToEnd() | ConvertFrom-Json
    foreach ($name in $names) {
        $path = (Resolve-Path -LiteralPath $name).Path
        $assembly = [Reflection.AssemblyName]::GetAssemblyName($path).Name
        $product = [Diagnostics.FileVersionInfo]::GetVersionInfo($path).ProductVersion
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        Write-Output "$assembly|$product|$hash"
    }
    """
    names = sorted(BINARIES)
    result = subprocess.run(["pwsh", "-NoProfile", "-NonInteractive", "-Command", script],
                            cwd=ROOT/"dev/bin/release", input=json.dumps(names), text=True,
                            stdout=subprocess.PIPE, check=True)
    rows = result.stdout.splitlines()
    require(len(rows) == len(names), "Cannot verify .NET assembly names")
    for path, row in zip(names, rows):
        assembly, product, checksum = row.split("|")
        require(assembly == Path(path).stem and checksum.lower() == digest(files[path]), "Assembly mismatch: "+path)
        if path in (MOD+"HuntMusicUpdater.exe", MOD+"HuntMusicPlayer.dll"):
            require(product == version, "Rebuild for VERSION: "+path)
    helper_hash = digest(files[MOD+"HuntMusicUpdater.exe"]).upper().encode("utf-16-le")
    require(helper_hash in files[MOD+"HuntMusicPlayer.dll"], "Player and updater are from different builds")


def update(version):
    files = {
        MOD+"version.txt": version.encode("ascii"),
        MOD+"README.txt": guide(version),
        MOD+"联机说明.txt": windows_text(document(ROOT/"docs/联机说明.txt")),
    }
    for name in BINARIES:
        data = (ROOT/"dev/bin/release"/name).read_bytes()
        require(len(data) >= 64 and data[:2] == b"MZ", "Not a Windows binary: "+name)
        offset = struct.unpack_from("<I", data, 60)[0]
        require(offset+24 < len(data) and data[offset:offset+6] == b"PE\0\0\x64\x86"
                and bool(data[offset+23] & 0x20) == name.endswith(".dll")
                and Path(name).name.encode("ascii") in data, "Unexpected x64 build: "+name)
        files[name] = data
    require(set(files) == UPDATE and len(files) == 7, "Unexpected update allowlist")
    require(all(0 < len(v) <= 16*1024*1024 for v in files.values())
            and sum(map(len, files.values())) <= 40*1024*1024, "Updater extraction limit")
    check_assemblies(files, version)
    return files


def archive(files):
    buf = io.BytesIO()
    with ZipFile(buf, "w") as z:
        for name, data in sorted(files.items()):
            item = ZipInfo(name, (2026, 12, 28, 0, 0, 0))
            item.create_system = 0
            item.external_attr = 32
            z.writestr(item, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    return buf.getvalue()


def inspect(data, allowed):
    with ZipFile(io.BytesIO(data)) as z:
        require(sorted(z.namelist()) == sorted(allowed), "ZIP has duplicate, extra or missing files")
        require(z.testzip() is None, "ZIP CRC failure")
        return {name: digest(z.read(name)) for name in sorted(allowed)}


def artifacts(version):
    patch = update(version)
    full = {**runtime(), **patch}
    output, sums = {}, []
    manifest = {"version": version, "tag": "v"+version}
    for kind, files in (("Full", full), ("Update", patch)):
        name = f"HuntMusic-MHW-v{version}-{kind}.zip"
        data = output[name] = archive(files)
        require(kind != "Update" or len(data) <= 32*1024*1024, "Updater download limit")
        hashes = inspect(data, RUNTIME | UPDATE if kind == "Full" else UPDATE)
        require(hashes == {k: digest(v) for k, v in files.items()}, name+" ZIP mismatch")
        manifest[kind.lower()] = dict(archive=name, size=len(data), sha256=digest(data), files=hashes)
        sums.append(digest(data)+"  "+name+"\n")
    output["manifest.json"] = (json.dumps(manifest, ensure_ascii=False, indent=2)+"\n").encode("utf-8")
    output["SHA256SUMS.txt"] = "".join(sums).encode("ascii")
    return output


def regular(path):
    return path.resolve() == path and not (getattr(path.lstat(), "st_file_attributes", 0)
                                          & stat.FILE_ATTRIBUTE_REPARSE_POINT)


def verify(folder, version, expected):
    require(folder.is_dir() and regular(folder), "Invalid release folder")
    require({f.name for f in folder.iterdir()} == set(expected), "Unexpected release inventory")
    for name in expected:
        path = folder/name
        require(path.is_file() and regular(path), "Invalid artifact: "+name)
    manifest = json.loads((folder/"manifest.json").read_text(encoding="utf-8"))
    require(manifest["version"] == version and manifest["tag"] == "v"+version, "Different release")
    checks = []
    for kind in ("Full", "Update"):
        item = manifest[kind.lower()]
        name = f"HuntMusic-MHW-v{version}-{kind}.zip"
        data = (folder/name).read_bytes()
        require(name == item["archive"] and digest(data) == item["sha256"] and len(data) == item["size"], name)
        require(inspect(data, RUNTIME | UPDATE if kind == "Full" else UPDATE) == item["files"], name+" file hashes")
        checks.append(digest(data)+"  "+name+"\n")
    require((folder/"SHA256SUMS.txt").read_bytes() == "".join(checks).encode("ascii"), "SHA256SUMS.txt mismatch")
    return all((folder/name).read_bytes() == data for name, data in expected.items())


def publish(folder, version, expected, rebuild):
    # Write and verify a complete sibling first. Never edit an existing ZIP in place.
    folder.parent.mkdir(exist_ok=True)
    require(regular(folder.parent), "Refusing a linked release directory")
    with tempfile.TemporaryDirectory(dir=folder.parent, prefix=".staging-") as tmp:
        staged = Path(tmp)/folder.name
        staged.mkdir()
        for name, data in expected.items():
            (staged/name).write_bytes(data)
        require(verify(staged, version, expected), "Staging failed")
        if not folder.exists():
            staged.rename(folder)
            return
        if verify(folder, version, expected):
            return
        require(rebuild and "-rc." in version, "Release exists with different content. Bump VERSION or use --rebuild for this RC.")
        backup = ROOT/"local/release-backups"
        require(backup.resolve() == backup, "Invalid backup directory")
        backup.mkdir(parents=True, exist_ok=True)
        previous = Path(tempfile.mkdtemp(dir=backup, prefix=folder.name+"-"))/folder.name
        folder.rename(previous)
        try:
            staged.rename(folder)
        except Exception:
            previous.rename(folder)
            raise
        print("Previous candidate retained in", previous.relative_to(ROOT))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--verify", action="store_true", help="compare the current release with this build, without writing")
    mode.add_argument("--rebuild", action="store_true", help="back up and replace an existing candidate of this exact version")
    args = parser.parse_args()
    version = version_number()
    target = ROOT/"release"/("v"+version)
    expected = artifacts(version)
    if not args.verify:
        publish(target, version, expected, args.rebuild)
    require(verify(target, version, expected), "Published files differ from this build")
    print("PASS", target.relative_to(ROOT), "Full 23 files, Update 7 files")
    print(expected["SHA256SUMS.txt"].decode("ascii"), end="")


if __name__ == "__main__":
    main()

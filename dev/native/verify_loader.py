"""Compare a release x64 loader's PE contract with upstream 2.0.0.
Run from a developer environment with pefile (no game, no injected hooks).
"""
from pathlib import Path
from hashlib import sha256
import sys
import pefile

ORIGINAL = "bdc7be03efe2540fc4bddf24b8d7077baa82bd01c596fc086bf37c1f1d68a934"
IMGUI = "afdbadeb0503e65f3e0883770eb51a10054957b731a73d84484248ef763b2036"
ROOT = Path(__file__).resolve().parents[2]


def require(condition, detail):
    if not condition:
        raise ValueError(detail)


def read_contract(path):
    with pefile.PE(str(path), fast_load=True) as pe:
        require(pe.FILE_HEADER.Machine == 0x8664 and pe.is_dll(), "Expected an x64 DLL")
        pe.parse_data_directories(directories=[0, 1, 13])
        exports = [(s.ordinal, s.name, s.forwarder) for s in pe.DIRECTORY_ENTRY_EXPORT.symbols]
        def imports(entries):
            return {dll.dll.lower(): {(f.name, f.ordinal) for f in dll.imports} for dll in entries}
        return exports, imports(pe.DIRECTORY_ENTRY_IMPORT), imports(getattr(pe, "DIRECTORY_ENTRY_DELAY_IMPORT", []))


def verify(original, candidate, *, modified=False, cimgui=None):
    require(sha256(original.read_bytes()).hexdigest() == ORIGINAL, "Use the upstream 2.0.0 winmm.dll")
    exports, imports, delayed = read_contract(original)
    e, i, d = read_contract(candidate)
    require(e == exports and len(e) == 2665 and sum(1 for sym in e if sym[2]) == 2664,
            "Changed exports, ordinals or forwarders")
    require(d == delayed and len(d[b"cimgui.dll"]) == 84, "Incorrect cimgui delay imports")
    require(set(i) == set(imports), "Different DLL dependencies: "+repr(set(i)^set(imports)))
    require(b"nethost.dll" not in i and b"cimgui.dll" not in i, "Unexpected startup dependency")
    cimgui = cimgui or ROOT/"dev/bin/refs/cimgui.dll"
    require(sha256(cimgui.read_bytes()).hexdigest() == IMGUI, "Unexpected Default.bin cimgui")
    names = {name for _, name, _ in read_contract(cimgui)[0]}
    require(all(name in names for name, _ in d[b"cimgui.dll"]), "Missing cimgui entry")
    print("PASS", candidate.name, sha256(candidate.read_bytes()).hexdigest(), len(e), "exports,",
          len(d[b"cimgui.dll"]), "cimgui, same", len(i), "startup DLL dependencies")
    for lib in sorted(i):
        if i[lib] != imports[lib]:
            print("  "+lib.decode(), "added", sorted(x[0].decode() for x in i[lib]-imports[lib]),
                  "removed", sorted(x[0].decode() for x in imports[lib]-i[lib]))
    if modified:
        require(any(f[0] == b"CreateProcessW" for f in i[b"kernel32.dll"]), "Missing diagnostic launcher")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit("python verify_loader.py upstream.dll rebuilt.dll [--modified]")
    verify(Path(sys.argv[1]), Path(sys.argv[2]), modified="--modified" in sys.argv)

"""Provide reproducible SHA-256 pinning without an EXE <-> DLL digest cycle.

The compiled loader contains a SHA-256 pin over the complete checker. The
checker verifies the pin against its own image and hashes the loader with
the pin and the linker-generated /Brepro identifiers cleared in memory.
These offsets are derived from the trusted PE at package time only. The
release inventory always hashes the complete bytes of both files.
"""
from hashlib import sha256
from struct import unpack_from
import re

TAG = b"HMCheckerPin1/"


def describe(image):
    def u32(pos):
        return unpack_from("<I", image, pos)[0]

    def check(ok):
        if not ok:
            raise ValueError("Unexpected rescue loader format")

    pe = u32(60)
    check(image[pe:pe+6] == b"PE\0\0\x64\x86" and image[pe+24:pe+26] == b"\x0b\x02")
    directories = pe+24+112
    sections = pe+24+unpack_from("<H", image, pe+20)[0]

    def offset(rva):
        for n in range(unpack_from("<H", image, pe+6)[0]):
            start = sections+40*n
            vaddr, size, raw = unpack_from("<III", image, start+12)
            if vaddr <= rva < vaddr+size:
                return raw+rva-vaddr
        raise ValueError("Unmapped PE directory")

    # MSVC /Brepro encodes the build id in IMAGE_DEBUG_TYPE_REPRO. The
    # timestamp is duplicated in the COFF, export and debug directories.
    debug = offset(u32(directories+6*8))
    check(u32(directories+6*8+4) == 56 and u32(debug+12) == 13 and u32(debug+40) == 16)
    record = u32(debug+28+24)
    check(u32(debug+28+16) == 36 and u32(record) == 32)
    stamp = [pe+8, offset(u32(directories))+4, debug+4, debug+32]
    check(all(u32(s) == u32(record+32) for s in stamp))
    check(image.count(TAG) == 1)
    pos = image.index(TAG)+len(TAG)
    pin = image[pos:pos+64]
    check(re.fullmatch(b"[0-9a-f]{64}", pin))
    data = bytearray(image)
    data[pos:pos+64] = bytes(64)
    data[record+4:record+36] = bytes(32)
    for s in stamp:
        data[s:s+4] = bytes(4)
    layout = ",".join(map(str, [pos, record+4, *stamp]))
    return sha256(data).hexdigest(), layout, pin.decode("ascii")

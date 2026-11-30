#!/usr/bin/env python3
"""Makes core_lib/System/Globalization/tzdata.bin, the data of System.TimeZoneInfo: the zones of the IANA database and the names of Windows.

    python tools/gen_tzdata.py [tzdata-*.whl] [windowsZones.xml]

The zones are the TZif files of the Python package `tzdata` (pip download tzdata); the names of Windows are those of the file windowsZones.xml of CLDR
(https://github.com/unicode-org/cldr/blob/main/common/supplemental/windowsZones.xml). Both are given as files; the script downloads nothing.

The file is a raw deflate stream (RFC 1951, zlib level 9) of:

    "TZD1"
    Int32  zones            (little endian)
    zones * { Int32 nameLength, UTF-8 name, Int32 dataLength, the TZif file }
    Int32  windows
    windows * { Int32 nameLength, UTF-8 Windows name, Int32 zoneLength, UTF-8 IANA name }

The file is committed: the build does not run this script.
"""
import glob
import os
import re
import struct
import sys
import zipfile
import zlib


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    wheel = sys.argv[1] if len(sys.argv) > 1 else (glob.glob("/tmp/tz/tzdata-*.whl") + glob.glob("tzdata-*.whl"))[0]
    windows_path = sys.argv[2] if len(sys.argv) > 2 else "/tmp/tz/windowsZones.xml"

    archive = zipfile.ZipFile(wheel)
    prefix = "tzdata/zoneinfo/"
    zones = []

    for name in sorted(archive.namelist()):
        if not name.startswith(prefix) or name.endswith("/"):
            continue

        zone = name[len(prefix):]
        if zone.endswith((".py", ".pyc", ".tab", ".zi", ".json")) or zone in ("leapseconds", "SECURITY", "+VERSION", "posixrules", "localtime"):
            continue

        if zone.startswith(("right/", "posix/")):
            continue

        data = archive.read(name)
        if data[:4] != b"TZif":
            continue

        zones.append((zone, data))

    # The names of Windows: the first zone of the territory 001 (the default one) of each name.
    xml = open(windows_path, encoding="utf-8").read()
    windows = []
    seen = set()
    for other, territory, kind in re.findall(r'<mapZone other="([^"]+)" territory="([^"]+)" type="([^"]+)"', xml):
        if territory == "001" and other not in seen:
            seen.add(other)
            windows.append((other, kind.split()[0]))

    out = bytearray(b"TZD1")
    out += struct.pack("<i", len(zones))
    for name, data in zones:
        raw = name.encode("utf-8")
        out += struct.pack("<i", len(raw)) + raw + struct.pack("<i", len(data)) + data

    out += struct.pack("<i", len(windows))
    for name, zone in windows:
        a = name.encode("utf-8")
        b = zone.encode("utf-8")
        out += struct.pack("<i", len(a)) + a + struct.pack("<i", len(b)) + b

    compressor = zlib.compressobj(9, zlib.DEFLATED, -15)
    packed = compressor.compress(bytes(out)) + compressor.flush()

    path = os.path.join(here, "..", "core_lib", "System", "Globalization", "tzdata.bin")
    with open(path, "wb") as f:
        f.write(packed)

    print("%d zones, %d names of Windows, %d bytes (%d before the compression)" % (len(zones), len(windows), len(packed), len(out)))


if __name__ == "__main__":
    main()

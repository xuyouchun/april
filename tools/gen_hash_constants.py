#!/usr/bin/env python3
"""Makes core_lib/System/Security/Cryptography/HashConstants.cs: the constants of MD5, SHA-256, SHA-384 and SHA-512.

The constants are the first bits of the fractional parts of the square and cube roots of the first primes (SHA-2), and of the sines (MD5).
They are made with integer arithmetic, and the first ones are compared with the known values.
"""
import math
import os


def primes(n):
    ps = []
    c = 2
    while len(ps) < n:
        if all(c % p for p in ps):
            ps.append(c)
        c += 1
    return ps


def frac_root(p, root, bits):
    v = p * (1 << (bits * root))
    lo, hi = 0, 1 << (bits + 8)
    while lo < hi:
        mid = (lo + hi + 1) // 2
        if mid ** root <= v:
            lo = mid
        else:
            hi = mid - 1
    return lo & ((1 << bits) - 1)


def array(name, values, typ, width):
    per_line = 4 if width == 16 else 6
    lines = []
    for i in range(0, len(values), per_line):
        chunk = values[i:i + per_line]
        lines.append("        " + ", ".join("0x%0*X" % (width, v) for v in chunk))
    return "    public static %s[] %s = new %s[]\n    {\n%s\n    };\n" % (typ, name, typ, ",\n".join(lines))


def main():
    ps = primes(80)
    k256 = [frac_root(p, 3, 32) for p in ps[:64]]
    h256 = [frac_root(p, 2, 32) for p in ps[:8]]
    k512 = [frac_root(p, 3, 64) for p in ps[:80]]
    h512 = [frac_root(p, 2, 64) for p in ps[:8]]
    h384 = [frac_root(p, 2, 64) for p in ps[8:16]]
    md5k = [int(abs(math.sin(i + 1)) * (1 << 32)) & 0xFFFFFFFF for i in range(64)]

    assert k256[0] == 0x428a2f98 and h256[0] == 0x6a09e667
    assert k512[0] == 0x428a2f98d728ae22 and h512[0] == 0x6a09e667f3bcc908
    assert h384[0] == 0xcbbb9d5dc1059ed8 and md5k[0] == 0xd76aa478

    out = """/*
 *  System.dll
 *
 *  The constants of the hash functions (made by tools/gen_hash_constants.py: the fractions of the roots of the primes, the sines).
 */

namespace Security.Cryptography;

////////// ////////// ////////// ////////// //////////

internal static class HashConstants
{
"""
    out += array("SHA256_K", k256, "UInt32", 8) + "\n"
    out += array("SHA256_H", h256, "UInt32", 8) + "\n"
    out += array("SHA512_K", k512, "UInt64", 16) + "\n"
    out += array("SHA512_H", h512, "UInt64", 16) + "\n"
    out += array("SHA384_H", h384, "UInt64", 16) + "\n"
    out += array("MD5_K", md5k, "UInt32", 8)
    out += "}\n"

    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Security", "Cryptography", "HashConstants.cs")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(out)


if __name__ == "__main__":
    main()

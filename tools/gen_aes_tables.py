#!/usr/bin/env python3
"""Makes core_lib/System/Security/Cryptography/AesTables.cs: the S-box of AES, its inverse, and the tables of the rounds.

The S-box is made of the inverse in GF(2^8) and the affine transform (FIPS 197), and it is compared with the known first values.
"""
import os


def xtime(a):
    a <<= 1
    if a & 0x100:
        a ^= 0x11B
    return a & 0xFF


def mul(a, b):
    r = 0
    while b:
        if b & 1:
            r ^= a
        a = xtime(a)
        b >>= 1
    return r


def make_sbox():
    inverse = [0] * 256
    for a in range(1, 256):
        for b in range(1, 256):
            if mul(a, b) == 1:
                inverse[a] = b
                break

    sbox = [0] * 256
    for a in range(256):
        x = inverse[a]
        y = x
        for _ in range(4):
            x = ((x << 1) | (x >> 7)) & 0xFF
            y ^= x
        sbox[a] = y ^ 0x63
    return sbox


def array(name, values, typ, width, per_line):
    lines = []
    for i in range(0, len(values), per_line):
        chunk = values[i:i + per_line]
        lines.append("        " + ", ".join("0x%0*X" % (width, v) for v in chunk))
    return "    public static %s[] %s = new %s[]\n    {\n%s\n    };\n" % (typ, name, typ, ",\n".join(lines))


def main():
    sbox = make_sbox()
    assert sbox[0] == 0x63 and sbox[1] == 0x7C and sbox[0x53] == 0xED and sbox[255] == 0x16
    inv = [0] * 256
    for i, v in enumerate(sbox):
        inv[v] = i

    out = """/*
 *  System.dll
 *
 *  The tables of AES (made by tools/gen_aes_tables.py): the S-box, its inverse, and the products of the bytes by 2, 3, 9, 11, 13 and 14.
 */

namespace Security.Cryptography;

////////// ////////// ////////// ////////// //////////

internal static class AesTables
{
"""
    out += array("SBox", sbox, "UInt8", 2, 16) + "\n"
    out += array("InvSBox", inv, "UInt8", 2, 16) + "\n"
    for k in (2, 3, 9, 11, 13, 14):
        out += array("Mul%d" % k, [mul(a, k) for a in range(256)], "UInt8", 2, 16) + "\n"
    out = out.rstrip("\n") + "\n}\n"

    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Security", "Cryptography", "AesTables.cs")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(out)


if __name__ == "__main__":
    main()

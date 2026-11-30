#!/usr/bin/env python3
"""Makes core_lib/System/Security/Cryptography/EcCurves.cs: the parameters of the curves P-256, P-384, P-521 and secp256k1.

The parameters are read from OpenSSL (`openssl ecparam -param_enc explicit -text`), so that nothing is typed by hand.
"""
import os
import re
import subprocess

CURVES = [("nistP256", "prime256v1", "1.2.840.10045.3.1.7"), ("nistP384", "secp384r1", "1.3.132.0.34"),
          ("nistP521", "secp521r1", "1.3.132.0.35"), ("secp256k1", "secp256k1", "1.3.132.0.10")]


def read_curve(name):
    text = subprocess.run(["openssl", "ecparam", "-name", name, "-param_enc", "explicit", "-text", "-noout"],
                          capture_output=True, text=True, check=True).stdout

    def block(label):
        m = re.search(label + r":[ \t]*\n((?:[ \t]+[0-9a-f:]+[ \t]*\n)+)", text)
        if m is not None:
            return int(re.sub(r"[^0-9a-f]", "", m.group(1)), 16)

        # A small number is on the line of its label: "A:   0" (the value is in decimal, with the hexadecimal in parentheses).
        m = re.search(label + r":[ \t]+(\d+)", text)
        return int(m.group(1))

    prime = block("Prime")
    a = block("A")
    b = block("B")
    gen = re.sub(r"[^0-9a-f]", "", re.search(r"Generator \(uncompressed\):[ \t]*\n((?:[ \t]+[0-9a-f:]+[ \t]*\n)+)", text).group(1))
    order = block("Order")
    size = (prime.bit_length() + 7) // 8
    gx = int(gen[2:2 + 2 * size], 16)
    gy = int(gen[2 + 2 * size:], 16)
    return prime, a, b, gx, gy, order, size


def main():
    out = """/*
 *  System.dll
 *
 *  The parameters of the elliptic curves (made by tools/gen_ec_curves.py from OpenSSL): the prime of the field, a, b, the base point,
 *  its order, as numbers in hexadecimal, and the object identifier of the curve.
 */

namespace Security.Cryptography;

////////// ////////// ////////// ////////// //////////

internal static class EcCurveData
{
"""
    for name, ossl, oid in CURVES:
        prime, a, b, gx, gy, order, size = read_curve(ossl)
        out += "    // %s (%s), %d bytes.\n" % (name, ossl, size)
        out += "    public static String[] %s = new String[]\n    {\n" % name
        for value in (prime, a % prime, b, gx, gy, order):
            out += '        "%0*x",\n' % (2 * size, value)
        out += '        "%s"\n    };\n\n' % oid
    out += "    // The parameters of the curve by its name.\n    public static String[] Get(String name)\n    {\n        switch (name)\n        {\n"
    for name, ossl, oid in CURVES:
        out += '            case "%s":\n                return %s;\n\n' % (name, name)
    out += '            default:\n                throw new CryptographicException("The curve " + name + " is not supported.");\n        }\n    }\n'
    out = out.rstrip("\n") + "\n}\n"
    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Security", "Cryptography", "EcCurves.cs")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(out)


if __name__ == "__main__":
    main()

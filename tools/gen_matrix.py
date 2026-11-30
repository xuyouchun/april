#!/usr/bin/env python3
"""Makes core_lib/System/Numerics/Matrix.cs: Quaternion and Matrix4x4 (System.Numerics).

The 16 elements of the matrix, their properties and the product are written by this script (the lists are long and the same by their form).
"""
import os

rows = range(1, 5)
names = ["M%d%d" % (r, c) for r in rows for c in rows]

HEAD = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "matrix_head.cs.txt"), encoding="utf-8").read()
TAIL = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "matrix_tail.cs.txt"), encoding="utf-8").read()


def main():
    out = []
    w = out.append
    w(HEAD)
    for n in names:
        w("    private Single __%s;" % n.lower())
    w("")
    w("    public Matrix4x4(%s)" % ", ".join("Single %s" % n.lower() for n in names))
    w("    {")
    for n in names:
        w("        __%s = %s;" % (n.lower(), n.lower()))
    w("    }")
    w("")
    for n in names:
        w("    public Single %s" % n)
        w("    {")
        w("        get { return __%s; }" % n.lower())
        w("        set { __%s = value; }" % n.lower())
        w("    }")
        w("")

    w("    public static Matrix4x4 Identity => new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);")
    w("")
    w("    public Boolean IsIdentity => this == Identity;")
    w("")
    w("    public Vector3 Translation")
    w("    {")
    w("        get { return new Vector3(__m41, __m42, __m43); }")
    w("")
    w("        set")
    w("        {")
    w("            __m41 = value.X;")
    w("            __m42 = value.Y;")
    w("            __m43 = value.Z;")
    w("        }")
    w("    }")
    w("")
    w("    public Single this[Int32 row, Int32 column]")
    w("    {")
    w("        get")
    w("        {")
    w("            switch (row * 4 + column)")
    w("            {")
    for i, n in enumerate(names):
        w("                case %d:" % i)
        w("                    return __%s;" % n.lower())
        w("")
    w("                default:")
    w("                    throw new OutOfRangeException();")
    w("            }")
    w("        }")
    w("    }")
    w("")

    def product(r, c):
        return " + ".join("a.__m%d%d * b.__m%d%d" % (r, k, k, c) for k in rows)

    w("    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(")
    w(",\n".join("        " + product(r, c) for r in rows for c in rows) + ");")
    w("")
    w("    public static Matrix4x4 operator *(Matrix4x4 a, Single b) => new Matrix4x4(%s);" % ", ".join("a.__%s * b" % n.lower() for n in names))
    w("")
    w("    public static Matrix4x4 operator +(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(%s);" % ", ".join("a.__%s + b.__%s" % (n.lower(), n.lower()) for n in names))
    w("")
    w("    public static Matrix4x4 operator -(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(%s);" % ", ".join("a.__%s - b.__%s" % (n.lower(), n.lower()) for n in names))
    w("")
    w("    public static Matrix4x4 operator -(Matrix4x4 a) => new Matrix4x4(%s);" % ", ".join("-a.__%s" % n.lower() for n in names))
    w("")
    w("    public static Boolean operator ==(Matrix4x4 a, Matrix4x4 b) => %s;" % " && ".join("a.__%s == b.__%s" % (n.lower(), n.lower()) for n in names))
    w("")
    w("    public static Boolean operator !=(Matrix4x4 a, Matrix4x4 b) => !(a == b);")
    w("")
    w("    public static Matrix4x4 Transpose(Matrix4x4 m) => new Matrix4x4(%s);" % ", ".join("m.__m%d%d" % (c, r) for r in rows for c in rows))
    w("")
    w(TAIL.split("//HASH//")[0])
    for n in names:
        w("        hash.Add(__%s);" % n.lower())
    w(TAIL.split("//HASH//")[1])
    w("    public String ToString() => \"{ \" + %s + \" }\";" % ' + " " + '.join(
        '"{M%d1:" + __m%d1.ToString() + " M%d2:" + __m%d2.ToString() + " M%d3:" + __m%d3.ToString() + " M%d4:" + __m%d4.ToString() + "}"' % ((r,) * 8)
        for r in rows))
    w("}")

    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Numerics", "Matrix.cs")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write("\n".join(out) + "\n")


if __name__ == "__main__":
    main()

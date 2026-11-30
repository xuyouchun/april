#!/usr/bin/env python3
"""Makes core_lib/System/Numerics/Vectors.cs: Vector2, Vector3 and Vector4 (System.Numerics), three structs of Single that have the same members.

The members that depend on the count of the components are written by this script (the sums, the products, the lists of the arguments), so that
the three types are the same by construction.
"""
import os


def comps(n):
    return "XYZW"[:n]


def lower(n):
    return "xyzw"[:n]


def join(items, sep=", "):
    return sep.join(items)


def make(n):
    name = "Vector%d" % n
    C = comps(n)
    c = lower(n)
    args = join(["Single %s" % ch for ch in c])
    out = []
    w = out.append

    w("public struct %s : IStringable" % name)
    w("{")
    w("    private Single __x;")
    for i in range(1, n):
        w("    private Single __%s;" % c[i])
    w("")
    w("    public %s(%s)" % (name, args))
    w("    {")
    for ch in c:
        w("        __%s = %s;" % (ch, ch))
    w("    }")
    w("")
    w("    // All the components are the value.")
    w("    public %s(Single value)" % name)
    w("    {")
    for ch in c:
        w("        __%s = value;" % ch)
    w("    }")
    w("")
    if n == 3:
        w("    public Vector3(Vector2 value, Single z)")
        w("    {")
        w("        __x = value.X;")
        w("        __y = value.Y;")
        w("        __z = z;")
        w("    }")
        w("")
    if n == 4:
        w("    public Vector4(Vector3 value, Single w)")
        w("    {")
        w("        __x = value.X;")
        w("        __y = value.Y;")
        w("        __z = value.Z;")
        w("        __w = w;")
        w("    }")
        w("")
        w("    public Vector4(Vector2 value, Single z, Single w)")
        w("    {")
        w("        __x = value.X;")
        w("        __y = value.Y;")
        w("        __z = z;")
        w("        __w = w;")
        w("    }")
        w("")
    for ch, up in zip(c, C):
        w("    public Single %s" % up)
        w("    {")
        w("        get { return __%s; }" % ch)
        w("        set { __%s = value; }" % ch)
        w("    }")
        w("")

    w("    public Single this[Int32 index]")
    w("    {")
    w("        get")
    w("        {")
    w("            switch (index)")
    w("            {")
    for i, ch in enumerate(c):
        w("                case %d:" % i)
        w("                    return __%s;" % ch)
        w("")
    w("                default:")
    w("                    throw new OutOfRangeException();")
    w("            }")
    w("        }")
    w("")
    w("        set")
    w("        {")
    w("            switch (index)")
    w("            {")
    for i, ch in enumerate(c):
        w("                case %d:" % i)
        w("                    __%s = value;" % ch)
        w("                    break;")
        w("")
    w("                default:")
    w("                    throw new OutOfRangeException();")
    w("            }")
    w("        }")
    w("    }")
    w("")
    w("    public static %s Zero => new %s(0);" % (name, name))
    w("")
    w("    public static %s One => new %s(1);" % (name, name))
    w("")
    for i, up in enumerate(C):
        vals = join(["1" if j == i else "0" for j in range(n)])
        w("    public static %s Unit%s => new %s(%s);" % (name, up, name, vals))
        w("")

    w("    public Single LengthSquared() => %s;" % join(["__%s * __%s" % (ch, ch) for ch in c], " + "))
    w("")
    w("    public Single Length() => MathF.Sqrt(LengthSquared());")
    w("")
    w("    public static Single Dot(%s a, %s b) => %s;" % (name, name, join(["a.__%s * b.__%s" % (ch, ch) for ch in c], " + ")))
    w("")
    w("    public static Single Distance(%s a, %s b) => (a - b).Length();" % (name, name))
    w("")
    w("    public static Single DistanceSquared(%s a, %s b) => (a - b).LengthSquared();" % (name, name))
    w("")
    w("    public static %s Normalize(%s value)" % (name, name))
    w("    {")
    w("        Single length = value.Length();")
    w("        return value / length;")
    w("    }")
    w("")
    w("    public static %s Lerp(%s a, %s b, Single amount) => a + (b - a) * amount;" % (name, name, name))
    w("")
    w("    public static %s Min(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["MathF.Min(a.__%s, b.__%s)" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s Max(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["MathF.Max(a.__%s, b.__%s)" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s Clamp(%s value, %s min, %s max) => Min(Max(value, min), max);" % (name, name, name, name))
    w("")
    w("    public static %s Abs(%s value) => new %s(%s);" % (name, name, name, join(["MathF.Abs(value.__%s)" % ch for ch in c])))
    w("")
    w("    public static %s SquareRoot(%s value) => new %s(%s);" % (name, name, name, join(["MathF.Sqrt(value.__%s)" % ch for ch in c])))
    w("")
    w("    public static %s Negate(%s value) => -value;" % (name, name))
    w("")
    w("    public static %s Add(%s a, %s b) => a + b;" % (name, name, name))
    w("")
    w("    public static %s Subtract(%s a, %s b) => a - b;" % (name, name, name))
    w("")
    w("    public static %s Multiply(%s a, %s b) => a * b;" % (name, name, name))
    w("")
    w("    public static %s Multiply(%s a, Single b) => a * b;" % (name, name))
    w("")
    w("    public static %s Multiply(Single a, %s b) => b * a;" % (name, name))
    w("")
    w("    public static %s Divide(%s a, %s b) => a / b;" % (name, name, name))
    w("")
    w("    public static %s Divide(%s a, Single b) => a / b;" % (name, name))
    w("")
    w("    // The reflection of the vector on the surface that has the normal (the normal has the length 1).")
    w("    public static %s Reflect(%s vector, %s normal) => vector - normal * (2 * Dot(vector, normal));" % (name, name, name))
    w("")
    if n == 3:
        w("    public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.__y * b.__z - a.__z * b.__y, a.__z * b.__x - a.__x * b.__z, a.__x * b.__y - a.__y * b.__x);")
        w("")
    if n == 2:
        w("    public static Vector2 Transform(Vector2 position, Matrix4x4 matrix) => new Vector2(position.__x * matrix.M11 + position.__y * matrix.M21 + matrix.M41, position.__x * matrix.M12 + position.__y * matrix.M22 + matrix.M42);")
        w("")
        w("    public static Vector2 TransformNormal(Vector2 normal, Matrix4x4 matrix) => new Vector2(normal.__x * matrix.M11 + normal.__y * matrix.M21, normal.__x * matrix.M12 + normal.__y * matrix.M22);")
        w("")
    if n == 3:
        w("    public static Vector3 Transform(Vector3 position, Matrix4x4 matrix) => new Vector3(position.__x * matrix.M11 + position.__y * matrix.M21 + position.__z * matrix.M31 + matrix.M41, position.__x * matrix.M12 + position.__y * matrix.M22 + position.__z * matrix.M32 + matrix.M42, position.__x * matrix.M13 + position.__y * matrix.M23 + position.__z * matrix.M33 + matrix.M43);")
        w("")
        w("    public static Vector3 TransformNormal(Vector3 normal, Matrix4x4 matrix) => new Vector3(normal.__x * matrix.M11 + normal.__y * matrix.M21 + normal.__z * matrix.M31, normal.__x * matrix.M12 + normal.__y * matrix.M22 + normal.__z * matrix.M32, normal.__x * matrix.M13 + normal.__y * matrix.M23 + normal.__z * matrix.M33);")
        w("")
        w("    public static Vector3 Transform(Vector3 value, Quaternion rotation)")
        w("    {")
        w("        Single x2 = rotation.X + rotation.X, y2 = rotation.Y + rotation.Y, z2 = rotation.Z + rotation.Z;")
        w("        Single wx2 = rotation.W * x2, wy2 = rotation.W * y2, wz2 = rotation.W * z2;")
        w("        Single xx2 = rotation.X * x2, xy2 = rotation.X * y2, xz2 = rotation.X * z2;")
        w("        Single yy2 = rotation.Y * y2, yz2 = rotation.Y * z2, zz2 = rotation.Z * z2;")
        w("")
        w("        return new Vector3(value.__x * (1 - yy2 - zz2) + value.__y * (xy2 - wz2) + value.__z * (xz2 + wy2), value.__x * (xy2 + wz2) + value.__y * (1 - xx2 - zz2) + value.__z * (yz2 - wx2), value.__x * (xz2 - wy2) + value.__y * (yz2 + wx2) + value.__z * (1 - xx2 - yy2));")
        w("    }")
        w("")
    if n == 4:
        w("    public static Vector4 Transform(Vector4 vector, Matrix4x4 matrix) => new Vector4(vector.__x * matrix.M11 + vector.__y * matrix.M21 + vector.__z * matrix.M31 + vector.__w * matrix.M41, vector.__x * matrix.M12 + vector.__y * matrix.M22 + vector.__z * matrix.M32 + vector.__w * matrix.M42, vector.__x * matrix.M13 + vector.__y * matrix.M23 + vector.__z * matrix.M33 + vector.__w * matrix.M43, vector.__x * matrix.M14 + vector.__y * matrix.M24 + vector.__z * matrix.M34 + vector.__w * matrix.M44);")
        w("")
    w("    public Void CopyTo(Single[] array) => CopyTo(array, 0);")
    w("")
    w("    public Void CopyTo(Single[] array, Int32 index)")
    w("    {")
    for i, ch in enumerate(c):
        w("        array[index + %d] = __%s;" % (i, ch))
    w("    }")
    w("")

    # operators
    w("    public static %s operator +(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["a.__%s + b.__%s" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s operator -(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["a.__%s - b.__%s" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s operator -(%s a) => new %s(%s);" % (name, name, name, join(["-a.__%s" % ch for ch in c])))
    w("")
    w("    public static %s operator *(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["a.__%s * b.__%s" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s operator *(%s a, Single b) => new %s(%s);" % (name, name, name, join(["a.__%s * b" % ch for ch in c])))
    w("")
    w("    public static %s operator *(Single a, %s b) => new %s(%s);" % (name, name, name, join(["a * b.__%s" % ch for ch in c])))
    w("")
    w("    public static %s operator /(%s a, %s b) => new %s(%s);" % (name, name, name, name, join(["a.__%s / b.__%s" % (ch, ch) for ch in c])))
    w("")
    w("    public static %s operator /(%s a, Single b) => new %s(%s);" % (name, name, name, join(["a.__%s / b" % ch for ch in c])))
    w("")
    w("    public static Boolean operator ==(%s a, %s b) => %s;" % (name, name, join(["a.__%s == b.__%s" % (ch, ch) for ch in c], " && ")))
    w("")
    w("    public static Boolean operator !=(%s a, %s b) => !(a == b);" % (name, name))
    w("")
    w("    public Boolean Equals(%s other) => this == other;" % name)
    w("")
    w("    public Boolean Equals(Object? obj) => obj is %s && this == (%s)obj;" % (name, name))
    w("")
    w("    public Int32 GetHashCode()")
    w("    {")
    w("        HashCode hash = new HashCode();")
    for ch in c:
        w("        hash.Add(__%s);" % ch)
    w("        return hash.ToHashCode();")
    w("    }")
    w("")
    w("    // <1, 2, 3>")
    w("    public String ToString() => \"<\" + %s + \">\";" % join(['__%s.ToString()' % ch for ch in c], ' + ", " + '))
    w("")
    w("    public String ToString(String? format) => \"<\" + %s + \">\";" % join(['__%s.ToString(format)' % ch for ch in c], ' + ", " + '))
    w("}")
    return "\n".join(out)


def main():
    text = """/*
 *  System.dll
 *
 *  Vector2, Vector3, Vector4 (System.Numerics): vectors of Single that have the operations of the graphics (made by tools/gen_vectors.py: the three
 *  types have the same members). The components are properties: a field of a type of the library cannot be read by another assembly yet.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

"""
    parts = []
    for n in (2, 3, 4):
        parts.append(make(n))

    text += "\n\n////////// ////////// ////////// ////////// //////////\n\n".join(parts) + "\n"

    # The members that only some of the types have.
    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Numerics", "Vectors.cs")
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(text)


if __name__ == "__main__":
    main()

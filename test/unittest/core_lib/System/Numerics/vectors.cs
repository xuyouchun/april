// Vector2, Vector3, Vector4, Quaternion and Matrix4x4 (System.Numerics): the operations, the rotations (a point is a row: v * M), the inverse, the view and
// the projection. The numbers are written with 4 decimals.

/* EXPECT

v2 <4,2> <2,6> <3,-8> <6,8> <6,8> <1.5,2> <-3,-4> 5 -5 6.3246 <0.6,0.8> <2.5,2.5> <1,-2><3,4> <1,1> <1,2> <2,3> True True True
v2 more <1,1> 34 <3, 4> <2.5, 2.5> <1,1> True
v3 <5,7,9> <-3,-3,-3> <4,10,18> <4,2.5,2> 32 <-3,6,-3> <0,0,1> 3.7417 14 5.1962 <0,0.6,0.8> <2.5,3.5,4.5> <1,2,3><2,2,9> <7,8,9> <1, 2, 3>
v3 reflect <1,1,0> 0 0
v4 <6,8,10,12> <4,4,4,4> 70 5.4772 <0,0,0.6,0.8> <1,2,3,4> <1,2,3,4> <3,4,5,6> <1, 2, 3, 4> 4
index True 1234
rotations <0,1,0> <0,0,1> <1,0,0> <11,22,33> <1,2,3> <2,6,12> <0,1> <2,3,4,1>
quaternion <0,0,0.7071,0.7071> <0,1,0> 1 <0,0,0,1> True <0,0,-0.7071,0.7071> <0,0,0,1> 0 1 0 0 | -1 0 0 0 | 0 0 1 0 | 0 0 0 1 True
quaternion 2 <0,0,1> <0,0,1> <0,0,0.3827,0.9239> <0,0,0.3827,0.9239> <0,0,0.7071,0.7071> <0.9975,0,0,0.0707> <0,0.7071,0,0.7071> {X:0 Y:0 Z:0.70710677 W:0.70710677}
matrix 2 0 0 0 | 0 2 0 0 | 0 0 2 0 | 1 2 3 1 <3,4,5> True 0.5 0 0 0 | 0 0.5 0 0 | 0 0 0.5 0 | -0.5 -1 -1.5 1 True 8 <1,2,3> False True
inverse True True 6 2 0 0 1 | 0 2 0 2 | 0 0 2 3 | 0 0 0 1
singular False True 4 0 -2 4 True True 1.5
camera 1 0 0 0 | 0 1 0 0 | 0 0 1 0 | 0 0 -5 1 <0,0,-5> 0.5 0 0 0 | 0 1 0 0 | 0 0 -1.1111 -1 | 0 0 -1.1111 0 0 1 5 0.5 0 0 0 | 0 1 0 0 | 0 0 -0.25 0 | 0 0 -0.25 1 <1,1,0>
axis 0 1 0 0 | -1 0 0 0 | 0 0 1 0 | 0 0 0 1 True { {M11:2 M12:0 M13:0 M14:0} {M21:0 M22:2

*/

import System;

using System;
using System.Numerics;

class Program
{
    static String R(Single v)
    {
        Double r = Math.Round((Double)v * 10000) / 10000;
        if (r == 0)
            r = 0;

        return r.ToString();
    }

    static String V2(Vector2 v) => "<" + R(v.X) + "," + R(v.Y) + ">";

    static String V3(Vector3 v) => "<" + R(v.X) + "," + R(v.Y) + "," + R(v.Z) + ">";

    static String V4(Vector4 v) => "<" + R(v.X) + "," + R(v.Y) + "," + R(v.Z) + "," + R(v.W) + ">";

    static String Q(Quaternion q) => "<" + R(q.X) + "," + R(q.Y) + "," + R(q.Z) + "," + R(q.W) + ">";

    static String M(Matrix4x4 m)
    {
        String s = "";
        for (Int32 r = 0; r < 4; r++)
        {
            for (Int32 c = 0; c < 4; c++)
                s += R(m[r, c]) + (c < 3 ? " " : "");

            s += r < 3 ? " | " : "";
        }

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Vector2 a2 = new Vector2(3, 4), b2 = new Vector2(1, -2);
        Console.WriteLine("v2 " + V2(a2 + b2) + " " + V2(a2 - b2) + " " + V2(a2 * b2) + " " + V2(a2 * 2) + " " + V2(2 * a2) + " " + V2(a2 / 2) + " " + V2(-a2) + " " + R(a2.Length()) + " " + R(Vector2.Dot(a2, b2))
            + " " + R(Vector2.Distance(a2, b2)) + " " + V2(Vector2.Normalize(a2)) + " " + V2(Vector2.Lerp(a2, b2, 0.25f)) + " " + V2(Vector2.Min(a2, b2)) + V2(Vector2.Max(a2, b2)) + " " + V2(Vector2.Clamp(a2, Vector2.Zero, Vector2.One))
            + " " + V2(Vector2.Abs(b2)) + " " + V2(Vector2.SquareRoot(new Vector2(4, 9))) + " " + (a2 == new Vector2(3, 4)) + " " + (a2 != b2) + " " + a2.Equals(new Vector2(3, 4)));
        Console.WriteLine("v2 more " + V2(Vector2.Reflect(new Vector2(1, -1), Vector2.UnitY)) + " " + a2[0] + a2[1] + " " + a2.ToString() + " " + new Vector2(2.5f).ToString() + " " + V2(Vector2.UnitX + Vector2.UnitY) + " " + (a2.GetHashCode() == new Vector2(3, 4).GetHashCode()));

        Vector3 a = new Vector3(1, 2, 3), b = new Vector3(4, 5, 6);
        Console.WriteLine("v3 " + V3(a + b) + " " + V3(a - b) + " " + V3(a * b) + " " + V3(b / a) + " " + R(Vector3.Dot(a, b)) + " " + V3(Vector3.Cross(a, b)) + " " + V3(Vector3.Cross(Vector3.UnitX, Vector3.UnitY))
            + " " + R(a.Length()) + " " + R(a.LengthSquared()) + " " + R(Vector3.Distance(a, b)) + " " + V3(Vector3.Normalize(new Vector3(0, 3, 4))) + " " + V3(Vector3.Lerp(a, b, 0.5f))
            + " " + V3(Vector3.Min(a, b)) + V3(Vector3.Max(a, new Vector3(2, 0, 9))) + " " + V3(new Vector3(new Vector2(7, 8), 9)) + " " + a.ToString());
        Console.WriteLine("v3 reflect " + V3(Vector3.Reflect(new Vector3(1, -1, 0), Vector3.UnitY)) + " " + R(Vector3.Dot(Vector3.Cross(a, b), a)) + " " + R(Vector3.Dot(Vector3.Cross(a, b), b)));

        Vector4 a4 = new Vector4(1, 2, 3, 4), b4 = new Vector4(5, 6, 7, 8);
        Console.WriteLine("v4 " + V4(a4 + b4) + " " + V4(b4 - a4) + " " + R(Vector4.Dot(a4, b4)) + " " + R(a4.Length()) + " " + V4(Vector4.Normalize(new Vector4(0, 0, 3, 4))) + " " + V4(new Vector4(new Vector3(1, 2, 3), 4)) + " " + V4(new Vector4(new Vector2(1, 2), 3, 4))
            + " " + V4(Vector4.Lerp(a4, b4, 0.5f)) + " " + a4.ToString() + " " + a4[3]);

        Boolean threw = false;
        try { Single x = a4[4]; } catch (OutOfRangeException) { threw = true; }
        Single[] copy = new Single[4];
        a4.CopyTo(copy);
        Console.WriteLine("index " + threw + " " + copy[0] + copy[1] + copy[2] + copy[3]);

        // Rotations: a point is a row that is multiplied by the matrix; the turn is counterclockwise.
        Single quarter = MathF.PI / 2;
        Console.WriteLine("rotations " + V3(Vector3.Transform(Vector3.UnitX, Matrix4x4.CreateRotationZ(quarter))) + " " + V3(Vector3.Transform(Vector3.UnitY, Matrix4x4.CreateRotationX(quarter)))
            + " " + V3(Vector3.Transform(Vector3.UnitZ, Matrix4x4.CreateRotationY(quarter))) + " " + V3(Vector3.Transform(new Vector3(1, 2, 3), Matrix4x4.CreateTranslation(10, 20, 30)))
            + " " + V3(Vector3.TransformNormal(new Vector3(1, 2, 3), Matrix4x4.CreateTranslation(10, 20, 30))) + " " + V3(Vector3.Transform(new Vector3(1, 2, 3), Matrix4x4.CreateScale(2, 3, 4))) + " " + V2(Vector2.Transform(new Vector2(1, 0), Matrix4x4.CreateRotationZ(quarter)))
            + " " + V4(Vector4.Transform(new Vector4(1, 2, 3, 1), Matrix4x4.CreateTranslation(1, 1, 1))));

        Quaternion qz = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, quarter);
        Console.WriteLine("quaternion " + Q(qz) + " " + V3(Vector3.Transform(Vector3.UnitX, qz)) + " " + R(qz.Length()) + " " + Q(Quaternion.Identity) + " " + Quaternion.Identity.IsIdentity + " " + Q(Quaternion.Conjugate(qz)) + " " + Q(qz * Quaternion.Inverse(qz))
            + " " + M(Matrix4x4.CreateFromQuaternion(qz)) + " " + (M(Matrix4x4.CreateFromQuaternion(qz)) == M(Matrix4x4.CreateRotationZ(quarter))));
        Quaternion qx = Quaternion.CreateFromAxisAngle(Vector3.UnitX, quarter);
        Quaternion both = Quaternion.Concatenate(qx, qz);
        Console.WriteLine("quaternion 2 " + V3(Vector3.Transform(Vector3.UnitY, both)) + " " + V3(Vector3.Transform(Vector3.UnitY, qz * qx)) + " " + Q(Quaternion.Slerp(Quaternion.Identity, qz, 0.5f)) + " " + Q(Quaternion.Lerp(Quaternion.Identity, qz, 0.5f))
            + " " + Q(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationZ(quarter))) + " " + Q(Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationX(3))) + " " + Q(Quaternion.CreateFromYawPitchRoll(quarter, 0, 0)) + " " + qz.ToString());

        // The matrices: the product (the first one is applied first), the inverse, the transpose, the determinant.
        Matrix4x4 t = Matrix4x4.CreateTranslation(1, 2, 3);
        Matrix4x4 s = Matrix4x4.CreateScale(2);
        Matrix4x4 m = s * t;
        Matrix4x4 inverse;
        Boolean ok = Matrix4x4.Invert(m, out inverse);
        Console.WriteLine("matrix " + M(m) + " " + V3(Vector3.Transform(new Vector3(1, 1, 1), m)) + " " + ok + " " + M(inverse) + " " + (M(m * inverse) == M(Matrix4x4.Identity)) + " " + R(m.GetDeterminant()) + " " + V3(m.Translation) + " " + m.IsIdentity + " " + Matrix4x4.Identity.IsIdentity);
        Matrix4x4 r = Matrix4x4.CreateRotationY(0.7f) * Matrix4x4.CreateTranslation(3, -1, 2) * Matrix4x4.CreateScale(1, 2, 3);
        Matrix4x4 ri;
        Matrix4x4.Invert(r, out ri);
        Console.WriteLine("inverse " + (M(r * ri) == M(Matrix4x4.Identity)) + " " + (M(ri * r) == M(Matrix4x4.Identity)) + " " + R(r.GetDeterminant()) + " " + M(Matrix4x4.Transpose(m)));
        Matrix4x4 singular;
        Console.WriteLine("singular " + Matrix4x4.Invert(Matrix4x4.CreateScale(1, 0, 1), out singular) + " " + Single.IsNaN(singular.M11) + " " + R((m + s).M11) + " " + R((m - s).M11) + " " + R((-m).M11) + " " + R((m * 2).M11) + " " + (m == m) + " " + (m != s)
            + " " + R(Matrix4x4.Lerp(Matrix4x4.Identity, s, 0.5f).M11));

        // The camera: the view looks down the -Z axis, the projection maps the near plane to 0 and the far one to 1 (the right handed).
        Matrix4x4 view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 5), Vector3.Zero, Vector3.UnitY);
        Matrix4x4 projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 2, 2, 1, 10);
        Vector4 inFront = Vector4.Transform(new Vector4(0, 0, 0, 1), view * projection);
        Vector4 nearPoint = Vector4.Transform(new Vector4(0, 0, -1, 1), projection);
        Vector4 farPoint = Vector4.Transform(new Vector4(0, 0, -10, 1), projection);
        Console.WriteLine("camera " + M(view) + " " + V3(Vector3.Transform(Vector3.Zero, view)) + " " + M(projection) + " " + R(nearPoint.Z / nearPoint.W) + " " + R(farPoint.Z / farPoint.W) + " " + R(inFront.W)
            + " " + M(Matrix4x4.CreateOrthographic(4, 2, 1, 5)) + " " + V3(Vector3.Transform(new Vector3(2, 1, -1), Matrix4x4.CreateOrthographic(4, 2, 1, 5))));
        Console.WriteLine("axis " + M(Matrix4x4.CreateFromAxisAngle(Vector3.UnitZ, quarter)) + " " + (M(Matrix4x4.CreateFromYawPitchRoll(0.3f, 0.2f, 0.1f)) == M(Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(0.3f, 0.2f, 0.1f)))) + " " + m.ToString().Substring(0, 40));
    }
}

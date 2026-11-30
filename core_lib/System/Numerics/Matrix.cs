/*
 *  System.dll
 *
 *  Quaternion and Matrix4x4 (System.Numerics): the rotations and the transformations of the graphics (made by tools/gen_matrix.py). The matrix
 *  has the elements by rows, a point is a row that is multiplied by the matrix (v * M), the translation is in M41, M42, M43 (as in .NET). The
 *  elements are properties: a field of a type of the library cannot be read by another assembly yet.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public struct Quaternion : IStringable
{
    private Single __x;
    private Single __y;
    private Single __z;
    private Single __w;

    public Quaternion(Single x, Single y, Single z, Single w)
    {
        __x = x;
        __y = y;
        __z = z;
        __w = w;
    }

    public Quaternion(Vector3 vectorPart, Single scalarPart)
    {
        __x = vectorPart.X;
        __y = vectorPart.Y;
        __z = vectorPart.Z;
        __w = scalarPart;
    }

    public Single X
    {
        get { return __x; }
        set { __x = value; }
    }

    public Single Y
    {
        get { return __y; }
        set { __y = value; }
    }

    public Single Z
    {
        get { return __z; }
        set { __z = value; }
    }

    public Single W
    {
        get { return __w; }
        set { __w = value; }
    }

    public static Quaternion Identity => new Quaternion(0, 0, 0, 1);

    public Boolean IsIdentity => __x == 0 && __y == 0 && __z == 0 && __w == 1;

    public Single LengthSquared() => __x * __x + __y * __y + __z * __z + __w * __w;

    public Single Length() => MathF.Sqrt(LengthSquared());

    public static Quaternion Normalize(Quaternion value)
    {
        Single length = value.Length();
        return new Quaternion(value.__x / length, value.__y / length, value.__z / length, value.__w / length);
    }

    public static Quaternion Conjugate(Quaternion value) => new Quaternion(-value.__x, -value.__y, -value.__z, value.__w);

    public static Quaternion Inverse(Quaternion value)
    {
        Single lengthSquared = value.LengthSquared();
        return new Quaternion(-value.__x / lengthSquared, -value.__y / lengthSquared, -value.__z / lengthSquared, value.__w / lengthSquared);
    }

    public static Single Dot(Quaternion a, Quaternion b) => a.__x * b.__x + a.__y * b.__y + a.__z * b.__z + a.__w * b.__w;

    public static Quaternion Negate(Quaternion value) => -value;

    public static Quaternion Add(Quaternion a, Quaternion b) => a + b;

    public static Quaternion Subtract(Quaternion a, Quaternion b) => a - b;

    public static Quaternion Multiply(Quaternion a, Quaternion b) => a * b;

    public static Quaternion Multiply(Quaternion a, Single b) => new Quaternion(a.__x * b, a.__y * b, a.__z * b, a.__w * b);

    // The rotation value1, then the rotation value2 (value2 * value1 in the product that .NET has).
    public static Quaternion Concatenate(Quaternion value1, Quaternion value2) => value2 * value1;

    public static Quaternion Lerp(Quaternion a, Quaternion b, Single amount)
    {
        Single t = amount;
        Single t1 = 1 - t;
        Single dot = Dot(a, b);
        Quaternion r;

        if (dot >= 0)
            r = new Quaternion(t1 * a.__x + t * b.__x, t1 * a.__y + t * b.__y, t1 * a.__z + t * b.__z, t1 * a.__w + t * b.__w);
        else
            r = new Quaternion(t1 * a.__x - t * b.__x, t1 * a.__y - t * b.__y, t1 * a.__z - t * b.__z, t1 * a.__w - t * b.__w);

        return Normalize(r);
    }

    public static Quaternion Slerp(Quaternion a, Quaternion b, Single amount)
    {
        Single cosOmega = Dot(a, b);
        Boolean flip = false;

        if (cosOmega < 0)
        {
            flip = true;
            cosOmega = -cosOmega;
        }

        Single s1, s2;

        if (cosOmega > 0.999999f)
        {
            // The two are almost the same: a straight line.
            s1 = 1 - amount;
            s2 = flip ? -amount : amount;
        }
        else
        {
            Single omega = MathF.Acos(cosOmega);
            Single invSinOmega = 1 / MathF.Sin(omega);

            s1 = MathF.Sin((1 - amount) * omega) * invSinOmega;
            s2 = flip ? -MathF.Sin(amount * omega) * invSinOmega : MathF.Sin(amount * omega) * invSinOmega;
        }

        return new Quaternion(s1 * a.__x + s2 * b.__x, s1 * a.__y + s2 * b.__y, s1 * a.__z + s2 * b.__z, s1 * a.__w + s2 * b.__w);
    }

    // The rotation of the angle (radians) round the axis (its length is 1).
    public static Quaternion CreateFromAxisAngle(Vector3 axis, Single angle)
    {
        Single half = angle * 0.5f;
        Single s = MathF.Sin(half);
        return new Quaternion(axis.X * s, axis.Y * s, axis.Z * s, MathF.Cos(half));
    }

    public static Quaternion CreateFromYawPitchRoll(Single yaw, Single pitch, Single roll)
    {
        Single sr = MathF.Sin(roll * 0.5f), cr = MathF.Cos(roll * 0.5f);
        Single sp = MathF.Sin(pitch * 0.5f), cp = MathF.Cos(pitch * 0.5f);
        Single sy = MathF.Sin(yaw * 0.5f), cy = MathF.Cos(yaw * 0.5f);

        return new Quaternion(cy * sp * cr + sy * cp * sr, sy * cp * cr - cy * sp * sr, cy * cp * sr - sy * sp * cr, cy * cp * cr + sy * sp * sr);
    }

    public static Quaternion CreateFromRotationMatrix(Matrix4x4 matrix)
    {
        Single trace = matrix.M11 + matrix.M22 + matrix.M33;

        if (trace > 0)
        {
            Single s = MathF.Sqrt(trace + 1);
            Single inverse = 0.5f / s;
            return new Quaternion((matrix.M23 - matrix.M32) * inverse, (matrix.M31 - matrix.M13) * inverse, (matrix.M12 - matrix.M21) * inverse, s * 0.5f);
        }

        if (matrix.M11 >= matrix.M22 && matrix.M11 >= matrix.M33)
        {
            Single s = MathF.Sqrt(1 + matrix.M11 - matrix.M22 - matrix.M33);
            Single inverse = 0.5f / s;
            return new Quaternion(0.5f * s, (matrix.M12 + matrix.M21) * inverse, (matrix.M13 + matrix.M31) * inverse, (matrix.M23 - matrix.M32) * inverse);
        }

        if (matrix.M22 > matrix.M33)
        {
            Single s = MathF.Sqrt(1 + matrix.M22 - matrix.M11 - matrix.M33);
            Single inverse = 0.5f / s;
            return new Quaternion((matrix.M21 + matrix.M12) * inverse, 0.5f * s, (matrix.M32 + matrix.M23) * inverse, (matrix.M31 - matrix.M13) * inverse);
        }

        Single t = MathF.Sqrt(1 + matrix.M33 - matrix.M11 - matrix.M22);
        Single u = 0.5f / t;
        return new Quaternion((matrix.M31 + matrix.M13) * u, (matrix.M32 + matrix.M23) * u, 0.5f * t, (matrix.M12 - matrix.M21) * u);
    }

    public static Quaternion operator +(Quaternion a, Quaternion b) => new Quaternion(a.__x + b.__x, a.__y + b.__y, a.__z + b.__z, a.__w + b.__w);

    public static Quaternion operator -(Quaternion a, Quaternion b) => new Quaternion(a.__x - b.__x, a.__y - b.__y, a.__z - b.__z, a.__w - b.__w);

    public static Quaternion operator -(Quaternion a) => new Quaternion(-a.__x, -a.__y, -a.__z, -a.__w);

    public static Quaternion operator *(Quaternion value1, Quaternion value2)
    {
        Single q1x = value1.__x, q1y = value1.__y, q1z = value1.__z, q1w = value1.__w;
        Single q2x = value2.__x, q2y = value2.__y, q2z = value2.__z, q2w = value2.__w;

        Single cx = q1y * q2z - q1z * q2y;
        Single cy = q1z * q2x - q1x * q2z;
        Single cz = q1x * q2y - q1y * q2x;
        Single dot = q1x * q2x + q1y * q2y + q1z * q2z;

        return new Quaternion(q1x * q2w + q2x * q1w + cx, q1y * q2w + q2y * q1w + cy, q1z * q2w + q2z * q1w + cz, q1w * q2w - dot);
    }

    public static Quaternion operator *(Quaternion a, Single b) => Multiply(a, b);

    public static Boolean operator ==(Quaternion a, Quaternion b) => a.__x == b.__x && a.__y == b.__y && a.__z == b.__z && a.__w == b.__w;

    public static Boolean operator !=(Quaternion a, Quaternion b) => !(a == b);

    public Boolean Equals(Quaternion other) => this == other;

    public Boolean Equals(Object? obj) => obj is Quaternion && this == (Quaternion)obj;

    public Int32 GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(__x);
        hash.Add(__y);
        hash.Add(__z);
        hash.Add(__w);
        return hash.ToHashCode();
    }

    // {X:1 Y:2 Z:3 W:4}
    public String ToString() => "{X:" + __x.ToString() + " Y:" + __y.ToString() + " Z:" + __z.ToString() + " W:" + __w.ToString() + "}";
}

////////// ////////// ////////// ////////// //////////

public struct Matrix4x4 : IStringable
{

    private Single __m11;
    private Single __m12;
    private Single __m13;
    private Single __m14;
    private Single __m21;
    private Single __m22;
    private Single __m23;
    private Single __m24;
    private Single __m31;
    private Single __m32;
    private Single __m33;
    private Single __m34;
    private Single __m41;
    private Single __m42;
    private Single __m43;
    private Single __m44;

    public Matrix4x4(Single m11, Single m12, Single m13, Single m14, Single m21, Single m22, Single m23, Single m24, Single m31, Single m32, Single m33, Single m34, Single m41, Single m42, Single m43, Single m44)
    {
        __m11 = m11;
        __m12 = m12;
        __m13 = m13;
        __m14 = m14;
        __m21 = m21;
        __m22 = m22;
        __m23 = m23;
        __m24 = m24;
        __m31 = m31;
        __m32 = m32;
        __m33 = m33;
        __m34 = m34;
        __m41 = m41;
        __m42 = m42;
        __m43 = m43;
        __m44 = m44;
    }

    public Single M11
    {
        get { return __m11; }
        set { __m11 = value; }
    }

    public Single M12
    {
        get { return __m12; }
        set { __m12 = value; }
    }

    public Single M13
    {
        get { return __m13; }
        set { __m13 = value; }
    }

    public Single M14
    {
        get { return __m14; }
        set { __m14 = value; }
    }

    public Single M21
    {
        get { return __m21; }
        set { __m21 = value; }
    }

    public Single M22
    {
        get { return __m22; }
        set { __m22 = value; }
    }

    public Single M23
    {
        get { return __m23; }
        set { __m23 = value; }
    }

    public Single M24
    {
        get { return __m24; }
        set { __m24 = value; }
    }

    public Single M31
    {
        get { return __m31; }
        set { __m31 = value; }
    }

    public Single M32
    {
        get { return __m32; }
        set { __m32 = value; }
    }

    public Single M33
    {
        get { return __m33; }
        set { __m33 = value; }
    }

    public Single M34
    {
        get { return __m34; }
        set { __m34 = value; }
    }

    public Single M41
    {
        get { return __m41; }
        set { __m41 = value; }
    }

    public Single M42
    {
        get { return __m42; }
        set { __m42 = value; }
    }

    public Single M43
    {
        get { return __m43; }
        set { __m43 = value; }
    }

    public Single M44
    {
        get { return __m44; }
        set { __m44 = value; }
    }

    public static Matrix4x4 Identity => new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);

    public Boolean IsIdentity => this == Identity;

    public Vector3 Translation
    {
        get { return new Vector3(__m41, __m42, __m43); }

        set
        {
            __m41 = value.X;
            __m42 = value.Y;
            __m43 = value.Z;
        }
    }

    public Single this[Int32 row, Int32 column]
    {
        get
        {
            switch (row * 4 + column)
            {
                case 0:
                    return __m11;

                case 1:
                    return __m12;

                case 2:
                    return __m13;

                case 3:
                    return __m14;

                case 4:
                    return __m21;

                case 5:
                    return __m22;

                case 6:
                    return __m23;

                case 7:
                    return __m24;

                case 8:
                    return __m31;

                case 9:
                    return __m32;

                case 10:
                    return __m33;

                case 11:
                    return __m34;

                case 12:
                    return __m41;

                case 13:
                    return __m42;

                case 14:
                    return __m43;

                case 15:
                    return __m44;

                default:
                    throw new OutOfRangeException();
            }
        }
    }

    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(
        a.__m11 * b.__m11 + a.__m12 * b.__m21 + a.__m13 * b.__m31 + a.__m14 * b.__m41,
        a.__m11 * b.__m12 + a.__m12 * b.__m22 + a.__m13 * b.__m32 + a.__m14 * b.__m42,
        a.__m11 * b.__m13 + a.__m12 * b.__m23 + a.__m13 * b.__m33 + a.__m14 * b.__m43,
        a.__m11 * b.__m14 + a.__m12 * b.__m24 + a.__m13 * b.__m34 + a.__m14 * b.__m44,
        a.__m21 * b.__m11 + a.__m22 * b.__m21 + a.__m23 * b.__m31 + a.__m24 * b.__m41,
        a.__m21 * b.__m12 + a.__m22 * b.__m22 + a.__m23 * b.__m32 + a.__m24 * b.__m42,
        a.__m21 * b.__m13 + a.__m22 * b.__m23 + a.__m23 * b.__m33 + a.__m24 * b.__m43,
        a.__m21 * b.__m14 + a.__m22 * b.__m24 + a.__m23 * b.__m34 + a.__m24 * b.__m44,
        a.__m31 * b.__m11 + a.__m32 * b.__m21 + a.__m33 * b.__m31 + a.__m34 * b.__m41,
        a.__m31 * b.__m12 + a.__m32 * b.__m22 + a.__m33 * b.__m32 + a.__m34 * b.__m42,
        a.__m31 * b.__m13 + a.__m32 * b.__m23 + a.__m33 * b.__m33 + a.__m34 * b.__m43,
        a.__m31 * b.__m14 + a.__m32 * b.__m24 + a.__m33 * b.__m34 + a.__m34 * b.__m44,
        a.__m41 * b.__m11 + a.__m42 * b.__m21 + a.__m43 * b.__m31 + a.__m44 * b.__m41,
        a.__m41 * b.__m12 + a.__m42 * b.__m22 + a.__m43 * b.__m32 + a.__m44 * b.__m42,
        a.__m41 * b.__m13 + a.__m42 * b.__m23 + a.__m43 * b.__m33 + a.__m44 * b.__m43,
        a.__m41 * b.__m14 + a.__m42 * b.__m24 + a.__m43 * b.__m34 + a.__m44 * b.__m44);

    public static Matrix4x4 operator *(Matrix4x4 a, Single b) => new Matrix4x4(a.__m11 * b, a.__m12 * b, a.__m13 * b, a.__m14 * b, a.__m21 * b, a.__m22 * b, a.__m23 * b, a.__m24 * b, a.__m31 * b, a.__m32 * b, a.__m33 * b, a.__m34 * b, a.__m41 * b, a.__m42 * b, a.__m43 * b, a.__m44 * b);

    public static Matrix4x4 operator +(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(a.__m11 + b.__m11, a.__m12 + b.__m12, a.__m13 + b.__m13, a.__m14 + b.__m14, a.__m21 + b.__m21, a.__m22 + b.__m22, a.__m23 + b.__m23, a.__m24 + b.__m24, a.__m31 + b.__m31, a.__m32 + b.__m32, a.__m33 + b.__m33, a.__m34 + b.__m34, a.__m41 + b.__m41, a.__m42 + b.__m42, a.__m43 + b.__m43, a.__m44 + b.__m44);

    public static Matrix4x4 operator -(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4(a.__m11 - b.__m11, a.__m12 - b.__m12, a.__m13 - b.__m13, a.__m14 - b.__m14, a.__m21 - b.__m21, a.__m22 - b.__m22, a.__m23 - b.__m23, a.__m24 - b.__m24, a.__m31 - b.__m31, a.__m32 - b.__m32, a.__m33 - b.__m33, a.__m34 - b.__m34, a.__m41 - b.__m41, a.__m42 - b.__m42, a.__m43 - b.__m43, a.__m44 - b.__m44);

    public static Matrix4x4 operator -(Matrix4x4 a) => new Matrix4x4(-a.__m11, -a.__m12, -a.__m13, -a.__m14, -a.__m21, -a.__m22, -a.__m23, -a.__m24, -a.__m31, -a.__m32, -a.__m33, -a.__m34, -a.__m41, -a.__m42, -a.__m43, -a.__m44);

    public static Boolean operator ==(Matrix4x4 a, Matrix4x4 b) => a.__m11 == b.__m11 && a.__m12 == b.__m12 && a.__m13 == b.__m13 && a.__m14 == b.__m14 && a.__m21 == b.__m21 && a.__m22 == b.__m22 && a.__m23 == b.__m23 && a.__m24 == b.__m24 && a.__m31 == b.__m31 && a.__m32 == b.__m32 && a.__m33 == b.__m33 && a.__m34 == b.__m34 && a.__m41 == b.__m41 && a.__m42 == b.__m42 && a.__m43 == b.__m43 && a.__m44 == b.__m44;

    public static Boolean operator !=(Matrix4x4 a, Matrix4x4 b) => !(a == b);

    public static Matrix4x4 Transpose(Matrix4x4 m) => new Matrix4x4(m.__m11, m.__m21, m.__m31, m.__m41, m.__m12, m.__m22, m.__m32, m.__m42, m.__m13, m.__m23, m.__m33, m.__m43, m.__m14, m.__m24, m.__m34, m.__m44);

    public static Matrix4x4 Multiply(Matrix4x4 a, Matrix4x4 b) => a * b;

    public static Matrix4x4 Multiply(Matrix4x4 a, Single b) => a * b;

    public static Matrix4x4 Add(Matrix4x4 a, Matrix4x4 b) => a + b;

    public static Matrix4x4 Subtract(Matrix4x4 a, Matrix4x4 b) => a - b;

    public static Matrix4x4 Negate(Matrix4x4 a) => -a;

    public static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, Single amount) => a + (b - a) * amount;

    public Single GetDeterminant()
    {
        Single a = __m11, b = __m12, c = __m13, d = __m14;
        Single e = __m21, f = __m22, g = __m23, h = __m24;
        Single i = __m31, j = __m32, k = __m33, l = __m34;
        Single m = __m41, n = __m42, o = __m43, p = __m44;

        Single kp_lo = k * p - l * o;
        Single jp_ln = j * p - l * n;
        Single jo_kn = j * o - k * n;
        Single ip_lm = i * p - l * m;
        Single io_km = i * o - k * m;
        Single in_jm = i * n - j * m;

        return a * (f * kp_lo - g * jp_ln + h * jo_kn)
             - b * (e * kp_lo - g * ip_lm + h * io_km)
             + c * (e * jp_ln - f * ip_lm + h * in_jm)
             - d * (e * jo_kn - f * io_km + g * in_jm);
    }

    // The inverse of the matrix; false when it has none (the determinant is zero): the result is a matrix of NaN.
    public static Boolean Invert(Matrix4x4 matrix, out Matrix4x4 result)
    {
        Single a = matrix.__m11, b = matrix.__m12, c = matrix.__m13, d = matrix.__m14;
        Single e = matrix.__m21, f = matrix.__m22, g = matrix.__m23, h = matrix.__m24;
        Single i = matrix.__m31, j = matrix.__m32, k = matrix.__m33, l = matrix.__m34;
        Single m = matrix.__m41, n = matrix.__m42, o = matrix.__m43, p = matrix.__m44;

        Single kp_lo = k * p - l * o;
        Single jp_ln = j * p - l * n;
        Single jo_kn = j * o - k * n;
        Single ip_lm = i * p - l * m;
        Single io_km = i * o - k * m;
        Single in_jm = i * n - j * m;

        Single a11 = f * kp_lo - g * jp_ln + h * jo_kn;
        Single a12 = -(e * kp_lo - g * ip_lm + h * io_km);
        Single a13 = e * jp_ln - f * ip_lm + h * in_jm;
        Single a14 = -(e * jo_kn - f * io_km + g * in_jm);

        Single det = a * a11 + b * a12 + c * a13 + d * a14;

        if (MathF.Abs(det) < Single.Epsilon)
        {
            Single nan = Single.NaN;
            result = new Matrix4x4(nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan, nan);
            return false;
        }

        Single invDet = 1 / det;

        Single gp_ho = g * p - h * o;
        Single fp_hn = f * p - h * n;
        Single fo_gn = f * o - g * n;
        Single ep_hm = e * p - h * m;
        Single eo_gm = e * o - g * m;
        Single en_fm = e * n - f * m;

        Single gl_hk = g * l - h * k;
        Single fl_hj = f * l - h * j;
        Single fk_gj = f * k - g * j;
        Single el_hi = e * l - h * i;
        Single ek_gi = e * k - g * i;
        Single ej_fi = e * j - f * i;

        result = new Matrix4x4(
            a11 * invDet,
            -(b * kp_lo - c * jp_ln + d * jo_kn) * invDet,
            (b * gp_ho - c * fp_hn + d * fo_gn) * invDet,
            -(b * gl_hk - c * fl_hj + d * fk_gj) * invDet,

            a12 * invDet,
            (a * kp_lo - c * ip_lm + d * io_km) * invDet,
            -(a * gp_ho - c * ep_hm + d * eo_gm) * invDet,
            (a * gl_hk - c * el_hi + d * ek_gi) * invDet,

            a13 * invDet,
            -(a * jp_ln - b * ip_lm + d * in_jm) * invDet,
            (a * fp_hn - b * ep_hm + d * en_fm) * invDet,
            -(a * fl_hj - b * el_hi + d * ej_fi) * invDet,

            a14 * invDet,
            (a * jo_kn - b * io_km + c * in_jm) * invDet,
            -(a * fo_gn - b * eo_gm + c * en_fm) * invDet,
            (a * fk_gj - b * ek_gi + c * ej_fi) * invDet);

        return true;
    }

    public static Matrix4x4 CreateTranslation(Vector3 position) => new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, position.X, position.Y, position.Z, 1);

    public static Matrix4x4 CreateTranslation(Single x, Single y, Single z) => new Matrix4x4(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1);

    public static Matrix4x4 CreateScale(Vector3 scales) => new Matrix4x4(scales.X, 0, 0, 0, 0, scales.Y, 0, 0, 0, 0, scales.Z, 0, 0, 0, 0, 1);

    public static Matrix4x4 CreateScale(Single x, Single y, Single z) => new Matrix4x4(x, 0, 0, 0, 0, y, 0, 0, 0, 0, z, 0, 0, 0, 0, 1);

    public static Matrix4x4 CreateScale(Single scale) => CreateScale(scale, scale, scale);

    public static Matrix4x4 CreateRotationX(Single radians)
    {
        Single c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Matrix4x4(1, 0, 0, 0, 0, c, s, 0, 0, -s, c, 0, 0, 0, 0, 1);
    }

    public static Matrix4x4 CreateRotationY(Single radians)
    {
        Single c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Matrix4x4(c, 0, -s, 0, 0, 1, 0, 0, s, 0, c, 0, 0, 0, 0, 1);
    }

    public static Matrix4x4 CreateRotationZ(Single radians)
    {
        Single c = MathF.Cos(radians), s = MathF.Sin(radians);
        return new Matrix4x4(c, s, 0, 0, -s, c, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
    }

    public static Matrix4x4 CreateFromAxisAngle(Vector3 axis, Single angle) => CreateFromQuaternion(Quaternion.CreateFromAxisAngle(axis, angle));

    public static Matrix4x4 CreateFromYawPitchRoll(Single yaw, Single pitch, Single roll) => CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll));

    public static Matrix4x4 CreateFromQuaternion(Quaternion q)
    {
        Single xx = q.X * q.X, yy = q.Y * q.Y, zz = q.Z * q.Z;
        Single xy = q.X * q.Y, wz = q.Z * q.W, xz = q.Z * q.X, wy = q.Y * q.W, yz = q.Y * q.Z, wx = q.X * q.W;

        return new Matrix4x4(
            1 - 2 * (yy + zz), 2 * (xy + wz), 2 * (xz - wy), 0,
            2 * (xy - wz), 1 - 2 * (zz + xx), 2 * (yz + wx), 0,
            2 * (xz + wy), 2 * (yz - wx), 1 - 2 * (yy + xx), 0,
            0, 0, 0, 1);
    }

    // The view of a camera that looks from the position to the target (the right handed system).
    public static Matrix4x4 CreateLookAt(Vector3 cameraPosition, Vector3 cameraTarget, Vector3 cameraUpVector)
    {
        Vector3 z = Vector3.Normalize(cameraPosition - cameraTarget);
        Vector3 x = Vector3.Normalize(Vector3.Cross(cameraUpVector, z));
        Vector3 y = Vector3.Cross(z, x);

        return new Matrix4x4(x.X, y.X, z.X, 0, x.Y, y.Y, z.Y, 0, x.Z, y.Z, z.Z, 0,
            -Vector3.Dot(x, cameraPosition), -Vector3.Dot(y, cameraPosition), -Vector3.Dot(z, cameraPosition), 1);
    }

    public static Matrix4x4 CreatePerspectiveFieldOfView(Single fieldOfView, Single aspectRatio, Single nearPlaneDistance, Single farPlaneDistance)
    {
        Single yScale = 1 / MathF.Tan(fieldOfView * 0.5f);
        Single xScale = yScale / aspectRatio;
        Single range = farPlaneDistance / (nearPlaneDistance - farPlaneDistance);

        return new Matrix4x4(xScale, 0, 0, 0, 0, yScale, 0, 0, 0, 0, range, -1, 0, 0, nearPlaneDistance * range, 0);
    }

    public static Matrix4x4 CreateOrthographic(Single width, Single height, Single zNearPlane, Single zFarPlane)
    {
        Single range = 1 / (zNearPlane - zFarPlane);
        return new Matrix4x4(2 / width, 0, 0, 0, 0, 2 / height, 0, 0, 0, 0, range, 0, 0, 0, range * zNearPlane, 1);
    }

    public Boolean Equals(Matrix4x4 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Matrix4x4 && this == (Matrix4x4)obj;

    public Int32 GetHashCode()
    {
        HashCode hash = new HashCode();

        hash.Add(__m11);
        hash.Add(__m12);
        hash.Add(__m13);
        hash.Add(__m14);
        hash.Add(__m21);
        hash.Add(__m22);
        hash.Add(__m23);
        hash.Add(__m24);
        hash.Add(__m31);
        hash.Add(__m32);
        hash.Add(__m33);
        hash.Add(__m34);
        hash.Add(__m41);
        hash.Add(__m42);
        hash.Add(__m43);
        hash.Add(__m44);
        return hash.ToHashCode();
    }

    // { {M11:1 M12:0 M13:0 M14:0} {M21:0 M22:1 ...} ... }

    public String ToString() => "{ " + "{M11:" + __m11.ToString() + " M12:" + __m12.ToString() + " M13:" + __m13.ToString() + " M14:" + __m14.ToString() + "}" + " " + "{M21:" + __m21.ToString() + " M22:" + __m22.ToString() + " M23:" + __m23.ToString() + " M24:" + __m24.ToString() + "}" + " " + "{M31:" + __m31.ToString() + " M32:" + __m32.ToString() + " M33:" + __m33.ToString() + " M34:" + __m34.ToString() + "}" + " " + "{M41:" + __m41.ToString() + " M42:" + __m42.ToString() + " M43:" + __m43.ToString() + " M44:" + __m44.ToString() + "}" + " }";
}

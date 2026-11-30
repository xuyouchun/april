/*
 *  System.dll
 *
 *  Vector2, Vector3, Vector4 (System.Numerics): vectors of Single that have the operations of the graphics (made by tools/gen_vectors.py: the three
 *  types have the same members). The components are properties: a field of a type of the library cannot be read by another assembly yet.
 */

namespace Numerics;

////////// ////////// ////////// ////////// //////////

public struct Vector2 : IStringable
{
    private Single __x;
    private Single __y;

    public Vector2(Single x, Single y)
    {
        __x = x;
        __y = y;
    }

    // All the components are the value.
    public Vector2(Single value)
    {
        __x = value;
        __y = value;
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

    public Single this[Int32 index]
    {
        get
        {
            switch (index)
            {
                case 0:
                    return __x;

                case 1:
                    return __y;

                default:
                    throw new OutOfRangeException();
            }
        }

        set
        {
            switch (index)
            {
                case 0:
                    __x = value;
                    break;

                case 1:
                    __y = value;
                    break;

                default:
                    throw new OutOfRangeException();
            }
        }
    }

    public static Vector2 Zero => new Vector2(0);

    public static Vector2 One => new Vector2(1);

    public static Vector2 UnitX => new Vector2(1, 0);

    public static Vector2 UnitY => new Vector2(0, 1);

    public Single LengthSquared() => __x * __x + __y * __y;

    public Single Length() => MathF.Sqrt(LengthSquared());

    public static Single Dot(Vector2 a, Vector2 b) => a.__x * b.__x + a.__y * b.__y;

    public static Single Distance(Vector2 a, Vector2 b) => (a - b).Length();

    public static Single DistanceSquared(Vector2 a, Vector2 b) => (a - b).LengthSquared();

    public static Vector2 Normalize(Vector2 value)
    {
        Single length = value.Length();
        return value / length;
    }

    public static Vector2 Lerp(Vector2 a, Vector2 b, Single amount) => a + (b - a) * amount;

    public static Vector2 Min(Vector2 a, Vector2 b) => new Vector2(MathF.Min(a.__x, b.__x), MathF.Min(a.__y, b.__y));

    public static Vector2 Max(Vector2 a, Vector2 b) => new Vector2(MathF.Max(a.__x, b.__x), MathF.Max(a.__y, b.__y));

    public static Vector2 Clamp(Vector2 value, Vector2 min, Vector2 max) => Min(Max(value, min), max);

    public static Vector2 Abs(Vector2 value) => new Vector2(MathF.Abs(value.__x), MathF.Abs(value.__y));

    public static Vector2 SquareRoot(Vector2 value) => new Vector2(MathF.Sqrt(value.__x), MathF.Sqrt(value.__y));

    public static Vector2 Negate(Vector2 value) => -value;

    public static Vector2 Add(Vector2 a, Vector2 b) => a + b;

    public static Vector2 Subtract(Vector2 a, Vector2 b) => a - b;

    public static Vector2 Multiply(Vector2 a, Vector2 b) => a * b;

    public static Vector2 Multiply(Vector2 a, Single b) => a * b;

    public static Vector2 Multiply(Single a, Vector2 b) => b * a;

    public static Vector2 Divide(Vector2 a, Vector2 b) => a / b;

    public static Vector2 Divide(Vector2 a, Single b) => a / b;

    // The reflection of the vector on the surface that has the normal (the normal has the length 1).
    public static Vector2 Reflect(Vector2 vector, Vector2 normal) => vector - normal * (2 * Dot(vector, normal));

    public static Vector2 Transform(Vector2 position, Matrix4x4 matrix) => new Vector2(position.__x * matrix.M11 + position.__y * matrix.M21 + matrix.M41, position.__x * matrix.M12 + position.__y * matrix.M22 + matrix.M42);

    public static Vector2 TransformNormal(Vector2 normal, Matrix4x4 matrix) => new Vector2(normal.__x * matrix.M11 + normal.__y * matrix.M21, normal.__x * matrix.M12 + normal.__y * matrix.M22);

    public Void CopyTo(Single[] array) => CopyTo(array, 0);

    public Void CopyTo(Single[] array, Int32 index)
    {
        array[index + 0] = __x;
        array[index + 1] = __y;
    }

    public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.__x + b.__x, a.__y + b.__y);

    public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.__x - b.__x, a.__y - b.__y);

    public static Vector2 operator -(Vector2 a) => new Vector2(-a.__x, -a.__y);

    public static Vector2 operator *(Vector2 a, Vector2 b) => new Vector2(a.__x * b.__x, a.__y * b.__y);

    public static Vector2 operator *(Vector2 a, Single b) => new Vector2(a.__x * b, a.__y * b);

    public static Vector2 operator *(Single a, Vector2 b) => new Vector2(a * b.__x, a * b.__y);

    public static Vector2 operator /(Vector2 a, Vector2 b) => new Vector2(a.__x / b.__x, a.__y / b.__y);

    public static Vector2 operator /(Vector2 a, Single b) => new Vector2(a.__x / b, a.__y / b);

    public static Boolean operator ==(Vector2 a, Vector2 b) => a.__x == b.__x && a.__y == b.__y;

    public static Boolean operator !=(Vector2 a, Vector2 b) => !(a == b);

    public Boolean Equals(Vector2 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Vector2 && this == (Vector2)obj;

    public Int32 GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(__x);
        hash.Add(__y);
        return hash.ToHashCode();
    }

    // <1, 2, 3>
    public String ToString() => "<" + __x.ToString() + ", " + __y.ToString() + ">";

    public String ToString(String? format) => "<" + __x.ToString(format) + ", " + __y.ToString(format) + ">";
}

////////// ////////// ////////// ////////// //////////

public struct Vector3 : IStringable
{
    private Single __x;
    private Single __y;
    private Single __z;

    public Vector3(Single x, Single y, Single z)
    {
        __x = x;
        __y = y;
        __z = z;
    }

    // All the components are the value.
    public Vector3(Single value)
    {
        __x = value;
        __y = value;
        __z = value;
    }

    public Vector3(Vector2 value, Single z)
    {
        __x = value.X;
        __y = value.Y;
        __z = z;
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

    public Single this[Int32 index]
    {
        get
        {
            switch (index)
            {
                case 0:
                    return __x;

                case 1:
                    return __y;

                case 2:
                    return __z;

                default:
                    throw new OutOfRangeException();
            }
        }

        set
        {
            switch (index)
            {
                case 0:
                    __x = value;
                    break;

                case 1:
                    __y = value;
                    break;

                case 2:
                    __z = value;
                    break;

                default:
                    throw new OutOfRangeException();
            }
        }
    }

    public static Vector3 Zero => new Vector3(0);

    public static Vector3 One => new Vector3(1);

    public static Vector3 UnitX => new Vector3(1, 0, 0);

    public static Vector3 UnitY => new Vector3(0, 1, 0);

    public static Vector3 UnitZ => new Vector3(0, 0, 1);

    public Single LengthSquared() => __x * __x + __y * __y + __z * __z;

    public Single Length() => MathF.Sqrt(LengthSquared());

    public static Single Dot(Vector3 a, Vector3 b) => a.__x * b.__x + a.__y * b.__y + a.__z * b.__z;

    public static Single Distance(Vector3 a, Vector3 b) => (a - b).Length();

    public static Single DistanceSquared(Vector3 a, Vector3 b) => (a - b).LengthSquared();

    public static Vector3 Normalize(Vector3 value)
    {
        Single length = value.Length();
        return value / length;
    }

    public static Vector3 Lerp(Vector3 a, Vector3 b, Single amount) => a + (b - a) * amount;

    public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.__x, b.__x), MathF.Min(a.__y, b.__y), MathF.Min(a.__z, b.__z));

    public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.__x, b.__x), MathF.Max(a.__y, b.__y), MathF.Max(a.__z, b.__z));

    public static Vector3 Clamp(Vector3 value, Vector3 min, Vector3 max) => Min(Max(value, min), max);

    public static Vector3 Abs(Vector3 value) => new Vector3(MathF.Abs(value.__x), MathF.Abs(value.__y), MathF.Abs(value.__z));

    public static Vector3 SquareRoot(Vector3 value) => new Vector3(MathF.Sqrt(value.__x), MathF.Sqrt(value.__y), MathF.Sqrt(value.__z));

    public static Vector3 Negate(Vector3 value) => -value;

    public static Vector3 Add(Vector3 a, Vector3 b) => a + b;

    public static Vector3 Subtract(Vector3 a, Vector3 b) => a - b;

    public static Vector3 Multiply(Vector3 a, Vector3 b) => a * b;

    public static Vector3 Multiply(Vector3 a, Single b) => a * b;

    public static Vector3 Multiply(Single a, Vector3 b) => b * a;

    public static Vector3 Divide(Vector3 a, Vector3 b) => a / b;

    public static Vector3 Divide(Vector3 a, Single b) => a / b;

    // The reflection of the vector on the surface that has the normal (the normal has the length 1).
    public static Vector3 Reflect(Vector3 vector, Vector3 normal) => vector - normal * (2 * Dot(vector, normal));

    public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.__y * b.__z - a.__z * b.__y, a.__z * b.__x - a.__x * b.__z, a.__x * b.__y - a.__y * b.__x);

    public static Vector3 Transform(Vector3 position, Matrix4x4 matrix) => new Vector3(position.__x * matrix.M11 + position.__y * matrix.M21 + position.__z * matrix.M31 + matrix.M41, position.__x * matrix.M12 + position.__y * matrix.M22 + position.__z * matrix.M32 + matrix.M42, position.__x * matrix.M13 + position.__y * matrix.M23 + position.__z * matrix.M33 + matrix.M43);

    public static Vector3 TransformNormal(Vector3 normal, Matrix4x4 matrix) => new Vector3(normal.__x * matrix.M11 + normal.__y * matrix.M21 + normal.__z * matrix.M31, normal.__x * matrix.M12 + normal.__y * matrix.M22 + normal.__z * matrix.M32, normal.__x * matrix.M13 + normal.__y * matrix.M23 + normal.__z * matrix.M33);

    public static Vector3 Transform(Vector3 value, Quaternion rotation)
    {
        Single x2 = rotation.X + rotation.X, y2 = rotation.Y + rotation.Y, z2 = rotation.Z + rotation.Z;
        Single wx2 = rotation.W * x2, wy2 = rotation.W * y2, wz2 = rotation.W * z2;
        Single xx2 = rotation.X * x2, xy2 = rotation.X * y2, xz2 = rotation.X * z2;
        Single yy2 = rotation.Y * y2, yz2 = rotation.Y * z2, zz2 = rotation.Z * z2;

        return new Vector3(value.__x * (1 - yy2 - zz2) + value.__y * (xy2 - wz2) + value.__z * (xz2 + wy2), value.__x * (xy2 + wz2) + value.__y * (1 - xx2 - zz2) + value.__z * (yz2 - wx2), value.__x * (xz2 - wy2) + value.__y * (yz2 + wx2) + value.__z * (1 - xx2 - yy2));
    }

    public Void CopyTo(Single[] array) => CopyTo(array, 0);

    public Void CopyTo(Single[] array, Int32 index)
    {
        array[index + 0] = __x;
        array[index + 1] = __y;
        array[index + 2] = __z;
    }

    public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.__x + b.__x, a.__y + b.__y, a.__z + b.__z);

    public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.__x - b.__x, a.__y - b.__y, a.__z - b.__z);

    public static Vector3 operator -(Vector3 a) => new Vector3(-a.__x, -a.__y, -a.__z);

    public static Vector3 operator *(Vector3 a, Vector3 b) => new Vector3(a.__x * b.__x, a.__y * b.__y, a.__z * b.__z);

    public static Vector3 operator *(Vector3 a, Single b) => new Vector3(a.__x * b, a.__y * b, a.__z * b);

    public static Vector3 operator *(Single a, Vector3 b) => new Vector3(a * b.__x, a * b.__y, a * b.__z);

    public static Vector3 operator /(Vector3 a, Vector3 b) => new Vector3(a.__x / b.__x, a.__y / b.__y, a.__z / b.__z);

    public static Vector3 operator /(Vector3 a, Single b) => new Vector3(a.__x / b, a.__y / b, a.__z / b);

    public static Boolean operator ==(Vector3 a, Vector3 b) => a.__x == b.__x && a.__y == b.__y && a.__z == b.__z;

    public static Boolean operator !=(Vector3 a, Vector3 b) => !(a == b);

    public Boolean Equals(Vector3 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Vector3 && this == (Vector3)obj;

    public Int32 GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(__x);
        hash.Add(__y);
        hash.Add(__z);
        return hash.ToHashCode();
    }

    // <1, 2, 3>
    public String ToString() => "<" + __x.ToString() + ", " + __y.ToString() + ", " + __z.ToString() + ">";

    public String ToString(String? format) => "<" + __x.ToString(format) + ", " + __y.ToString(format) + ", " + __z.ToString(format) + ">";
}

////////// ////////// ////////// ////////// //////////

public struct Vector4 : IStringable
{
    private Single __x;
    private Single __y;
    private Single __z;
    private Single __w;

    public Vector4(Single x, Single y, Single z, Single w)
    {
        __x = x;
        __y = y;
        __z = z;
        __w = w;
    }

    // All the components are the value.
    public Vector4(Single value)
    {
        __x = value;
        __y = value;
        __z = value;
        __w = value;
    }

    public Vector4(Vector3 value, Single w)
    {
        __x = value.X;
        __y = value.Y;
        __z = value.Z;
        __w = w;
    }

    public Vector4(Vector2 value, Single z, Single w)
    {
        __x = value.X;
        __y = value.Y;
        __z = z;
        __w = w;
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

    public Single this[Int32 index]
    {
        get
        {
            switch (index)
            {
                case 0:
                    return __x;

                case 1:
                    return __y;

                case 2:
                    return __z;

                case 3:
                    return __w;

                default:
                    throw new OutOfRangeException();
            }
        }

        set
        {
            switch (index)
            {
                case 0:
                    __x = value;
                    break;

                case 1:
                    __y = value;
                    break;

                case 2:
                    __z = value;
                    break;

                case 3:
                    __w = value;
                    break;

                default:
                    throw new OutOfRangeException();
            }
        }
    }

    public static Vector4 Zero => new Vector4(0);

    public static Vector4 One => new Vector4(1);

    public static Vector4 UnitX => new Vector4(1, 0, 0, 0);

    public static Vector4 UnitY => new Vector4(0, 1, 0, 0);

    public static Vector4 UnitZ => new Vector4(0, 0, 1, 0);

    public static Vector4 UnitW => new Vector4(0, 0, 0, 1);

    public Single LengthSquared() => __x * __x + __y * __y + __z * __z + __w * __w;

    public Single Length() => MathF.Sqrt(LengthSquared());

    public static Single Dot(Vector4 a, Vector4 b) => a.__x * b.__x + a.__y * b.__y + a.__z * b.__z + a.__w * b.__w;

    public static Single Distance(Vector4 a, Vector4 b) => (a - b).Length();

    public static Single DistanceSquared(Vector4 a, Vector4 b) => (a - b).LengthSquared();

    public static Vector4 Normalize(Vector4 value)
    {
        Single length = value.Length();
        return value / length;
    }

    public static Vector4 Lerp(Vector4 a, Vector4 b, Single amount) => a + (b - a) * amount;

    public static Vector4 Min(Vector4 a, Vector4 b) => new Vector4(MathF.Min(a.__x, b.__x), MathF.Min(a.__y, b.__y), MathF.Min(a.__z, b.__z), MathF.Min(a.__w, b.__w));

    public static Vector4 Max(Vector4 a, Vector4 b) => new Vector4(MathF.Max(a.__x, b.__x), MathF.Max(a.__y, b.__y), MathF.Max(a.__z, b.__z), MathF.Max(a.__w, b.__w));

    public static Vector4 Clamp(Vector4 value, Vector4 min, Vector4 max) => Min(Max(value, min), max);

    public static Vector4 Abs(Vector4 value) => new Vector4(MathF.Abs(value.__x), MathF.Abs(value.__y), MathF.Abs(value.__z), MathF.Abs(value.__w));

    public static Vector4 SquareRoot(Vector4 value) => new Vector4(MathF.Sqrt(value.__x), MathF.Sqrt(value.__y), MathF.Sqrt(value.__z), MathF.Sqrt(value.__w));

    public static Vector4 Negate(Vector4 value) => -value;

    public static Vector4 Add(Vector4 a, Vector4 b) => a + b;

    public static Vector4 Subtract(Vector4 a, Vector4 b) => a - b;

    public static Vector4 Multiply(Vector4 a, Vector4 b) => a * b;

    public static Vector4 Multiply(Vector4 a, Single b) => a * b;

    public static Vector4 Multiply(Single a, Vector4 b) => b * a;

    public static Vector4 Divide(Vector4 a, Vector4 b) => a / b;

    public static Vector4 Divide(Vector4 a, Single b) => a / b;

    // The reflection of the vector on the surface that has the normal (the normal has the length 1).
    public static Vector4 Reflect(Vector4 vector, Vector4 normal) => vector - normal * (2 * Dot(vector, normal));

    public static Vector4 Transform(Vector4 vector, Matrix4x4 matrix) => new Vector4(vector.__x * matrix.M11 + vector.__y * matrix.M21 + vector.__z * matrix.M31 + vector.__w * matrix.M41, vector.__x * matrix.M12 + vector.__y * matrix.M22 + vector.__z * matrix.M32 + vector.__w * matrix.M42, vector.__x * matrix.M13 + vector.__y * matrix.M23 + vector.__z * matrix.M33 + vector.__w * matrix.M43, vector.__x * matrix.M14 + vector.__y * matrix.M24 + vector.__z * matrix.M34 + vector.__w * matrix.M44);

    public Void CopyTo(Single[] array) => CopyTo(array, 0);

    public Void CopyTo(Single[] array, Int32 index)
    {
        array[index + 0] = __x;
        array[index + 1] = __y;
        array[index + 2] = __z;
        array[index + 3] = __w;
    }

    public static Vector4 operator +(Vector4 a, Vector4 b) => new Vector4(a.__x + b.__x, a.__y + b.__y, a.__z + b.__z, a.__w + b.__w);

    public static Vector4 operator -(Vector4 a, Vector4 b) => new Vector4(a.__x - b.__x, a.__y - b.__y, a.__z - b.__z, a.__w - b.__w);

    public static Vector4 operator -(Vector4 a) => new Vector4(-a.__x, -a.__y, -a.__z, -a.__w);

    public static Vector4 operator *(Vector4 a, Vector4 b) => new Vector4(a.__x * b.__x, a.__y * b.__y, a.__z * b.__z, a.__w * b.__w);

    public static Vector4 operator *(Vector4 a, Single b) => new Vector4(a.__x * b, a.__y * b, a.__z * b, a.__w * b);

    public static Vector4 operator *(Single a, Vector4 b) => new Vector4(a * b.__x, a * b.__y, a * b.__z, a * b.__w);

    public static Vector4 operator /(Vector4 a, Vector4 b) => new Vector4(a.__x / b.__x, a.__y / b.__y, a.__z / b.__z, a.__w / b.__w);

    public static Vector4 operator /(Vector4 a, Single b) => new Vector4(a.__x / b, a.__y / b, a.__z / b, a.__w / b);

    public static Boolean operator ==(Vector4 a, Vector4 b) => a.__x == b.__x && a.__y == b.__y && a.__z == b.__z && a.__w == b.__w;

    public static Boolean operator !=(Vector4 a, Vector4 b) => !(a == b);

    public Boolean Equals(Vector4 other) => this == other;

    public Boolean Equals(Object? obj) => obj is Vector4 && this == (Vector4)obj;

    public Int32 GetHashCode()
    {
        HashCode hash = new HashCode();
        hash.Add(__x);
        hash.Add(__y);
        hash.Add(__z);
        hash.Add(__w);
        return hash.ToHashCode();
    }

    // <1, 2, 3>
    public String ToString() => "<" + __x.ToString() + ", " + __y.ToString() + ", " + __z.ToString() + ", " + __w.ToString() + ">";

    public String ToString(String? format) => "<" + __x.ToString(format) + ", " + __y.ToString(format) + ", " + __z.ToString(format) + ", " + __w.ToString(format) + ">";
}

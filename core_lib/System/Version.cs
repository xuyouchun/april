/*
 *  System.dll
 *
 *  Version: a version number of 2 to 4 parts (major.minor.build.revision), and HashCode: the combination of hash codes.
 */

////////// ////////// ////////// ////////// //////////

// A version number: "1.2", "1.2.3" or "1.2.3.4". The parts that are not in the text are -1 (Build, Revision); the parts are not
// negative.
public class Version : IComparable<Version>, IEquatable<Version>, IEquality, IStringable
{
    public Version(Int32 major, Int32 minor)
    {
        __Check(major, minor);
        __major = major;
        __minor = minor;
        __build = -1;
        __revision = -1;
    }

    public Version(Int32 major, Int32 minor, Int32 build)
    {
        __Check(major, minor);
        __Check(build, 0);
        __major = major;
        __minor = minor;
        __build = build;
        __revision = -1;
    }

    public Version(Int32 major, Int32 minor, Int32 build, Int32 revision)
    {
        __Check(major, minor);
        __Check(build, revision);
        __major = major;
        __minor = minor;
        __build = build;
        __revision = revision;
    }

    public Int32 Major => __major;

    public Int32 Minor => __minor;

    // The third part, -1 if the version has not it.
    public Int32 Build => __build;

    // The fourth part, -1 if the version has not it.
    public Int32 Revision => __revision;

    private Int32 __major;
    private Int32 __minor;
    private Int32 __build;
    private Int32 __revision;

    // The version of a text; FormatException.
    public static Version Parse(String text)
    {
        Version result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out Version? result)
    {
        result = null;
        if (text == null)
            return false;

        String[] parts = text.Trim().Split('.');
        if (parts.Length < 2 || parts.Length > 4)
            return false;

        Int32[] numbers = new Int32[4];
        for (Int32 k = 0; k < 4; k++)
            numbers[k] = -1;

        for (Int32 k = 0; k < parts.Length; k++)
        {
            Int32 value;
            if (!Int32.TryParse(parts[k], out value) || value < 0)
                return false;

            numbers[k] = value;
        }

        result = parts.Length == 2? new Version(numbers[0], numbers[1])
               : (parts.Length == 3? new Version(numbers[0], numbers[1], numbers[2]) : new Version(numbers[0], numbers[1], numbers[2], numbers[3]));
        return true;
    }

    public Int32 CompareTo(Version? other)
    {
        if (other == null)
            return 1;

        if (Major != other.Major)
            return Major < other.Major? -1 : 1;

        if (Minor != other.Minor)
            return Minor < other.Minor? -1 : 1;

        if (Build != other.Build)
            return Build < other.Build? -1 : 1;

        return Revision == other.Revision? 0 : (Revision < other.Revision? -1 : 1);
    }

    public Boolean Equals(Version? other) => other != null && CompareTo(other) == 0;

    public Boolean Equals(Object? obj) => obj is Version && Equals((Version)obj);

    public Int32 GetHashCode() => (Major * 31 + Minor) * 31 * 31 + Build * 31 + Revision;

    public String ToString()
    {
        String text = Major + "." + Minor;

        if (Build >= 0)
            text += "." + Build;

        if (Revision >= 0)
            text += "." + Revision;

        return text;
    }

    private static Void __Check(Int32 a, Int32 b)
    {
        if (a < 0 || b < 0)
            throw new OutOfRangeException();
    }
}

////////// ////////// ////////// ////////// //////////

// The hash code of several values: the code of the values, mixed (the order matters). The same values give the same code in a run of
// the program, and in the others.
public struct HashCode
{
    public Void Add(Int32 value)
    {
        __value = (__value ^ (Int32)((UInt32)value * 2654435761)) * 16777619 + 374761393 + __count;
        __count++;
    }

    // The code of an object (0 for null).
    public Void Add(Object? value)
    {
        Add(value == null? 0 : Utilities.ObjectUtility.HashOf(value));
    }

    public Int32 ToHashCode() => __value ^ (__value >> 15);

    public static Int32 Combine(Int32 a, Int32 b)
    {
        HashCode h = new HashCode();
        h.Add(a);
        h.Add(b);
        return h.ToHashCode();
    }

    public static Int32 Combine(Int32 a, Int32 b, Int32 c)
    {
        HashCode h = new HashCode();
        h.Add(a);
        h.Add(b);
        h.Add(c);
        return h.ToHashCode();
    }

    public static Int32 Combine(Int32 a, Int32 b, Int32 c, Int32 d)
    {
        HashCode h = new HashCode();
        h.Add(a);
        h.Add(b);
        h.Add(c);
        h.Add(d);
        return h.ToHashCode();
    }

    private Int32 __value;
    private Int32 __count;
}

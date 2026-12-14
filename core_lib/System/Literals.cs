/*
 *  System.dll
 *
 *  The literals that the language literals gives (docs/literals.md): the compiler writes the call of a method of these classes.
 *
 *      "abc"u8    StringLiteral.OfUtf8("abc")            ReadOnlySpan<UInt8>
 *      "2024-01-02"d    OfDate        DateOnly         "10:30"t       OfTime       TimeOnly
 *      "1.02:03:04"ts   OfTimeSpan    TimeSpan         "2024-01-02T10:30:00"dt  OfDateTime   DateTime
 *      "..."guid  OfGuid   Guid        "1.2.3"v  OfVersion  Version        "http://x"uri  OfUri  Uri
 *      "0aff"hex  OfHex    UInt8[]     "AQID"b64  OfBase64  UInt8[]       "a+b"re  OfRegex  Regex
 *
 *      1.5f16     NumberLiteral.OfHalf(1.5)              Half
 *      2i  1.5i   NumberLiteral.OfImaginary(2.0)         Complex (0, 2)
 *      123i128    NumberLiteral.OfInt128(upper, lower)   Int128      123u128   OfUInt128
 *      123n       NumberLiteral.OfBigInteger("123")      BigInteger
 *
 *  The compiler has checked the text of d, t, dt, ts, uri, guid, hex, b64 and v (the forms of d, t and dt are the ones that do not depend on the culture).
 *  The text of re is checked when the program runs (an exception).
 */

////////// ////////// ////////// ////////// //////////

/// <summary>The literals that have a string and a suffix ("abc"u8).</summary>
public static class StringLiteral
{
    public static ReadOnlySpan<UInt8> OfUtf8(String text) => new ReadOnlySpan<UInt8>(Text.Encoding.UTF8.GetBytes(text));

    public static DateOnly OfDate(String text) => DateOnly.Parse(text);

    public static TimeOnly OfTime(String text) => TimeOnly.Parse(text);

    public static TimeSpan OfTimeSpan(String text) => TimeSpan.Parse(text);

    public static DateTime OfDateTime(String text) => DateTime.Parse(text);

    public static Guid OfGuid(String text) => Guid.Parse(text);

    public static Version OfVersion(String text) => Version.Parse(text);

    public static Net.Uri OfUri(String text) => new Net.Uri(text);

    public static UInt8[] OfHex(String text) => Convert.FromHexString(text);

    public static UInt8[] OfBase64(String text) => Convert.FromBase64String(text);

    public static Text.RegularExpressions.Regex OfRegex(String text) => new Text.RegularExpressions.Regex(text);
}

////////// ////////// ////////// ////////// //////////

/// <summary>The literals that are numbers with a suffix (1.5f16, 2i, 123i128, 123n).</summary>
public static class NumberLiteral
{
    public static Half OfHalf(Double value) => (Half)value;

    public static Numerics.Complex OfImaginary(Double value) => new Numerics.Complex(0.0, value);

    public static Int128 OfInt128(UInt64 upper, UInt64 lower) => new Int128(upper, lower);

    public static UInt128 OfUInt128(UInt64 upper, UInt64 lower) => new UInt128(upper, lower);

    public static Numerics.BigInteger OfBigInteger(String text) => Numerics.BigInteger.Parse(text);
}

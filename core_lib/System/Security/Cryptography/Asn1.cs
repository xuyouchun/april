/*
 *  System.dll
 *
 *  ASN.1 DER (the reader and the writer of the structures that the keys and the certificates are made of), PEM, the numbers of any size
 *  as bytes (BigMath), and the object identifiers that are known.
 */

namespace Security.Cryptography;

using Collections;
using IO;
using Numerics;
using Text;

////////// ////////// ////////// ////////// //////////

// BigInteger from and to the bytes of the protocols: unsigned, the most significant byte first.
internal static class BigMath
{
    public static BigInteger FromBigEndian(UInt8[] data) => FromBigEndian(data, 0, data.Length);

    public static BigInteger FromBigEndian(UInt8[] data, Int32 offset, Int32 count)
    {
        // The bytes of BigInteger are little endian and of two's complement: one more byte (zero) for the sign.
        UInt8[] little = new UInt8[count + 1];
        for (Int32 i = 0; i < count; i++)
            little[i] = data[offset + count - 1 - i];

        return new BigInteger(little);
    }

    // The bytes of the number, `length` of them (the zeros before it); 0 for the shortest form.
    public static UInt8[] ToBigEndian(BigInteger value, Int32 length)
    {
        UInt8[] little = value.ToByteArray();

        Int32 used = little.Length;
        while (used > 1 && little[used - 1] == 0)
            used--;

        if (length == 0)
            length = used;

        if (used > length)
            throw new CryptographicException("The number does not fit in " + length + " bytes.");

        UInt8[] result = new UInt8[length];
        for (Int32 i = 0; i < used; i++)
            result[length - 1 - i] = little[i];

        return result;
    }

    // The inverse of a modulo m (m is prime or a and m are coprime).
    public static BigInteger ModInverse(BigInteger a, BigInteger m)
    {
        BigInteger t = BigInteger.Zero, newT = BigInteger.One;
        BigInteger r = m, newR = a % m;

        if (newR.Sign < 0)
            newR += m;

        while (!newR.IsZero)
        {
            BigInteger q = r / newR;

            BigInteger tmp = t - q * newT;
            t = newT;
            newT = tmp;

            tmp = r - q * newR;
            r = newR;
            newR = tmp;
        }

        if (!r.IsOne)
            throw new CryptographicException("The number has no inverse.");

        if (t.Sign < 0)
            t += m;

        return t;
    }

    // A random number from 0 to max - 1.
    public static BigInteger Random(BigInteger max)
    {
        Int32 bytes = (Int32)((max.GetBitLength() + 7) / 8) + 8;
        UInt8[] data = RandomNumberGenerator.GetBytes(bytes);
        return FromBigEndian(data) % max;
    }

    private static Int32[] SmallPrimes = new Int32[]
    {
        2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47, 53,
        59, 61, 67, 71, 73, 79, 83, 89, 97, 101, 103, 107, 109, 113, 127, 131,
        137, 139, 149, 151, 157, 163, 167, 173, 179, 181, 191, 193, 197, 199, 211, 223,
        227, 229, 233, 239, 241, 251, 257, 263, 269, 271, 277, 281, 283, 293, 307, 311,
        313, 317, 331, 337, 347, 349, 353, 359, 367, 373, 379, 383, 389, 397, 401, 409,
        419, 421, 431, 433, 439, 443, 449, 457, 461, 463, 467, 479, 487, 491, 499, 503,
        509, 521, 523, 541, 547, 557, 563, 569, 571, 577, 587, 593, 599, 601, 607, 613,
        617, 619, 631, 641, 643, 647, 653, 659, 661, 673, 677, 683, 691, 701, 709, 719,
        727, 733, 739, 743, 751, 757, 761, 769, 773, 787, 797, 809, 811, 821, 823, 827,
        829, 839, 853, 857, 859, 863, 877, 881, 883, 887, 907, 911, 919, 929, 937, 941,
        947, 953, 967, 971, 977, 983, 991, 997
    };

    public static Boolean IsProbablePrime(BigInteger n, Int32 rounds)
    {
        if (n < new BigInteger(2))
            return false;

        Int32[] small = SmallPrimes;
        for (Int32 i = 0; i < small.Length; i++)
        {
            BigInteger p = new BigInteger(small[i]);
            if (n == p)
                return true;

            if ((n % p).IsZero)
                return false;
        }

        BigInteger d = n - BigInteger.One;
        Int32 s = 0;
        while (d.IsEven)
        {
            d = d >> 1;
            s++;
        }

        for (Int32 round = 0; round < rounds; round++)
        {
            BigInteger a = new BigInteger(2) + Random(n - new BigInteger(3));
            BigInteger x = BigInteger.ModPow(a, d, n);

            if (x.IsOne || x == n - BigInteger.One)
                continue;

            Boolean composite = true;
            for (Int32 k = 1; k < s; k++)
            {
                x = (x * x) % n;
                if (x == n - BigInteger.One)
                {
                    composite = false;
                    break;
                }
            }

            if (composite)
                return false;
        }

        return true;
    }
}

////////// ////////// ////////// ////////// //////////

// One element of DER: a tag, and the bytes of the value (the elements that are inside a constructed one are read with a reader of the value).
internal class Asn1Element
{
    public Int32 Tag;                  // The whole first byte (the class, the constructed bit, the number).
    public UInt8[] Data;               // The bytes of the whole element, from its tag to its end.
    public Int32 ValueOffset;          // Where the value starts in Data.
    public Int32 ValueLength;

    public Boolean IsConstructed => (Tag & 0x20) != 0;

    public UInt8[] Value()
    {
        UInt8[] value = new UInt8[ValueLength];
        Bytes.Copy(Data, ValueOffset, value, 0, ValueLength);
        return value;
    }

    // The element as it is written (tag, length, value).
    public UInt8[] Encoded() => Data;

    public Asn1Reader Reader() => new Asn1Reader(Data, ValueOffset, ValueLength);
}

internal class Asn1Reader
{
    private UInt8[] __data;
    private Int32 __position;
    private Int32 __end;

    public Asn1Reader(UInt8[] data) : this(data, 0, data.Length)
    {
    }

    public Asn1Reader(UInt8[] data, Int32 offset, Int32 count)
    {
        __data = data;
        __position = offset;
        __end = offset + count;
    }

    public Boolean HasData => __position < __end;

    public Int32 PeekTag()
    {
        if (__position >= __end)
            throw new CryptographicException("The ASN.1 data is cut.");

        return __data[__position];
    }

    public Asn1Element Read()
    {
        if (__position + 2 > __end)
            throw new CryptographicException("The ASN.1 data is cut.");

        Int32 start = __position;
        Int32 tag = __data[__position++];

        if ((tag & 0x1F) == 0x1F)
            throw new CryptographicException("The tags of ASN.1 that are long are not supported.");

        Int32 first = __data[__position++];
        Int32 length;

        if (first < 0x80)
        {
            length = first;
        }
        else
        {
            Int32 count = first & 0x7F;
            if (count == 0 || count > 4 || __position + count > __end)
                throw new CryptographicException("The length of the ASN.1 element is not valid.");

            length = 0;
            for (Int32 i = 0; i < count; i++)
                length = (length << 8) | __data[__position++];

            if (length < 0)
                throw new CryptographicException("The length of the ASN.1 element is not valid.");
        }

        if (__position + length > __end)
            throw new CryptographicException("The ASN.1 element is longer than its data.");

        Asn1Element element = new Asn1Element();
        element.Tag = tag;
        element.ValueOffset = 0;
        element.ValueLength = length;

        // The element keeps its own bytes.
        Int32 total = __position + length - start;
        element.Data = new UInt8[total];
        Bytes.Copy(__data, start, element.Data, 0, total);
        element.ValueOffset = total - length;

        __position += length;
        return element;
    }

    public Asn1Element Read(Int32 expectedTag)
    {
        Asn1Element element = Read();
        if (element.Tag != expectedTag)
            throw new CryptographicException("The ASN.1 element has the tag " + element.Tag + ", not " + expectedTag + ".");

        return element;
    }

    public Asn1Reader ReadSequence() => Read(0x30).Reader();

    public BigInteger ReadInteger()
    {
        Asn1Element e = Read(0x02);
        UInt8[] value = e.Value();

        // Two's complement, the most significant byte first: the numbers of the keys are positive.
        BigInteger result = BigMath.FromBigEndian(value);
        if (value.Length > 0 && (value[0] & 0x80) != 0)
            result = result - (BigInteger.One << (8 * value.Length));

        return result;
    }

    public String ReadOid() => Asn1.OidToString(Read(0x06).Value());

    public UInt8[] ReadOctetString() => Read(0x04).Value();

    // The bits of a BIT STRING (without the byte of the count of the unused bits).
    public UInt8[] ReadBitString()
    {
        UInt8[] value = Read(0x03).Value();
        if (value.Length == 0)
            throw new CryptographicException("The BIT STRING is empty.");

        UInt8[] bits = new UInt8[value.Length - 1];
        Bytes.Copy(value, 1, bits, 0, bits.Length);
        return bits;
    }
}

internal class Asn1Writer
{
    private List<UInt8> __bytes = new List<UInt8>();

    public UInt8[] ToArray() => __bytes.ToArray();

    public Void WriteRaw(UInt8[] encoded)
    {
        for (Int32 i = 0; i < encoded.Length; i++)
            __bytes.Add(encoded[i]);
    }

    public static UInt8[] Element(Int32 tag, UInt8[] value)
    {
        List<UInt8> result = new List<UInt8>();
        result.Add((UInt8)tag);

        if (value.Length < 0x80)
        {
            result.Add((UInt8)value.Length);
        }
        else if (value.Length < 0x100)
        {
            result.Add(0x81);
            result.Add((UInt8)value.Length);
        }
        else if (value.Length < 0x10000)
        {
            result.Add(0x82);
            result.Add((UInt8)(value.Length >> 8));
            result.Add((UInt8)value.Length);
        }
        else
        {
            result.Add(0x83);
            result.Add((UInt8)(value.Length >> 16));
            result.Add((UInt8)(value.Length >> 8));
            result.Add((UInt8)value.Length);
        }

        for (Int32 i = 0; i < value.Length; i++)
            result.Add(value[i]);

        return result.ToArray();
    }

    public Void Write(Int32 tag, UInt8[] value) => WriteRaw(Element(tag, value));

    public Void WriteSequence(Asn1Writer content) => Write(0x30, content.ToArray());

    public Void WriteInteger(BigInteger value)
    {
        // The shortest two's complement form: a zero byte before the number when its first bit is set.
        UInt8[] bytes = BigMath.ToBigEndian(value, 0);

        if ((bytes[0] & 0x80) != 0)
        {
            UInt8[] longer = new UInt8[bytes.Length + 1];
            Bytes.Copy(bytes, 0, longer, 1, bytes.Length);
            bytes = longer;
        }

        Write(0x02, bytes);
    }

    public Void WriteOctetString(UInt8[] value) => Write(0x04, value);

    public Void WriteBitString(UInt8[] bits)
    {
        UInt8[] value = new UInt8[bits.Length + 1];
        Bytes.Copy(bits, 0, value, 1, bits.Length);
        Write(0x03, value);
    }

    public Void WriteOid(String oid) => Write(0x06, Asn1.OidToBytes(oid));

    public Void WriteNull() => Write(0x05, new UInt8[0]);
}

internal static class Asn1
{
    // The object identifier as 1.2.840.113549.
    public static String OidToString(UInt8[] bytes)
    {
        if (bytes.Length == 0)
            throw new CryptographicException("The object identifier is empty.");

        StringBuilder builder = new StringBuilder();
        builder.Append(bytes[0] / 40);
        builder.Append('.');
        builder.Append(bytes[0] % 40);

        UInt64 value = 0;
        for (Int32 i = 1; i < bytes.Length; i++)
        {
            value = (value << 7) | (UInt64)(bytes[i] & 0x7F);

            if ((bytes[i] & 0x80) == 0)
            {
                builder.Append('.');
                builder.Append(value);
                value = 0;
            }
        }

        return builder.ToString();
    }

    public static UInt8[] OidToBytes(String oid)
    {
        String[] parts = oid.Split('.');
        List<UInt8> result = new List<UInt8>();
        result.Add((UInt8)(Int32.Parse(parts[0]) * 40 + Int32.Parse(parts[1])));

        for (Int32 i = 2; i < parts.Length; i++)
        {
            UInt64 value = UInt64.Parse(parts[i]);
            List<UInt8> chunk = new List<UInt8>();
            chunk.Add((UInt8)(value & 0x7F));
            value = value >> 7;

            while (value != 0)
            {
                chunk.Add((UInt8)((value & 0x7F) | 0x80));
                value = value >> 7;
            }

            for (Int32 k = chunk.Count - 1; k >= 0; k--)
                result.Add(chunk[k]);
        }

        return result.ToArray();
    }

    // The object identifiers that are known.
    public static String Rsa => "1.2.840.113549.1.1.1";

    public static String RsaPss => "1.2.840.113549.1.1.10";

    public static String EcPublicKey => "1.2.840.10045.2.1";

    public static String X25519 => "1.3.101.110";

    public static String Ed25519 => "1.3.101.112";

    public static String P256 => "1.2.840.10045.3.1.7";

    public static String P384 => "1.3.132.0.34";

    public static String P521 => "1.3.132.0.35";
}

////////// ////////// ////////// ////////// //////////

// PEM: the base 64 text of a DER structure between the lines -----BEGIN LABEL----- and -----END LABEL-----.
public static class PemEncoding
{
    // The text of the structure.
    public static String Write(String label, UInt8[] data)
    {
        StringBuilder builder = new StringBuilder();
        builder.Append("-----BEGIN " + label + "-----\n");

        String text = Convert.ToBase64String(data);
        for (Int32 i = 0; i < text.Length; i += 64)
        {
            Int32 n = text.Length - i < 64 ? text.Length - i : 64;
            builder.Append(text.Substring(i, n));
            builder.Append('\n');
        }

        builder.Append("-----END " + label + "-----\n");
        return builder.ToString();
    }

    // The structures of the text, one for each pair of lines (the labels are in `labels`).
    public static List<UInt8[]> ReadAll(String text, List<String>? labels)
    {
        List<UInt8[]> result = new List<UInt8[]>();
        Int32 position = 0;

        while (true)
        {
            Int32 begin = text.IndexOf("-----BEGIN ", position);
            if (begin < 0)
                break;

            Int32 labelEnd = text.IndexOf("-----", begin + 11);
            if (labelEnd < 0)
                break;

            String label = text.Substring(begin + 11, labelEnd - begin - 11);
            Int32 end = text.IndexOf("-----END " + label + "-----", labelEnd + 5);
            if (end < 0)
                break;

            String body = text.Substring(labelEnd + 5, end - labelEnd - 5);
            StringBuilder compact = new StringBuilder();
            for (Int32 i = 0; i < body.Length; i++)
            {
                Char c = body[i];
                if (c != '\n' && c != '\r' && c != ' ' && c != '\t')
                    compact.Append(c);
            }

            result.Add(Convert.FromBase64String(compact.ToString()));
            if (labels != null)
                labels.Add(label);

            position = end + 9 + label.Length + 5;
        }

        return result;
    }
}

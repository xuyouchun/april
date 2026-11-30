/*
 *  System.dll
 *
 *  Checksums: Crc32 (the CRC-32 of zip, gzip and PNG) and Adler32 (zlib). They are not hash functions for security.
 */

namespace IO.Hashing;

////////// ////////// ////////// ////////// //////////

public class Crc32
{
    private static UInt32[] __table = __MakeTable();

    private UInt32 __crc = 0xFFFFFFFF;

    private static UInt32[] __MakeTable()
    {
        UInt32[] table = new UInt32[256];

        for (UInt32 n = 0; n < 256; n++)
        {
            UInt32 c = n;

            for (Int32 k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;

            table[n] = c;
        }

        return table;
    }

    public Crc32()
    {
    }

    // The checksum of the bytes.
    public static UInt32 HashToUInt32(UInt8[] source) => Update(0, source, 0, source.Length);

    // The 4 bytes of the checksum, the least significant first (as System.IO.Hashing gives them).
    public static UInt8[] Hash(UInt8[] source)
    {
        UInt32 crc = HashToUInt32(source);
        return new UInt8[] { (UInt8)crc, (UInt8)(crc >> 8), (UInt8)(crc >> 16), (UInt8)(crc >> 24) };
    }

    // The checksum of the bytes that follow the ones that `crc` is the checksum of (0 for none).
    public static UInt32 Update(UInt32 crc, UInt8[] buffer, Int32 offset, Int32 count)
    {
        UInt32 c = crc ^ 0xFFFFFFFF;

        for (Int32 i = 0; i < count; i++)
            c = __table[(c ^ buffer[offset + i]) & 0xFF] ^ (c >> 8);

        return c ^ 0xFFFFFFFF;
    }

    public Void Append(UInt8[] source) => Append(source, 0, source.Length);

    public Void Append(UInt8[] source, Int32 offset, Int32 count)
    {
        UInt32 c = __crc;

        for (Int32 i = 0; i < count; i++)
            c = __table[(c ^ source[offset + i]) & 0xFF] ^ (c >> 8);

        __crc = c;
    }

    public UInt32 GetCurrentHashAsUInt32() => __crc ^ 0xFFFFFFFF;

    public Void Reset()
    {
        __crc = 0xFFFFFFFF;
    }
}

////////// ////////// ////////// ////////// //////////

public class Adler32
{
    // The checksum of the bytes that follow the ones that `adler` is the checksum of (1 for none).
    public static UInt32 Update(UInt32 adler, UInt8[] buffer, Int32 offset, Int32 count)
    {
        UInt32 a = (UInt32)(adler & 0xFFFF);
        UInt32 b = (UInt32)((adler >> 16) & 0xFFFF);

        for (Int32 i = 0; i < count; i++)
        {
            a = (UInt32)((a + (UInt32)buffer[offset + i]) % 65521);
            b = (UInt32)((b + a) % 65521);
        }

        return (UInt32)((b << 16) | a);
    }

    public static UInt32 HashToUInt32(UInt8[] source) => Update(1, source, 0, source.Length);
}

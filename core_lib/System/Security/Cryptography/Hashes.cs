/*
 *  System.dll
 *
 *  The hash functions: MD5, SHA1, SHA256, SHA384, SHA512, and HashAlgorithm that is the base of them (and of HMAC).
 *
 *  The names and the members are those of .NET (System.Security.Cryptography), in the namespace Security.Cryptography. MD5 and SHA1 are
 *  here because the protocols use them (they are not safe for signatures).
 */

namespace Security.Cryptography;

using IO;
using Numerics;

////////// ////////// ////////// ////////// //////////

// The name of a hash function: "MD5", "SHA1", "SHA256", "SHA384", "SHA512".
public class HashAlgorithmName
{
    private String? __name;

    public HashAlgorithmName(String? name)
    {
        __name = name;
    }

    public String? Name => __name;

    public static HashAlgorithmName MD5 => new HashAlgorithmName("MD5");

    public static HashAlgorithmName SHA1 => new HashAlgorithmName("SHA1");

    public static HashAlgorithmName SHA256 => new HashAlgorithmName("SHA256");

    public static HashAlgorithmName SHA384 => new HashAlgorithmName("SHA384");

    public static HashAlgorithmName SHA512 => new HashAlgorithmName("SHA512");

    public String ToString() => Name == null ? "" : Name;

    public Boolean Equals(HashAlgorithmName other) => other != null && Name == other.Name;
}

////////// ////////// ////////// ////////// //////////

// The base of the hash functions: the bytes are given in parts (TransformBlock, TransformFinalBlock) or at once (ComputeHash).
public abstract class HashAlgorithm : IDisposable
{
    // The size of the hash, in bits.
    public abstract Int32 HashSize { get; }

    // The hash of the bytes that were given since Initialize (set by TransformFinalBlock).
    public UInt8[]? Hash => __hash;

    // The size of the blocks that the function takes, in bytes.
    public abstract Int32 BlockSize { get; }

    // The state is the one of the start: nothing was given.
    public abstract Void Initialize();

    protected abstract Void HashCore(UInt8[] array, Int32 ibStart, Int32 cbSize);

    // The hash of the bytes that were given (the function is at its start after it).
    protected abstract UInt8[] HashFinal();

    public UInt8[] ComputeHash(UInt8[] buffer) => ComputeHash(buffer, 0, buffer.Length);

    public UInt8[] ComputeHash(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        Initialize();
        HashCore(buffer, offset, count);

        __hash = HashFinal();
        Initialize();
        return __hash;
    }

    // The hash of the bytes of a stream, to its end.
    public UInt8[] ComputeHash(Stream inputStream)
    {
        Initialize();

        UInt8[] buffer = new UInt8[4096];
        Int32 n;
        while ((n = inputStream.Read(buffer, 0, buffer.Length)) > 0)
            HashCore(buffer, 0, n);

        __hash = HashFinal();
        Initialize();
        return __hash;
    }

    // Gives a part of the bytes; the bytes are copied to the output when it is given.
    public Int32 TransformBlock(UInt8[] inputBuffer, Int32 inputOffset, Int32 inputCount, UInt8[]? outputBuffer, Int32 outputOffset)
    {
        if (inputOffset < 0 || inputCount < 0 || inputOffset + inputCount > inputBuffer.Length)
            throw new OutOfRangeException();

        HashCore(inputBuffer, inputOffset, inputCount);

        if (outputBuffer != null)
            Bytes.Copy(inputBuffer, inputOffset, outputBuffer, outputOffset, inputCount);

        return inputCount;
    }

    // Gives the last part of the bytes: the hash is in Hash. The part is returned.
    public UInt8[] TransformFinalBlock(UInt8[] inputBuffer, Int32 inputOffset, Int32 inputCount)
    {
        if (inputOffset < 0 || inputCount < 0 || inputOffset + inputCount > inputBuffer.Length)
            throw new OutOfRangeException();

        HashCore(inputBuffer, inputOffset, inputCount);
        __hash = HashFinal();
        Initialize();

        UInt8[] part = new UInt8[inputCount];
        Bytes.Copy(inputBuffer, inputOffset, part, 0, inputCount);
        return part;
    }

    public Void Dispose()
    {
    }

    // The function of the name ("MD5", "SHA1", "SHA256", "SHA384", "SHA512", "SHA-256" ... in any case), null when it is not known.
    public static HashAlgorithm? Create(String hashName)
    {
        switch (hashName.Replace("-", "").ToUpper())
        {
            case "MD5":
                return new MD5();

            case "SHA1":
                return new SHA1();

            case "SHA256":
                return new SHA256();

            case "SHA384":
                return new SHA384();

            case "SHA512":
                return new SHA512();

            default:
                return null;
        }
    }

    public static HashAlgorithm Create(HashAlgorithmName name)
    {
        HashAlgorithm? result = name.Name == null ? null : Create(name.Name);
        if (result == null)
            throw new ArgumentException("The hash function '" + name + "' is not known.");

        return result;
    }

    private UInt8[]? __hash;
}

////////// ////////// ////////// ////////// //////////

// A function that works on blocks (64 or 128 bytes): the bytes that do not fill one wait in a buffer.
internal abstract class BlockHashAlgorithm : HashAlgorithm
{
    private UInt8[] __buffer;
    private Int32 __fill;
    private UInt64 __length;           // The bytes that were given.

    protected BlockHashAlgorithm(Int32 blockSize)
    {
        __buffer = new UInt8[blockSize];
    }

    public override Int32 BlockSize => __buffer.Length;

    public override Void Initialize()
    {
        __fill = 0;
        __length = 0;
        Reset();
    }

    // The state is the one of the start.
    protected abstract Void Reset();

    // The block of the bytes from the offset.
    protected abstract Void ProcessBlock(UInt8[] data, Int32 offset);

    protected override Void HashCore(UInt8[] array, Int32 ibStart, Int32 cbSize)
    {
        __length += (UInt64)cbSize;

        Int32 size = __buffer.Length;

        if (__fill > 0)
        {
            Int32 room = size - __fill;
            Int32 n = cbSize < room ? cbSize : room;

            Bytes.Copy(array, ibStart, __buffer, __fill, n);
            __fill += n;
            ibStart += n;
            cbSize -= n;

            if (__fill < size)
                return;

            ProcessBlock(__buffer, 0);
            __fill = 0;
        }

        while (cbSize >= size)
        {
            ProcessBlock(array, ibStart);
            ibStart += size;
            cbSize -= size;
        }

        if (cbSize > 0)
        {
            Bytes.Copy(array, ibStart, __buffer, 0, cbSize);
            __fill = cbSize;
        }
    }

    // The padding: a bit 1, zeros, and the length in bits in the last `lengthBytes` bytes (8 or 16).
    protected Void Finish(Int32 lengthBytes, Boolean bigEndian)
    {
        UInt64 bits = __length << 3;
        UInt64 high = __length >> 61;

        Int32 size = __buffer.Length;

        __buffer[__fill] = 0x80;
        __fill++;

        if (__fill > size - lengthBytes)
        {
            while (__fill < size)
            {
                __buffer[__fill] = 0;
                __fill++;
            }

            ProcessBlock(__buffer, 0);
            __fill = 0;
        }

        while (__fill < size - lengthBytes)
        {
            __buffer[__fill] = 0;
            __fill++;
        }

        // The length in bits: the low 64 bits, and for 16 bytes the high 64 bits before them (SHA384, SHA512: big endian).
        for (Int32 k = 0; k < 8; k++)
        {
            UInt8 low = (UInt8)((bits >> (8 * k)) & 0xFF);

            if (bigEndian)
                __buffer[size - 1 - k] = low;
            else
                __buffer[size - lengthBytes + k] = low;

            if (lengthBytes == 16)
                __buffer[size - 9 - k] = (UInt8)((high >> (8 * k)) & 0xFF);
        }

        ProcessBlock(__buffer, 0);
        __fill = 0;
    }
}

////////// ////////// ////////// ////////// //////////

public class MD5 : BlockHashAlgorithm
{
    private UInt32 __a, __b, __c, __d;
    private UInt32[] __words = new UInt32[16];

    private static Int32[] S = new Int32[]
    {
        7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22,
        5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20,
        4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23,
        6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21
    };

    public MD5() : base(64)
    {
        Initialize();
    }

    public override Int32 HashSize => 128;

    public static UInt8[] HashData(UInt8[] source) => new MD5().ComputeHash(source);

    protected override Void Reset()
    {
        __a = 0x67452301;
        __b = 0xEFCDAB89;
        __c = 0x98BADCFE;
        __d = 0x10325476;
    }

    protected override Void ProcessBlock(UInt8[] data, Int32 offset)
    {
        for (Int32 i = 0; i < 16; i++)
        {
            Int32 p = offset + i * 4;
            __words[i] = (UInt32)data[p] | ((UInt32)data[p + 1] << 8) | ((UInt32)data[p + 2] << 16) | ((UInt32)data[p + 3] << 24);
        }

        UInt32 a = __a, b = __b, c = __c, d = __d;

        for (Int32 i = 0; i < 64; i++)
        {
            UInt32 f;
            Int32 g;

            if (i < 16)
            {
                f = (b & c) | ((b ^ 0xFFFFFFFF) & d);
                g = i;
            }
            else if (i < 32)
            {
                f = (d & b) | ((d ^ 0xFFFFFFFF) & c);
                g = (5 * i + 1) & 15;
            }
            else if (i < 48)
            {
                f = b ^ c ^ d;
                g = (3 * i + 5) & 15;
            }
            else
            {
                f = c ^ (b | (d ^ 0xFFFFFFFF));
                g = (7 * i) & 15;
            }

            f = f + a + HashConstants.MD5_K[i] + __words[g];
            a = d;
            d = c;
            c = b;
            b = b + BitOperations.RotateLeft(f, S[i]);
        }

        __a += a;
        __b += b;
        __c += c;
        __d += d;
    }

    protected override UInt8[] HashFinal()
    {
        Finish(8, false);

        UInt8[] result = new UInt8[16];
        UInt32[] state = new UInt32[] { __a, __b, __c, __d };

        for (Int32 i = 0; i < 4; i++)
        {
            for (Int32 k = 0; k < 4; k++)
                result[i * 4 + k] = (UInt8)((state[i] >> (8 * k)) & 0xFF);
        }

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

public class SHA1 : BlockHashAlgorithm
{
    private UInt32 __h0, __h1, __h2, __h3, __h4;
    private UInt32[] __w = new UInt32[80];

    public SHA1() : base(64)
    {
        Initialize();
    }

    public override Int32 HashSize => 160;

    public static UInt8[] HashData(UInt8[] source) => new SHA1().ComputeHash(source);

    protected override Void Reset()
    {
        __h0 = 0x67452301;
        __h1 = 0xEFCDAB89;
        __h2 = 0x98BADCFE;
        __h3 = 0x10325476;
        __h4 = 0xC3D2E1F0;
    }

    protected override Void ProcessBlock(UInt8[] data, Int32 offset)
    {
        for (Int32 i = 0; i < 16; i++)
        {
            Int32 p = offset + i * 4;
            __w[i] = ((UInt32)data[p] << 24) | ((UInt32)data[p + 1] << 16) | ((UInt32)data[p + 2] << 8) | (UInt32)data[p + 3];
        }

        for (Int32 i = 16; i < 80; i++)
            __w[i] = BitOperations.RotateLeft(__w[i - 3] ^ __w[i - 8] ^ __w[i - 14] ^ __w[i - 16], 1);

        UInt32 a = __h0, b = __h1, c = __h2, d = __h3, e = __h4;

        for (Int32 i = 0; i < 80; i++)
        {
            UInt32 f, k;

            if (i < 20)
            {
                f = (b & c) | ((b ^ 0xFFFFFFFF) & d);
                k = 0x5A827999;
            }
            else if (i < 40)
            {
                f = b ^ c ^ d;
                k = 0x6ED9EBA1;
            }
            else if (i < 60)
            {
                f = (b & c) | (b & d) | (c & d);
                k = 0x8F1BBCDC;
            }
            else
            {
                f = b ^ c ^ d;
                k = 0xCA62C1D6;
            }

            UInt32 temp = BitOperations.RotateLeft(a, 5) + f + e + k + __w[i];
            e = d;
            d = c;
            c = BitOperations.RotateLeft(b, 30);
            b = a;
            a = temp;
        }

        __h0 += a;
        __h1 += b;
        __h2 += c;
        __h3 += d;
        __h4 += e;
    }

    protected override UInt8[] HashFinal()
    {
        Finish(8, true);

        UInt8[] result = new UInt8[20];
        UInt32[] state = new UInt32[] { __h0, __h1, __h2, __h3, __h4 };

        for (Int32 i = 0; i < 5; i++)
        {
            for (Int32 k = 0; k < 4; k++)
                result[i * 4 + k] = (UInt8)((state[i] >> (24 - 8 * k)) & 0xFF);
        }

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

public class SHA256 : BlockHashAlgorithm
{
    private UInt32[] __h = new UInt32[8];
    private UInt32[] __w = new UInt32[64];

    public SHA256() : base(64)
    {
        Initialize();
    }

    public override Int32 HashSize => 256;

    public static UInt8[] HashData(UInt8[] source) => new SHA256().ComputeHash(source);

    protected override Void Reset()
    {
        for (Int32 i = 0; i < 8; i++)
            __h[i] = HashConstants.SHA256_H[i];
    }

    protected override Void ProcessBlock(UInt8[] data, Int32 offset)
    {
        for (Int32 i = 0; i < 16; i++)
        {
            Int32 p = offset + i * 4;
            __w[i] = ((UInt32)data[p] << 24) | ((UInt32)data[p + 1] << 16) | ((UInt32)data[p + 2] << 8) | (UInt32)data[p + 3];
        }

        for (Int32 i = 16; i < 64; i++)
        {
            UInt32 x = __w[i - 15], y = __w[i - 2];
            UInt32 s0 = BitOperations.RotateRight(x, 7) ^ BitOperations.RotateRight(x, 18) ^ (UInt32)(x >> 3);
            UInt32 s1 = BitOperations.RotateRight(y, 17) ^ BitOperations.RotateRight(y, 19) ^ (UInt32)(y >> 10);
            __w[i] = __w[i - 16] + s0 + __w[i - 7] + s1;
        }

        UInt32 a = __h[0], b = __h[1], c = __h[2], d = __h[3], e = __h[4], f = __h[5], g = __h[6], h = __h[7];

        for (Int32 i = 0; i < 64; i++)
        {
            UInt32 s1 = BitOperations.RotateRight(e, 6) ^ BitOperations.RotateRight(e, 11) ^ BitOperations.RotateRight(e, 25);
            UInt32 ch = (e & f) ^ ((e ^ 0xFFFFFFFF) & g);
            UInt32 t1 = h + s1 + ch + HashConstants.SHA256_K[i] + __w[i];
            UInt32 s0 = BitOperations.RotateRight(a, 2) ^ BitOperations.RotateRight(a, 13) ^ BitOperations.RotateRight(a, 22);
            UInt32 maj = (a & b) ^ (a & c) ^ (b & c);
            UInt32 t2 = s0 + maj;

            h = g;
            g = f;
            f = e;
            e = d + t1;
            d = c;
            c = b;
            b = a;
            a = t1 + t2;
        }

        __h[0] += a;
        __h[1] += b;
        __h[2] += c;
        __h[3] += d;
        __h[4] += e;
        __h[5] += f;
        __h[6] += g;
        __h[7] += h;
    }

    protected override UInt8[] HashFinal()
    {
        Finish(8, true);

        UInt8[] result = new UInt8[32];
        for (Int32 i = 0; i < 8; i++)
        {
            for (Int32 k = 0; k < 4; k++)
                result[i * 4 + k] = (UInt8)((__h[i] >> (24 - 8 * k)) & 0xFF);
        }

        return result;
    }
}

////////// ////////// ////////// ////////// //////////

// The 64 bit functions: SHA384 is SHA512 that starts with other values and gives the first 48 bytes.
internal abstract class SHA2Wide : BlockHashAlgorithm
{
    private UInt64[] __h = new UInt64[8];
    private UInt64[] __w = new UInt64[80];
    private Int32 __outputBytes;

    protected SHA2Wide(Int32 outputBytes) : base(128)
    {
        __outputBytes = outputBytes;
    }

    public override Int32 HashSize => __outputBytes * 8;

    protected abstract UInt64[] Start { get; }

    protected override Void Reset()
    {
        UInt64[] start = Start;
        for (Int32 i = 0; i < 8; i++)
            __h[i] = start[i];
    }

    protected override Void ProcessBlock(UInt8[] data, Int32 offset)
    {
        for (Int32 i = 0; i < 16; i++)
        {
            Int32 p = offset + i * 8;
            UInt64 v = 0;

            for (Int32 k = 0; k < 8; k++)
                v = (v << 8) | (UInt64)data[p + k];

            __w[i] = v;
        }

        for (Int32 i = 16; i < 80; i++)
        {
            UInt64 x = __w[i - 15], y = __w[i - 2];
            UInt64 s0 = BitOperations.RotateRight(x, 1) ^ BitOperations.RotateRight(x, 8) ^ (x >> 7);
            UInt64 s1 = BitOperations.RotateRight(y, 19) ^ BitOperations.RotateRight(y, 61) ^ (y >> 6);
            __w[i] = __w[i - 16] + s0 + __w[i - 7] + s1;
        }

        UInt64 a = __h[0], b = __h[1], c = __h[2], d = __h[3], e = __h[4], f = __h[5], g = __h[6], h = __h[7];

        for (Int32 i = 0; i < 80; i++)
        {
            UInt64 s1 = BitOperations.RotateRight(e, 14) ^ BitOperations.RotateRight(e, 18) ^ BitOperations.RotateRight(e, 41);
            UInt64 ch = (e & f) ^ ((e ^ 0xFFFFFFFFFFFFFFFF) & g);
            UInt64 t1 = h + s1 + ch + HashConstants.SHA512_K[i] + __w[i];
            UInt64 s0 = BitOperations.RotateRight(a, 28) ^ BitOperations.RotateRight(a, 34) ^ BitOperations.RotateRight(a, 39);
            UInt64 maj = (a & b) ^ (a & c) ^ (b & c);
            UInt64 t2 = s0 + maj;

            h = g;
            g = f;
            f = e;
            e = d + t1;
            d = c;
            c = b;
            b = a;
            a = t1 + t2;
        }

        __h[0] += a;
        __h[1] += b;
        __h[2] += c;
        __h[3] += d;
        __h[4] += e;
        __h[5] += f;
        __h[6] += g;
        __h[7] += h;
    }

    protected override UInt8[] HashFinal()
    {
        Finish(16, true);

        UInt8[] result = new UInt8[__outputBytes];
        for (Int32 k = 0; k < __outputBytes; k++)
            result[k] = (UInt8)((__h[k / 8] >> (56 - 8 * (k % 8))) & 0xFF);

        return result;
    }
}

public class SHA512 : SHA2Wide
{
    public SHA512() : base(64)
    {
        Initialize();
    }

    protected override UInt64[] Start => HashConstants.SHA512_H;

    public static UInt8[] HashData(UInt8[] source) => new SHA512().ComputeHash(source);
}

public class SHA384 : SHA2Wide
{
    public SHA384() : base(48)
    {
        Initialize();
    }

    protected override UInt64[] Start => HashConstants.SHA384_H;

    public static UInt8[] HashData(UInt8[] source) => new SHA384().ComputeHash(source);
}

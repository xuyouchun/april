/*
 *  System.dll
 *
 *  HMAC (HMACMD5, HMACSHA1, HMACSHA256, HMACSHA384, HMACSHA512), the derivation of keys (Rfc2898DeriveBytes: PBKDF2, HKDF), the random
 *  numbers of the system (RandomNumberGenerator) and CryptographicOperations.
 */

namespace Security.Cryptography;

using IO;

////////// ////////// ////////// ////////// //////////

// A hash that is made with a key: HMAC(key, data) = H((key ^ opad) || H((key ^ ipad) || data)).
public class HMAC : HashAlgorithm
{
    private HashAlgorithm __hash;
    private UInt8[] __key;
    private UInt8[] __ipad;
    private UInt8[] __opad;
    private Boolean __started;

    public HMAC(String hashName, UInt8[] key)
    {
        HashAlgorithm? hash = HashAlgorithm.Create(hashName);
        if (hash == null)
            throw new ArgumentException("The hash function '" + hashName + "' is not known.");

        __hash = hash;
        Key = key;
    }

    // The key: it is hashed when it is longer than a block.
    public UInt8[] Key
    {
        get
        {
            return __key;
        }

        set
        {
            Int32 block = __hash.BlockSize;
            UInt8[] k = value;

            if (k.Length > block)
                k = __hash.ComputeHash(k);

            __key = Bytes.Clone(value);
            __ipad = new UInt8[block];
            __opad = new UInt8[block];

            for (Int32 i = 0; i < block; i++)
            {
                UInt8 b = i < k.Length ? k[i] : (UInt8)0;
                __ipad[i] = (UInt8)(b ^ 0x36);
                __opad[i] = (UInt8)(b ^ 0x5C);
            }

            Initialize();
        }
    }

    public override Int32 HashSize => __hash.HashSize;

    public override Int32 BlockSize => __hash.BlockSize;

    public override Void Initialize()
    {
        __hash.Initialize();
        __hash.TransformBlock(__ipad, 0, __ipad.Length, null, 0);
        __started = true;
    }

    protected override Void HashCore(UInt8[] array, Int32 ibStart, Int32 cbSize)
    {
        if (!__started)
            Initialize();

        __hash.TransformBlock(array, ibStart, cbSize, null, 0);
    }

    protected override UInt8[] HashFinal()
    {
        __hash.TransformFinalBlock(new UInt8[0], 0, 0);
        UInt8[] inner = __hash.Hash;

        __hash.Initialize();
        __hash.TransformBlock(__opad, 0, __opad.Length, null, 0);
        __hash.TransformFinalBlock(inner, 0, inner.Length);
        UInt8[] result = __hash.Hash;

        __started = false;
        return result;
    }
}

public class HMACMD5 : HMAC
{
    public HMACMD5(UInt8[] key) : base("MD5", key)
    {
    }

    public static UInt8[] HashData(UInt8[] key, UInt8[] source) => new HMACMD5(key).ComputeHash(source);
}

public class HMACSHA1 : HMAC
{
    public HMACSHA1(UInt8[] key) : base("SHA1", key)
    {
    }

    public static UInt8[] HashData(UInt8[] key, UInt8[] source) => new HMACSHA1(key).ComputeHash(source);
}

public class HMACSHA256 : HMAC
{
    public HMACSHA256(UInt8[] key) : base("SHA256", key)
    {
    }

    public static UInt8[] HashData(UInt8[] key, UInt8[] source) => new HMACSHA256(key).ComputeHash(source);
}

public class HMACSHA384 : HMAC
{
    public HMACSHA384(UInt8[] key) : base("SHA384", key)
    {
    }

    public static UInt8[] HashData(UInt8[] key, UInt8[] source) => new HMACSHA384(key).ComputeHash(source);
}

public class HMACSHA512 : HMAC
{
    public HMACSHA512(UInt8[] key) : base("SHA512", key)
    {
    }

    public static UInt8[] HashData(UInt8[] key, UInt8[] source) => new HMACSHA512(key).ComputeHash(source);
}

////////// ////////// ////////// ////////// //////////

// PBKDF2 (RFC 8018): keys that are made of a password, a salt and a count of the rounds.
public class Rfc2898DeriveBytes
{
    private HMAC __hmac;
    private UInt8[] __salt;
    private Int32 __iterations;
    private UInt32 __block;
    private UInt8[] __buffer = new UInt8[0];
    private Int32 __bufferPosition;

    public Rfc2898DeriveBytes(UInt8[] password, UInt8[] salt, Int32 iterations, HashAlgorithmName hashAlgorithm)
    {
        if (iterations <= 0)
            throw new OutOfRangeException("The count of the rounds must be more than 0.");

        __hmac = new HMAC(hashAlgorithm.ToString(), password);
        __salt = Bytes.Clone(salt);
        __iterations = iterations;
    }

    public Rfc2898DeriveBytes(UInt8[] password, UInt8[] salt, Int32 iterations) : this(password, salt, iterations, HashAlgorithmName.SHA1)
    {
    }

    public Rfc2898DeriveBytes(String password, UInt8[] salt, Int32 iterations, HashAlgorithmName hashAlgorithm)
        : this(Text.Encoding.UTF8.GetBytes(password), salt, iterations, hashAlgorithm)
    {
    }

    public Rfc2898DeriveBytes(String password, UInt8[] salt, Int32 iterations) : this(password, salt, iterations, HashAlgorithmName.SHA1)
    {
    }

    public Int32 IterationCount => __iterations;

    // The next bytes of the key (the bytes follow the ones that were asked before).
    public UInt8[] GetBytes(Int32 cb)
    {
        if (cb < 0)
            throw new OutOfRangeException();

        UInt8[] result = new UInt8[cb];
        Int32 done = 0;

        while (done < cb)
        {
            if (__bufferPosition >= __buffer.Length)
            {
                __block++;
                __buffer = __Block(__block);
                __bufferPosition = 0;
            }

            Int32 n = __buffer.Length - __bufferPosition;
            if (n > cb - done)
                n = cb - done;

            Bytes.Copy(__buffer, __bufferPosition, result, done, n);
            __bufferPosition += n;
            done += n;
        }

        return result;
    }

    public Void Reset()
    {
        __block = 0;
        __buffer = new UInt8[0];
        __bufferPosition = 0;
    }

    // T_i = U_1 ^ U_2 ^ ... ^ U_c, U_1 = HMAC(password, salt || i), U_k = HMAC(password, U_k-1).
    private UInt8[] __Block(UInt32 index)
    {
        UInt8[] input = new UInt8[__salt.Length + 4];
        Bytes.Copy(__salt, 0, input, 0, __salt.Length);
        input[__salt.Length] = (UInt8)(index >> 24);
        input[__salt.Length + 1] = (UInt8)(index >> 16);
        input[__salt.Length + 2] = (UInt8)(index >> 8);
        input[__salt.Length + 3] = (UInt8)index;

        UInt8[] u = __hmac.ComputeHash(input);
        UInt8[] t = Bytes.Clone(u);

        for (Int32 round = 1; round < __iterations; round++)
        {
            u = __hmac.ComputeHash(u);

            for (Int32 k = 0; k < t.Length; k++)
                t[k] = (UInt8)(t[k] ^ u[k]);
        }

        return t;
    }

    public static UInt8[] Pbkdf2(UInt8[] password, UInt8[] salt, Int32 iterations, HashAlgorithmName hashAlgorithm, Int32 outputLength)
    {
        return new Rfc2898DeriveBytes(password, salt, iterations, hashAlgorithm).GetBytes(outputLength);
    }

    public static UInt8[] Pbkdf2(String password, UInt8[] salt, Int32 iterations, HashAlgorithmName hashAlgorithm, Int32 outputLength)
    {
        return new Rfc2898DeriveBytes(password, salt, iterations, hashAlgorithm).GetBytes(outputLength);
    }
}

////////// ////////// ////////// ////////// //////////

// HKDF (RFC 5869): a key is made of a secret, a salt and the information.
public static class HKDF
{
    // The pseudo random key.
    public static UInt8[] Extract(HashAlgorithmName hashAlgorithm, UInt8[] ikm, UInt8[]? salt)
    {
        HMAC hmac = new HMAC(hashAlgorithm.ToString(), new UInt8[0]);
        Int32 size = hmac.HashSize / 8;

        UInt8[] key = salt == null || salt.Length == 0 ? new UInt8[size] : salt;
        hmac.Key = key;
        return hmac.ComputeHash(ikm);
    }

    // The bytes of the key, the length is up to 255 times the size of the hash.
    public static UInt8[] Expand(HashAlgorithmName hashAlgorithm, UInt8[] prk, Int32 outputLength, UInt8[]? info)
    {
        HMAC hmac = new HMAC(hashAlgorithm.ToString(), prk);
        Int32 size = hmac.HashSize / 8;

        if (outputLength < 0 || outputLength > 255 * size)
            throw new OutOfRangeException();

        UInt8[] information = info == null ? new UInt8[0] : info;
        UInt8[] result = new UInt8[outputLength];
        UInt8[] previous = new UInt8[0];
        Int32 done = 0;
        Int32 counter = 1;

        while (done < outputLength)
        {
            UInt8[] input = new UInt8[previous.Length + information.Length + 1];
            Bytes.Copy(previous, 0, input, 0, previous.Length);
            Bytes.Copy(information, 0, input, previous.Length, information.Length);
            input[input.Length - 1] = (UInt8)counter;

            previous = hmac.ComputeHash(input);

            Int32 n = previous.Length;
            if (n > outputLength - done)
                n = outputLength - done;

            Bytes.Copy(previous, 0, result, done, n);
            done += n;
            counter++;
        }

        return result;
    }

    public static UInt8[] DeriveKey(HashAlgorithmName hashAlgorithm, UInt8[] ikm, Int32 outputLength, UInt8[]? salt, UInt8[]? info)
    {
        return Expand(hashAlgorithm, Extract(hashAlgorithm, ikm, salt), outputLength, info);
    }
}

////////// ////////// ////////// ////////// //////////

// Random bytes of the operating system (they can be used for keys).
public class RandomNumberGenerator
{
    public static RandomNumberGenerator Create() => new RandomNumberGenerator();

    public Void GetBytes(UInt8[] data) => Fill(data);

    public Void GetBytes(UInt8[] data, Int32 offset, Int32 count) => Fill(data, offset, count);

    public static UInt8[] GetBytes(Int32 count)
    {
        UInt8[] data = new UInt8[count];
        Fill(data);
        return data;
    }

    public static Void Fill(UInt8[] data) => Fill(data, 0, data.Length);

    public static Void Fill(UInt8[] data, Int32 offset, Int32 count)
    {
        if (offset < 0 || count < 0 || offset + count > data.Length)
            throw new OutOfRangeException();

        if (count > 0)
            Internal.System_RandomBytes(Ptr.AddressOf(data, offset), count);
    }

    // A number from 0 to toExclusive - 1.
    public static Int32 GetInt32(Int32 toExclusive) => GetInt32(0, toExclusive);

    // A number from fromInclusive to toExclusive - 1 (all the numbers are as likely).
    public static Int32 GetInt32(Int32 fromInclusive, Int32 toExclusive)
    {
        if (fromInclusive >= toExclusive)
            throw new OutOfRangeException();

        UInt32 range = (UInt32)(toExclusive - fromInclusive);

        // The numbers that are over the last whole multiple of the range are not taken.
        UInt32 limit = (UInt32)(0xFFFFFFFFu - (0xFFFFFFFFu % range + 1) % range);
        UInt8[] four = new UInt8[4];

        while (true)
        {
            Fill(four);
            UInt32 v = (UInt32)((UInt32)four[0] | ((UInt32)four[1] << 8) | ((UInt32)four[2] << 16) | ((UInt32)four[3] << 24));

            if (v <= limit)
                return fromInclusive + (Int32)(v % range);
        }
    }

    public Void Dispose()
    {
    }
}

////////// ////////// ////////// ////////// //////////

public static class CryptographicOperations
{
    // Whether the bytes are the same: the time does not tell where they differ.
    public static Boolean FixedTimeEquals(UInt8[] left, UInt8[] right)
    {
        if (left.Length != right.Length)
            return false;

        Int32 difference = 0;
        for (Int32 i = 0; i < left.Length; i++)
            difference |= left[i] ^ right[i];

        return difference == 0;
    }

    // The bytes are set to zero (a key that is not used any more).
    public static Void ZeroMemory(UInt8[] buffer)
    {
        for (Int32 i = 0; i < buffer.Length; i++)
            buffer[i] = 0;
    }
}

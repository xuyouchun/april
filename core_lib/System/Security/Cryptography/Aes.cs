/*
 *  System.dll
 *
 *  AES (FIPS 197): the block cipher with a key of 128, 192 or 256 bits, in the modes ECB and CBC (Aes), and in the mode GCM (AesGcm, the
 *  authenticated encryption that TLS uses). The names and the members are those of .NET.
 *
 *  The tables are those of the bytes (AesTables): the code is made for being clear and for being right, not for being fast; the key is not
 *  protected from the timing of the tables.
 */

namespace Security.Cryptography;

using IO;

////////// ////////// ////////// ////////// //////////

// Something that the cryptography refuses: a key of a size that is not known, a padding that is not right.
public class CryptographicException : SystemException
{
    public CryptographicException() : base("An error of the cryptography.")
    {
    }

    public CryptographicException(String message) : base(message)
    {
    }
}

// The tag of the authenticated encryption is not the one of the data: they were changed (or the key is not the one).
public class AuthenticationTagMismatchException : CryptographicException
{
    public AuthenticationTagMismatchException() : base("The computed authentication tag did not match the input authentication tag.")
    {
    }
}

public enum CipherMode
{
    CBC = 1,
    ECB = 2
}

public enum PaddingMode
{
    None = 1,
    PKCS7 = 2,
    Zeros = 3,
    ANSIX923 = 4,
    ISO10126 = 5
}

// A function that is done on the bytes that are given (a part of a message).
public interface ICryptoTransform : IDisposable
{
    Int32 InputBlockSize { get; }

    Int32 OutputBlockSize { get; }

    // The result of the whole input (the transform is made for one message).
    UInt8[] TransformFinalBlock(UInt8[] inputBuffer, Int32 inputOffset, Int32 inputCount);
}

////////// ////////// ////////// ////////// //////////

// The block cipher itself: one block of 16 bytes at a time.
internal class AesCore
{
    private UInt8[] __roundKeys;
    private Int32 __rounds;
    private UInt8[] __state = new UInt8[16];
    private UInt8[] __temp = new UInt8[16];

    private static UInt8[] Rcon = new UInt8[] { 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80, 0x1B, 0x36 };

    public AesCore(UInt8[] key)
    {
        Int32 nk = key.Length / 4;

        if (key.Length != 16 && key.Length != 24 && key.Length != 32)
            throw new CryptographicException("The key of AES must have 16, 24 or 32 bytes.");

        __rounds = nk + 6;
        Int32 words = 4 * (__rounds + 1);
        __roundKeys = new UInt8[words * 4];

        for (Int32 i = 0; i < key.Length; i++)
            __roundKeys[i] = key[i];

        UInt8[] t = new UInt8[4];

        for (Int32 i = nk; i < words; i++)
        {
            for (Int32 k = 0; k < 4; k++)
                t[k] = __roundKeys[(i - 1) * 4 + k];

            if (i % nk == 0)
            {
                // RotWord, SubWord, Rcon.
                UInt8 first = t[0];
                t[0] = (UInt8)(AesTables.SBox[t[1]] ^ Rcon[i / nk - 1]);
                t[1] = AesTables.SBox[t[2]];
                t[2] = AesTables.SBox[t[3]];
                t[3] = AesTables.SBox[first];
            }
            else if (nk > 6 && i % nk == 4)
            {
                for (Int32 k = 0; k < 4; k++)
                    t[k] = AesTables.SBox[t[k]];
            }

            for (Int32 k = 0; k < 4; k++)
                __roundKeys[i * 4 + k] = (UInt8)(__roundKeys[(i - nk) * 4 + k] ^ t[k]);
        }
    }

    private Void __AddRoundKey(Int32 round)
    {
        Int32 offset = round * 16;

        for (Int32 i = 0; i < 16; i++)
            __state[i] = (UInt8)(__state[i] ^ __roundKeys[offset + i]);
    }

    // The block of 16 bytes at `inOffset` is encrypted to `outOffset` (the two can be the same place).
    public Void EncryptBlock(UInt8[] input, Int32 inOffset, UInt8[] output, Int32 outOffset)
    {
        UInt8[] s = __state;
        UInt8[] t = __temp;

        for (Int32 i = 0; i < 16; i++)
            s[i] = input[inOffset + i];

        __AddRoundKey(0);

        for (Int32 round = 1; round <= __rounds; round++)
        {
            // SubBytes and ShiftRows: the row r moves to the left by r columns.
            for (Int32 c = 0; c < 4; c++)
            {
                for (Int32 r = 0; r < 4; r++)
                    t[r + 4 * c] = AesTables.SBox[s[r + 4 * ((c + r) & 3)]];
            }

            if (round < __rounds)
            {
                for (Int32 c = 0; c < 4; c++)
                {
                    UInt8 a0 = t[4 * c], a1 = t[4 * c + 1], a2 = t[4 * c + 2], a3 = t[4 * c + 3];

                    s[4 * c] = (UInt8)(AesTables.Mul2[a0] ^ AesTables.Mul3[a1] ^ a2 ^ a3);
                    s[4 * c + 1] = (UInt8)(a0 ^ AesTables.Mul2[a1] ^ AesTables.Mul3[a2] ^ a3);
                    s[4 * c + 2] = (UInt8)(a0 ^ a1 ^ AesTables.Mul2[a2] ^ AesTables.Mul3[a3]);
                    s[4 * c + 3] = (UInt8)(AesTables.Mul3[a0] ^ a1 ^ a2 ^ AesTables.Mul2[a3]);
                }
            }
            else
            {
                for (Int32 i = 0; i < 16; i++)
                    s[i] = t[i];
            }

            __AddRoundKey(round);
        }

        for (Int32 i = 0; i < 16; i++)
            output[outOffset + i] = s[i];
    }

    public Void DecryptBlock(UInt8[] input, Int32 inOffset, UInt8[] output, Int32 outOffset)
    {
        UInt8[] s = __state;
        UInt8[] t = __temp;

        for (Int32 i = 0; i < 16; i++)
            s[i] = input[inOffset + i];

        __AddRoundKey(__rounds);

        for (Int32 round = __rounds - 1; round >= 0; round--)
        {
            // InvShiftRows and InvSubBytes: the row r moves to the right by r columns.
            for (Int32 c = 0; c < 4; c++)
            {
                for (Int32 r = 0; r < 4; r++)
                    t[r + 4 * ((c + r) & 3)] = AesTables.InvSBox[s[r + 4 * c]];
            }

            for (Int32 i = 0; i < 16; i++)
                s[i] = t[i];

            __AddRoundKey(round);

            if (round > 0)
            {
                for (Int32 c = 0; c < 4; c++)
                {
                    UInt8 a0 = s[4 * c], a1 = s[4 * c + 1], a2 = s[4 * c + 2], a3 = s[4 * c + 3];

                    s[4 * c] = (UInt8)(AesTables.Mul14[a0] ^ AesTables.Mul11[a1] ^ AesTables.Mul13[a2] ^ AesTables.Mul9[a3]);
                    s[4 * c + 1] = (UInt8)(AesTables.Mul9[a0] ^ AesTables.Mul14[a1] ^ AesTables.Mul11[a2] ^ AesTables.Mul13[a3]);
                    s[4 * c + 2] = (UInt8)(AesTables.Mul13[a0] ^ AesTables.Mul9[a1] ^ AesTables.Mul14[a2] ^ AesTables.Mul11[a3]);
                    s[4 * c + 3] = (UInt8)(AesTables.Mul11[a0] ^ AesTables.Mul13[a1] ^ AesTables.Mul9[a2] ^ AesTables.Mul14[a3]);
                }
            }
        }

        for (Int32 i = 0; i < 16; i++)
            output[outOffset + i] = s[i];
    }
}

////////// ////////// ////////// ////////// //////////

public class Aes : IDisposable
{
    private UInt8[]? __key;
    private UInt8[]? __iv;

    protected Aes()
    {
        Mode = CipherMode.CBC;
        Padding = PaddingMode.PKCS7;
    }

    public static Aes Create() => new Aes();

    public Int32 BlockSize => 128;

    public CipherMode Mode { get; set; }

    public PaddingMode Padding { get; set; }

    public Int32 KeySize
    {
        get
        {
            return Key.Length * 8;
        }

        set
        {
            if (value != 128 && value != 192 && value != 256)
                throw new CryptographicException("The size of the key of AES is 128, 192 or 256 bits.");

            GenerateKey(value / 8);
        }
    }

    // The key: it is made when it is asked for the first time.
    public UInt8[] Key
    {
        get
        {
            if (__key == null)
                GenerateKey(32);

            return Bytes.Clone(__key);
        }

        set
        {
            if (value.Length != 16 && value.Length != 24 && value.Length != 32)
                throw new CryptographicException("The key of AES must have 16, 24 or 32 bytes.");

            __key = Bytes.Clone(value);
        }
    }

    public UInt8[] IV
    {
        get
        {
            if (__iv == null)
                GenerateIV();

            return Bytes.Clone(__iv);
        }

        set
        {
            if (value.Length != 16)
                throw new CryptographicException("The IV of AES must have 16 bytes.");

            __iv = Bytes.Clone(value);
        }
    }

    public Void GenerateKey() => GenerateKey(32);

    private Void GenerateKey(Int32 bytes)
    {
        __key = RandomNumberGenerator.GetBytes(bytes);
    }

    public Void GenerateIV()
    {
        __iv = RandomNumberGenerator.GetBytes(16);
    }

    public Void Dispose()
    {
        if (__key != null)
            CryptographicOperations.ZeroMemory(__key);
    }

    // ---- One message at once

    public UInt8[] EncryptEcb(UInt8[] plaintext, PaddingMode paddingMode)
    {
        AesCore core = new AesCore(Key);
        UInt8[] padded = __Pad(plaintext, paddingMode);
        UInt8[] result = new UInt8[padded.Length];

        for (Int32 i = 0; i < padded.Length; i += 16)
            core.EncryptBlock(padded, i, result, i);

        return result;
    }

    public UInt8[] DecryptEcb(UInt8[] ciphertext, PaddingMode paddingMode)
    {
        if (ciphertext.Length % 16 != 0)
            throw new CryptographicException("The length of the data is not a multiple of the block (16 bytes).");

        AesCore core = new AesCore(Key);
        UInt8[] result = new UInt8[ciphertext.Length];

        for (Int32 i = 0; i < ciphertext.Length; i += 16)
            core.DecryptBlock(ciphertext, i, result, i);

        return __Unpad(result, paddingMode);
    }

    public UInt8[] EncryptCbc(UInt8[] plaintext, UInt8[] iv, PaddingMode paddingMode)
    {
        if (iv.Length != 16)
            throw new CryptographicException("The IV of AES must have 16 bytes.");

        AesCore core = new AesCore(Key);
        UInt8[] padded = __Pad(plaintext, paddingMode);
        UInt8[] result = new UInt8[padded.Length];
        UInt8[] block = new UInt8[16];
        UInt8[] chain = Bytes.Clone(iv);

        for (Int32 i = 0; i < padded.Length; i += 16)
        {
            for (Int32 k = 0; k < 16; k++)
                block[k] = (UInt8)(padded[i + k] ^ chain[k]);

            core.EncryptBlock(block, 0, result, i);

            for (Int32 k = 0; k < 16; k++)
                chain[k] = result[i + k];
        }

        return result;
    }

    public UInt8[] DecryptCbc(UInt8[] ciphertext, UInt8[] iv, PaddingMode paddingMode)
    {
        if (iv.Length != 16)
            throw new CryptographicException("The IV of AES must have 16 bytes.");

        if (ciphertext.Length % 16 != 0)
            throw new CryptographicException("The length of the data is not a multiple of the block (16 bytes).");

        AesCore core = new AesCore(Key);
        UInt8[] result = new UInt8[ciphertext.Length];
        UInt8[] chain = Bytes.Clone(iv);

        for (Int32 i = 0; i < ciphertext.Length; i += 16)
        {
            core.DecryptBlock(ciphertext, i, result, i);

            for (Int32 k = 0; k < 16; k++)
                result[i + k] = (UInt8)(result[i + k] ^ chain[k]);

            for (Int32 k = 0; k < 16; k++)
                chain[k] = ciphertext[i + k];
        }

        return __Unpad(result, paddingMode);
    }

    public ICryptoTransform CreateEncryptor() => new AesTransform(this, true);

    public ICryptoTransform CreateDecryptor() => new AesTransform(this, false);

    public ICryptoTransform CreateEncryptor(UInt8[] key, UInt8[]? iv)
    {
        Key = key;
        if (iv != null)
            IV = iv;

        return CreateEncryptor();
    }

    public ICryptoTransform CreateDecryptor(UInt8[] key, UInt8[]? iv)
    {
        Key = key;
        if (iv != null)
            IV = iv;

        return CreateDecryptor();
    }

    // ---- The padding

    private static UInt8[] __Pad(UInt8[] data, PaddingMode mode)
    {
        Int32 rest = data.Length % 16;
        Int32 add;

        switch (mode)
        {
            case PaddingMode.None:
                if (rest != 0)
                    throw new CryptographicException("The length of the data is not a multiple of the block (16 bytes) and there is no padding.");

                return Bytes.Clone(data);

            case PaddingMode.Zeros:
                add = rest == 0 ? 0 : 16 - rest;
                break;

            default:
                add = 16 - rest;
                break;
        }

        UInt8[] result = new UInt8[data.Length + add];
        Bytes.Copy(data, 0, result, 0, data.Length);

        switch (mode)
        {
            case PaddingMode.PKCS7:
                for (Int32 i = 0; i < add; i++)
                    result[data.Length + i] = (UInt8)add;

                break;

            case PaddingMode.ANSIX923:
                result[result.Length - 1] = (UInt8)add;
                break;

            case PaddingMode.ISO10126:
                if (add > 1)
                    RandomNumberGenerator.Fill(result, data.Length, add - 1);

                result[result.Length - 1] = (UInt8)add;
                break;

            default:
                break;
        }

        return result;
    }

    private static UInt8[] __Unpad(UInt8[] data, PaddingMode mode)
    {
        if (mode == PaddingMode.None)
            return data;

        if (data.Length == 0)
            return data;

        if (mode == PaddingMode.Zeros)
        {
            Int32 end = data.Length;
            while (end > 0 && data[end - 1] == 0)
                end--;

            return __Slice(data, end);
        }

        Int32 pad = data[data.Length - 1];
        if (pad < 1 || pad > 16 || pad > data.Length)
            throw new CryptographicException("The padding is not valid and cannot be removed.");

        if (mode == PaddingMode.PKCS7)
        {
            for (Int32 i = data.Length - pad; i < data.Length; i++)
            {
                if (data[i] != pad)
                    throw new CryptographicException("The padding is not valid and cannot be removed.");
            }
        }
        else if (mode == PaddingMode.ANSIX923)
        {
            for (Int32 i = data.Length - pad; i < data.Length - 1; i++)
            {
                if (data[i] != 0)
                    throw new CryptographicException("The padding is not valid and cannot be removed.");
            }
        }

        return __Slice(data, data.Length - pad);
    }

    private static UInt8[] __Slice(UInt8[] data, Int32 length)
    {
        UInt8[] result = new UInt8[length];
        Bytes.Copy(data, 0, result, 0, length);
        return result;
    }
}

// The transform of Aes: the whole message is given to TransformFinalBlock.
internal class AesTransform : ICryptoTransform
{
    private Aes __aes;
    private Boolean __encrypt;
    private UInt8[] __key;
    private UInt8[] __iv;
    private CipherMode __mode;
    private PaddingMode __padding;

    public AesTransform(Aes aes, Boolean encrypt)
    {
        __aes = aes;
        __encrypt = encrypt;
        __key = aes.Key;
        __iv = aes.IV;
        __mode = aes.Mode;
        __padding = aes.Padding;
    }

    public Int32 InputBlockSize => 16;

    public Int32 OutputBlockSize => 16;

    public UInt8[] TransformFinalBlock(UInt8[] inputBuffer, Int32 inputOffset, Int32 inputCount)
    {
        UInt8[] data = new UInt8[inputCount];
        Bytes.Copy(inputBuffer, inputOffset, data, 0, inputCount);

        Aes aes = Aes.Create();
        aes.Key = __key;

        if (__mode == CipherMode.ECB)
            return __encrypt ? aes.EncryptEcb(data, __padding) : aes.DecryptEcb(data, __padding);

        return __encrypt ? aes.EncryptCbc(data, __iv, __padding) : aes.DecryptCbc(data, __iv, __padding);
    }

    public Void Dispose()
    {
    }
}

////////// ////////// ////////// ////////// //////////

// AES in the mode GCM (NIST SP 800-38D): the data is encrypted and the tag proves that the data and the associated data are not changed. The nonce
// has 12 bytes, the tag from 12 to 16.
public class AesGcm : IDisposable
{
    private AesCore __core;
    private UInt64 __hHigh;
    private UInt64 __hLow;
    private Int32 __tagSize;

    public AesGcm(UInt8[] key) : this(key, 16)
    {
    }

    public AesGcm(UInt8[] key, Int32 tagSizeInBytes)
    {
        if (tagSizeInBytes < 12 || tagSizeInBytes > 16)
            throw new CryptographicException("The size of the tag is from 12 to 16 bytes.");

        __core = new AesCore(key);
        __tagSize = tagSizeInBytes;

        UInt8[] zero = new UInt8[16];
        UInt8[] h = new UInt8[16];
        __core.EncryptBlock(zero, 0, h, 0);
        __hHigh = __Load(h, 0);
        __hLow = __Load(h, 8);
    }

    public static Int32 NonceByteSizes => 12;

    public Void Dispose()
    {
    }

    public Void Encrypt(UInt8[] nonce, UInt8[] plaintext, UInt8[] ciphertext, UInt8[] tag) => Encrypt(nonce, plaintext, ciphertext, tag, null);

    public Void Decrypt(UInt8[] nonce, UInt8[] ciphertext, UInt8[] tag, UInt8[] plaintext) => Decrypt(nonce, ciphertext, tag, plaintext, null);

    // The ciphertext has the length of the plaintext; the tag is written to `tag`.
    public Void Encrypt(UInt8[] nonce, UInt8[] plaintext, UInt8[] ciphertext, UInt8[] tag, UInt8[]? associatedData)
    {
        __Check(nonce, tag);

        if (ciphertext.Length != plaintext.Length)
            throw new ArgumentException("The ciphertext and the plaintext must have the same length.");

        UInt8[] counter = __FirstCounter(nonce);
        __Ctr(counter, plaintext, ciphertext);
        __Tag(nonce, associatedData, ciphertext, tag);
    }

    // The plaintext is made if the tag is the one of the data: AuthenticationTagMismatchException when it is not (the plaintext is not written).
    public Void Decrypt(UInt8[] nonce, UInt8[] ciphertext, UInt8[] tag, UInt8[] plaintext, UInt8[]? associatedData)
    {
        __Check(nonce, tag);

        if (ciphertext.Length != plaintext.Length)
            throw new ArgumentException("The ciphertext and the plaintext must have the same length.");

        UInt8[] expected = new UInt8[tag.Length];
        __Tag(nonce, associatedData, ciphertext, expected);

        if (!CryptographicOperations.FixedTimeEquals(expected, tag))
            throw new AuthenticationTagMismatchException();

        UInt8[] counter = __FirstCounter(nonce);
        __Ctr(counter, ciphertext, plaintext);
    }

    private Void __Check(UInt8[] nonce, UInt8[] tag)
    {
        if (nonce.Length != 12)
            throw new ArgumentException("The nonce of AES-GCM has 12 bytes.");

        if (tag.Length != __tagSize)
            throw new ArgumentException("The tag must have the size that was given to the constructor.");
    }

    // The counter after J0 (J0 is the nonce and 00 00 00 01).
    private static UInt8[] __FirstCounter(UInt8[] nonce)
    {
        UInt8[] counter = new UInt8[16];
        Bytes.Copy(nonce, 0, counter, 0, 12);
        counter[15] = 2;
        return counter;
    }

    // The data xor the keystream: E(counter), E(counter + 1) ... (the last 32 bits of the counter go round).
    private Void __Ctr(UInt8[] counter, UInt8[] input, UInt8[] output)
    {
        UInt8[] stream = new UInt8[16];

        for (Int32 i = 0; i < input.Length; i += 16)
        {
            __core.EncryptBlock(counter, 0, stream, 0);

            Int32 n = input.Length - i < 16 ? input.Length - i : 16;
            for (Int32 k = 0; k < n; k++)
                output[i + k] = (UInt8)(input[i + k] ^ stream[k]);

            for (Int32 k = 15; k >= 12; k--)
            {
                counter[k] = (UInt8)(counter[k] + 1);
                if (counter[k] != 0)
                    break;
            }
        }
    }

    // The tag: E(J0) xor GHASH(aad, ciphertext, lengths), cut to the size.
    private Void __Tag(UInt8[] nonce, UInt8[]? aad, UInt8[] ciphertext, UInt8[] tag)
    {
        UInt64 yHigh = 0, yLow = 0;
        UInt8[] a = aad == null ? new UInt8[0] : aad;

        __Ghash(a, ref yHigh, ref yLow);
        __Ghash(ciphertext, ref yHigh, ref yLow);

        UInt8[] lengths = new UInt8[16];
        UInt64 abits = (UInt64)a.Length * 8, cbits = (UInt64)ciphertext.Length * 8;
        for (Int32 k = 0; k < 8; k++)
        {
            lengths[7 - k] = (UInt8)((abits >> (8 * k)) & 0xFF);
            lengths[15 - k] = (UInt8)((cbits >> (8 * k)) & 0xFF);
        }

        __Ghash(lengths, ref yHigh, ref yLow);

        UInt8[] j0 = new UInt8[16];
        Bytes.Copy(nonce, 0, j0, 0, 12);
        j0[15] = 1;

        UInt8[] mask = new UInt8[16];
        __core.EncryptBlock(j0, 0, mask, 0);

        for (Int32 k = 0; k < tag.Length; k++)
        {
            UInt64 word = k < 8 ? yHigh : yLow;
            UInt8 y = (UInt8)((word >> (56 - 8 * (k & 7))) & 0xFF);
            tag[k] = (UInt8)(y ^ mask[k]);
        }
    }

    // y = (y xor block) * H for each block of 16 bytes (the last one is filled with zeros).
    private Void __Ghash(UInt8[] data, ref UInt64 yHigh, ref UInt64 yLow)
    {
        UInt8[] block = new UInt8[16];

        for (Int32 i = 0; i < data.Length; i += 16)
        {
            Int32 n = data.Length - i < 16 ? data.Length - i : 16;

            for (Int32 k = 0; k < 16; k++)
                block[k] = k < n ? data[i + k] : (UInt8)0;

            UInt64 xHigh = yHigh ^ __Load(block, 0);
            UInt64 xLow = yLow ^ __Load(block, 8);

            __Multiply(xHigh, xLow, ref yHigh, ref yLow);
        }
    }

    // z = x * H in GF(2^128) (the bit 0 is the most significant one of the first byte).
    private Void __Multiply(UInt64 xHigh, UInt64 xLow, ref UInt64 zHigh, ref UInt64 zLow)
    {
        UInt64 zh = 0, zl = 0;
        UInt64 vh = __hHigh, vl = __hLow;

        for (Int32 i = 0; i < 128; i++)
        {
            UInt64 bit = i < 64 ? (xHigh >> (63 - i)) & 1 : (xLow >> (127 - i)) & 1;

            if (bit != 0)
            {
                zh = zh ^ vh;
                zl = zl ^ vl;
            }

            Boolean carry = (vl & 1) != 0;
            vl = (vl >> 1) | (vh << 63);
            vh = vh >> 1;

            if (carry)
                vh = vh ^ 0xE100000000000000;
        }

        zHigh = zh;
        zLow = zl;
    }

    private static UInt64 __Load(UInt8[] data, Int32 offset)
    {
        UInt64 v = 0;
        for (Int32 k = 0; k < 8; k++)
            v = (v << 8) | (UInt64)data[offset + k];

        return v;
    }
}

/*
 *  System.dll
 *
 *  ChaCha20 and Poly1305 (RFC 8439), and ChaCha20Poly1305, the authenticated encryption that TLS 1.3 has beside AES-GCM. The tag is made by
 *  BigInteger (a number of 130 bits): it is clear, it is not the fastest way.
 */

namespace Security.Cryptography;

using IO;
using Numerics;

////////// ////////// ////////// ////////// //////////

internal static class ChaCha20
{
    private static Void __Quarter(UInt32[] x, Int32 a, Int32 b, Int32 c, Int32 d)
    {
        x[a] = (UInt32)(x[a] + x[b]);
        x[d] = BitOperations.RotateLeft((UInt32)(x[d] ^ x[a]), 16);
        x[c] = (UInt32)(x[c] + x[d]);
        x[b] = BitOperations.RotateLeft((UInt32)(x[b] ^ x[c]), 12);
        x[a] = (UInt32)(x[a] + x[b]);
        x[d] = BitOperations.RotateLeft((UInt32)(x[d] ^ x[a]), 8);
        x[c] = (UInt32)(x[c] + x[d]);
        x[b] = BitOperations.RotateLeft((UInt32)(x[b] ^ x[c]), 7);
    }

    private static UInt32 __Word(UInt8[] data, Int32 offset)
    {
        return (UInt32)((UInt32)data[offset] | ((UInt32)data[offset + 1] << 8) | ((UInt32)data[offset + 2] << 16) | ((UInt32)data[offset + 3] << 24));
    }

    // The block of 64 bytes of the keystream for the counter.
    public static Void Block(UInt8[] key, UInt32 counter, UInt8[] nonce, UInt8[] output, Int32 outputOffset)
    {
        UInt32[] state = new UInt32[16];
        state[0] = 0x61707865;
        state[1] = 0x3320646E;
        state[2] = 0x79622D32;
        state[3] = 0x6B206574;

        for (Int32 i = 0; i < 8; i++)
            state[4 + i] = __Word(key, i * 4);

        state[12] = counter;
        state[13] = __Word(nonce, 0);
        state[14] = __Word(nonce, 4);
        state[15] = __Word(nonce, 8);

        UInt32[] x = new UInt32[16];
        for (Int32 i = 0; i < 16; i++)
            x[i] = state[i];

        for (Int32 round = 0; round < 10; round++)
        {
            __Quarter(x, 0, 4, 8, 12);
            __Quarter(x, 1, 5, 9, 13);
            __Quarter(x, 2, 6, 10, 14);
            __Quarter(x, 3, 7, 11, 15);
            __Quarter(x, 0, 5, 10, 15);
            __Quarter(x, 1, 6, 11, 12);
            __Quarter(x, 2, 7, 8, 13);
            __Quarter(x, 3, 4, 9, 14);
        }

        for (Int32 i = 0; i < 16; i++)
        {
            UInt32 v = (UInt32)(x[i] + state[i]);

            output[outputOffset + i * 4] = (UInt8)(v & 0xFF);
            output[outputOffset + i * 4 + 1] = (UInt8)((v >> 8) & 0xFF);
            output[outputOffset + i * 4 + 2] = (UInt8)((v >> 16) & 0xFF);
            output[outputOffset + i * 4 + 3] = (UInt8)((v >> 24) & 0xFF);
        }
    }

    // The input xor the keystream that starts at the counter.
    public static Void Xor(UInt8[] key, UInt32 counter, UInt8[] nonce, UInt8[] input, UInt8[] output)
    {
        UInt8[] stream = new UInt8[64];

        for (Int32 i = 0; i < input.Length; i += 64)
        {
            Block(key, counter, nonce, stream, 0);
            counter = (UInt32)(counter + 1);

            Int32 n = input.Length - i < 64 ? input.Length - i : 64;
            for (Int32 k = 0; k < n; k++)
                output[i + k] = (UInt8)(input[i + k] ^ stream[k]);
        }
    }
}

////////// ////////// ////////// ////////// //////////

internal static class Poly1305
{
    private static BigInteger __FromLittleEndian(UInt8[] data, Int32 offset, Int32 count, Boolean addOne)
    {
        UInt8[] bytes = new UInt8[count + 2];
        for (Int32 i = 0; i < count; i++)
            bytes[i] = data[offset + i];

        // A byte of 1 after the block (the block that is not full has it right after its last byte), and a zero for the sign.
        if (addOne)
            bytes[count] = 1;

        return new BigInteger(bytes);
    }

    // The tag of the message: key = r (16 bytes, clamped) and s (16 bytes).
    public static UInt8[] Tag(UInt8[] key, UInt8[] message)
    {
        UInt8[] rBytes = new UInt8[16];
        Bytes.Copy(key, 0, rBytes, 0, 16);

        rBytes[3] = (UInt8)(rBytes[3] & 15);
        rBytes[7] = (UInt8)(rBytes[7] & 15);
        rBytes[11] = (UInt8)(rBytes[11] & 15);
        rBytes[15] = (UInt8)(rBytes[15] & 15);
        rBytes[4] = (UInt8)(rBytes[4] & 252);
        rBytes[8] = (UInt8)(rBytes[8] & 252);
        rBytes[12] = (UInt8)(rBytes[12] & 252);

        BigInteger r = __FromLittleEndian(rBytes, 0, 16, false);
        BigInteger s = __FromLittleEndian(key, 16, 16, false);
        BigInteger p = (BigInteger.One << 130) - new BigInteger(5);
        BigInteger acc = BigInteger.Zero;

        for (Int32 i = 0; i < message.Length; i += 16)
        {
            Int32 n = message.Length - i < 16 ? message.Length - i : 16;
            BigInteger block = __FromLittleEndian(message, i, n, true);

            acc = ((acc + block) * r) % p;
        }

        BigInteger sum = (acc + s) & ((BigInteger.One << 128) - BigInteger.One);

        UInt8[] raw = sum.ToByteArray();
        UInt8[] tag = new UInt8[16];
        for (Int32 i = 0; i < 16 && i < raw.Length; i++)
            tag[i] = raw[i];

        return tag;
    }
}

////////// ////////// ////////// ////////// //////////

// ChaCha20-Poly1305 (RFC 8439): a key of 32 bytes, a nonce of 12 bytes, a tag of 16 bytes.
public class ChaCha20Poly1305 : IDisposable
{
    private UInt8[] __key;

    public ChaCha20Poly1305(UInt8[] key)
    {
        if (key.Length != 32)
            throw new ArgumentException("The key of ChaCha20-Poly1305 has 32 bytes.");

        __key = Bytes.Clone(key);
    }

    public Void Dispose()
    {
        CryptographicOperations.ZeroMemory(__key);
    }

    public Void Encrypt(UInt8[] nonce, UInt8[] plaintext, UInt8[] ciphertext, UInt8[] tag) => Encrypt(nonce, plaintext, ciphertext, tag, null);

    public Void Decrypt(UInt8[] nonce, UInt8[] ciphertext, UInt8[] tag, UInt8[] plaintext) => Decrypt(nonce, ciphertext, tag, plaintext, null);

    public Void Encrypt(UInt8[] nonce, UInt8[] plaintext, UInt8[] ciphertext, UInt8[] tag, UInt8[]? associatedData)
    {
        __Check(nonce, tag);

        if (ciphertext.Length != plaintext.Length)
            throw new ArgumentException("The ciphertext and the plaintext must have the same length.");

        ChaCha20.Xor(__key, 1, nonce, plaintext, ciphertext);
        __Tag(nonce, associatedData, ciphertext, tag);
    }

    public Void Decrypt(UInt8[] nonce, UInt8[] ciphertext, UInt8[] tag, UInt8[] plaintext, UInt8[]? associatedData)
    {
        __Check(nonce, tag);

        if (ciphertext.Length != plaintext.Length)
            throw new ArgumentException("The ciphertext and the plaintext must have the same length.");

        UInt8[] expected = new UInt8[16];
        __Tag(nonce, associatedData, ciphertext, expected);

        if (!CryptographicOperations.FixedTimeEquals(expected, tag))
            throw new AuthenticationTagMismatchException();

        ChaCha20.Xor(__key, 1, nonce, ciphertext, plaintext);
    }

    private Void __Check(UInt8[] nonce, UInt8[] tag)
    {
        if (nonce.Length != 12)
            throw new ArgumentException("The nonce of ChaCha20-Poly1305 has 12 bytes.");

        if (tag.Length != 16)
            throw new ArgumentException("The tag of ChaCha20-Poly1305 has 16 bytes.");
    }

    // The one time key of Poly1305 is the first 32 bytes of the block 0; the message is aad, padding, ciphertext, padding, and the two lengths.
    private Void __Tag(UInt8[] nonce, UInt8[]? aad, UInt8[] ciphertext, UInt8[] tag)
    {
        UInt8[] block = new UInt8[64];
        ChaCha20.Block(__key, 0, nonce, block, 0);

        UInt8[] oneTime = new UInt8[32];
        Bytes.Copy(block, 0, oneTime, 0, 32);

        UInt8[] a = aad == null ? new UInt8[0] : aad;
        Int32 aPad = (16 - a.Length % 16) % 16;
        Int32 cPad = (16 - ciphertext.Length % 16) % 16;

        UInt8[] message = new UInt8[a.Length + aPad + ciphertext.Length + cPad + 16];
        Bytes.Copy(a, 0, message, 0, a.Length);
        Bytes.Copy(ciphertext, 0, message, a.Length + aPad, ciphertext.Length);

        Int32 at = a.Length + aPad + ciphertext.Length + cPad;
        UInt64 aLength = (UInt64)a.Length, cLength = (UInt64)ciphertext.Length;
        for (Int32 k = 0; k < 8; k++)
        {
            message[at + k] = (UInt8)((aLength >> (8 * k)) & 0xFF);
            message[at + 8 + k] = (UInt8)((cLength >> (8 * k)) & 0xFF);
        }

        UInt8[] result = Poly1305.Tag(oneTime, message);
        Bytes.Copy(result, 0, tag, 0, 16);
    }
}

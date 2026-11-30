/*
 *  System.dll
 *
 *  RSA (RFC 8017): the signatures PKCS#1 v1.5 and PSS, the encryption PKCS#1 v1.5 and OAEP, the keys as the numbers (RSAParameters), as
 *  PKCS#1, PKCS#8 and SubjectPublicKeyInfo (DER and PEM), and the generation of a key. The numbers are BigInteger: the operations with the
 *  private key are made by the Chinese remainder theorem. Nothing is done against the attacks of timing.
 */

namespace Security.Cryptography;

using Collections;
using IO;
using Numerics;
using Text;

////////// ////////// ////////// ////////// //////////

public class RSAParameters
{
    public UInt8[]? Modulus { get; set; }
    public UInt8[]? Exponent { get; set; }
    public UInt8[]? D { get; set; }
    public UInt8[]? P { get; set; }
    public UInt8[]? Q { get; set; }
    public UInt8[]? DP { get; set; }
    public UInt8[]? DQ { get; set; }
    public UInt8[]? InverseQ { get; set; }
}

public enum RSASignaturePaddingMode
{
    Pkcs1 = 1,
    Pss = 2
}

public class RSASignaturePadding
{
    private RSASignaturePaddingMode __mode;

    private RSASignaturePadding(RSASignaturePaddingMode mode)
    {
        __mode = mode;
    }

    public RSASignaturePaddingMode Mode => __mode;

    public static RSASignaturePadding Pkcs1 => new RSASignaturePadding(RSASignaturePaddingMode.Pkcs1);

    public static RSASignaturePadding Pss => new RSASignaturePadding(RSASignaturePaddingMode.Pss);
}

public enum RSAEncryptionPaddingMode
{
    Pkcs1 = 0,
    Oaep = 1
}

public class RSAEncryptionPadding
{
    private RSAEncryptionPaddingMode __mode;
    private HashAlgorithmName __hash;

    private RSAEncryptionPadding(RSAEncryptionPaddingMode mode, HashAlgorithmName hash)
    {
        __mode = mode;
        __hash = hash;
    }

    public RSAEncryptionPaddingMode Mode => __mode;

    public HashAlgorithmName OaepHashAlgorithm => __hash;

    public static RSAEncryptionPadding Pkcs1 => new RSAEncryptionPadding(RSAEncryptionPaddingMode.Pkcs1, new HashAlgorithmName(null));

    public static RSAEncryptionPadding OaepSHA1 => new RSAEncryptionPadding(RSAEncryptionPaddingMode.Oaep, HashAlgorithmName.SHA1);

    public static RSAEncryptionPadding OaepSHA256 => new RSAEncryptionPadding(RSAEncryptionPaddingMode.Oaep, HashAlgorithmName.SHA256);

    public static RSAEncryptionPadding OaepSHA384 => new RSAEncryptionPadding(RSAEncryptionPaddingMode.Oaep, HashAlgorithmName.SHA384);

    public static RSAEncryptionPadding OaepSHA512 => new RSAEncryptionPadding(RSAEncryptionPaddingMode.Oaep, HashAlgorithmName.SHA512);
}

////////// ////////// ////////// ////////// //////////

public class RSA : IDisposable
{
    private BigInteger __n;
    private BigInteger __e;
    private BigInteger __d;
    private BigInteger __p;
    private BigInteger __q;
    private BigInteger __dp;
    private BigInteger __dq;
    private BigInteger __qinv;
    private Boolean __hasKey;
    private Boolean __hasPrivate;
    private Boolean __hasCrt;
    private Int32 __pendingBits;       // The size of the key that is made when it is needed (Create(size)): a key that is imported is not made.

    protected RSA()
    {
    }

    // An object without a key (the key is imported).
    internal static RSA CreateEmpty() => new RSA();

    public static RSA Create() => Create(2048);

    // A new key of the size (bits).
    public static RSA Create(Int32 keySizeInBits)
    {
        if (keySizeInBits < 512 || keySizeInBits % 2 != 0)
            throw new CryptographicException("The size of the key is not valid.");

        RSA rsa = new RSA();
        rsa.__pendingBits = keySizeInBits;
        return rsa;
    }

    public static RSA Create(RSAParameters parameters)
    {
        RSA rsa = new RSA();
        rsa.ImportParameters(parameters);
        return rsa;
    }

    public Void Dispose()
    {
    }

    public Int32 KeySize
    {
        get
        {
            __CheckKey();
            return (Int32)__n.GetBitLength();
        }
    }

    public Boolean HasPrivateKey
    {
        get
        {
            __CheckKey();
            return __hasPrivate;
        }
    }

    private Void __CheckKey()
    {
        // The key that was asked for is made now.
        if (!__hasKey && __pendingBits > 0)
            GenerateKey(__pendingBits);

        if (!__hasKey)
            throw new CryptographicException("The RSA object has no key.");
    }

    // ---- The key

    public Void GenerateKey(Int32 keySizeInBits)
    {
        if (keySizeInBits < 512 || keySizeInBits % 2 != 0)
            throw new CryptographicException("The size of the key is not valid.");

        BigInteger e = new BigInteger(65537);

        while (true)
        {
            BigInteger p = __RandomPrime(keySizeInBits / 2);
            BigInteger q = __RandomPrime(keySizeInBits - keySizeInBits / 2);

            if (p == q)
                continue;

            if (p < q)
            {
                BigInteger swap = p;
                p = q;
                q = swap;
            }

            BigInteger n = p * q;
            if (n.GetBitLength() != keySizeInBits)
                continue;

            BigInteger p1 = p - BigInteger.One, q1 = q - BigInteger.One;
            BigInteger lcm = p1 * q1 / BigInteger.GreatestCommonDivisor(p1, q1);

            if (!BigInteger.GreatestCommonDivisor(e, lcm).IsOne)
                continue;

            __Set(n, e, BigMath.ModInverse(e, lcm), p, q);
            return;
        }
    }

    // A prime of the bits, the two first bits are 1 (a product of two of them has the double of the bits).
    private static BigInteger __RandomPrime(Int32 bits)
    {
        while (true)
        {
            UInt8[] bytes = RandomNumberGenerator.GetBytes((bits + 7) / 8);
            Int32 extra = bytes.Length * 8 - bits;
            bytes[0] = (UInt8)(bytes[0] & (0xFF >> extra));
            bytes[0] = (UInt8)(bytes[0] | (0xC0 >> extra));
            bytes[bytes.Length - 1] = (UInt8)(bytes[bytes.Length - 1] | 1);

            BigInteger candidate = BigMath.FromBigEndian(bytes);
            if (BigMath.IsProbablePrime(candidate, 20))
                return candidate;
        }
    }

    private Void __Set(BigInteger n, BigInteger e, BigInteger d, BigInteger p, BigInteger q)
    {
        __pendingBits = 0;
        __n = n;
        __e = e;
        __d = d;
        __p = p;
        __q = q;
        __hasKey = true;
        __hasPrivate = !d.IsZero;
        __hasCrt = !p.IsZero && !q.IsZero;

        if (__hasCrt)
        {
            __dp = d % (p - BigInteger.One);
            __dq = d % (q - BigInteger.One);
            __qinv = BigMath.ModInverse(q, p);
        }
    }

    public Void ImportParameters(RSAParameters parameters)
    {
        if (parameters.Modulus == null || parameters.Exponent == null)
            throw new CryptographicException("The modulus and the exponent are needed.");

        BigInteger n = BigMath.FromBigEndian(parameters.Modulus);
        BigInteger e = BigMath.FromBigEndian(parameters.Exponent);
        BigInteger d = parameters.D == null ? BigInteger.Zero : BigMath.FromBigEndian(parameters.D);
        BigInteger p = parameters.P == null ? BigInteger.Zero : BigMath.FromBigEndian(parameters.P);
        BigInteger q = parameters.Q == null ? BigInteger.Zero : BigMath.FromBigEndian(parameters.Q);

        __Set(n, e, d, p, q);
    }

    public RSAParameters ExportParameters(Boolean includePrivateParameters)
    {
        __CheckKey();

        RSAParameters parameters = new RSAParameters();
        Int32 size = (Int32)((__n.GetBitLength() + 7) / 8);

        parameters.Modulus = BigMath.ToBigEndian(__n, size);
        parameters.Exponent = BigMath.ToBigEndian(__e, 0);

        if (includePrivateParameters)
        {
            if (!__hasPrivate)
                throw new CryptographicException("The key has no private part.");

            parameters.D = BigMath.ToBigEndian(__d, size);

            if (__hasCrt)
            {
                Int32 half = (size + 1) / 2;
                parameters.P = BigMath.ToBigEndian(__p, half);
                parameters.Q = BigMath.ToBigEndian(__q, half);
                parameters.DP = BigMath.ToBigEndian(__dp, half);
                parameters.DQ = BigMath.ToBigEndian(__dq, half);
                parameters.InverseQ = BigMath.ToBigEndian(__qinv, half);
            }
        }

        return parameters;
    }

    // ---- DER and PEM

    // RSAPublicKey (PKCS#1): SEQUENCE { modulus, exponent }.
    public Void ImportRSAPublicKey(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        BigInteger n = reader.ReadInteger();
        BigInteger e = reader.ReadInteger();
        __Set(n, e, BigInteger.Zero, BigInteger.Zero, BigInteger.Zero);
    }

    public UInt8[] ExportRSAPublicKey()
    {
        __CheckKey();

        Asn1Writer content = new Asn1Writer();
        content.WriteInteger(__n);
        content.WriteInteger(__e);

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // SubjectPublicKeyInfo: SEQUENCE { SEQUENCE { rsaEncryption, NULL }, BIT STRING { RSAPublicKey } }.
    public Void ImportSubjectPublicKeyInfo(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        Asn1Reader algorithm = reader.ReadSequence();

        if (algorithm.ReadOid() != Asn1.Rsa)
            throw new CryptographicException("The key is not an RSA key.");

        ImportRSAPublicKey(reader.ReadBitString());
    }

    public UInt8[] ExportSubjectPublicKeyInfo()
    {
        Asn1Writer algorithm = new Asn1Writer();
        algorithm.WriteOid(Asn1.Rsa);
        algorithm.WriteNull();

        Asn1Writer content = new Asn1Writer();
        content.WriteSequence(algorithm);
        content.WriteBitString(ExportRSAPublicKey());

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // RSAPrivateKey (PKCS#1): SEQUENCE { 0, n, e, d, p, q, dp, dq, qinv }.
    public Void ImportRSAPrivateKey(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        reader.ReadInteger();

        BigInteger n = reader.ReadInteger();
        BigInteger e = reader.ReadInteger();
        BigInteger d = reader.ReadInteger();
        BigInteger p = reader.ReadInteger();
        BigInteger q = reader.ReadInteger();

        __Set(n, e, d, p, q);
    }

    public UInt8[] ExportRSAPrivateKey()
    {
        __CheckKey();
        if (!__hasPrivate)
            throw new CryptographicException("The key has no private part.");

        Asn1Writer content = new Asn1Writer();
        content.WriteInteger(BigInteger.Zero);
        content.WriteInteger(__n);
        content.WriteInteger(__e);
        content.WriteInteger(__d);
        content.WriteInteger(__p);
        content.WriteInteger(__q);
        content.WriteInteger(__dp);
        content.WriteInteger(__dq);
        content.WriteInteger(__qinv);

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // PrivateKeyInfo (PKCS#8): SEQUENCE { 0, SEQUENCE { rsaEncryption, NULL }, OCTET STRING { RSAPrivateKey } }.
    public Void ImportPkcs8PrivateKey(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        reader.ReadInteger();

        Asn1Reader algorithm = reader.ReadSequence();
        if (algorithm.ReadOid() != Asn1.Rsa)
            throw new CryptographicException("The key is not an RSA key.");

        ImportRSAPrivateKey(reader.ReadOctetString());
    }

    public UInt8[] ExportPkcs8PrivateKey()
    {
        Asn1Writer algorithm = new Asn1Writer();
        algorithm.WriteOid(Asn1.Rsa);
        algorithm.WriteNull();

        Asn1Writer content = new Asn1Writer();
        content.WriteInteger(BigInteger.Zero);
        content.WriteSequence(algorithm);
        content.WriteOctetString(ExportRSAPrivateKey());

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // The keys of a PEM text: "PUBLIC KEY", "RSA PUBLIC KEY", "PRIVATE KEY", "RSA PRIVATE KEY".
    public Void ImportFromPem(String input)
    {
        List<String> labels = new List<String>();
        List<UInt8[]> items = PemEncoding.ReadAll(input, labels);

        for (Int32 i = 0; i < items.Count; i++)
        {
            switch (labels[i])
            {
                case "PUBLIC KEY":
                    ImportSubjectPublicKeyInfo(items[i]);
                    return;

                case "RSA PUBLIC KEY":
                    ImportRSAPublicKey(items[i]);
                    return;

                case "PRIVATE KEY":
                    ImportPkcs8PrivateKey(items[i]);
                    return;

                case "RSA PRIVATE KEY":
                    ImportRSAPrivateKey(items[i]);
                    return;

                default:
                    break;
            }
        }

        throw new CryptographicException("There is no RSA key in the text.");
    }

    public String ExportSubjectPublicKeyInfoPem() => PemEncoding.Write("PUBLIC KEY", ExportSubjectPublicKeyInfo());

    public String ExportRSAPrivateKeyPem() => PemEncoding.Write("RSA PRIVATE KEY", ExportRSAPrivateKey());

    public String ExportPkcs8PrivateKeyPem() => PemEncoding.Write("PRIVATE KEY", ExportPkcs8PrivateKey());

    // ---- The primitives: x^e and x^d modulo n

    private UInt8[] __Public(UInt8[] data)
    {
        Int32 size = (Int32)((__n.GetBitLength() + 7) / 8);
        BigInteger m = BigMath.FromBigEndian(data);

        if (m >= __n)
            throw new CryptographicException("The data is as large as the modulus.");

        return BigMath.ToBigEndian(BigInteger.ModPow(m, __e, __n), size);
    }

    private UInt8[] __Private(UInt8[] data)
    {
        if (!__hasPrivate)
            throw new CryptographicException("The key has no private part.");

        Int32 size = (Int32)((__n.GetBitLength() + 7) / 8);
        BigInteger c = BigMath.FromBigEndian(data);

        if (c >= __n)
            throw new CryptographicException("The data is as large as the modulus.");

        BigInteger m;
        if (__hasCrt)
        {
            BigInteger m1 = BigInteger.ModPow(c % __p, __dp, __p);
            BigInteger m2 = BigInteger.ModPow(c % __q, __dq, __q);
            BigInteger h = (__qinv * (m1 - m2)) % __p;

            if (h.Sign < 0)
                h += __p;

            m = m2 + h * __q;
        }
        else
        {
            m = BigInteger.ModPow(c, __d, __n);
        }

        return BigMath.ToBigEndian(m, size);
    }

    // ---- The signatures

    public UInt8[] SignData(UInt8[] data, HashAlgorithmName hashAlgorithm, RSASignaturePadding padding)
    {
        return SignHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data), hashAlgorithm, padding);
    }

    public Boolean VerifyData(UInt8[] data, UInt8[] signature, HashAlgorithmName hashAlgorithm, RSASignaturePadding padding)
    {
        return VerifyHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data), signature, hashAlgorithm, padding);
    }

    public UInt8[] SignHash(UInt8[] hash, HashAlgorithmName hashAlgorithm, RSASignaturePadding padding)
    {
        __CheckKey();
        Int32 size = (Int32)((__n.GetBitLength() + 7) / 8);

        UInt8[] encoded = padding.Mode == RSASignaturePaddingMode.Pss
            ? __PssEncode(hash, hashAlgorithm, (Int32)__n.GetBitLength() - 1)
            : __Pkcs1Encode(hash, hashAlgorithm, size);

        return __Private(encoded);
    }

    public Boolean VerifyHash(UInt8[] hash, UInt8[] signature, HashAlgorithmName hashAlgorithm, RSASignaturePadding padding)
    {
        __CheckKey();
        Int32 size = (Int32)((__n.GetBitLength() + 7) / 8);

        if (signature.Length != size)
            return false;

        UInt8[] encoded;
        try
        {
            encoded = __Public(signature);
        }
        catch (CryptographicException)
        {
            return false;
        }

        if (padding.Mode == RSASignaturePaddingMode.Pss)
            return __PssVerify(hash, encoded, hashAlgorithm, (Int32)__n.GetBitLength() - 1);

        UInt8[] expected = __Pkcs1Encode(hash, hashAlgorithm, size);
        return CryptographicOperations.FixedTimeEquals(expected, encoded);
    }

    // EMSA-PKCS1-v1_5: 00 01 FF ... FF 00 DigestInfo.
    private static UInt8[] __Pkcs1Encode(UInt8[] hash, HashAlgorithmName hashAlgorithm, Int32 size)
    {
        UInt8[] prefix = __DigestInfoPrefix(hashAlgorithm);
        Int32 t = prefix.Length + hash.Length;

        if (size < t + 11)
            throw new CryptographicException("The key is too small for the hash.");

        UInt8[] em = new UInt8[size];
        em[1] = 1;
        for (Int32 i = 2; i < size - t - 1; i++)
            em[i] = 0xFF;

        Bytes.Copy(prefix, 0, em, size - t, prefix.Length);
        Bytes.Copy(hash, 0, em, size - hash.Length, hash.Length);
        return em;
    }

    private static UInt8[] __DigestInfoPrefix(HashAlgorithmName name)
    {
        switch (name.ToString())
        {
            case "MD5":
                return Convert.FromHexString("3020300c06082a864886f70d020505000410");

            case "SHA1":
                return Convert.FromHexString("3021300906052b0e03021a05000414");

            case "SHA256":
                return Convert.FromHexString("3031300d060960864801650304020105000420");

            case "SHA384":
                return Convert.FromHexString("3041300d060960864801650304020205000430");

            case "SHA512":
                return Convert.FromHexString("3051300d060960864801650304020305000440");

            default:
                throw new CryptographicException("The hash function '" + name + "' is not supported for the signatures.");
        }
    }

    // MGF1 (RFC 8017, B.2.1): the bytes of the mask.
    internal static UInt8[] Mgf1(HashAlgorithmName hashAlgorithm, UInt8[] seed, Int32 length)
    {
        HashAlgorithm hash = HashAlgorithm.Create(hashAlgorithm);
        UInt8[] mask = new UInt8[length];
        Int32 done = 0;
        UInt32 counter = 0;

        while (done < length)
        {
            UInt8[] input = new UInt8[seed.Length + 4];
            Bytes.Copy(seed, 0, input, 0, seed.Length);
            input[seed.Length] = (UInt8)(counter >> 24);
            input[seed.Length + 1] = (UInt8)(counter >> 16);
            input[seed.Length + 2] = (UInt8)(counter >> 8);
            input[seed.Length + 3] = (UInt8)counter;

            UInt8[] block = hash.ComputeHash(input);
            Int32 n = block.Length < length - done ? block.Length : length - done;
            Bytes.Copy(block, 0, mask, done, n);

            done += n;
            counter++;
        }

        return mask;
    }

    // EMSA-PSS: the salt is as long as the hash.
    private static UInt8[] __PssEncode(UInt8[] mHash, HashAlgorithmName hashAlgorithm, Int32 emBits)
    {
        HashAlgorithm hash = HashAlgorithm.Create(hashAlgorithm);
        Int32 hLen = mHash.Length;
        Int32 sLen = hLen;
        Int32 emLen = (emBits + 7) / 8;

        if (emLen < hLen + sLen + 2)
            throw new CryptographicException("The key is too small for the hash.");

        UInt8[] salt = RandomNumberGenerator.GetBytes(sLen);

        UInt8[] m1 = new UInt8[8 + hLen + sLen];
        Bytes.Copy(mHash, 0, m1, 8, hLen);
        Bytes.Copy(salt, 0, m1, 8 + hLen, sLen);
        UInt8[] h = hash.ComputeHash(m1);

        UInt8[] db = new UInt8[emLen - hLen - 1];
        db[emLen - sLen - hLen - 2] = 1;
        Bytes.Copy(salt, 0, db, emLen - sLen - hLen - 1, sLen);

        UInt8[] mask = Mgf1(hashAlgorithm, h, db.Length);
        for (Int32 i = 0; i < db.Length; i++)
            db[i] = (UInt8)(db[i] ^ mask[i]);

        Int32 clear = 8 * emLen - emBits;
        db[0] = (UInt8)(db[0] & (0xFF >> clear));

        UInt8[] em = new UInt8[emLen];
        Bytes.Copy(db, 0, em, 0, db.Length);
        Bytes.Copy(h, 0, em, db.Length, hLen);
        em[emLen - 1] = 0xBC;
        return em;
    }

    private static Boolean __PssVerify(UInt8[] mHash, UInt8[] em, HashAlgorithmName hashAlgorithm, Int32 emBits)
    {
        HashAlgorithm hash = HashAlgorithm.Create(hashAlgorithm);
        Int32 hLen = mHash.Length;
        Int32 sLen = hLen;
        Int32 emLen = (emBits + 7) / 8;

        // The signature is as long as the modulus: when emBits is one bit less than the bytes, the first byte is not part of EM.
        if (em.Length > emLen)
        {
            for (Int32 i = 0; i < em.Length - emLen; i++)
            {
                if (em[i] != 0)
                    return false;
            }

            UInt8[] cut = new UInt8[emLen];
            Bytes.Copy(em, em.Length - emLen, cut, 0, emLen);
            em = cut;
        }

        if (emLen < hLen + sLen + 2 || em[emLen - 1] != 0xBC)
            return false;

        Int32 dbLen = emLen - hLen - 1;
        UInt8[] db = new UInt8[dbLen];
        Bytes.Copy(em, 0, db, 0, dbLen);

        UInt8[] h = new UInt8[hLen];
        Bytes.Copy(em, dbLen, h, 0, hLen);

        Int32 clear = 8 * emLen - emBits;
        if ((db[0] & ~(0xFF >> clear) & 0xFF) != 0)
            return false;

        UInt8[] mask = Mgf1(hashAlgorithm, h, dbLen);
        for (Int32 i = 0; i < dbLen; i++)
            db[i] = (UInt8)(db[i] ^ mask[i]);

        db[0] = (UInt8)(db[0] & (0xFF >> clear));

        Int32 zeros = dbLen - sLen - 1;
        for (Int32 i = 0; i < zeros; i++)
        {
            if (db[i] != 0)
                return false;
        }

        if (db[zeros] != 1)
            return false;

        UInt8[] m1 = new UInt8[8 + hLen + sLen];
        Bytes.Copy(mHash, 0, m1, 8, hLen);
        Bytes.Copy(db, dbLen - sLen, m1, 8 + hLen, sLen);

        return CryptographicOperations.FixedTimeEquals(hash.ComputeHash(m1), h);
    }

    // ---- The encryption

    public UInt8[] Encrypt(UInt8[] data, RSAEncryptionPadding padding)
    {
        __CheckKey();
        Int32 k = (Int32)((__n.GetBitLength() + 7) / 8);
        UInt8[] em = new UInt8[k];

        if (padding.Mode == RSAEncryptionPaddingMode.Pkcs1)
        {
            if (data.Length > k - 11)
                throw new CryptographicException("The data is too long for the key.");

            em[1] = 2;

            // The padding: bytes that are not zero.
            Int32 padLength = k - data.Length - 3;
            for (Int32 i = 0; i < padLength; i++)
            {
                UInt8[] one = RandomNumberGenerator.GetBytes(1);
                while (one[0] == 0)
                    one = RandomNumberGenerator.GetBytes(1);

                em[2 + i] = one[0];
            }

            Bytes.Copy(data, 0, em, k - data.Length, data.Length);
        }
        else
        {
            HashAlgorithmName name = padding.OaepHashAlgorithm;
            HashAlgorithm hash = HashAlgorithm.Create(name);
            Int32 hLen = hash.HashSize / 8;

            if (data.Length > k - 2 * hLen - 2)
                throw new CryptographicException("The data is too long for the key.");

            UInt8[] lHash = hash.ComputeHash(new UInt8[0]);
            UInt8[] db = new UInt8[k - hLen - 1];
            Bytes.Copy(lHash, 0, db, 0, hLen);
            db[db.Length - data.Length - 1] = 1;
            Bytes.Copy(data, 0, db, db.Length - data.Length, data.Length);

            UInt8[] seed = RandomNumberGenerator.GetBytes(hLen);
            UInt8[] dbMask = Mgf1(name, seed, db.Length);
            for (Int32 i = 0; i < db.Length; i++)
                db[i] = (UInt8)(db[i] ^ dbMask[i]);

            UInt8[] seedMask = Mgf1(name, db, hLen);
            for (Int32 i = 0; i < hLen; i++)
                seed[i] = (UInt8)(seed[i] ^ seedMask[i]);

            Bytes.Copy(seed, 0, em, 1, hLen);
            Bytes.Copy(db, 0, em, 1 + hLen, db.Length);
        }

        return __Public(em);
    }

    public UInt8[] Decrypt(UInt8[] data, RSAEncryptionPadding padding)
    {
        __CheckKey();
        Int32 k = (Int32)((__n.GetBitLength() + 7) / 8);

        if (data.Length != k)
            throw new CryptographicException("The data has not the size of the key.");

        UInt8[] em = __Private(data);

        if (padding.Mode == RSAEncryptionPaddingMode.Pkcs1)
        {
            if (em[0] != 0 || em[1] != 2)
                throw new CryptographicException("The padding is not valid.");

            Int32 end = 2;
            while (end < k && em[end] != 0)
                end++;

            if (end >= k || end < 10)
                throw new CryptographicException("The padding is not valid.");

            UInt8[] message = new UInt8[k - end - 1];
            Bytes.Copy(em, end + 1, message, 0, message.Length);
            return message;
        }

        HashAlgorithmName name = padding.OaepHashAlgorithm;
        HashAlgorithm hash = HashAlgorithm.Create(name);
        Int32 hLen = hash.HashSize / 8;

        if (k < 2 * hLen + 2 || em[0] != 0)
            throw new CryptographicException("The padding is not valid.");

        UInt8[] seed = new UInt8[hLen];
        Bytes.Copy(em, 1, seed, 0, hLen);
        UInt8[] db = new UInt8[k - hLen - 1];
        Bytes.Copy(em, 1 + hLen, db, 0, db.Length);

        UInt8[] seedMask = Mgf1(name, db, hLen);
        for (Int32 i = 0; i < hLen; i++)
            seed[i] = (UInt8)(seed[i] ^ seedMask[i]);

        UInt8[] dbMask = Mgf1(name, seed, db.Length);
        for (Int32 i = 0; i < db.Length; i++)
            db[i] = (UInt8)(db[i] ^ dbMask[i]);

        UInt8[] lHash = hash.ComputeHash(new UInt8[0]);
        Boolean good = true;
        for (Int32 i = 0; i < hLen; i++)
        {
            if (db[i] != lHash[i])
                good = false;
        }

        Int32 index = hLen;
        while (index < db.Length && db[index] == 0)
            index++;

        if (!good || index >= db.Length || db[index] != 1)
            throw new CryptographicException("The padding is not valid.");

        UInt8[] result = new UInt8[db.Length - index - 1];
        Bytes.Copy(db, index + 1, result, 0, result.Length);
        return result;
    }
}

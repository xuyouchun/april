/*
 *  System.dll
 *
 *  Elliptic curves over a prime field (NIST P-256, P-384, P-521, secp256k1): ECDsa (FIPS 186) and ECDiffieHellman, the keys as numbers
 *  (ECParameters) and as SubjectPublicKeyInfo, PKCS#8 and SEC1 (DER and PEM), and X25519 (RFC 7748).
 *
 *  The points are in Jacobian coordinates, the numbers are BigInteger. Nothing is done against the attacks of timing: do not use it where
 *  the keys must be protected from a program that measures the time.
 */

namespace Security.Cryptography;

using Collections;
using IO;
using Numerics;
using Text;

////////// ////////// ////////// ////////// //////////

public class ECCurve
{
    private String __name;
    private String __oid;

    internal ECCurve(String name, String oid)
    {
        __name = name;
        __oid = oid;
    }

    public String FriendlyName => __name;

    public String Oid => __oid;

    public static ECCurve CreateFromValue(String oidValue)
    {
        String[] names = new String[] { "nistP256", "nistP384", "nistP521", "secp256k1" };

        for (Int32 i = 0; i < names.Length; i++)
        {
            ECCurve curve = EcCurves.ByName(names[i]);
            if (curve.Oid == oidValue)
                return curve;
        }

        throw new CryptographicException("The curve " + oidValue + " is not supported.");
    }

    public static ECCurve CreateFromFriendlyName(String oidFriendlyName)
    {
        switch (oidFriendlyName)
        {
            case "nistP256":
            case "P-256":
            case "secp256r1":
            case "prime256v1":
                return EcCurves.ByName("nistP256");

            case "nistP384":
            case "P-384":
            case "secp384r1":
                return EcCurves.ByName("nistP384");

            case "nistP521":
            case "P-521":
            case "secp521r1":
                return EcCurves.ByName("nistP521");

            case "secp256k1":
                return EcCurves.ByName("secp256k1");

            default:
                throw new CryptographicException("The curve '" + oidFriendlyName + "' is not supported.");
        }
    }

    public static ECCurve nistP256 => EcCurves.ByName("nistP256");

    public static ECCurve nistP384 => EcCurves.ByName("nistP384");

    public static ECCurve nistP521 => EcCurves.ByName("nistP521");

    public static ECCurve secp256k1 => EcCurves.ByName("secp256k1");
}

public class ECPoint
{
    public UInt8[]? X { get; set; }
    public UInt8[]? Y { get; set; }
}

public class ECParameters
{
    public ECCurve? Curve { get; set; }
    private ECPoint __q = new ECPoint();

    public ECPoint Q
    {
        get { return __q; }
        set { __q = value; }
    }
    public UInt8[]? D { get; set; }
}

public enum DSASignatureFormat
{
    IeeeP1363FixedFieldConcatenation = 0,
    Rfc3279DerSequence = 1
}

////////// ////////// ////////// ////////// //////////

// The numbers of a curve.
internal class EcDomain
{
    public BigInteger P, A, B, Gx, Gy, N;
    public Int32 Size;                 // The bytes of a coordinate.
    public Int32 Bits;                 // The bits of the order.
    public ECCurve Curve;

    public EcDomain(String name)
    {
        String[] data = EcCurveData.Get(name);

        P = BigMath.FromBigEndian(Convert.FromHexString(data[0]));
        A = BigMath.FromBigEndian(Convert.FromHexString(data[1]));
        B = BigMath.FromBigEndian(Convert.FromHexString(data[2]));
        Gx = BigMath.FromBigEndian(Convert.FromHexString(data[3]));
        Gy = BigMath.FromBigEndian(Convert.FromHexString(data[4]));
        N = BigMath.FromBigEndian(Convert.FromHexString(data[5]));
        Size = data[0].Length / 2;
        Bits = (Int32)N.GetBitLength();
        Curve = new ECCurve(name, data[6]);
    }

    private BigInteger __Mod(BigInteger x)
    {
        BigInteger r = x % P;
        return r.Sign < 0 ? r + P : r;
    }

    public Boolean IsOnCurve(BigInteger x, BigInteger y)
    {
        if (x.Sign < 0 || y.Sign < 0 || x >= P || y >= P)
            return false;

        BigInteger left = __Mod(y * y);
        BigInteger right = __Mod(x * x * x + A * x + B);
        return left == right;
    }

    // Jacobian points: {X, Y, Z}; the point at infinity has Z = 0.
    private static BigInteger[] __Infinity() => new BigInteger[] { BigInteger.One, BigInteger.One, BigInteger.Zero };

    private BigInteger[] __Double(BigInteger[] p)
    {
        if (p[2].IsZero || p[1].IsZero)
            return __Infinity();

        BigInteger xx = __Mod(p[0] * p[0]);
        BigInteger yy = __Mod(p[1] * p[1]);
        BigInteger yyyy = __Mod(yy * yy);
        BigInteger zz = __Mod(p[2] * p[2]);

        BigInteger s = __Mod(new BigInteger(2) * ((p[0] + yy) * (p[0] + yy) - xx - yyyy));
        BigInteger m = __Mod(new BigInteger(3) * xx + A * __Mod(zz * zz));
        BigInteger t = __Mod(m * m - new BigInteger(2) * s);

        BigInteger x3 = t;
        BigInteger y3 = __Mod(m * (s - t) - new BigInteger(8) * yyyy);
        BigInteger z3 = __Mod((p[1] + p[2]) * (p[1] + p[2]) - yy - zz);

        return new BigInteger[] { x3, y3, z3 };
    }

    private BigInteger[] __Add(BigInteger[] p, BigInteger[] q)
    {
        if (p[2].IsZero)
            return q;

        if (q[2].IsZero)
            return p;

        BigInteger z1z1 = __Mod(p[2] * p[2]);
        BigInteger z2z2 = __Mod(q[2] * q[2]);
        BigInteger u1 = __Mod(p[0] * z2z2);
        BigInteger u2 = __Mod(q[0] * z1z1);
        BigInteger s1 = __Mod(p[1] * q[2] * z2z2);
        BigInteger s2 = __Mod(q[1] * p[2] * z1z1);

        BigInteger h = __Mod(u2 - u1);
        BigInteger r = __Mod(new BigInteger(2) * (s2 - s1));

        if (h.IsZero)
            return r.IsZero ? __Double(p) : __Infinity();

        BigInteger i = __Mod(new BigInteger(4) * h * h);
        BigInteger j = __Mod(h * i);
        BigInteger v = __Mod(u1 * i);

        BigInteger x3 = __Mod(r * r - j - new BigInteger(2) * v);
        BigInteger y3 = __Mod(r * (v - x3) - new BigInteger(2) * s1 * j);
        BigInteger z3 = __Mod(((p[2] + q[2]) * (p[2] + q[2]) - z1z1 - z2z2) * h);

        return new BigInteger[] { x3, y3, z3 };
    }

    private BigInteger[] __FromAffine(BigInteger x, BigInteger y) => new BigInteger[] { x, y, BigInteger.One };

    // The point as affine coordinates: {x, y}, null for the point at infinity.
    private BigInteger[]? __ToAffine(BigInteger[] p)
    {
        if (p[2].IsZero)
            return null;

        BigInteger zInv = BigMath.ModInverse(p[2], P);
        BigInteger zInv2 = __Mod(zInv * zInv);

        return new BigInteger[] { __Mod(p[0] * zInv2), __Mod(p[1] * zInv2 * zInv) };
    }

    // k * (x, y), null at infinity.
    public BigInteger[]? Multiply(BigInteger k, BigInteger x, BigInteger y)
    {
        BigInteger[] point = __FromAffine(x, y);
        BigInteger[] result = __Infinity();
        Int64 bits = k.GetBitLength();

        for (Int64 i = bits - 1; i >= 0; i--)
        {
            result = __Double(result);

            if (!((k >> (Int32)i) & BigInteger.One).IsZero)
                result = __Add(result, point);
        }

        return __ToAffine(result);
    }

    // u1 * G + u2 * Q (the two multiplications go together: one doubling for the two).
    public BigInteger[]? MultiplyAdd(BigInteger u1, BigInteger u2, BigInteger qx, BigInteger qy)
    {
        BigInteger[] g = __FromAffine(Gx, Gy);
        BigInteger[] q = __FromAffine(qx, qy);
        BigInteger[] gq = __Add(g, q);
        BigInteger[] result = __Infinity();

        Int64 bits = u1.GetBitLength() > u2.GetBitLength() ? u1.GetBitLength() : u2.GetBitLength();

        for (Int64 i = bits - 1; i >= 0; i--)
        {
            result = __Double(result);

            Boolean b1 = !((u1 >> (Int32)i) & BigInteger.One).IsZero;
            Boolean b2 = !((u2 >> (Int32)i) & BigInteger.One).IsZero;

            if (b1 && b2)
                result = __Add(result, gq);
            else if (b1)
                result = __Add(result, g);
            else if (b2)
                result = __Add(result, q);
        }

        return __ToAffine(result);
    }

    public BigInteger RandomScalar()
    {
        return BigInteger.One + BigMath.Random(N - BigInteger.One);
    }

    // The leftmost bits of the hash (as many as the order has), as a number.
    public BigInteger HashToNumber(UInt8[] hash)
    {
        BigInteger e = BigMath.FromBigEndian(hash);
        Int32 excess = hash.Length * 8 - Bits;

        if (excess > 0)
            e = e >> excess;

        return e;
    }
}

internal static class EcCurves
{
    private static Dictionary<String, EcDomain> __domains = new Dictionary<String, EcDomain>();

    public static EcDomain Domain(String name)
    {
        EcDomain? domain;
        if (__domains.TryGetValue(name, out domain))
            return domain;

        domain = new EcDomain(name);
        __domains[name] = domain;
        return domain;
    }

    public static ECCurve ByName(String name) => Domain(name).Curve;

    public static EcDomain Domain(ECCurve curve) => Domain(curve.FriendlyName);

    public static EcDomain DomainByOid(String oid) => Domain(ECCurve.CreateFromValue(oid).FriendlyName);
}

////////// ////////// ////////// ////////// //////////

// What ECDsa and ECDiffieHellman have in common: the curve and the numbers of a key.
public abstract class ECAlgorithm : IDisposable
{
    internal EcDomain? __domain;
    internal ECCurve? __pendingCurve;        // The curve of the key that is made when it is needed: a key that is imported is not made.
    internal BigInteger __d;
    internal BigInteger __qx;
    internal BigInteger __qy;
    internal Boolean __hasPrivate;

    public Void Dispose()
    {
    }

    public Int32 KeySize
    {
        get
        {
            __Check();
            return (Int32)__domain.P.GetBitLength();
        }
    }

    public Boolean HasPrivateKey
    {
        get
        {
            __Check();
            return __hasPrivate;
        }
    }

    internal Void __Check()
    {
        if (__domain == null && __pendingCurve != null)
            GenerateKey(__pendingCurve);

        if (__domain == null)
            throw new CryptographicException("The object has no key.");
    }

    // A new key on the curve.
    public Void GenerateKey(ECCurve curve)
    {
        EcDomain domain = EcCurves.Domain(curve);
        BigInteger d = domain.RandomScalar();
        BigInteger[]? q = domain.Multiply(d, domain.Gx, domain.Gy);

        __domain = domain;
        __d = d;
        __qx = q[0];
        __qy = q[1];
        __hasPrivate = true;
        __pendingCurve = null;
    }

    public Void ImportParameters(ECParameters parameters)
    {
        __pendingCurve = null;

        if (parameters.Curve == null)
            throw new CryptographicException("The curve is needed.");

        EcDomain domain = EcCurves.Domain(parameters.Curve);

        if (parameters.D != null)
        {
            BigInteger d = BigMath.FromBigEndian(parameters.D);
            if (d.IsZero || d >= domain.N)
                throw new CryptographicException("The private key is not valid.");

            BigInteger[]? q = domain.Multiply(d, domain.Gx, domain.Gy);

            if (parameters.Q.X != null && parameters.Q.Y != null)
            {
                if (BigMath.FromBigEndian(parameters.Q.X) != q[0] || BigMath.FromBigEndian(parameters.Q.Y) != q[1])
                    throw new CryptographicException("The public key is not the one of the private key.");
            }

            __domain = domain;
            __d = d;
            __qx = q[0];
            __qy = q[1];
            __hasPrivate = true;
            return;
        }

        if (parameters.Q.X == null || parameters.Q.Y == null)
            throw new CryptographicException("The public key is needed.");

        BigInteger x = BigMath.FromBigEndian(parameters.Q.X);
        BigInteger y = BigMath.FromBigEndian(parameters.Q.Y);

        if (!domain.IsOnCurve(x, y))
            throw new CryptographicException("The point is not on the curve.");

        __domain = domain;
        __qx = x;
        __qy = y;
        __d = BigInteger.Zero;
        __hasPrivate = false;
    }

    public ECParameters ExportParameters(Boolean includePrivateParameters)
    {
        __Check();

        ECParameters parameters = new ECParameters();
        parameters.Curve = __domain.Curve;
        parameters.Q.X = BigMath.ToBigEndian(__qx, __domain.Size);
        parameters.Q.Y = BigMath.ToBigEndian(__qy, __domain.Size);

        if (includePrivateParameters)
        {
            if (!__hasPrivate)
                throw new CryptographicException("The key has no private part.");

            parameters.D = BigMath.ToBigEndian(__d, __domain.Size);
        }

        return parameters;
    }

    // The public key as a point: 04 || X || Y.
    public UInt8[] ExportPublicPoint()
    {
        __Check();

        UInt8[] point = new UInt8[1 + 2 * __domain.Size];
        point[0] = 4;
        Bytes.Copy(BigMath.ToBigEndian(__qx, __domain.Size), 0, point, 1, __domain.Size);
        Bytes.Copy(BigMath.ToBigEndian(__qy, __domain.Size), 0, point, 1 + __domain.Size, __domain.Size);
        return point;
    }

    // The public key from a point of the curve (04 || X || Y).
    public Void ImportPublicPoint(ECCurve curve, UInt8[] point)
    {
        EcDomain domain = EcCurves.Domain(curve);

        if (point.Length != 1 + 2 * domain.Size || point[0] != 4)
            throw new CryptographicException("Only the points that are not compressed are supported.");

        ECParameters parameters = new ECParameters();
        parameters.Curve = curve;
        parameters.Q.X = new UInt8[domain.Size];
        parameters.Q.Y = new UInt8[domain.Size];
        Bytes.Copy(point, 1, parameters.Q.X, 0, domain.Size);
        Bytes.Copy(point, 1 + domain.Size, parameters.Q.Y, 0, domain.Size);
        ImportParameters(parameters);
    }

    // SubjectPublicKeyInfo: SEQUENCE { SEQUENCE { id-ecPublicKey, curve }, BIT STRING { point } }.
    public Void ImportSubjectPublicKeyInfo(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        Asn1Reader algorithm = reader.ReadSequence();

        if (algorithm.ReadOid() != Asn1.EcPublicKey)
            throw new CryptographicException("The key is not an EC key.");

        ECCurve curve = ECCurve.CreateFromValue(algorithm.ReadOid());
        ImportPublicPoint(curve, reader.ReadBitString());
    }

    public UInt8[] ExportSubjectPublicKeyInfo()
    {
        __Check();

        Asn1Writer algorithm = new Asn1Writer();
        algorithm.WriteOid(Asn1.EcPublicKey);
        algorithm.WriteOid(__domain.Curve.Oid);

        Asn1Writer content = new Asn1Writer();
        content.WriteSequence(algorithm);
        content.WriteBitString(ExportPublicPoint());

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // ECPrivateKey (SEC1): SEQUENCE { 1, OCTET STRING d, [0] curve, [1] BIT STRING point }.
    public Void ImportECPrivateKey(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        reader.ReadInteger();

        UInt8[] d = reader.ReadOctetString();
        ECCurve? curve = null;

        while (reader.HasData)
        {
            Asn1Element tagged = reader.Read();

            if (tagged.Tag == 0xA0)
                curve = ECCurve.CreateFromValue(tagged.Reader().ReadOid());
        }

        if (curve == null)
            throw new CryptographicException("The curve of the key is not given.");

        ECParameters parameters = new ECParameters();
        parameters.Curve = curve;
        parameters.D = d;
        ImportParameters(parameters);
    }

    public UInt8[] ExportECPrivateKey() => __ExportEcPrivateKey(true);

    private UInt8[] __ExportEcPrivateKey(Boolean withCurve)
    {
        __Check();
        if (!__hasPrivate)
            throw new CryptographicException("The key has no private part.");

        Asn1Writer content = new Asn1Writer();
        content.WriteInteger(BigInteger.One);
        content.WriteOctetString(BigMath.ToBigEndian(__d, __domain.Size));

        if (withCurve)
        {
            Asn1Writer curve = new Asn1Writer();
            curve.WriteOid(__domain.Curve.Oid);
            content.Write(0xA0, curve.ToArray());
        }

        Asn1Writer point = new Asn1Writer();
        point.WriteBitString(ExportPublicPoint());
        content.Write(0xA1, point.ToArray());

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // PrivateKeyInfo (PKCS#8): SEQUENCE { 0, SEQUENCE { id-ecPublicKey, curve }, OCTET STRING { ECPrivateKey } }.
    public Void ImportPkcs8PrivateKey(UInt8[] source)
    {
        Asn1Reader reader = new Asn1Reader(source).ReadSequence();
        reader.ReadInteger();

        Asn1Reader algorithm = reader.ReadSequence();
        if (algorithm.ReadOid() != Asn1.EcPublicKey)
            throw new CryptographicException("The key is not an EC key.");

        ECCurve curve = ECCurve.CreateFromValue(algorithm.ReadOid());

        // The ECPrivateKey inside may not have the curve (it is the one of the algorithm).
        Asn1Reader inner = new Asn1Reader(reader.ReadOctetString()).ReadSequence();
        inner.ReadInteger();

        ECParameters parameters = new ECParameters();
        parameters.Curve = curve;
        parameters.D = inner.ReadOctetString();
        ImportParameters(parameters);
    }

    public UInt8[] ExportPkcs8PrivateKey()
    {
        Asn1Writer algorithm = new Asn1Writer();
        algorithm.WriteOid(Asn1.EcPublicKey);
        algorithm.WriteOid(__domain.Curve.Oid);

        Asn1Writer content = new Asn1Writer();
        content.WriteInteger(BigInteger.Zero);
        content.WriteSequence(algorithm);
        content.WriteOctetString(__ExportEcPrivateKey(false));

        Asn1Writer result = new Asn1Writer();
        result.WriteSequence(content);
        return result.ToArray();
    }

    // The keys of a PEM text: "PUBLIC KEY", "PRIVATE KEY", "EC PRIVATE KEY".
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

                case "PRIVATE KEY":
                    ImportPkcs8PrivateKey(items[i]);
                    return;

                case "EC PRIVATE KEY":
                    ImportECPrivateKey(items[i]);
                    return;

                default:
                    break;
            }
        }

        throw new CryptographicException("There is no EC key in the text.");
    }

    public String ExportSubjectPublicKeyInfoPem() => PemEncoding.Write("PUBLIC KEY", ExportSubjectPublicKeyInfo());

    public String ExportPkcs8PrivateKeyPem() => PemEncoding.Write("PRIVATE KEY", ExportPkcs8PrivateKey());

    public String ExportECPrivateKeyPem() => PemEncoding.Write("EC PRIVATE KEY", ExportECPrivateKey());
}

////////// ////////// ////////// ////////// //////////

public class ECDsa : ECAlgorithm
{
    protected ECDsa()
    {
    }

    internal static ECDsa CreateEmpty() => new ECDsa();

    public static ECDsa Create()
    {
        ECDsa ecdsa = new ECDsa();
        ecdsa.__pendingCurve = ECCurve.nistP256;
        return ecdsa;
    }

    public static ECDsa Create(ECCurve curve)
    {
        ECDsa ecdsa = new ECDsa();
        ecdsa.__pendingCurve = curve;
        return ecdsa;
    }

    public static ECDsa Create(ECParameters parameters)
    {
        ECDsa ecdsa = new ECDsa();
        ecdsa.ImportParameters(parameters);
        return ecdsa;
    }

    public UInt8[] SignData(UInt8[] data, HashAlgorithmName hashAlgorithm)
    {
        return SignHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data));
    }

    public UInt8[] SignData(UInt8[] data, HashAlgorithmName hashAlgorithm, DSASignatureFormat format)
    {
        return SignHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data), format);
    }

    public Boolean VerifyData(UInt8[] data, UInt8[] signature, HashAlgorithmName hashAlgorithm)
    {
        return VerifyHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data), signature);
    }

    public Boolean VerifyData(UInt8[] data, UInt8[] signature, HashAlgorithmName hashAlgorithm, DSASignatureFormat format)
    {
        return VerifyHash(HashAlgorithm.Create(hashAlgorithm).ComputeHash(data), signature, format);
    }

    // The signature r || s (the size of the order each).
    public UInt8[] SignHash(UInt8[] hash) => SignHash(hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

    public UInt8[] SignHash(UInt8[] hash, DSASignatureFormat format)
    {
        __Check();
        if (!__hasPrivate)
            throw new CryptographicException("The key has no private part.");

        EcDomain domain = __domain;
        BigInteger e = domain.HashToNumber(hash);

        while (true)
        {
            BigInteger k = domain.RandomScalar();
            BigInteger[]? point = domain.Multiply(k, domain.Gx, domain.Gy);
            BigInteger r = point[0] % domain.N;

            if (r.IsZero)
                continue;

            BigInteger s = (BigMath.ModInverse(k, domain.N) * (e + r * __d)) % domain.N;
            if (s.IsZero)
                continue;

            return __EncodeSignature(r, s, format);
        }
    }

    public Boolean VerifyHash(UInt8[] hash, UInt8[] signature) => VerifyHash(hash, signature, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

    public Boolean VerifyHash(UInt8[] hash, UInt8[] signature, DSASignatureFormat format)
    {
        __Check();
        EcDomain domain = __domain;

        BigInteger r, s;
        if (!__DecodeSignature(signature, format, out r, out s))
            return false;

        if (r.Sign <= 0 || s.Sign <= 0 || r >= domain.N || s >= domain.N)
            return false;

        BigInteger e = domain.HashToNumber(hash);
        BigInteger w = BigMath.ModInverse(s, domain.N);
        BigInteger u1 = (e * w) % domain.N;
        BigInteger u2 = (r * w) % domain.N;

        BigInteger[]? point = domain.MultiplyAdd(u1, u2, __qx, __qy);
        if (point == null)
            return false;

        return point[0] % domain.N == r;
    }

    private UInt8[] __EncodeSignature(BigInteger r, BigInteger s, DSASignatureFormat format)
    {
        if (format == DSASignatureFormat.Rfc3279DerSequence)
        {
            Asn1Writer content = new Asn1Writer();
            content.WriteInteger(r);
            content.WriteInteger(s);

            Asn1Writer result = new Asn1Writer();
            result.WriteSequence(content);
            return result.ToArray();
        }

        Int32 size = (__domain.Bits + 7) / 8;
        UInt8[] raw = new UInt8[2 * size];
        Bytes.Copy(BigMath.ToBigEndian(r, size), 0, raw, 0, size);
        Bytes.Copy(BigMath.ToBigEndian(s, size), 0, raw, size, size);
        return raw;
    }

    private Boolean __DecodeSignature(UInt8[] signature, DSASignatureFormat format, out BigInteger r, out BigInteger s)
    {
        r = BigInteger.Zero;
        s = BigInteger.Zero;

        if (format == DSASignatureFormat.Rfc3279DerSequence)
        {
            try
            {
                Asn1Reader reader = new Asn1Reader(signature).ReadSequence();
                r = reader.ReadInteger();
                s = reader.ReadInteger();
                return true;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        Int32 size = (__domain.Bits + 7) / 8;
        if (signature.Length != 2 * size)
            return false;

        r = BigMath.FromBigEndian(signature, 0, size);
        s = BigMath.FromBigEndian(signature, size, size);
        return true;
    }
}

////////// ////////// ////////// ////////// //////////

// The public key of the other side of a key agreement.
public class ECDiffieHellmanPublicKey
{
    private ECParameters __parameters;

    internal ECDiffieHellmanPublicKey(ECParameters parameters)
    {
        __parameters = parameters;
    }

    public ECParameters ExportParameters() => __parameters;
}

public class ECDiffieHellman : ECAlgorithm
{
    protected ECDiffieHellman()
    {
    }

    public static ECDiffieHellman Create()
    {
        ECDiffieHellman ecdh = new ECDiffieHellman();
        ecdh.__pendingCurve = ECCurve.nistP256;
        return ecdh;
    }

    public static ECDiffieHellman Create(ECCurve curve)
    {
        ECDiffieHellman ecdh = new ECDiffieHellman();
        ecdh.__pendingCurve = curve;
        return ecdh;
    }

    public static ECDiffieHellman Create(ECParameters parameters)
    {
        ECDiffieHellman ecdh = new ECDiffieHellman();
        ecdh.ImportParameters(parameters);
        return ecdh;
    }

    public ECDiffieHellmanPublicKey PublicKey => new ECDiffieHellmanPublicKey(ExportParameters(false));

    // The x coordinate of the shared point (both sides have the same bytes).
    public UInt8[] DeriveRawSecretAgreement(ECDiffieHellmanPublicKey otherPartyPublicKey)
    {
        __Check();
        if (!__hasPrivate)
            throw new CryptographicException("The key has no private part.");

        ECParameters other = otherPartyPublicKey.ExportParameters();
        return DeriveRawSecretAgreement(other.Curve, other.Q.X, other.Q.Y);
    }

    internal UInt8[] DeriveRawSecretAgreement(ECCurve? curve, UInt8[] x, UInt8[] y)
    {
        EcDomain domain = EcCurves.Domain(curve);
        if (domain != __domain)
            throw new CryptographicException("The keys are not on the same curve.");

        BigInteger px = BigMath.FromBigEndian(x), py = BigMath.FromBigEndian(y);
        if (!domain.IsOnCurve(px, py))
            throw new CryptographicException("The point is not on the curve.");

        BigInteger[]? shared = domain.Multiply(__d, px, py);
        if (shared == null)
            throw new CryptographicException("The shared point is not valid.");

        return BigMath.ToBigEndian(shared[0], domain.Size);
    }

    // The shared secret from a point of the other side (04 || X || Y).
    public UInt8[] DeriveRawSecretAgreement(UInt8[] otherPublicPoint)
    {
        __Check();
        UInt8[] x = new UInt8[__domain.Size];
        UInt8[] y = new UInt8[__domain.Size];

        if (otherPublicPoint.Length != 1 + 2 * __domain.Size || otherPublicPoint[0] != 4)
            throw new CryptographicException("The point is not valid.");

        Bytes.Copy(otherPublicPoint, 1, x, 0, __domain.Size);
        Bytes.Copy(otherPublicPoint, 1 + __domain.Size, y, 0, __domain.Size);
        return DeriveRawSecretAgreement(__domain.Curve, x, y);
    }
}

////////// ////////// ////////// ////////// //////////

// X25519 (RFC 7748): the key agreement on Curve25519, the keys have 32 bytes.
public static class X25519
{
    private static BigInteger P => (BigInteger.One << 255) - new BigInteger(19);

    private static BigInteger A24 => new BigInteger(121665);

    // The scalar as the protocol makes it of 32 random bytes: the bits are cleared and set.
    private static BigInteger __Clamp(UInt8[] k)
    {
        UInt8[] c = Bytes.Clone(k);
        c[0] = (UInt8)(c[0] & 248);
        c[31] = (UInt8)(c[31] & 127);
        c[31] = (UInt8)(c[31] | 64);
        return __LittleEndian(c);
    }

    private static BigInteger __LittleEndian(UInt8[] data)
    {
        UInt8[] bytes = new UInt8[data.Length + 1];
        Bytes.Copy(data, 0, bytes, 0, data.Length);
        return new BigInteger(bytes);
    }

    private static UInt8[] __ToLittleEndian(BigInteger value)
    {
        UInt8[] raw = value.ToByteArray();
        UInt8[] result = new UInt8[32];
        for (Int32 i = 0; i < 32 && i < raw.Length; i++)
            result[i] = raw[i];

        return result;
    }

    private static BigInteger __Mod(BigInteger x)
    {
        BigInteger r = x % P;
        return r.Sign < 0 ? r + P : r;
    }

    // The scalar multiplication: the Montgomery ladder on the u coordinate.
    public static UInt8[] ScalarMult(UInt8[] scalar, UInt8[] u)
    {
        if (scalar.Length != 32 || u.Length != 32)
            throw new CryptographicException("The keys of X25519 have 32 bytes.");

        BigInteger k = __Clamp(scalar);
        UInt8[] uBytes = Bytes.Clone(u);
        uBytes[31] = (UInt8)(uBytes[31] & 127);
        BigInteger x1 = __Mod(__LittleEndian(uBytes));

        BigInteger x2 = BigInteger.One, z2 = BigInteger.Zero;
        BigInteger x3 = x1, z3 = BigInteger.One;
        Int32 swap = 0;

        for (Int32 t = 254; t >= 0; t--)
        {
            Int32 bit = (Int32)((k >> t) & BigInteger.One);
            swap = swap ^ bit;

            if (swap != 0)
            {
                BigInteger tx = x2; x2 = x3; x3 = tx;
                BigInteger tz = z2; z2 = z3; z3 = tz;
            }

            swap = bit;

            BigInteger a = __Mod(x2 + z2);
            BigInteger aa = __Mod(a * a);
            BigInteger b = __Mod(x2 - z2);
            BigInteger bb = __Mod(b * b);
            BigInteger e = __Mod(aa - bb);
            BigInteger c = __Mod(x3 + z3);
            BigInteger d = __Mod(x3 - z3);
            BigInteger da = __Mod(d * a);
            BigInteger cb = __Mod(c * b);

            x3 = __Mod((da + cb) * (da + cb));
            z3 = __Mod(x1 * __Mod((da - cb) * (da - cb)));
            x2 = __Mod(aa * bb);
            z2 = __Mod(e * (aa + A24 * e));
        }

        if (swap != 0)
        {
            BigInteger tx = x2; x2 = x3; x3 = tx;
            BigInteger tz = z2; z2 = z3; z3 = tz;
        }

        BigInteger result = __Mod(x2 * BigMath.ModInverse(z2, P));
        return __ToLittleEndian(result);
    }

    // The public key of a private key: the multiplication of the point 9.
    public static UInt8[] PublicKey(UInt8[] privateKey)
    {
        UInt8[] nine = new UInt8[32];
        nine[0] = 9;
        return ScalarMult(privateKey, nine);
    }

    public static UInt8[] GeneratePrivateKey() => RandomNumberGenerator.GetBytes(32);

    // The shared secret: it is not used as it is, a function of derivation of keys is needed.
    public static UInt8[] SharedSecret(UInt8[] privateKey, UInt8[] otherPublicKey)
    {
        UInt8[] secret = ScalarMult(privateKey, otherPublicKey);

        Int32 any = 0;
        for (Int32 i = 0; i < 32; i++)
            any |= secret[i];

        if (any == 0)
            throw new CryptographicException("The shared secret is zero (the key of the other side is not valid).");

        return secret;
    }
}

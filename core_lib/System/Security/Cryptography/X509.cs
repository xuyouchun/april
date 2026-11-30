/*
 *  System.dll
 *
 *  X.509 certificates (RFC 5280): X509Certificate2 (the fields, the names, the extensions that a client needs), the check of the signature of
 *  a certificate by the one of its issuer, the check of a host name, X509Chain (a chain of certificates up to a root that is trusted) and
 *  X509Store (the roots of the system, or the ones of a file).
 *
 *  The names and the members are those of .NET (System.Security.Cryptography.X509Certificates), in the namespace Security.Cryptography.X509Certificates.
 */

namespace Security.Cryptography.X509Certificates;

using Collections;
using IO;
using Numerics;
using Text;

////////// ////////// ////////// ////////// //////////

public class Oid
{
    public Oid(String value)
    {
        Value = value;
    }

    public String Value { get; set; }

    public String FriendlyName => Oid.__Name(Value);

    internal static String __Name(String oid)
    {
        switch (oid)
        {
            case "1.2.840.113549.1.1.1":
                return "RSA";

            case "1.2.840.113549.1.1.11":
                return "sha256RSA";

            case "1.2.840.113549.1.1.12":
                return "sha384RSA";

            case "1.2.840.113549.1.1.13":
                return "sha512RSA";

            case "1.2.840.113549.1.1.5":
                return "sha1RSA";

            case "1.2.840.113549.1.1.10":
                return "RSASSA-PSS";

            case "1.2.840.10045.2.1":
                return "ECC";

            case "1.2.840.10045.4.3.2":
                return "sha256ECDSA";

            case "1.2.840.10045.4.3.3":
                return "sha384ECDSA";

            case "1.2.840.10045.4.3.4":
                return "sha512ECDSA";

            case "1.2.840.10045.4.1":
                return "sha1ECDSA";

            default:
                return oid;
        }
    }
}

public class X509Extension
{
    public String Oid { get; set; }

    public Boolean Critical { get; set; }

    public UInt8[] RawData { get; set; }
}

public class DistinguishedName
{
    private List<String[]> __parts = new List<String[]>();
    private UInt8[] __raw;

    // The names of the attributes that are known: CN, O, OU, C, L, ST ...
    internal static String __AttributeName(String oid)
    {
        switch (oid)
        {
            case "2.5.4.3":
                return "CN";

            case "2.5.4.6":
                return "C";

            case "2.5.4.7":
                return "L";

            case "2.5.4.8":
                return "S";

            case "2.5.4.10":
                return "O";

            case "2.5.4.11":
                return "OU";

            case "2.5.4.5":
                return "SERIALNUMBER";

            case "2.5.4.9":
                return "STREET";

            case "1.2.840.113549.1.9.1":
                return "E";

            case "0.9.2342.19200300.100.1.25":
                return "DC";

            default:
                return oid;
        }
    }

    internal DistinguishedName(UInt8[] encoded)
    {
        __raw = encoded;

        Asn1Reader sequence = new Asn1Reader(encoded).ReadSequence();
        while (sequence.HasData)
        {
            // RelativeDistinguishedName: SET OF AttributeTypeAndValue.
            Asn1Reader set = sequence.Read(0x31).Reader();
            while (set.HasData)
            {
                Asn1Reader pair = set.ReadSequence();
                String oid = pair.ReadOid();
                Asn1Element value = pair.Read();

                __parts.Add(new String[] { __AttributeName(oid), __DecodeString(value) });
            }
        }
    }

    public UInt8[] Raw => __raw;

    // The text of a string of ASN.1: UTF8String, PrintableString, IA5String, BMPString ...
    private static String __DecodeString(Asn1Element element)
    {
        UInt8[] bytes = element.Value();

        // BMPString: UTF-16 big endian.
        if (element.Tag == 0x1E)
        {
            StringBuilder builder = new StringBuilder();
            for (Int32 i = 0; i + 1 < bytes.Length; i += 2)
                builder.Append((Char)((bytes[i] << 8) | bytes[i + 1]));

            return builder.ToString();
        }

        // UTF8String and the others are ASCII, or Latin-1 for T61String.
        if (element.Tag == 0x0C)
            return Encoding.UTF8.GetString(bytes);

        StringBuilder text = new StringBuilder();
        for (Int32 i = 0; i < bytes.Length; i++)
            text.Append((Char)bytes[i]);

        return text.ToString();
    }

    // The value of the first attribute of the name (CN, O ...), null when there is none.
    public String? Get(String name)
    {
        for (Int32 i = 0; i < __parts.Count; i++)
        {
            if (__parts[i][0] == name)
                return __parts[i][1];
        }

        return null;
    }

    public Boolean Equals(DistinguishedName other) => CryptographicOperations.FixedTimeEquals(Raw, other.Raw) || Name == other.Name;

    // "CN=example.com, O=Example Inc, C=US": the attributes as they are in the certificate.
    public String Name
    {
        get
        {
            StringBuilder builder = new StringBuilder();
            for (Int32 i = 0; i < __parts.Count; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                builder.Append(__parts[i][0]);
                builder.Append('=');
                builder.Append(__parts[i][1]);
            }

            return builder.ToString();
        }
    }
}

////////// ////////// ////////// ////////// //////////

public class X509Certificate2 : IDisposable
{
    private UInt8[] __raw;
    private UInt8[] __tbs;
    private UInt8[] __signature;
    private String __signatureOid;
    private UInt8[]? __signatureParameters;
    private String __publicKeyOid;
    private UInt8[] __publicKeyInfo;
    private DistinguishedName __subject;
    private DistinguishedName __issuer;
    private BigInteger __serial;
    private DateTime __notBefore;
    private DateTime __notAfter;
    private Int32 __version;
    private List<X509Extension> __extensions = new List<X509Extension>();
    private List<String> __dnsNames = new List<String>();
    private List<UInt8[]> __ipAddresses = new List<UInt8[]>();
    private Boolean __isCa;
    private Boolean __hasBasicConstraints;
    private Int32 __pathLength = -1;
    private Int32 __keyUsage = -1;

    public X509Certificate2(UInt8[] rawData)
    {
        __Parse(rawData);
    }

    // A certificate of a file: PEM or DER.
    public X509Certificate2(String fileName) : this(__LoadFile(fileName))
    {
    }

    private static UInt8[] __LoadFile(String fileName)
    {
        UInt8[] data = File.ReadAllBytes(fileName);
        if (data.Length > 0 && data[0] == 0x30)
            return data;

        List<UInt8[]> items = PemEncoding.ReadAll(Encoding.UTF8.GetString(data), null);
        if (items.Count == 0)
            throw new CryptographicException("There is no certificate in the file.");

        return items[0];
    }

    // The first certificate of a PEM text.
    public static X509Certificate2 CreateFromPem(String certPem)
    {
        List<String> labels = new List<String>();
        List<UInt8[]> items = PemEncoding.ReadAll(certPem, labels);

        for (Int32 i = 0; i < items.Count; i++)
        {
            if (labels[i] == "CERTIFICATE")
                return new X509Certificate2(items[i]);
        }

        throw new CryptographicException("There is no certificate in the text.");
    }

    public Void Dispose()
    {
    }

    public UInt8[] RawData => Bytes.Clone(__raw);

    public DistinguishedName SubjectName => __subject;

    public DistinguishedName IssuerName => __issuer;

    public String Subject => __subject.Name;

    public String Issuer => __issuer.Name;

    public String SerialNumber
    {
        get
        {
            UInt8[] bytes = BigMath.ToBigEndian(__serial, 0);
            return Convert.ToHexString(bytes);
        }
    }

    public DateTime NotBefore => __notBefore;

    public DateTime NotAfter => __notAfter;

    public Int32 Version => __version;

    // The SHA-1 of the certificate, in hexadecimal.
    public String Thumbprint => Convert.ToHexString(SHA1.HashData(__raw));

    public Oid SignatureAlgorithm => new Oid(__signatureOid);

    public Oid PublicKeyAlgorithm => new Oid(__publicKeyOid);

    public List<X509Extension> Extensions => __extensions;

    public Boolean IsCertificateAuthority => __isCa;

    // The names of the extension subjectAltName.
    public List<String> DnsNames => __dnsNames;

    private RSA? __rsaPrivate;
    private ECDsa? __ecPrivate;

    public Boolean HasPrivateKey => __rsaPrivate != null || __ecPrivate != null;

    public RSA? GetRSAPrivateKey() => __rsaPrivate;

    public ECDsa? GetECDsaPrivateKey() => __ecPrivate;

    // The same certificate with the private key of its public key.
    public X509Certificate2 CopyWithPrivateKey(RSA privateKey)
    {
        X509Certificate2 copy = new X509Certificate2(__raw);
        copy.__rsaPrivate = privateKey;
        return copy;
    }

    public X509Certificate2 CopyWithPrivateKey(ECDsa privateKey)
    {
        X509Certificate2 copy = new X509Certificate2(__raw);
        copy.__ecPrivate = privateKey;
        return copy;
    }

    // The certificate of a PEM text and the private key of another one (PKCS#8, "RSA PRIVATE KEY" or "EC PRIVATE KEY").
    public static X509Certificate2 CreateFromPem(String certPem, String keyPem)
    {
        X509Certificate2 certificate = CreateFromPem(certPem);

        List<String> labels = new List<String>();
        List<UInt8[]> items = PemEncoding.ReadAll(keyPem, labels);

        for (Int32 i = 0; i < items.Count; i++)
        {
            switch (labels[i])
            {
                case "PRIVATE KEY":
                {
                    // PKCS#8: the algorithm tells which key it is.
                    Asn1Reader reader = new Asn1Reader(items[i]).ReadSequence();
                    reader.ReadInteger();
                    String algorithm = reader.ReadSequence().ReadOid();

                    if (algorithm == Asn1.Rsa)
                    {
                        RSA rsa = RSA.CreateEmpty();
                        rsa.ImportPkcs8PrivateKey(items[i]);
                        return certificate.CopyWithPrivateKey(rsa);
                    }

                    ECDsa ecdsa = ECDsa.CreateEmpty();
                    ecdsa.ImportPkcs8PrivateKey(items[i]);
                    return certificate.CopyWithPrivateKey(ecdsa);
                }

                case "RSA PRIVATE KEY":
                {
                    RSA rsa = RSA.CreateEmpty();
                    rsa.ImportRSAPrivateKey(items[i]);
                    return certificate.CopyWithPrivateKey(rsa);
                }

                case "EC PRIVATE KEY":
                {
                    ECDsa ecdsa = ECDsa.CreateEmpty();
                    ecdsa.ImportECPrivateKey(items[i]);
                    return certificate.CopyWithPrivateKey(ecdsa);
                }

                default:
                    break;
            }
        }

        throw new CryptographicException("There is no private key in the text.");
    }

    public Boolean IsSelfSigned => __subject.Equals(__issuer);

    // The key of the certificate, as SubjectPublicKeyInfo.
    public UInt8[] PublicKeyInfo => Bytes.Clone(__publicKeyInfo);

    public RSA? GetRSAPublicKey()
    {
        if (__publicKeyOid != Asn1.Rsa)
            return null;

        RSA rsa = RSA.CreateEmpty();
        rsa.ImportSubjectPublicKeyInfo(__publicKeyInfo);
        return rsa;
    }

    public ECDsa? GetECDsaPublicKey()
    {
        if (__publicKeyOid != Asn1.EcPublicKey)
            return null;

        ECDsa ecdsa = ECDsa.CreateEmpty();
        ecdsa.ImportSubjectPublicKeyInfo(__publicKeyInfo);
        return ecdsa;
    }

    // ---- The parsing

    private Void __Parse(UInt8[] raw)
    {
        __raw = Bytes.Clone(raw);

        Asn1Reader certificate = new Asn1Reader(raw).ReadSequence();

        Asn1Element tbsElement = certificate.Read(0x30);
        __tbs = tbsElement.Encoded();

        Asn1Reader algorithm = certificate.ReadSequence();
        __signatureOid = algorithm.ReadOid();
        if (algorithm.HasData)
            __signatureParameters = algorithm.Read().Encoded();

        __signature = certificate.ReadBitString();

        Asn1Reader tbs = tbsElement.Reader();

        // version [0] EXPLICIT INTEGER DEFAULT v1.
        __version = 1;
        if (tbs.PeekTag() == 0xA0)
        {
            Asn1Element version = tbs.Read();
            __version = (Int32)version.Reader().ReadInteger() + 1;
        }

        __serial = tbs.ReadInteger();
        tbs.ReadSequence();                                // The algorithm again: the same as the one outside.
        __issuer = new DistinguishedName(tbs.Read(0x30).Encoded());

        Asn1Reader validity = tbs.ReadSequence();
        __notBefore = __ReadTime(validity.Read());
        __notAfter = __ReadTime(validity.Read());

        __subject = new DistinguishedName(tbs.Read(0x30).Encoded());

        Asn1Element spki = tbs.Read(0x30);
        __publicKeyInfo = spki.Encoded();
        __publicKeyOid = spki.Reader().ReadSequence().ReadOid();

        while (tbs.HasData)
        {
            Asn1Element tagged = tbs.Read();

            // [3] EXPLICIT Extensions.
            if (tagged.Tag == 0xA3)
            {
                Asn1Reader list = tagged.Reader().ReadSequence();
                while (list.HasData)
                    __ParseExtension(list.ReadSequence());
            }
        }
    }

    private Void __ParseExtension(Asn1Reader reader)
    {
        X509Extension extension = new X509Extension();
        extension.Oid = reader.ReadOid();
        extension.Critical = false;

        if (reader.PeekTag() == 0x01)
            extension.Critical = reader.Read().Value()[0] != 0;

        extension.RawData = reader.ReadOctetString();
        __extensions.Add(extension);

        switch (extension.Oid)
        {
            case "2.5.29.17":
                __ParseAlternativeNames(extension.RawData);
                break;

            case "2.5.29.19":
                __ParseBasicConstraints(extension.RawData);
                break;

            case "2.5.29.15":
            {
                UInt8[] bits = new Asn1Reader(extension.RawData).ReadBitString();
                __keyUsage = 0;
                if (bits.Length > 0)
                    __keyUsage |= bits[0];

                if (bits.Length > 1)
                    __keyUsage |= bits[1] << 8;
            }
                break;

            default:
                break;
        }
    }

    // GeneralNames: [2] dNSName, [7] iPAddress.
    private Void __ParseAlternativeNames(UInt8[] data)
    {
        Asn1Reader names = new Asn1Reader(data).ReadSequence();
        while (names.HasData)
        {
            Asn1Element name = names.Read();

            if (name.Tag == 0x82)
                __dnsNames.Add(Encoding.UTF8.GetString(name.Value()));
            else if (name.Tag == 0x87)
                __ipAddresses.Add(name.Value());
        }
    }

    private Void __ParseBasicConstraints(UInt8[] data)
    {
        __hasBasicConstraints = true;
        Asn1Reader reader = new Asn1Reader(data).ReadSequence();

        if (reader.HasData && reader.PeekTag() == 0x01)
            __isCa = reader.Read().Value()[0] != 0;

        if (reader.HasData && reader.PeekTag() == 0x02)
            __pathLength = (Int32)reader.ReadInteger();
    }

    // UTCTime YYMMDDHHMMSSZ (the years 50 to 99 are 19xx) and GeneralizedTime YYYYMMDDHHMMSSZ.
    private static DateTime __ReadTime(Asn1Element element)
    {
        String text = Encoding.UTF8.GetString(element.Value());
        Int32 year;
        Int32 at;

        if (element.Tag == 0x17)
        {
            year = Int32.Parse(text.Substring(0, 2));
            year += year >= 50 ? 1900 : 2000;
            at = 2;
        }
        else
        {
            year = Int32.Parse(text.Substring(0, 4));
            at = 4;
        }

        Int32 month = Int32.Parse(text.Substring(at, 2));
        Int32 day = Int32.Parse(text.Substring(at + 2, 2));
        Int32 hour = Int32.Parse(text.Substring(at + 4, 2));
        Int32 minute = Int32.Parse(text.Substring(at + 6, 2));
        Int32 second = text.Length >= at + 10 && text[at + 8] >= '0' && text[at + 8] <= '9' ? Int32.Parse(text.Substring(at + 8, 2)) : 0;

        return new DateTime(year, month, day, hour, minute, second);
    }

    // ---- The checks

    // Whether the certificate is valid at the time (UTC).
    public Boolean IsValidAt(DateTime utc) => utc >= __notBefore && utc <= __notAfter;

    // Whether the signature of this certificate is the one of the key of the issuer.
    public Boolean VerifySignature(X509Certificate2 issuer)
    {
        HashAlgorithmName hash;
        Boolean isRsa = false, isPss = false, isEc = false;

        switch (__signatureOid)
        {
            case "1.2.840.113549.1.1.5":
                hash = HashAlgorithmName.SHA1;
                isRsa = true;
                break;

            case "1.2.840.113549.1.1.11":
                hash = HashAlgorithmName.SHA256;
                isRsa = true;
                break;

            case "1.2.840.113549.1.1.12":
                hash = HashAlgorithmName.SHA384;
                isRsa = true;
                break;

            case "1.2.840.113549.1.1.13":
                hash = HashAlgorithmName.SHA512;
                isRsa = true;
                break;

            case "1.2.840.10045.4.1":
                hash = HashAlgorithmName.SHA1;
                isEc = true;
                break;

            case "1.2.840.10045.4.3.2":
                hash = HashAlgorithmName.SHA256;
                isEc = true;
                break;

            case "1.2.840.10045.4.3.3":
                hash = HashAlgorithmName.SHA384;
                isEc = true;
                break;

            case "1.2.840.10045.4.3.4":
                hash = HashAlgorithmName.SHA512;
                isEc = true;
                break;

            case "1.2.840.113549.1.1.10":
                hash = __PssHash();
                isPss = true;
                break;

            default:
                return false;
        }

        if (isRsa || isPss)
        {
            RSA? rsa = issuer.GetRSAPublicKey();
            if (rsa == null)
                return false;

            return rsa.VerifyData(__tbs, __signature, hash, isPss ? RSASignaturePadding.Pss : RSASignaturePadding.Pkcs1);
        }

        if (isEc)
        {
            if (issuer.__publicKeyOid != Asn1.EcPublicKey)
                return false;

            ECDsa ecdsa = ECDsa.CreateEmpty();
            try
            {
                ecdsa.ImportSubjectPublicKeyInfo(issuer.__publicKeyInfo);
            }
            catch (CryptographicException)
            {
                return false;
            }

            return ecdsa.VerifyData(__tbs, __signature, hash, DSASignatureFormat.Rfc3279DerSequence);
        }

        return false;
    }

    // RSASSA-PSS-params: [0] hashAlgorithm (the default is SHA1).
    private HashAlgorithmName __PssHash()
    {
        if (__signatureParameters == null)
            return HashAlgorithmName.SHA1;

        Asn1Reader reader = new Asn1Reader(__signatureParameters).ReadSequence();
        while (reader.HasData)
        {
            Asn1Element tagged = reader.Read();

            if (tagged.Tag == 0xA0)
            {
                String oid = tagged.Reader().ReadSequence().ReadOid();

                switch (oid)
                {
                    case "2.16.840.1.101.3.4.2.1":
                        return HashAlgorithmName.SHA256;

                    case "2.16.840.1.101.3.4.2.2":
                        return HashAlgorithmName.SHA384;

                    case "2.16.840.1.101.3.4.2.3":
                        return HashAlgorithmName.SHA512;

                    default:
                        return HashAlgorithmName.SHA1;
                }
            }
        }

        return HashAlgorithmName.SHA1;
    }

    // Whether the certificate is for the host: a name of the extension subjectAltName (a name that starts with *. takes one label), or the CN
    // when there are no names (an address is compared with the addresses of the extension).
    public Boolean MatchesHostname(String hostname)
    {
        String host = hostname.ToLower();

        UInt8[]? address = __ParseAddress(host);
        if (address != null)
        {
            for (Int32 i = 0; i < __ipAddresses.Count; i++)
            {
                if (CryptographicOperations.FixedTimeEquals(__ipAddresses[i], address))
                    return true;
            }

            return false;
        }

        if (__dnsNames.Count > 0)
        {
            for (Int32 i = 0; i < __dnsNames.Count; i++)
            {
                if (__MatchName(__dnsNames[i].ToLower(), host))
                    return true;
            }

            return false;
        }

        String? common = __subject.Get("CN");
        return common != null && __MatchName(common.ToLower(), host);
    }

    private static Boolean __MatchName(String pattern, String host)
    {
        if (pattern == host)
            return true;

        if (!pattern.StartsWith("*."))
            return false;

        // The wildcard is one label: *.example.com is for www.example.com, not for example.com or a.b.example.com.
        Int32 dot = host.IndexOf('.');
        return dot > 0 && host.Substring(dot + 1) == pattern.Substring(2);
    }

    // The bytes of an IPv4 address (a.b.c.d), null if the text is not one.
    private static UInt8[]? __ParseAddress(String text)
    {
        String[] parts = text.Split('.');
        if (parts.Length != 4)
            return null;

        UInt8[] bytes = new UInt8[4];
        for (Int32 i = 0; i < 4; i++)
        {
            Int32 value;
            if (parts[i].Length == 0 || parts[i].Length > 3 || !Int32.TryParse(parts[i], out value) || value < 0 || value > 255)
                return null;

            bytes[i] = (UInt8)value;
        }

        return bytes;
    }

    // Whether the key of the certificate may sign certificates (the extension of the constraints, and the usage when it is there).
    internal Boolean CanSignCertificates()
    {
        if (__version >= 3 && __hasBasicConstraints && !__isCa)
            return false;

        // keyCertSign is the bit 5 (the byte 0 holds the bits from the most significant: 0x04).
        if (__keyUsage >= 0 && (__keyUsage & 0x04) == 0)
            return false;

        return true;
    }

    internal Int32 PathLengthConstraint => __pathLength;

    internal Boolean HasBasicConstraints => __hasBasicConstraints;
}

////////// ////////// ////////// ////////// //////////

public class X509Certificate2Collection : IReadOnlyList<X509Certificate2>
{
    private List<X509Certificate2> __items = new List<X509Certificate2>();

    public Int32 Count => __items.Count;

    public X509Certificate2 this[Int32 index] => __items[index];

    public Int32 Add(X509Certificate2 certificate)
    {
        __items.Add(certificate);
        return __items.Count - 1;
    }

    public Void AddRange(X509Certificate2Collection other)
    {
        for (Int32 i = 0; i < other.Count; i++)
            __items.Add(other[i]);
    }

    public IEnumerator<X509Certificate2> GetEnumerator() => __items.GetEnumerator();

    // The certificates of a PEM file (all of them).
    public Void ImportFromPemFile(String path)
    {
        List<String> labels = new List<String>();
        List<UInt8[]> items = PemEncoding.ReadAll(File.ReadAllText(path), labels);

        for (Int32 i = 0; i < items.Count; i++)
        {
            if (labels[i] != "CERTIFICATE")
                continue;

            try
            {
                __items.Add(new X509Certificate2(items[i]));
            }
            catch (CryptographicException)
            {
                // A certificate that is not read (a form that is not supported) is left.
            }
        }
    }
}

public enum StoreName
{
    Root = 6,
    CertificateAuthority = 3
}

public enum StoreLocation
{
    CurrentUser = 1,
    LocalMachine = 2
}

// The certificates that the system trusts: the store of Windows, or the files that the system has (the bundles of PEM).
public class X509Store : IDisposable
{
    private X509Certificate2Collection __certificates = new X509Certificate2Collection();
    private static X509Certificate2Collection? __roots;

    public X509Store(StoreName storeName) : this(storeName, StoreLocation.CurrentUser)
    {
    }

    public X509Store(StoreName storeName, StoreLocation storeLocation)
    {
        if (storeName == StoreName.Root)
            __certificates = Roots();
    }

    public Void Open()
    {
    }

    public Void Close()
    {
    }

    public Void Dispose()
    {
    }

    public X509Certificate2Collection Certificates => __certificates;

    // The roots of the system, read once. The variable SSL_CERT_FILE names a file of PEM that takes the place of them.
    public static X509Certificate2Collection Roots()
    {
        if (__roots != null)
            return __roots;

        X509Certificate2Collection roots = new X509Certificate2Collection();

        String? file = Environment.GetEnvironmentVariable("SSL_CERT_FILE");
        if (file != null && File.Exists(file))
        {
            roots.ImportFromPemFile(file);
            __roots = roots;
            return roots;
        }

        Int32 count = Internal.System_RootCertificate(-1, Ptr.Null, 0);
        for (Int32 i = 0; i < count; i++)
        {
            Int32 size = Internal.System_RootCertificate(i, Ptr.Null, 0);
            if (size <= 0)
                continue;

            UInt8[] der = new UInt8[size];
            if (Internal.System_RootCertificate(i, Ptr.AddressOf(der, 0), size) != size)
                continue;

            try
            {
                roots.Add(new X509Certificate2(der));
            }
            catch (CryptographicException)
            {
            }
        }

        String[] files = new String[]
        {
            "/etc/ssl/certs/ca-certificates.crt",
            "/etc/pki/tls/certs/ca-bundle.crt",
            "/etc/ssl/ca-bundle.pem",
            "/etc/ssl/cert.pem"
        };

        for (Int32 i = 0; i < files.Length && roots.Count == 0; i++)
        {
            if (File.Exists(files[i]))
                roots.ImportFromPemFile(files[i]);
        }

        __roots = roots;
        return roots;
    }
}

////////// ////////// ////////// ////////// //////////

public enum X509ChainStatusFlags
{
    NoError = 0,
    NotTimeValid = 1,
    NotSignatureValid = 8,
    UntrustedRoot = 32,
    PartialChain = 65536,
    InvalidBasicConstraints = 1024,
    CtlNotSignatureValid = 262144
}

public class X509ChainStatus
{
    public X509ChainStatusFlags Status { get; set; }

    public String StatusInformation { get; set; }
}

// The chain from a certificate to a root that is trusted: each certificate is signed by the one that follows it.
public class X509Chain : IDisposable
{
    private List<X509Certificate2> __elements = new List<X509Certificate2>();
    private List<X509ChainStatus> __status = new List<X509ChainStatus>();

    public X509Chain()
    {
        ExtraStore = new X509Certificate2Collection();
        TrustedRoots = null;
        VerificationTime = DateTime.UtcNow;
    }

    public Void Dispose()
    {
    }

    // The certificates that the server gave, they are not trusted by themselves (the intermediate ones).
    public X509Certificate2Collection ExtraStore { get; set; }

    // The roots that are trusted: the ones of the system when it is null.
    public X509Certificate2Collection? TrustedRoots { get; set; }

    public DateTime VerificationTime { get; set; }

    // When it is true the check of the dates is not made.
    public Boolean IgnoreValidity { get; set; }

    public List<X509ChainStatus> ChainStatus => __status;

    public List<X509Certificate2> ChainElements => __elements;

    private Void __Fail(X509ChainStatusFlags flag, String text)
    {
        X509ChainStatus status = new X509ChainStatus();
        status.Status = flag;
        status.StatusInformation = text;
        __status.Add(status);
    }

    // Builds the chain and checks it: true when it ends in a trusted root and nothing is wrong (the dates, the signatures, the constraints).
    public Boolean Build(X509Certificate2 certificate)
    {
        __elements.Clear();
        __status.Clear();

        X509Certificate2Collection roots = TrustedRoots != null ? TrustedRoots : X509Store.Roots();

        X509Certificate2 current = certificate;
        __elements.Add(current);

        // The chain is not longer than 10 certificates.
        for (Int32 depth = 0; depth < 10; depth++)
        {
            if (!IgnoreValidity && !current.IsValidAt(VerificationTime))
                __Fail(X509ChainStatusFlags.NotTimeValid, "The certificate '" + current.Subject + "' is not valid at this time.");

            // A root that is trusted: the same certificate, or the one that signed this one.
            X509Certificate2? root = __FindIn(roots, current, true);
            if (root != null)
            {
                if (root.Thumbprint != current.Thumbprint)
                    __elements.Add(root);

                if (!IgnoreValidity && !root.IsValidAt(VerificationTime))
                    __Fail(X509ChainStatusFlags.NotTimeValid, "The root '" + root.Subject + "' is not valid at this time.");

                return __status.Count == 0;
            }

            X509Certificate2? issuer = __FindIn(ExtraStore, current, false);
            if (issuer == null)
            {
                if (current.IsSelfSigned)
                    __Fail(X509ChainStatusFlags.UntrustedRoot, "The root '" + current.Subject + "' is not trusted.");
                else
                    __Fail(X509ChainStatusFlags.PartialChain, "The issuer of '" + current.Subject + "' is not found.");

                return false;
            }

            if (!issuer.CanSignCertificates())
                __Fail(X509ChainStatusFlags.InvalidBasicConstraints, "The certificate '" + issuer.Subject + "' is not an authority.");

            // pathLenConstraint: the number of the authorities that may be between this one and the end.
            if (issuer.PathLengthConstraint >= 0 && depth > issuer.PathLengthConstraint)
                __Fail(X509ChainStatusFlags.InvalidBasicConstraints, "The path is longer than the constraint of '" + issuer.Subject + "'.");

            __elements.Add(issuer);
            current = issuer;
        }

        __Fail(X509ChainStatusFlags.PartialChain, "The chain is too long.");
        return false;
    }

    // The certificate of the collection that signed `certificate` (the same name of the issuer, and a good signature), or that is the same one
    // when `allowSame`.
    private static X509Certificate2? __FindIn(X509Certificate2Collection collection, X509Certificate2 certificate, Boolean allowSame)
    {
        for (Int32 i = 0; i < collection.Count; i++)
        {
            X509Certificate2 candidate = collection[i];

            if (allowSame && candidate.Thumbprint == certificate.Thumbprint)
                return candidate;

            if (!candidate.SubjectName.Equals(certificate.IssuerName))
                continue;

            if (candidate.Thumbprint == certificate.Thumbprint)
                continue;

            if (certificate.VerifySignature(candidate))
                return candidate;
        }

        return null;
    }
}

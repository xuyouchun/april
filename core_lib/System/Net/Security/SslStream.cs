/*
 *  System.dll
 *
 *  SslStream: a stream that is made safe by TLS 1.3 (RFC 8446), on the client side: the handshake, the check of the certificate of the server
 *  (the chain up to a root that is trusted, the name of the host, the signature of the handshake), the records that are encrypted with AES-GCM
 *  or ChaCha20-Poly1305. The keys are made by X25519 or by P-256 / P-384.
 *
 *  The server side is here too (AuthenticateAsServer: one certificate, no certificate of the client).
 *
 *  TLS 1.2 is spoken by the client (ECDHE with AES-GCM or ChaCha20-Poly1305), not by the server. What is not here: the older versions, the certificates
 *  of the client, the resumption of a session and the early data.
 */

namespace Net.Security;

using Collections;
using IO;
using Numerics;
using Security.Cryptography;
using Security.Cryptography.X509Certificates;
using Text;

////////// ////////// ////////// ////////// //////////

public class AuthenticationException : SystemException
{
    public AuthenticationException(String message) : base(message)
    {
    }
}

public enum SslPolicyErrors
{
    None = 0,
    RemoteCertificateNotAvailable = 1,
    RemoteCertificateNameMismatch = 2,
    RemoteCertificateChainErrors = 4
}

public enum SslProtocols
{
    None = 0,
    Tls13 = 12288
}

// What the client asks: the host, the protocols of the application (ALPN), the roots that are trusted and the callback that decides (a callback
// that returns true accepts the certificate that the checks refused).
public class SslClientAuthenticationOptions
{
    public String? TargetHost { get; set; }

    public List<String>? ApplicationProtocols { get; set; }

    public X509Certificate2Collection? TrustedRoots { get; set; }

    public Func<Boolean, Object, X509Certificate2, X509Chain, SslPolicyErrors>? RemoteCertificateValidationCallback { get; set; }

    public DateTime? VerificationTime { get; set; }
}

////////// ////////// ////////// ////////// //////////

// The bytes of a message of TLS: the numbers are big endian, the vectors have their length before them.
internal class TlsWriter
{
    private List<UInt8> __bytes = new List<UInt8>();

    public Int32 Length => __bytes.Count;

    public UInt8[] ToArray() => __bytes.ToArray();

    public Void U8(Int32 value)
    {
        __bytes.Add((UInt8)value);
    }

    public Void U16(Int32 value)
    {
        __bytes.Add((UInt8)(value >> 8));
        __bytes.Add((UInt8)value);
    }

    public Void U24(Int32 value)
    {
        __bytes.Add((UInt8)(value >> 16));
        __bytes.Add((UInt8)(value >> 8));
        __bytes.Add((UInt8)value);
    }

    public Void Raw(UInt8[] data)
    {
        for (Int32 i = 0; i < data.Length; i++)
            __bytes.Add(data[i]);
    }

    public Void Vector8(UInt8[] data)
    {
        U8(data.Length);
        Raw(data);
    }

    public Void Vector16(UInt8[] data)
    {
        U16(data.Length);
        Raw(data);
    }

    public Void Vector24(UInt8[] data)
    {
        U24(data.Length);
        Raw(data);
    }
}

internal class TlsReader
{
    private UInt8[] __data;
    private Int32 __position;
    private Int32 __end;

    public TlsReader(UInt8[] data) : this(data, 0, data.Length)
    {
    }

    public TlsReader(UInt8[] data, Int32 offset, Int32 count)
    {
        __data = data;
        __position = offset;
        __end = offset + count;
    }

    public Int32 Remaining => __end - __position;

    private Void __Need(Int32 count)
    {
        if (count < 0 || __position + count > __end)
            throw new AuthenticationException("A message of TLS is cut.");
    }

    public Int32 U8()
    {
        __Need(1);
        return __data[__position++];
    }

    public Int32 U16()
    {
        __Need(2);
        Int32 v = (__data[__position] << 8) | __data[__position + 1];
        __position += 2;
        return v;
    }

    public Int32 U24()
    {
        __Need(3);
        Int32 v = (__data[__position] << 16) | (__data[__position + 1] << 8) | __data[__position + 2];
        __position += 3;
        return v;
    }

    public UInt8[] Bytes(Int32 count)
    {
        __Need(count);
        UInt8[] result = new UInt8[count];
        IO.Bytes.Copy(__data, __position, result, 0, count);
        __position += count;
        return result;
    }

    public UInt8[] Vector8() => Bytes(U8());

    public UInt8[] Vector16() => Bytes(U16());

    public UInt8[] Vector24() => Bytes(U24());
}

////////// ////////// ////////// ////////// //////////

// A cipher suite of TLS 1.3.
internal class TlsSuite
{
    public Int32 Id;
    public String Name;
    public Int32 KeyLength;
    public String HashName;
    public Int32 HashLength;
    public Boolean IsChaCha;
    public Boolean IsTls12;

    public TlsSuite(Int32 id, String name, Int32 keyLength, String hashName, Int32 hashLength, Boolean isChaCha)
    {
        Id = id;
        Name = name;
        KeyLength = keyLength;
        HashName = hashName;
        HashLength = hashLength;
        IsChaCha = isChaCha;
    }

    public static TlsSuite? ById(Int32 id)
    {
        switch (id)
        {
            case 0x1301:
                return new TlsSuite(0x1301, "TLS_AES_128_GCM_SHA256", 16, "SHA256", 32, false);

            case 0x1302:
                return new TlsSuite(0x1302, "TLS_AES_256_GCM_SHA384", 32, "SHA384", 48, false);

            case 0x1303:
                return new TlsSuite(0x1303, "TLS_CHACHA20_POLY1305_SHA256", 32, "SHA256", 32, true);

            // TLS 1.2: ECDHE with a certificate of RSA (C02F, C030, CCA8) or of EC (C02B, C02C, CCA9).
            case 0xC02B:
                return __Make12(id, "TLS_ECDHE_ECDSA_WITH_AES_128_GCM_SHA256", 16, "SHA256", 32, false);

            case 0xC02F:
                return __Make12(id, "TLS_ECDHE_RSA_WITH_AES_128_GCM_SHA256", 16, "SHA256", 32, false);

            case 0xC02C:
                return __Make12(id, "TLS_ECDHE_ECDSA_WITH_AES_256_GCM_SHA384", 32, "SHA384", 48, false);

            case 0xC030:
                return __Make12(id, "TLS_ECDHE_RSA_WITH_AES_256_GCM_SHA384", 32, "SHA384", 48, false);

            case 0xCCA8:
                return __Make12(id, "TLS_ECDHE_RSA_WITH_CHACHA20_POLY1305_SHA256", 32, "SHA256", 32, true);

            case 0xCCA9:
                return __Make12(id, "TLS_ECDHE_ECDSA_WITH_CHACHA20_POLY1305_SHA256", 32, "SHA256", 32, true);

            default:
                return null;
        }
    }

    private static TlsSuite __Make12(Int32 id, String name, Int32 keyLength, String hashName, Int32 hashLength, Boolean isChaCha)
    {
        TlsSuite suite = new TlsSuite(id, name, keyLength, hashName, hashLength, isChaCha);
        suite.IsTls12 = true;
        return suite;
    }
}

// The keys of one direction: the secret, the key of the AEAD, the iv, and the number of the records.
internal class TlsDirection
{
    private TlsSuite __suite;
    private UInt8[] __secret;
    private UInt8[] __iv;
    private AesGcm? __gcm;
    private ChaCha20Poly1305? __chacha;
    private UInt64 __sequence;

    public TlsDirection(TlsSuite suite, UInt8[] secret)
    {
        __suite = suite;
        Install(secret);
    }

    public UInt8[] Secret => __secret;

    public Void Install(UInt8[] secret)
    {
        __secret = secret;
        UInt8[] key = Tls13.ExpandLabel(__suite.HashName, secret, "key", new UInt8[0], __suite.KeyLength);
        __iv = Tls13.ExpandLabel(__suite.HashName, secret, "iv", new UInt8[0], 12);
        __sequence = 0;

        if (__suite.IsChaCha)
            __chacha = new ChaCha20Poly1305(key);
        else
            __gcm = new AesGcm(key);
    }

    private UInt8[] __Nonce()
    {
        UInt8[] nonce = Bytes.Clone(__iv);
        for (Int32 k = 0; k < 8; k++)
            nonce[11 - k] = (UInt8)(nonce[11 - k] ^ (UInt8)((__sequence >> (8 * k)) & 0xFF));

        return nonce;
    }

    // The ciphertext and the tag of the inner plaintext; `header` is the additional data.
    public UInt8[] Seal(UInt8[] header, UInt8[] plaintext)
    {
        UInt8[] nonce = __Nonce();
        UInt8[] ciphertext = new UInt8[plaintext.Length];
        UInt8[] tag = new UInt8[16];

        if (__chacha != null)
            __chacha.Encrypt(nonce, plaintext, ciphertext, tag, header);
        else
            __gcm.Encrypt(nonce, plaintext, ciphertext, tag, header);

        __sequence++;

        UInt8[] result = new UInt8[ciphertext.Length + 16];
        Bytes.Copy(ciphertext, 0, result, 0, ciphertext.Length);
        Bytes.Copy(tag, 0, result, ciphertext.Length, 16);
        return result;
    }

    public UInt8[] Open(UInt8[] header, UInt8[] data)
    {
        if (data.Length < 16)
            throw new AuthenticationException("A record of TLS is too short.");

        UInt8[] nonce = __Nonce();
        UInt8[] ciphertext = new UInt8[data.Length - 16];
        UInt8[] tag = new UInt8[16];
        Bytes.Copy(data, 0, ciphertext, 0, ciphertext.Length);
        Bytes.Copy(data, ciphertext.Length, tag, 0, 16);

        UInt8[] plaintext = new UInt8[ciphertext.Length];

        try
        {
            if (__chacha != null)
                __chacha.Decrypt(nonce, ciphertext, tag, plaintext, header);
            else
                __gcm.Decrypt(nonce, ciphertext, tag, plaintext, header);
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new AuthenticationException("A record of TLS was changed (the tag is not the right one).");
        }

        __sequence++;
        return plaintext;
    }
}

// The keys of one direction of TLS 1.2: the key of the AEAD, the iv (4 bytes for GCM, 12 for ChaCha20), the number of the records.
internal class Tls12Direction
{
    private Boolean __chacha;
    private AesGcm? __gcm;
    private ChaCha20Poly1305? __cc;
    private UInt8[] __iv;
    private UInt64 __sequence;

    public Tls12Direction(Boolean chacha, UInt8[] key, UInt8[] iv)
    {
        __chacha = chacha;
        __iv = iv;

        if (chacha)
            __cc = new ChaCha20Poly1305(key);
        else
            __gcm = new AesGcm(key);
    }

    private UInt8[] __Sequence(UInt64 value)
    {
        UInt8[] s = new UInt8[8];
        for (Int32 k = 0; k < 8; k++)
            s[7 - k] = (UInt8)((value >> (8 * k)) & 0xFF);

        return s;
    }

    // The additional data: the number of the record, the type, the version, the length of the plaintext.
    private UInt8[] __Aad(UInt64 sequence, Int32 type, Int32 length)
    {
        UInt8[] aad = new UInt8[13];
        Bytes.Copy(__Sequence(sequence), 0, aad, 0, 8);
        aad[8] = (UInt8)type;
        aad[9] = 3;
        aad[10] = 3;
        aad[11] = (UInt8)(length >> 8);
        aad[12] = (UInt8)length;
        return aad;
    }

    private UInt8[] __ChaChaNonce(UInt64 sequence)
    {
        UInt8[] nonce = Bytes.Clone(__iv);
        UInt8[] s = __Sequence(sequence);
        for (Int32 k = 0; k < 8; k++)
            nonce[4 + k] = (UInt8)(nonce[4 + k] ^ s[k]);

        return nonce;
    }

    // The fragment of the record: for GCM the explicit nonce (the number of the record), the ciphertext and the tag; for ChaCha20 the ciphertext and the tag.
    public UInt8[] Seal(Int32 type, UInt8[] plaintext)
    {
        UInt64 sequence = __sequence;
        __sequence++;

        UInt8[] aad = __Aad(sequence, type, plaintext.Length);
        UInt8[] ciphertext = new UInt8[plaintext.Length];
        UInt8[] tag = new UInt8[16];

        if (__chacha)
        {
            __cc.Encrypt(__ChaChaNonce(sequence), plaintext, ciphertext, tag, aad);

            UInt8[] result = new UInt8[ciphertext.Length + 16];
            Bytes.Copy(ciphertext, 0, result, 0, ciphertext.Length);
            Bytes.Copy(tag, 0, result, ciphertext.Length, 16);
            return result;
        }

        UInt8[] counter = __Sequence(sequence);
        UInt8[] nonce = new UInt8[12];
        Bytes.Copy(__iv, 0, nonce, 0, 4);
        Bytes.Copy(counter, 0, nonce, 4, 8);

        __gcm.Encrypt(nonce, plaintext, ciphertext, tag, aad);

        UInt8[] fragment = new UInt8[8 + ciphertext.Length + 16];
        Bytes.Copy(counter, 0, fragment, 0, 8);
        Bytes.Copy(ciphertext, 0, fragment, 8, ciphertext.Length);
        Bytes.Copy(tag, 0, fragment, 8 + ciphertext.Length, 16);
        return fragment;
    }

    public UInt8[] Open(Int32 type, UInt8[] fragment)
    {
        UInt64 sequence = __sequence;
        __sequence++;

        Int32 overhead = __chacha ? 16 : 24;
        if (fragment.Length < overhead)
            throw new AuthenticationException("A record of TLS is too short.");

        Int32 length = fragment.Length - overhead;
        UInt8[] aad = __Aad(sequence, type, length);
        UInt8[] plaintext = new UInt8[length];
        UInt8[] ciphertext = new UInt8[length];
        UInt8[] tag = new UInt8[16];

        try
        {
            if (__chacha)
            {
                Bytes.Copy(fragment, 0, ciphertext, 0, length);
                Bytes.Copy(fragment, length, tag, 0, 16);
                __cc.Decrypt(__ChaChaNonce(sequence), ciphertext, tag, plaintext, aad);
            }
            else
            {
                UInt8[] nonce = new UInt8[12];
                Bytes.Copy(__iv, 0, nonce, 0, 4);
                Bytes.Copy(fragment, 0, nonce, 4, 8);
                Bytes.Copy(fragment, 8, ciphertext, 0, length);
                Bytes.Copy(fragment, 8 + length, tag, 0, 16);
                __gcm.Decrypt(nonce, ciphertext, tag, plaintext, aad);
            }
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new AuthenticationException("A record of TLS was changed (the tag is not the right one).");
        }

        return plaintext;
    }
}

// The functions of the key schedule of TLS 1.3 (RFC 8446, 7.1).
internal static class Tls13
{
    public static UInt8[] HkdfExtract(String hashName, UInt8[] salt, UInt8[] ikm)
    {
        HMAC hmac = new HMAC(hashName, salt);
        return hmac.ComputeHash(ikm);
    }

    public static UInt8[] HkdfExpand(String hashName, UInt8[] prk, UInt8[] info, Int32 length)
    {
        return HKDF.Expand(new HashAlgorithmName(hashName), prk, length, info);
    }

    // HKDF-Expand-Label(secret, label, context, length): the label has "tls13 " before it.
    public static UInt8[] ExpandLabel(String hashName, UInt8[] secret, String label, UInt8[] context, Int32 length)
    {
        TlsWriter info = new TlsWriter();
        info.U16(length);
        info.Vector8(Encoding.UTF8.GetBytes("tls13 " + label));
        info.Vector8(context);

        return HkdfExpand(hashName, secret, info.ToArray(), length);
    }

    // Derive-Secret(secret, label, transcript hash).
    public static UInt8[] DeriveSecret(String hashName, UInt8[] secret, String label, UInt8[] transcriptHash)
    {
        Int32 length = HashAlgorithm.Create(hashName).HashSize / 8;
        return ExpandLabel(hashName, secret, label, transcriptHash, length);
    }
}

////////// ////////// ////////// ////////// //////////

public class SslStream : Stream
{
    private Stream __inner;
    private Boolean __leaveOpen;
    private Boolean __authenticated;
    private Boolean __closed;
    private Boolean __eof;

    private TlsSuite? __suite;
    private TlsDirection? __send;
    private TlsDirection? __receive;

    // The bytes of the handshake messages that were sent and received (for the hashes).
    private UInt8[] __transcript = new UInt8[0];
    private Int32 __transcriptLength;

    // The bytes of the records that are not made into messages, and the data of the application that is not read.
    private UInt8[] __handshakeBuffer = new UInt8[0];
    private UInt8[] __application = new UInt8[0];
    private Int32 __applicationPosition;

    private X509Certificate2? __remoteCertificate;
    private String? __protocol;
    private Func<Boolean, Object, X509Certificate2, X509Chain, SslPolicyErrors>? __callback;

    public SslStream(Stream innerStream) : this(innerStream, false, null)
    {
    }

    public SslStream(Stream innerStream, Boolean leaveInnerStreamOpen) : this(innerStream, leaveInnerStreamOpen, null)
    {
    }

    public SslStream(Stream innerStream, Boolean leaveInnerStreamOpen, Func<Boolean, Object, X509Certificate2, X509Chain, SslPolicyErrors>? userCertificateValidationCallback)
    {
        __inner = innerStream;
        __leaveOpen = leaveInnerStreamOpen;
        __callback = userCertificateValidationCallback;
    }

    public Boolean IsAuthenticated => __authenticated;

    public Boolean IsEncrypted => __authenticated;

    public Boolean IsSigned => __authenticated;

    public SslProtocols SslProtocol => __authenticated ? SslProtocols.Tls13 : SslProtocols.None;

    public String? NegotiatedCipherSuite => __suite == null ? null : __suite.Name;

    public X509Certificate2? RemoteCertificate => __remoteCertificate;

    // The protocol of the application that was agreed (ALPN), null when there is none.
    public String? NegotiatedApplicationProtocol => __protocol;

    public Stream InnerStream => __inner;

    public override Boolean CanRead => __authenticated && !__closed;

    public override Boolean CanWrite => __authenticated && !__closed;

    public override Boolean CanSeek => false;

    public override Int64 Length
    {
        get { throw new NotSupportedException("a stream of TLS has no length"); }
    }

    public override Int64 Position
    {
        get { throw new NotSupportedException("a stream of TLS has no position"); }
        set { throw new NotSupportedException("a stream of TLS has no position"); }
    }

    public override Int64 Seek(Int64 offset, SeekOrigin origin)
    {
        throw new NotSupportedException("a stream of TLS cannot seek");
    }

    public override Void SetLength(Int64 value)
    {
        throw new NotSupportedException("a stream of TLS has no length");
    }

    // ---- The transcript

    private Void __Transcript(UInt8[] message)
    {
        if (__transcriptLength + message.Length > __transcript.Length)
        {
            UInt8[] bigger = new UInt8[(__transcriptLength + message.Length) * 2];
            Bytes.Copy(__transcript, 0, bigger, 0, __transcriptLength);
            __transcript = bigger;
        }

        Bytes.Copy(message, 0, __transcript, __transcriptLength, message.Length);
        __transcriptLength += message.Length;
    }

    private UInt8[] __TranscriptHash()
    {
        return HashAlgorithm.Create(__suite.HashName).ComputeHash(__transcript, 0, __transcriptLength);
    }

    // ---- The records

    // The bytes that are given are all read (a stream may give less).
    private Void __ReadFully(UInt8[] buffer, Int32 count)
    {
        Int32 done = 0;
        while (done < count)
        {
            Int32 n = __inner.Read(buffer, done, count - done);
            if (n <= 0)
                throw new AuthenticationException("The connection was closed in the middle of a record of TLS.");

            done += n;
        }
    }

    // The next record: its type, and its content (decrypted when the keys are there). A record that has the type change_cipher_spec is not
    // given (it is for the old servers).
    private Int32 __ReadRecord(out UInt8[] content)
    {
        while (true)
        {
            UInt8[] header = new UInt8[5];

            // The end of the connection at the start of a record: no more records (a server that closes without the alert close_notify).
            Int32 first = __inner.Read(header, 0, 5);
            if (first <= 0)
            {
                content = new UInt8[0];
                return -1;
            }

            if (first < 5)
            {
                UInt8[] rest = new UInt8[5 - first];
                __ReadFully(rest, rest.Length);
                Bytes.Copy(rest, 0, header, first, rest.Length);
            }

            Int32 type = header[0];
            Int32 length = (header[3] << 8) | header[4];

            if (length > 16384 + 256)
                throw new AuthenticationException("A record of TLS is too long.");

            UInt8[] body = new UInt8[length];
            __ReadFully(body, length);

            if (type == 20)
                continue;

            if (__receive12 != null && (type == 22 || type == 23 || type == 21))
            {
                content = __receive12.Open(type, body);
                return type;
            }

            if (__receive != null && type == 23)
            {
                UInt8[] plaintext = __receive.Open(header, body);

                // The content ends with its type, and the padding of zeros after it.
                Int32 end = plaintext.Length;
                while (end > 0 && plaintext[end - 1] == 0)
                    end--;

                if (end == 0)
                    throw new AuthenticationException("A record of TLS has no content.");

                Int32 innerType = plaintext[end - 1];
                content = new UInt8[end - 1];
                Bytes.Copy(plaintext, 0, content, 0, end - 1);
                return innerType;
            }

            if (type == 21 && __receive == null)
            {
                __ThrowAlert(body);
            }

            content = body;
            return type;
        }
    }

    private Void __ThrowAlert(UInt8[] alert)
    {
        Int32 description = alert.Length > 1 ? alert[1] : 0;
        throw new AuthenticationException("The server sent the alert " + description + " of TLS (" + __AlertName(description) + ").");
    }

    private static String __AlertName(Int32 description)
    {
        switch (description)
        {
            case 0:
                return "close_notify";

            case 10:
                return "unexpected_message";

            case 20:
                return "bad_record_mac";

            case 40:
                return "handshake_failure";

            case 42:
                return "bad_certificate";

            case 43:
                return "unsupported_certificate";

            case 44:
                return "certificate_revoked";

            case 45:
                return "certificate_expired";

            case 46:
                return "certificate_unknown";

            case 47:
                return "illegal_parameter";

            case 48:
                return "unknown_ca";

            case 50:
                return "decode_error";

            case 51:
                return "decrypt_error";

            case 70:
                return "protocol_version";

            case 71:
                return "insufficient_security";

            case 80:
                return "internal_error";

            case 109:
                return "missing_extension";

            case 110:
                return "unsupported_extension";

            case 112:
                return "unrecognized_name";

            case 120:
                return "no_application_protocol";

            default:
                return "unknown";
        }
    }

    // A record that is not encrypted (the ClientHello).
    private Void __WritePlainRecord(Int32 type, UInt8[] content)
    {
        UInt8[] record = new UInt8[5 + content.Length];
        record[0] = (UInt8)type;
        record[1] = 3;

        // The version of the record is 1.0 for the first ClientHello (the servers of old read it), 1.2 for the others.
        record[2] = (UInt8)(type == 22 && __transcriptLength == 0 && __send == null && !__tls12 ? 1 : 3);
        record[3] = (UInt8)(content.Length >> 8);
        record[4] = (UInt8)content.Length;
        Bytes.Copy(content, 0, record, 5, content.Length);
        __inner.Write(record, 0, record.Length);
    }

    // A record that is encrypted: the content, its type, no padding.
    private Void __WriteEncryptedRecord(Int32 type, UInt8[] content, Int32 offset, Int32 count)
    {
        UInt8[] plaintext = new UInt8[count + 1];
        Bytes.Copy(content, offset, plaintext, 0, count);
        plaintext[count] = (UInt8)type;

        Int32 total = plaintext.Length + 16;
        UInt8[] header = new UInt8[] { 23, 3, 3, (UInt8)(total >> 8), (UInt8)total };

        UInt8[] sealedData = __send.Seal(header, plaintext);

        UInt8[] record = new UInt8[5 + sealedData.Length];
        Bytes.Copy(header, 0, record, 0, 5);
        Bytes.Copy(sealedData, 0, record, 5, sealedData.Length);
        __inner.Write(record, 0, record.Length);
    }

    // ---- The messages of the handshake

    private static UInt8[] __Message(Int32 type, UInt8[] body)
    {
        TlsWriter w = new TlsWriter();
        w.U8(type);
        w.Vector24(body);
        return w.ToArray();
    }

    // The next message of the handshake (with its header), the records are joined or cut as it is needed.
    private UInt8[] __ReadMessage()
    {
        while (true)
        {
            if (__handshakeBuffer.Length >= 4)
            {
                Int32 length = (__handshakeBuffer[1] << 16) | (__handshakeBuffer[2] << 8) | __handshakeBuffer[3];

                if (__handshakeBuffer.Length >= 4 + length)
                {
                    UInt8[] message = new UInt8[4 + length];
                    Bytes.Copy(__handshakeBuffer, 0, message, 0, 4 + length);

                    UInt8[] rest = new UInt8[__handshakeBuffer.Length - 4 - length];
                    Bytes.Copy(__handshakeBuffer, 4 + length, rest, 0, rest.Length);
                    __handshakeBuffer = rest;
                    return message;
                }
            }

            UInt8[] content;
            Int32 type = __ReadRecord(out content);

            if (type == -1)
                throw new AuthenticationException("The connection was closed during the handshake.");

            if (type == 21)
            {
                __ThrowAlert(content);
            }

            if (type != 22)
                throw new AuthenticationException("A record of the type " + type + " came during the handshake.");

            UInt8[] joined = new UInt8[__handshakeBuffer.Length + content.Length];
            Bytes.Copy(__handshakeBuffer, 0, joined, 0, __handshakeBuffer.Length);
            Bytes.Copy(content, 0, joined, __handshakeBuffer.Length, content.Length);
            __handshakeBuffer = joined;
        }
    }

    // ---- The handshake

    public Void AuthenticateAsClient(String targetHost)
    {
        SslClientAuthenticationOptions options = new SslClientAuthenticationOptions();
        options.TargetHost = targetHost;
        AuthenticateAsClient(options);
    }

    public Void AuthenticateAsClient(SslClientAuthenticationOptions options)
    {
        if (__authenticated)
            throw new InvalidOperationException("The stream is authenticated already.");

        String host = options.TargetHost == null ? "" : options.TargetHost;

        UInt8[] sharedSecret = __HelloExchange(host, options);

        if (__tls12)
        {
            __Tls12Handshake(host, options);
            return;
        }

        // The keys of the handshake.
        String hash = __suite.HashName;
        Int32 hashLength = __suite.HashLength;
        UInt8[] zeros = new UInt8[hashLength];
        UInt8[] emptyHash = HashAlgorithm.Create(hash).ComputeHash(new UInt8[0]);

        UInt8[] earlySecret = Tls13.HkdfExtract(hash, new UInt8[0], zeros);
        UInt8[] derived = Tls13.DeriveSecret(hash, earlySecret, "derived", emptyHash);
        UInt8[] handshakeSecret = Tls13.HkdfExtract(hash, derived, sharedSecret);

        UInt8[] helloHash = __TranscriptHash();
        UInt8[] clientHandshakeSecret = Tls13.DeriveSecret(hash, handshakeSecret, "c hs traffic", helloHash);
        UInt8[] serverHandshakeSecret = Tls13.DeriveSecret(hash, handshakeSecret, "s hs traffic", helloHash);

        __receive = new TlsDirection(__suite, serverHandshakeSecret);
        __send = new TlsDirection(__suite, clientHandshakeSecret);

        // The messages of the server up to its Finished.
        List<X509Certificate2> certificates = new List<X509Certificate2>();
        Boolean certificateRequested = __ServerFlight(serverHandshakeSecret, certificates);
        UInt8[] serverFinishedHash = __TranscriptHash();

        // The certificate: the chain, the name, the callback.
        __CheckCertificate(host, options, certificates);

        // The keys of the application (the transcript is up to the Finished of the server).
        UInt8[] derived2 = Tls13.DeriveSecret(hash, handshakeSecret, "derived", emptyHash);
        UInt8[] masterSecret = Tls13.HkdfExtract(hash, derived2, zeros);
        UInt8[] clientApplicationSecret = Tls13.DeriveSecret(hash, masterSecret, "c ap traffic", serverFinishedHash);
        UInt8[] serverApplicationSecret = Tls13.DeriveSecret(hash, masterSecret, "s ap traffic", serverFinishedHash);

        __ClientFinish(clientHandshakeSecret, certificateRequested);

        __send = new TlsDirection(__suite, clientApplicationSecret);
        __receive = new TlsDirection(__suite, serverApplicationSecret);
        __authenticated = true;
    }

    // ClientHello, ServerHello (and the retry that the server may ask for): the shared secret of the key exchange.
    private UInt8[] __HelloExchange(String host, SslClientAuthenticationOptions options)
    {
        // The key exchanges that are offered: X25519 first, and P-256 when the server asks for it by a retry.
        UInt8[] x25519Private = X25519.GeneratePrivateKey();
        UInt8[] x25519Public = X25519.PublicKey(x25519Private);
        ECDiffieHellman? ecdh = null;

        UInt8[] random = RandomNumberGenerator.GetBytes(32);
        UInt8[] sessionId = RandomNumberGenerator.GetBytes(32);
        __clientRandom = random;

        UInt8[] clientHello = __BuildClientHello(host, options, random, sessionId, 0x001D, x25519Public);
        __WritePlainRecord(22, clientHello);

        // The transcript has the hash of the first ClientHello alone when the server asks for a retry; that is told when the message is read.
        UInt8[] firstHello = clientHello;

        UInt8[] serverHello = __ReadMessage();
        if (serverHello[0] != 2)
            throw new AuthenticationException("The server did not answer with a ServerHello.");

        Int32 group;
        UInt8[] serverShare;

        __ParseServerHello(serverHello, sessionId, out group, out serverShare);

        // TLS 1.2: there is no key share here, the key exchange is made after the messages of the server.
        if (__tls12)
        {
            __Transcript(firstHello);
            __Transcript(serverHello);
            return new UInt8[0];
        }

        // HelloRetryRequest: the server wants another group; the transcript is changed (RFC 8446, 4.4.1).
        if (__isRetry)
        {
            Int32 wanted = __retryGroup;
            if (wanted != 0x0017 && wanted != 0x001D)
                throw new AuthenticationException("The server asked for a group that is not supported (" + wanted + ").");

            UInt8[] hashOfFirst = HashAlgorithm.Create(__suite.HashName).ComputeHash(firstHello);
            __transcriptLength = 0;
            __Transcript(new UInt8[] { 254, 0, 0, (UInt8)hashOfFirst.Length });
            __Transcript(hashOfFirst);
            __Transcript(serverHello);

            UInt8[] share;
            if (wanted == 0x0017)
            {
                ecdh = ECDiffieHellman.Create(ECCurve.nistP256);
                share = ecdh.ExportPublicPoint();
            }
            else
            {
                share = x25519Public;
            }

            clientHello = __BuildClientHello(host, options, random, sessionId, wanted, share);
            __WritePlainRecord(22, clientHello);
            __Transcript(clientHello);

            serverHello = __ReadMessage();
            if (serverHello[0] != 2)
                throw new AuthenticationException("The server did not answer with a ServerHello.");

            __isRetry = false;
            __ParseServerHello(serverHello, sessionId, out group, out serverShare);

            if (__isRetry)
                throw new AuthenticationException("The server asked for a second retry.");
        }
        else
        {
            __Transcript(firstHello);
        }

        __Transcript(serverHello);

        if (group == 0x001D)
            return X25519.SharedSecret(x25519Private, serverShare);

        if (group == 0x0017 && ecdh != null)
            return ecdh.DeriveRawSecretAgreement(serverShare);

        throw new AuthenticationException("The server chose a key exchange that was not offered.");
    }

    // EncryptedExtensions, (CertificateRequest), Certificate, CertificateVerify, Finished: the certificates are in the list; the result tells
    // whether the server asked for a certificate.
    private Boolean __ServerFlight(UInt8[] serverHandshakeSecret, List<X509Certificate2> certificates)
    {
        String hash = __suite.HashName;
        Boolean gotExtensions = false, gotCertificate = false, gotVerify = false;
        Boolean certificateRequested = false;

        while (true)
        {
            UInt8[] message = __ReadMessage();
            Int32 type = message[0];
            UInt8[] body = new UInt8[message.Length - 4];
            Bytes.Copy(message, 4, body, 0, body.Length);

            if (type == 8)
            {
                __ParseEncryptedExtensions(body);
                gotExtensions = true;
                __Transcript(message);
            }
            else if (type == 13)
            {
                certificateRequested = true;
                __Transcript(message);
            }
            else if (type == 11)
            {
                if (!gotExtensions)
                    throw new AuthenticationException("The Certificate came before the EncryptedExtensions.");

                __ParseCertificates(body, certificates);
                gotCertificate = true;
                __Transcript(message);
            }
            else if (type == 15)
            {
                if (!gotCertificate || certificates.Count == 0)
                    throw new AuthenticationException("The server gave no certificate.");

                __VerifyCertificateVerify(body, certificates[0], __TranscriptHash());
                gotVerify = true;
                __Transcript(message);
            }
            else if (type == 20)
            {
                if (!gotVerify)
                    throw new AuthenticationException("The server did not prove that it has the key of its certificate.");

                // The Finished of the server is the HMAC of the transcript before it.
                UInt8[] finishedKey = Tls13.ExpandLabel(hash, serverHandshakeSecret, "finished", new UInt8[0], __suite.HashLength);
                UInt8[] expected = new HMAC(hash, finishedKey).ComputeHash(__TranscriptHash());

                if (!CryptographicOperations.FixedTimeEquals(expected, body))
                    throw new AuthenticationException("The Finished of the server is not the right one.");

                __Transcript(message);
                return certificateRequested;
            }
            else
            {
                throw new AuthenticationException("A message of the type " + type + " came in the handshake.");
            }
        }
    }

    private Void __ParseCertificates(UInt8[] body, List<X509Certificate2> certificates)
    {
        TlsReader reader = new TlsReader(body);
        reader.Vector8();
        TlsReader list = new TlsReader(reader.Vector24());

        while (list.Remaining > 0)
        {
            UInt8[] der = list.Vector24();
            list.Vector16();

            try
            {
                certificates.Add(new X509Certificate2(der));
            }
            catch (CryptographicException)
            {
                throw new AuthenticationException("The certificate of the server cannot be read.");
            }
        }
    }

    // The Finished of the client, with the keys of the handshake (a server that asked for a certificate gets an empty one before it).
    private Void __ClientFinish(UInt8[] clientHandshakeSecret, Boolean certificateRequested)
    {
        String hash = __suite.HashName;

        if (certificateRequested)
        {
            TlsWriter empty = new TlsWriter();
            empty.Vector8(new UInt8[0]);
            empty.Vector24(new UInt8[0]);
            UInt8[] certificateMessage = __Message(11, empty.ToArray());
            __Transcript(certificateMessage);
            __WriteEncryptedRecord(22, certificateMessage, 0, certificateMessage.Length);
        }

        UInt8[] clientFinishedKey = Tls13.ExpandLabel(hash, clientHandshakeSecret, "finished", new UInt8[0], __suite.HashLength);
        UInt8[] verifyData = new HMAC(hash, clientFinishedKey).ComputeHash(__TranscriptHash());
        UInt8[] finished = __Message(20, verifyData);
        __WriteEncryptedRecord(22, finished, 0, finished.Length);
        __Transcript(finished);
    }

    private Boolean __isRetry;
    private Int32 __retryGroup;

    private UInt8[] __BuildClientHello(String host, SslClientAuthenticationOptions options, UInt8[] random, UInt8[] sessionId, Int32 group, UInt8[] keyShare)
    {
        TlsWriter w = new TlsWriter();
        w.U16(0x0303);
        w.Raw(random);
        w.Vector8(sessionId);

        // The suites: those of TLS 1.3 (AES-128-GCM, ChaCha20-Poly1305, AES-256-GCM), then those of TLS 1.2.
        Int32[] suites = new Int32[] { 0x1301, 0x1303, 0x1302, 0xC02B, 0xC02F, 0xCCA9, 0xCCA8, 0xC02C, 0xC030 };
        w.U16(suites.Length * 2);
        for (Int32 i = 0; i < suites.Length; i++)
            w.U16(suites[i]);

        w.Vector8(new UInt8[] { 0 });

        TlsWriter ext = new TlsWriter();

        // server_name: not for an address.
        if (host.Length > 0 && !__IsAddress(host))
        {
            TlsWriter name = new TlsWriter();
            name.U8(0);
            name.Vector16(Encoding.UTF8.GetBytes(host));

            TlsWriter list = new TlsWriter();
            list.Vector16(name.ToArray());

            ext.U16(0);
            ext.Vector16(list.ToArray());
        }

        // supported_groups: x25519, secp256r1, secp384r1.
        ext.U16(10);
        ext.U16(8);
        ext.U16(6);
        ext.U16(0x001D);
        ext.U16(0x0017);
        ext.U16(0x0018);

        // ec_point_formats (for TLS 1.2): the points are not compressed.
        ext.U16(11);
        ext.U16(2);
        ext.U8(1);
        ext.U8(0);

        // extended_master_secret (TLS 1.2).
        ext.U16(23);
        ext.U16(0);

        // signature_algorithms.
        Int32[] algorithms = new Int32[] { 0x0403, 0x0503, 0x0603, 0x0804, 0x0805, 0x0806, 0x0401, 0x0501, 0x0601 };
        ext.U16(13);
        ext.U16(2 + algorithms.Length * 2);
        ext.U16(algorithms.Length * 2);
        for (Int32 i = 0; i < algorithms.Length; i++)
            ext.U16(algorithms[i]);

        // supported_versions: TLS 1.3, and 1.2.
        ext.U16(43);
        ext.U16(5);
        ext.U8(4);
        ext.U16(0x0304);
        ext.U16(0x0303);

        // key_share.
        TlsWriter entry = new TlsWriter();
        entry.U16(group);
        entry.Vector16(keyShare);

        ext.U16(51);
        ext.U16(2 + entry.Length);
        ext.U16(entry.Length);
        ext.Raw(entry.ToArray());

        // application_layer_protocol_negotiation.
        if (options.ApplicationProtocols != null && options.ApplicationProtocols.Count > 0)
        {
            TlsWriter protocols = new TlsWriter();
            for (Int32 i = 0; i < options.ApplicationProtocols.Count; i++)
                protocols.Vector8(Encoding.UTF8.GetBytes(options.ApplicationProtocols[i]));

            ext.U16(16);
            ext.U16(2 + protocols.Length);
            ext.U16(protocols.Length);
            ext.Raw(protocols.ToArray());
        }

        w.Vector16(ext.ToArray());
        return __Message(1, w.ToArray());
    }

    private static Boolean __IsAddress(String host)
    {
        if (host.IndexOf(':') >= 0)
            return true;

        String[] parts = host.Split('.');
        if (parts.Length != 4)
            return false;

        for (Int32 i = 0; i < 4; i++)
        {
            Int32 v;
            if (!Int32.TryParse(parts[i], out v))
                return false;
        }

        return true;
    }

    // ServerHello: the suite, the extensions (supported_versions, key_share). The retry request has the same layout and a special random.
    private Void __ParseServerHello(UInt8[] message, UInt8[] sessionId, out Int32 group, out UInt8[] keyShare)
    {
        UInt8[] body = new UInt8[message.Length - 4];
        Bytes.Copy(message, 4, body, 0, body.Length);

        TlsReader r = new TlsReader(body);
        r.U16();
        UInt8[] random = r.Bytes(32);
        UInt8[] echoed = r.Vector8();
        Int32 suiteId = r.U16();
        Int32 compression = r.U8();
        TlsReader extensions = new TlsReader(r.Vector16());

        if (compression != 0)
            throw new AuthenticationException("The server chose a compression.");

        TlsSuite? suite = TlsSuite.ById(suiteId);
        if (suite == null)
            throw new AuthenticationException("The server chose a cipher suite that was not offered (" + suiteId + ").");

        if (__suite != null && __suite.Id != suite.Id)
            throw new AuthenticationException("The server changed the cipher suite after the retry.");

        __suite = suite;
        __serverRandom = random;

        __isRetry = Convert.ToHexString(random) == "CF21AD74E59A6111BE1D8C021E65B891C2A211167ABB8C5E079E09E2C8A8339C";

        group = 0;
        keyShare = new UInt8[0];
        Boolean version13 = false;

        while (extensions.Remaining > 0)
        {
            Int32 type = extensions.U16();
            TlsReader data = new TlsReader(extensions.Vector16());

            if (type == 43)
            {
                version13 = data.U16() == 0x0304;
            }
            else if (type == 51)
            {
                group = data.U16();

                if (__isRetry)
                    __retryGroup = group;
                else
                    keyShare = data.Vector16();
            }
            else if (type == 23)
            {
                __extendedMasterSecret = true;
            }
        }

        // TLS 1.3 repeats the session id of the client (TLS 1.2 gives its own).
        if (version13 && !CryptographicOperations.FixedTimeEquals(echoed, sessionId))
            throw new AuthenticationException("The server did not repeat the session id.");

        if (!version13)
        {
            // A server that chose a suite of TLS 1.2 answers without the extension: the handshake goes on as TLS 1.2.
            if (!suite.IsTls12)
                throw new AuthenticationException("The server does not speak TLS 1.3.");

            __tls12 = true;
        }
        else if (suite.IsTls12)
        {
            throw new AuthenticationException("The server chose a suite of TLS 1.2 for TLS 1.3.");
        }
    }

    private Void __ParseEncryptedExtensions(UInt8[] body)
    {
        TlsReader extensions = new TlsReader(new TlsReader(body).Vector16());

        while (extensions.Remaining > 0)
        {
            Int32 type = extensions.U16();
            TlsReader data = new TlsReader(extensions.Vector16());

            // ALPN: the list has one name.
            if (type == 16)
            {
                TlsReader list = new TlsReader(data.Vector16());
                if (list.Remaining > 0)
                    __protocol = Encoding.UTF8.GetString(list.Vector8());
            }
        }
    }

    // The signature of the server: the 64 spaces, the context, a zero, and the hash of the transcript up to the Certificate.
    private Void __VerifyCertificateVerify(UInt8[] body, X509Certificate2 leaf, UInt8[] transcriptHash)
    {
        TlsReader r = new TlsReader(body);
        Int32 algorithm = r.U16();
        UInt8[] signature = r.Vector16();

        UInt8[] context = Encoding.UTF8.GetBytes("TLS 1.3, server CertificateVerify");
        UInt8[] signed = new UInt8[64 + context.Length + 1 + transcriptHash.Length];
        for (Int32 i = 0; i < 64; i++)
            signed[i] = 0x20;

        Bytes.Copy(context, 0, signed, 64, context.Length);
        signed[64 + context.Length] = 0;
        Bytes.Copy(transcriptHash, 0, signed, 64 + context.Length + 1, transcriptHash.Length);

        Boolean good = false;

        switch (algorithm)
        {
            case 0x0403:
            case 0x0503:
            case 0x0603:
            {
                ECDsa? ecdsa = leaf.GetECDsaPublicKey();
                if (ecdsa == null)
                    throw new AuthenticationException("The key of the certificate is not an EC key.");

                HashAlgorithmName name = algorithm == 0x0403 ? HashAlgorithmName.SHA256 : algorithm == 0x0503 ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA512;
                good = ecdsa.VerifyData(signed, signature, name, DSASignatureFormat.Rfc3279DerSequence);
            }
                break;

            case 0x0804:
            case 0x0805:
            case 0x0806:
            {
                RSA? rsa = leaf.GetRSAPublicKey();
                if (rsa == null)
                    throw new AuthenticationException("The key of the certificate is not an RSA key.");

                HashAlgorithmName name = algorithm == 0x0804 ? HashAlgorithmName.SHA256 : algorithm == 0x0805 ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA512;
                good = rsa.VerifyData(signed, signature, name, RSASignaturePadding.Pss);
            }
                break;

            default:
                throw new AuthenticationException("The server signed with an algorithm that is not supported (" + algorithm + ").");
        }

        if (!good)
            throw new AuthenticationException("The signature of the server (CertificateVerify) is not valid.");
    }

    private Void __CheckCertificate(String host, SslClientAuthenticationOptions options, List<X509Certificate2> certificates)
    {
        X509Certificate2 leaf = certificates[0];
        __remoteCertificate = leaf;

        SslPolicyErrors errors = SslPolicyErrors.None;

        X509Chain chain = new X509Chain();
        for (Int32 i = 1; i < certificates.Count; i++)
            chain.ExtraStore.Add(certificates[i]);

        if (options.TrustedRoots != null)
            chain.TrustedRoots = options.TrustedRoots;

        if (options.VerificationTime != null)
            chain.VerificationTime = options.VerificationTime.Value;

        if (!chain.Build(leaf))
            errors = errors | SslPolicyErrors.RemoteCertificateChainErrors;

        if (host.Length > 0 && !leaf.MatchesHostname(host))
            errors = errors | SslPolicyErrors.RemoteCertificateNameMismatch;

        Func<Boolean, Object, X509Certificate2, X509Chain, SslPolicyErrors>? callback = __callback;
        if (options.RemoteCertificateValidationCallback.HasValue)
            callback = options.RemoteCertificateValidationCallback;

        if (callback.HasValue)
        {
            Func<Boolean, Object, X509Certificate2, X509Chain, SslPolicyErrors> decide = callback.Value;

            if (!decide(this, leaf, chain, errors))
                throw new AuthenticationException("The certificate of the server was refused by the callback (" + (Int32)errors + ").");

            return;
        }

        if (errors != SslPolicyErrors.None)
        {
            String detail = "";
            for (Int32 i = 0; i < chain.ChainStatus.Count; i++)
                detail += " " + chain.ChainStatus[i].StatusInformation;

            throw new AuthenticationException("The certificate of the server is not valid (" + (Int32)errors + ")." + detail);
        }
    }

    // ---- TLS 1.2 (the client side: ECDHE with AES-GCM or ChaCha20-Poly1305, the extended master secret)

    private Boolean __tls12;
    private UInt8[] __clientRandom = new UInt8[0];
    private UInt8[] __serverRandom = new UInt8[0];
    private Boolean __extendedMasterSecret;
    private Tls12Direction? __send12;
    private Tls12Direction? __receive12;

    // P_hash (RFC 5246, 5): the bytes that the secret, the label and the seed make.
    private static UInt8[] __Prf(String hashName, UInt8[] secret, String label, UInt8[] seed, Int32 length)
    {
        UInt8[] labelBytes = Encoding.UTF8.GetBytes(label);
        UInt8[] labelSeed = new UInt8[labelBytes.Length + seed.Length];
        Bytes.Copy(labelBytes, 0, labelSeed, 0, labelBytes.Length);
        Bytes.Copy(seed, 0, labelSeed, labelBytes.Length, seed.Length);

        HMAC hmac = new HMAC(hashName, secret);
        UInt8[] result = new UInt8[length];
        UInt8[] a = labelSeed;
        Int32 done = 0;

        while (done < length)
        {
            a = hmac.ComputeHash(a);

            UInt8[] input = new UInt8[a.Length + labelSeed.Length];
            Bytes.Copy(a, 0, input, 0, a.Length);
            Bytes.Copy(labelSeed, 0, input, a.Length, labelSeed.Length);
            UInt8[] block = hmac.ComputeHash(input);

            Int32 n = block.Length < length - done ? block.Length : length - done;
            Bytes.Copy(block, 0, result, done, n);
            done += n;
        }

        return result;
    }

    private static UInt8[] __Concat(UInt8[] first, UInt8[] second)
    {
        UInt8[] result = new UInt8[first.Length + second.Length];
        Bytes.Copy(first, 0, result, 0, first.Length);
        Bytes.Copy(second, 0, result, first.Length, second.Length);
        return result;
    }

    private Void __Tls12Handshake(String host, SslClientAuthenticationOptions options)
    {
        String hash = __suite.HashName;

        // The messages of the server up to ServerHelloDone.
        List<X509Certificate2> certificates = new List<X509Certificate2>();
        UInt8[]? keyExchange = null;

        while (true)
        {
            UInt8[] message = __ReadMessage();
            Int32 type = message[0];
            UInt8[] body = new UInt8[message.Length - 4];
            Bytes.Copy(message, 4, body, 0, body.Length);
            __Transcript(message);

            if (type == 11)
            {
                TlsReader list = new TlsReader(new TlsReader(body).Vector24());
                while (list.Remaining > 0)
                {
                    try
                    {
                        certificates.Add(new X509Certificate2(list.Vector24()));
                    }
                    catch (CryptographicException)
                    {
                        throw new AuthenticationException("The certificate of the server cannot be read.");
                    }
                }
            }
            else if (type == 12)
            {
                keyExchange = body;
            }
            else if (type == 14)
            {
                break;
            }
            else if (type != 13 && type != 22)
            {
                throw new AuthenticationException("A message of the type " + type + " came in the handshake.");
            }
        }

        if (certificates.Count == 0 || keyExchange == null)
            throw new AuthenticationException("The server gave no certificate or no key exchange.");

        __CheckCertificate(host, options, certificates);

        // ServerKeyExchange: the curve, the point of the server, and the signature of them with the key of the certificate.
        TlsReader ske = new TlsReader(keyExchange);
        if (ske.U8() != 3)
            throw new AuthenticationException("The server uses a key exchange that is not supported.");

        Int32 curve = ske.U16();
        UInt8[] serverPoint = ske.Vector8();
        Int32 algorithm = ske.U16();
        UInt8[] signature = ske.Vector16();

        UInt8[] parameters = new UInt8[4 + serverPoint.Length];
        parameters[0] = 3;
        parameters[1] = (UInt8)(curve >> 8);
        parameters[2] = (UInt8)curve;
        parameters[3] = (UInt8)serverPoint.Length;
        Bytes.Copy(serverPoint, 0, parameters, 4, serverPoint.Length);

        UInt8[] signed = __Concat(__Concat(__clientRandom, __serverRandom), parameters);
        __VerifyKeyExchangeSignature(certificates[0], algorithm, signed, signature);

        // The key of the client and the shared secret.
        UInt8[] clientPoint;
        UInt8[] preMaster;

        if (curve == 0x001D)
        {
            UInt8[] privateKey = X25519.GeneratePrivateKey();
            clientPoint = X25519.PublicKey(privateKey);
            preMaster = X25519.SharedSecret(privateKey, serverPoint);
        }
        else if (curve == 0x0017 || curve == 0x0018)
        {
            ECDiffieHellman ecdh = ECDiffieHellman.Create(curve == 0x0017 ? ECCurve.nistP256 : ECCurve.nistP384);
            clientPoint = ecdh.ExportPublicPoint();
            preMaster = ecdh.DeriveRawSecretAgreement(serverPoint);
        }
        else
        {
            throw new AuthenticationException("The server chose a curve that is not supported (" + curve + ").");
        }

        TlsWriter exchange = new TlsWriter();
        exchange.Vector8(clientPoint);
        UInt8[] clientKeyExchange = __Message(16, exchange.ToArray());
        __Transcript(clientKeyExchange);
        __WritePlainRecord(22, clientKeyExchange);

        // The master secret: of the hash of the handshake when the server accepted the extended one.
        UInt8[] master;
        if (__extendedMasterSecret)
            master = __Prf(hash, preMaster, "extended master secret", __TranscriptHash(), 48);
        else
            master = __Prf(hash, preMaster, "master secret", __Concat(__clientRandom, __serverRandom), 48);

        // The keys: client key, server key, client iv, server iv.
        Int32 keyLength = __suite.KeyLength;
        Int32 ivLength = __suite.IsChaCha ? 12 : 4;
        UInt8[] block = __Prf(hash, master, "key expansion", __Concat(__serverRandom, __clientRandom), 2 * keyLength + 2 * ivLength);

        UInt8[] clientKey = new UInt8[keyLength], serverKey = new UInt8[keyLength];
        UInt8[] clientIv = new UInt8[ivLength], serverIv = new UInt8[ivLength];
        Bytes.Copy(block, 0, clientKey, 0, keyLength);
        Bytes.Copy(block, keyLength, serverKey, 0, keyLength);
        Bytes.Copy(block, 2 * keyLength, clientIv, 0, ivLength);
        Bytes.Copy(block, 2 * keyLength + ivLength, serverIv, 0, ivLength);

        // ChangeCipherSpec, then the Finished of the client with the new keys.
        __WritePlainRecord(20, new UInt8[] { 1 });

        __send12 = new Tls12Direction(__suite.IsChaCha, clientKey, clientIv);
        __receive12 = new Tls12Direction(__suite.IsChaCha, serverKey, serverIv);

        UInt8[] clientVerify = __Prf(hash, master, "client finished", __TranscriptHash(), 12);
        UInt8[] clientFinished = __Message(20, clientVerify);
        __Transcript(clientFinished);
        __WriteEncryptedRecord12(22, clientFinished, 0, clientFinished.Length);

        // The Finished of the server (its ChangeCipherSpec is not given by the reading of the records).
        UInt8[] serverFinished = __ReadMessage();
        if (serverFinished[0] != 20)
            throw new AuthenticationException("The server did not end the handshake with a Finished.");

        UInt8[] expected = __Prf(hash, master, "server finished", __TranscriptHash(), 12);
        UInt8[] received = new UInt8[serverFinished.Length - 4];
        Bytes.Copy(serverFinished, 4, received, 0, received.Length);

        if (!CryptographicOperations.FixedTimeEquals(expected, received))
            throw new AuthenticationException("The Finished of the server is not the right one.");

        __authenticated = true;
    }

    private Void __VerifyKeyExchangeSignature(X509Certificate2 leaf, Int32 algorithm, UInt8[] signed, UInt8[] signature)
    {
        Boolean good = false;

        switch (algorithm)
        {
            case 0x0401:
            case 0x0501:
            case 0x0601:
            case 0x0804:
            case 0x0805:
            case 0x0806:
            {
                RSA? rsa = leaf.GetRSAPublicKey();
                if (rsa == null)
                    throw new AuthenticationException("The key of the certificate is not an RSA key.");

                // 0x04xx, 0x05xx, 0x06xx: PKCS#1 with SHA-256, 384, 512 (the first byte is the hash); 0x0804, 0x0805, 0x0806: PSS (the second byte).
                Boolean pss = (algorithm >> 8) == 0x08;
                Int32 which = pss ? algorithm & 0xFF : algorithm >> 8;
                HashAlgorithmName name = which == 0x04 ? HashAlgorithmName.SHA256 : which == 0x05 ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA512;
                RSASignaturePadding padding = pss ? RSASignaturePadding.Pss : RSASignaturePadding.Pkcs1;
                good = rsa.VerifyData(signed, signature, name, padding);
            }
                break;

            case 0x0403:
            case 0x0503:
            case 0x0603:
            {
                ECDsa? ecdsa = leaf.GetECDsaPublicKey();
                if (ecdsa == null)
                    throw new AuthenticationException("The key of the certificate is not an EC key.");

                HashAlgorithmName name = algorithm == 0x0403 ? HashAlgorithmName.SHA256 : algorithm == 0x0503 ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA512;
                good = ecdsa.VerifyData(signed, signature, name, DSASignatureFormat.Rfc3279DerSequence);
            }
                break;

            default:
                throw new AuthenticationException("The server signed with an algorithm that is not supported (" + algorithm + ").");
        }

        if (!good)
            throw new AuthenticationException("The signature of the key exchange of the server is not valid.");
    }

    // A record of TLS 1.2 that is encrypted: the type is the one of the content (it is in the header).
    private Void __WriteEncryptedRecord12(Int32 type, UInt8[] content, Int32 offset, Int32 count)
    {
        UInt8[] plaintext = new UInt8[count];
        Bytes.Copy(content, offset, plaintext, 0, count);

        UInt8[] fragment = __send12.Seal(type, plaintext);

        UInt8[] record = new UInt8[5 + fragment.Length];
        record[0] = (UInt8)type;
        record[1] = 3;
        record[2] = 3;
        record[3] = (UInt8)(fragment.Length >> 8);
        record[4] = (UInt8)fragment.Length;
        Bytes.Copy(fragment, 0, record, 5, fragment.Length);
        __inner.Write(record, 0, record.Length);
    }

    // ---- The server side

    // The server of TLS 1.3: the certificate (with its private key; the certificates after it, up to the root, are in `chain`) is the proof of the
    // identity. The client does not give a certificate.
    public Void AuthenticateAsServer(X509Certificate2 serverCertificate)
    {
        AuthenticateAsServer(serverCertificate, null, null);
    }

    public Void AuthenticateAsServer(X509Certificate2 serverCertificate, X509Certificate2Collection? chain, List<String>? applicationProtocols)
    {
        if (__authenticated)
            throw new InvalidOperationException("The stream is authenticated already.");

        if (!serverCertificate.HasPrivateKey)
            throw new AuthenticationException("The certificate of the server has no private key.");

        // ClientHello.
        UInt8[] clientHello = __ReadMessage();
        if (clientHello[0] != 1)
            throw new AuthenticationException("The client did not start with a ClientHello.");

        UInt8[] helloBody = new UInt8[clientHello.Length - 4];
        Bytes.Copy(clientHello, 4, helloBody, 0, helloBody.Length);

        TlsReader r = new TlsReader(helloBody);
        r.U16();
        r.Bytes(32);
        UInt8[] sessionId = r.Vector8();
        TlsReader suites = new TlsReader(r.Vector16());
        r.Vector8();
        TlsReader extensions = new TlsReader(r.Vector16());

        List<Int32> offered = new List<Int32>();
        while (suites.Remaining > 0)
            offered.Add(suites.U16());

        Boolean tls13 = false;
        Int32 group = 0;
        UInt8[] clientShare = new UInt8[0];
        List<Int32> signatureAlgorithms = new List<Int32>();
        List<String> clientProtocols = new List<String>();

        while (extensions.Remaining > 0)
        {
            Int32 type = extensions.U16();
            TlsReader data = new TlsReader(extensions.Vector16());

            if (type == 43)
            {
                TlsReader versions = new TlsReader(data.Vector8());
                while (versions.Remaining > 0)
                {
                    if (versions.U16() == 0x0304)
                        tls13 = true;
                }
            }
            else if (type == 51)
            {
                TlsReader shares = new TlsReader(data.Vector16());
                while (shares.Remaining > 0)
                {
                    Int32 g = shares.U16();
                    UInt8[] key = shares.Vector16();

                    // X25519 is preferred to P-256.
                    if ((g == 0x001D && group != 0x001D) || (g == 0x0017 && group == 0))
                    {
                        group = g;
                        clientShare = key;
                    }
                }
            }
            else if (type == 13)
            {
                TlsReader list = new TlsReader(data.Vector16());
                while (list.Remaining > 0)
                    signatureAlgorithms.Add(list.U16());
            }
            else if (type == 16)
            {
                TlsReader list = new TlsReader(data.Vector16());
                while (list.Remaining > 0)
                    clientProtocols.Add(Encoding.UTF8.GetString(list.Vector8()));
            }
        }

        if (!tls13)
            throw new AuthenticationException("The client does not speak TLS 1.3.");

        if (group == 0)
            throw new AuthenticationException("The client offered no key exchange that is supported.");

        Int32[] preference = new Int32[] { 0x1301, 0x1303, 0x1302 };
        TlsSuite? chosen = null;
        for (Int32 i = 0; i < preference.Length && chosen == null; i++)
        {
            if (offered.Contains(preference[i]))
                chosen = TlsSuite.ById(preference[i]);
        }

        if (chosen == null)
            throw new AuthenticationException("The client offered no cipher suite that is supported.");

        __suite = chosen;
        __Transcript(clientHello);

        // The key exchange.
        UInt8[] myShare;
        UInt8[] sharedSecret;
        if (group == 0x001D)
        {
            UInt8[] privateKey = X25519.GeneratePrivateKey();
            myShare = X25519.PublicKey(privateKey);
            sharedSecret = X25519.SharedSecret(privateKey, clientShare);
        }
        else
        {
            ECDiffieHellman ecdh = ECDiffieHellman.Create(ECCurve.nistP256);
            myShare = ecdh.ExportPublicPoint();
            sharedSecret = ecdh.DeriveRawSecretAgreement(clientShare);
        }

        // ServerHello.
        TlsWriter hello = new TlsWriter();
        hello.U16(0x0303);
        hello.Raw(RandomNumberGenerator.GetBytes(32));
        hello.Vector8(sessionId);
        hello.U16(chosen.Id);
        hello.U8(0);

        TlsWriter helloExtensions = new TlsWriter();
        helloExtensions.U16(43);
        helloExtensions.U16(2);
        helloExtensions.U16(0x0304);

        TlsWriter entry = new TlsWriter();
        entry.U16(group);
        entry.Vector16(myShare);
        helloExtensions.U16(51);
        helloExtensions.Vector16(entry.ToArray());

        hello.Vector16(helloExtensions.ToArray());
        UInt8[] serverHello = __Message(2, hello.ToArray());
        __WritePlainRecord(22, serverHello);
        __Transcript(serverHello);

        // The keys of the handshake.
        String hash = chosen.HashName;
        Int32 hashLength = chosen.HashLength;
        UInt8[] zeros = new UInt8[hashLength];
        UInt8[] emptyHash = HashAlgorithm.Create(hash).ComputeHash(new UInt8[0]);
        UInt8[] earlySecret = Tls13.HkdfExtract(hash, new UInt8[0], zeros);
        UInt8[] derived = Tls13.DeriveSecret(hash, earlySecret, "derived", emptyHash);
        UInt8[] handshakeSecret = Tls13.HkdfExtract(hash, derived, sharedSecret);

        UInt8[] helloHash = __TranscriptHash();
        UInt8[] clientHandshakeSecret = Tls13.DeriveSecret(hash, handshakeSecret, "c hs traffic", helloHash);
        UInt8[] serverHandshakeSecret = Tls13.DeriveSecret(hash, handshakeSecret, "s hs traffic", helloHash);

        __send = new TlsDirection(chosen, serverHandshakeSecret);
        __receive = new TlsDirection(chosen, clientHandshakeSecret);

        // EncryptedExtensions: the protocol of the application that both sides have.
        TlsWriter encrypted = new TlsWriter();
        TlsWriter encryptedExtensions = new TlsWriter();

        if (applicationProtocols != null)
        {
            for (Int32 i = 0; i < applicationProtocols.Count; i++)
            {
                if (clientProtocols.Contains(applicationProtocols[i]))
                {
                    __protocol = applicationProtocols[i];

                    TlsWriter name = new TlsWriter();
                    name.Vector8(Encoding.UTF8.GetBytes(__protocol));
                    TlsWriter list = new TlsWriter();
                    list.Vector16(name.ToArray());

                    encryptedExtensions.U16(16);
                    encryptedExtensions.Vector16(list.ToArray());
                    break;
                }
            }
        }

        encrypted.Vector16(encryptedExtensions.ToArray());
        __SendHandshake(__Message(8, encrypted.ToArray()));

        // Certificate: the certificate, and the ones of the chain.
        TlsWriter certificates = new TlsWriter();
        certificates.Vector8(new UInt8[0]);

        TlsWriter list2 = new TlsWriter();
        list2.Vector24(serverCertificate.RawData);
        list2.Vector16(new UInt8[0]);

        if (chain != null)
        {
            for (Int32 i = 0; i < chain.Count; i++)
            {
                list2.Vector24(chain[i].RawData);
                list2.Vector16(new UInt8[0]);
            }
        }

        certificates.Vector24(list2.ToArray());
        __SendHandshake(__Message(11, certificates.ToArray()));

        // CertificateVerify: the signature of the transcript with the key of the certificate.
        __SendCertificateVerify(serverCertificate, signatureAlgorithms);

        // Finished.
        UInt8[] finishedKey = Tls13.ExpandLabel(hash, serverHandshakeSecret, "finished", new UInt8[0], hashLength);
        UInt8[] verifyData = new HMAC(hash, finishedKey).ComputeHash(__TranscriptHash());
        __SendHandshake(__Message(20, verifyData));
        UInt8[] serverFinishedHash = __TranscriptHash();

        // The keys of the application.
        UInt8[] derived2 = Tls13.DeriveSecret(hash, handshakeSecret, "derived", emptyHash);
        UInt8[] masterSecret = Tls13.HkdfExtract(hash, derived2, zeros);
        UInt8[] clientApplicationSecret = Tls13.DeriveSecret(hash, masterSecret, "c ap traffic", serverFinishedHash);
        UInt8[] serverApplicationSecret = Tls13.DeriveSecret(hash, masterSecret, "s ap traffic", serverFinishedHash);

        // The Finished of the client.
        UInt8[] clientFinished = __ReadMessage();
        if (clientFinished[0] != 20)
            throw new AuthenticationException("The client did not end the handshake with a Finished.");

        UInt8[] clientKey = Tls13.ExpandLabel(hash, clientHandshakeSecret, "finished", new UInt8[0], hashLength);
        UInt8[] expected = new HMAC(hash, clientKey).ComputeHash(__TranscriptHash());
        UInt8[] received = new UInt8[clientFinished.Length - 4];
        Bytes.Copy(clientFinished, 4, received, 0, received.Length);

        if (!CryptographicOperations.FixedTimeEquals(expected, received))
            throw new AuthenticationException("The Finished of the client is not the right one.");

        __Transcript(clientFinished);

        __send = new TlsDirection(chosen, serverApplicationSecret);
        __receive = new TlsDirection(chosen, clientApplicationSecret);
        __remoteCertificate = null;
        __authenticated = true;
    }

    // A message of the handshake of the server: it goes in the transcript and in an encrypted record.
    private Void __SendHandshake(UInt8[] message)
    {
        __Transcript(message);
        __WriteEncryptedRecord(22, message, 0, message.Length);
    }

    private Void __SendCertificateVerify(X509Certificate2 certificate, List<Int32> accepted)
    {
        UInt8[] context = Encoding.UTF8.GetBytes("TLS 1.3, server CertificateVerify");
        UInt8[] transcriptHash = __TranscriptHash();
        UInt8[] signed = new UInt8[64 + context.Length + 1 + transcriptHash.Length];
        for (Int32 i = 0; i < 64; i++)
            signed[i] = 0x20;

        Bytes.Copy(context, 0, signed, 64, context.Length);
        Bytes.Copy(transcriptHash, 0, signed, 64 + context.Length + 1, transcriptHash.Length);

        Int32 algorithm;
        UInt8[] signature;

        RSA? rsa = certificate.GetRSAPrivateKey();
        if (rsa != null)
        {
            algorithm = 0x0804;
            if (!accepted.Contains(0x0804))
                throw new AuthenticationException("The client does not accept RSA-PSS signatures.");

            signature = rsa.SignData(signed, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        }
        else
        {
            ECDsa? ecdsa = certificate.GetECDsaPrivateKey();
            if (ecdsa == null)
                throw new AuthenticationException("The key of the certificate is not supported.");

            Boolean p384 = ecdsa.KeySize == 384;
            algorithm = p384 ? 0x0503 : 0x0403;
            if (!accepted.Contains(algorithm))
                throw new AuthenticationException("The client does not accept the signature of the key of the certificate.");

            signature = ecdsa.SignData(signed, p384 ? HashAlgorithmName.SHA384 : HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }

        TlsWriter w = new TlsWriter();
        w.U16(algorithm);
        w.Vector16(signature);
        __SendHandshake(__Message(15, w.ToArray()));
    }

    // ---- The data of the application

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (!__authenticated)
            throw new InvalidOperationException("The stream is not authenticated.");

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        if (count == 0)
            return 0;

        while (__applicationPosition >= __application.Length)
        {
            if (__eof || __closed)
                return 0;

            __ReceiveApplicationRecord();
        }

        Int32 n = __application.Length - __applicationPosition;
        if (n > count)
            n = count;

        Bytes.Copy(__application, __applicationPosition, buffer, offset, n);
        __applicationPosition += n;
        return n;
    }

    // The next record that has data of the application (the records of the handshake that come after it are made, the alerts end the stream).
    private Void __ReceiveApplicationRecord()
    {
        UInt8[] content;
        Int32 type = __ReadRecord(out content);

        if (type == -1)
        {
            __eof = true;
        }
        else if (type == 23)
        {
            __application = content;
            __applicationPosition = 0;
        }
        else if (type == 21)
        {
            Int32 description = content.Length > 1 ? content[1] : 0;
            if (description == 0)
            {
                __eof = true;
                return;
            }

            throw new AuthenticationException("The server sent the alert " + description + " of TLS (" + __AlertName(description) + ").");
        }
        else if (type == 22)
        {
            __PostHandshake(content);
        }
        else
        {
            throw new AuthenticationException("A record of the type " + type + " came.");
        }
    }

    // The messages after the handshake: the tickets (ignored), the update of the keys.
    private Void __PostHandshake(UInt8[] content)
    {
        TlsReader r = new TlsReader(content);

        while (r.Remaining >= 4)
        {
            Int32 type = r.U8();
            UInt8[] body = r.Vector24();

            if (type == 24)
            {
                // KeyUpdate: the keys of the server change; when it asks, the keys of the client change too.
                UInt8[] next = Tls13.ExpandLabel(__suite.HashName, __receive.Secret, "traffic upd", new UInt8[0], __suite.HashLength);
                __receive.Install(next);

                if (body.Length > 0 && body[0] == 1)
                {
                    UInt8[] update = __Message(24, new UInt8[] { 0 });
                    __WriteEncryptedRecord(22, update, 0, update.Length);

                    UInt8[] mine = Tls13.ExpandLabel(__suite.HashName, __send.Secret, "traffic upd", new UInt8[0], __suite.HashLength);
                    __send.Install(mine);
                }
            }
        }
    }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count)
    {
        if (!__authenticated)
            throw new InvalidOperationException("The stream is not authenticated.");

        if (__closed)
            throw new ObjectDisposedException("the stream is closed");

        if (offset < 0 || count < 0 || offset + count > buffer.Length)
            throw new OutOfRangeException();

        while (count > 0)
        {
            Int32 n = count > 16384 ? 16384 : count;

            if (__tls12)
                __WriteEncryptedRecord12(23, buffer, offset, n);
            else
                __WriteEncryptedRecord(23, buffer, offset, n);

            offset += n;
            count -= n;
        }
    }

    public override Void Flush()
    {
        __inner.Flush();
    }

    public override Void Close()
    {
        if (__closed)
            return;

        if (__authenticated)
        {
            try
            {
                UInt8[] alert = new UInt8[] { 1, 0 };

                if (__tls12)
                    __WriteEncryptedRecord12(21, alert, 0, 2);
                else
                    __WriteEncryptedRecord(21, alert, 0, 2);
            }
            catch (Exception)
            {
            }
        }

        __closed = true;

        if (!__leaveOpen)
            __inner.Close();
    }
}

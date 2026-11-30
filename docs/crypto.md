# System.Security.Cryptography, TLS

Everything is written in the language (`core_lib/System/Security/Cryptography/`, `Net/Security/`); the only natives are the bytes of the random
generator of the system (`System_RandomBytes`) and the certificates of the system (`System_RootCertificate`). The names and the members are those of
.NET where the thing exists there. The constant tables are resources made by `tools/gen_hash_constants.py`, `gen_aes_tables.py`,
`gen_ec_curves.py` (the build does not run them).

## Hashes, MACs, keys

* `MD5`, `SHA1`, `SHA256`, `SHA384`, `SHA512` (`ComputeHash(bytes | stream)`, `HashData`, `TransformBlock/FinalBlock`), `CRC32` and `Adler32`
  (`System.IO.Hashing`). Checked against OpenSSL.
* `HMACMD5 ... HMACSHA512`, `HKDF` (`Extract`, `Expand`, `DeriveKey`), `Rfc2898DeriveBytes` / `Pbkdf2` (PBKDF2 with any HMAC),
  `CryptographicOperations.FixedTimeEquals`, `RandomNumberGenerator` (`GetBytes`, `Fill`, `GetInt32`).

## Ciphers

* `Aes` (128, 192, 256 bit keys; `CreateEncryptor/Decryptor`, `EncryptEcb`, `EncryptCbc` and their `Decrypt`, `PaddingMode` PKCS7, zeros, none), `AesGcm` (associated data, the tag),
  `ChaCha20Poly1305` (RFC 8439). The tests have the vectors of NIST and of the RFC.
* `RSA` (`RSA.Create(bits)`, `GenerateKey`, `Encrypt/Decrypt` with `RSAEncryptionPadding.Pkcs1` and `OaepSHA1/256/384/512`, `SignData/VerifyData` with
  `RSASignaturePadding.Pkcs1` and `Pss`, `ExportParameters`, `ImportPkcs8PrivateKey`, `ImportSubjectPublicKeyInfo`), on `BigInteger` (CRT). `ECDsa` and `ECDiffieHellman` on P-256, P-384, P-521 (Jacobian coordinates), `X25519`.
  `SignData` gives the raw `r || s` (`DSASignatureFormat.IeeeP1363FixedFieldConcatenation`, the default) or DER (`Rfc3279DerSequence`).
* The keys are read and written as DER/PEM (`Asn1` reader and writer inside; `PemEncoding`).

These are not constant-time implementations (the big numbers branch on the data): they are for the programs that talk to others, not for a
hostile machine that measures the time.

## Certificates: `X509Certificate2`, `X509Chain`

`new X509Certificate2(bytes | fileName)` (DER or PEM): `Subject`, `Issuer`, `NotBefore/NotAfter`, `SerialNumber`, `Thumbprint`, `PublicKey`, the extensions that the
verification needs (basic constraints, key usage, subject alternative names). `X509Chain.Build` makes the chain to a trusted root and checks the
signatures (RSA PKCS1/PSS, ECDSA with SHA-256/384/512), the dates, `CA:TRUE`, the name of the host (`*.example.com`). The roots are those of the system
(on Windows the store: native `System_RootCertificate`; elsewhere the file of `SSL_CERT_FILE`, `/etc/ssl/certs`), or the ones that the program gives
(`TrustedRoots`). No revocation (CRL, OCSP).

## `SslStream`

`new SslStream(innerStream, leaveOpen)`, `AuthenticateAsClient(host)` or `AuthenticateAsClient(SslClientAuthenticationOptions)` (`TargetHost`,
`TrustedRoots`, `RemoteCertificateValidationCallback`, `VerificationTime`, `ApplicationProtocols`), `AuthenticateAsServer(certificate [, chain, protocols])`
(the certificate has its private key), then `Read`, `Write`, `Close`. `SslProtocol`, `NegotiatedCipherSuite`, `NegotiatedApplicationProtocol`,
`RemoteCertificate`.

* The client speaks TLS 1.3 and TLS 1.2 (ECDHE with AES-GCM or ChaCha20-Poly1305, extended master secret); the server speaks TLS 1.3.
* Checked against `openssl s_server` / `s_client` and against real sites (TLS 1.3 and the 1.2 of badssl). No client certificates, no session
  resumption, no 0-RTT, no renegotiation, no compression.
* `HttpClient` uses it for `https://` (`HttpClient.SslOptions`), `ClientWebSocket` for `wss://`.
* The TLS programs do not wait for a pump: the handshake blocks the thread that calls `AuthenticateAsClient` (it is a few round trips).
  Use `Task.Run` for it in a program that has other work.

## Compression: `System.IO.Compression`

`DeflateStream`, `GZipStream`, `ZLibStream` (`CompressionMode.Compress/Decompress`, `CompressionLevel`), `Deflater`/`Inflater`
(`Deflate(bytes)`, `Inflate(bytes)`). The compressor is LZ77 with hash chains and dynamic Huffman blocks; the output is read by zlib (checked both
ways against Python). A stream reads (or writes) all of its input in memory: it is not for files larger than the memory. `HttpClient` asks for
`Accept-Encoding: gzip, deflate` and decodes (`AutomaticDecompression`).

// RSA (PKCS#1 v1.5, PSS, OAEP, the keys in DER and PEM) and the elliptic curves P-256, P-384, P-521 (ECDSA, the keys in DER and PEM, ECDH), X25519:
// the signatures and the encryptions that OpenSSL made are read, the ones that are made here are checked by this library (and were checked by
// OpenSSL when the test was written); the keys that are made here have the sizes that were asked.

/* EXPECT
rsa 2048 True False True True
rsa-openssl True True False False
rsa-decrypt hello rsa world hello rsa world
rsa-mine True True
rsa-small 768 True True True True False False hello rsa world hello rsa world 96 True True
rsa-parameters 256 3 True True
prime256v1 256 True False True True
 openssl True False False
 mine True True 64 False
 ecdh True 32
secp384r1 384 True False True True
 openssl True False False
secp521r1 521 True False True True
 openssl True False False
x25519 8520f0098930a754748b7ddcb43ef75a0dbf3a0d26381af4eba4a98eaa9b4e6a de9edb7d7b7dc1b4d35b61c2ece435373f8343c85b78674dadfc7e146f882b4f 4a5d9d5ba4ce2de1728e3bf480350f25e07e21c947d19e3376f09b3c1e161742 4a5d9d5ba4ce2de1728e3bf480350f25e07e21c947d19e3376f09b3c1e161742
*/

import System;

using System;
using System.Security.Cryptography;

class Program
{
    static String Hex(UInt8[] b) => Convert.ToHexString(b).ToLower();

    static String RsaKey = "-----BEGIN PRIVATE KEY-----\nMIIEvQIBADANBgkqhkiG9w0BAQEFAASCBKcwggSjAgEAAoIBAQDq9towGl6UJtfg\nS4U17viAOobGQwtgBoOZE4Rg3sZMDH2H36K60KhxLi07DN98e6HwZ03d3JJY/UEO\nqdZAHVGoZYgfzhqH6lCSuV50DkIJncNcuXT2UFHp2+Jw+ygckZmAjeaJl+sQzhHI\npuG5srXYoZJqF3aVhyeXvJce0OV3pA2+WqeDaJ+TDKfuDq6Exflfd7RfibI+iVNr\nTPE4XxespnX0VfZd1xseh+ht/DgmOxqkbTuP8p96nUofpQCFGamKlPJupOwgPhd5\nt2TvxqBHwhDPJ67s4HGVJ3e2RXfjoYasWgC93nxUjVri+/CsyuP3M2ZFe1R03EpN\nx9zIQo/bAgMBAAECggEAKWuEwRAU9ib2zUpi3EQZOHmYwqCVA8OCNVz0bCM5b7SP\n+IDa7fXUi8cpIAy/5PDidj+vwVmdzuQuMMiNxVWlzHrBiWHK2YTb2VGmLe1JhOpz\nwwfKb5VvKzug6mvMAWVFWx0os769KIQ7LFUG27Z+SgcJiXxDYk6mEyCiv0LyAKnr\naNrfmEv+JdYcDqo40ROmFzSrKwHb3vumS1ljpFEJVAavVe1r8aaHC6Dz3EiY9pwe\npJPaIoz9lnqaQdR4Aj3uYaddfpzubSlX5uQdnNUJguT/KDKiExcaw5t/diI7am3e\n3anpq0tL8wfxByQ3s6/Ky9SBYp167bCsEh7CIWhZwQKBgQD6lzqw9/uRffQh1EEV\nXSaA+A2GMsaMm8YKc+rQ/NLr9w+IUKiEGkFR9t41kpLJgKiwUJSQsA0y46bmVjQr\nbdbIPZeKGp7l5Dqxw6eZwN8gcHYtR0AgfJiT4rio8251GWLjY0u42vPYK5sgXgWq\nNpY7EGXfj/jcW6qHZao6InzWYQKBgQDwCUVQD+waeRIC8rsmyXAdBkayKNbv/jNQ\nQbBHroOlwiGRSlERwtUT7+8FxRZ8jtAk3dcOZxsn9CLB6Fu3+w3zgJS/nKwxIbdH\n1gOjuDrUsDgk6sJj4LXSKJ8tvdxnzA4rjMFy9Vp4lq3Buu9ugTUoogmdr1o9LK5G\n0oPIF5dXuwKBgQD29ku1VO/s90C+hjyOHXtw5wYNF8VtlaebbZoh1MjaHGaGZVdu\nuaFecfmUuptHUzDscr23yol3ebxmjNZlZp6iQXEzfgDTeBYQU069zMMZaTxOa0Xb\nvm9wb6SlfSOC7D3080sRJ1fh1zfOslrK4Xk1RHfh2DXelch+H8ef+5UkgQKBgAOV\n794hTsKaemVm4NrUeYNFe7rfl05ger3BLXP0rGzGeJ/l/04Hng09MVHhvtM/guZ6\nFeNWMPao0/gXk38tFelES3SNT5kwSr+c99LzRpW0yDHs+9hoG+82wiH5yxgV2URX\nRvCDr8VLYu8Y7si0z2l6+i/L1cpCJ5xROry7dXxPAoGAMf9mZ7mB4FINdnGs6FT9\nVkVbrbblfU5SrZulrV6IfYppJPrNAyWcD1kBMmTvwguRmldpIKzG3BuZHlTvMbpa\n+7X8qq+0MB3HImHX9srQi6wq6KN11FdoBL0TQgHZNIvDxPEeiry6nmL2/SpIbbAt\nuKTuRX1PX1hvKIIRZiuxEUM=\n-----END PRIVATE KEY-----\n";
    static String RsaPub = "-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA6vbaMBpelCbX4EuFNe74\ngDqGxkMLYAaDmROEYN7GTAx9h9+iutCocS4tOwzffHuh8GdN3dySWP1BDqnWQB1R\nqGWIH84ah+pQkrledA5CCZ3DXLl09lBR6dvicPsoHJGZgI3miZfrEM4RyKbhubK1\n2KGSahd2lYcnl7yXHtDld6QNvlqng2ifkwyn7g6uhMX5X3e0X4myPolTa0zxOF8X\nrKZ19FX2XdcbHofobfw4JjsapG07j/Kfep1KH6UAhRmpipTybqTsID4Xebdk78ag\nR8IQzyeu7OBxlSd3tkV346GGrFoAvd58VI1a4vvwrMrj9zNmRXtUdNxKTcfcyEKP\n2wIDAQAB\n-----END PUBLIC KEY-----\n";

    static UInt8[] Clone(UInt8[] a)
    {
        UInt8[] c = new UInt8[a.Length];
        for (Int32 i = 0; i < a.Length; i++)
            c[i] = a[i];

        return c;
    }

    static Void Curve(String name, ECCurve curve, String keyPem, String pubPem, String sigDer, String pubDer, String keyDer, Boolean full)
    {
        UInt8[] msg = Text.Encoding.UTF8.GetBytes("hello ec world");
        ECDsa key = ECDsa.Create(ECCurve.nistP256);
        key.ImportFromPem(keyPem);
        ECDsa pub = ECDsa.Create(ECCurve.nistP256);
        pub.ImportFromPem(pubPem);
        Console.WriteLine(name + " " + key.KeySize + " " + key.HasPrivateKey + " " + pub.HasPrivateKey
            + " " + (Hex(key.ExportSubjectPublicKeyInfo()) == pubDer) + " " + (Hex(key.ExportPkcs8PrivateKey()) == keyDer));

        UInt8[] sig = Convert.FromHexString(sigDer);
        Console.WriteLine(" openssl " + pub.VerifyData(msg, sig, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)
            + " " + pub.VerifyData(new UInt8[] { 1 }, sig, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)
            + " " + pub.VerifyData(msg, sig, HashAlgorithmName.SHA384, DSASignatureFormat.Rfc3279DerSequence));

        // The big curves are slow in the interpreter: they are only read (the signing and the agreement are checked on P-256).
        if (!full)
            return;

        UInt8[] mine = key.SignData(msg, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        UInt8[] p1363 = key.SignData(msg, HashAlgorithmName.SHA384);
        UInt8[] damaged = Clone(mine);
        damaged[damaged.Length - 3] = (UInt8)(damaged[damaged.Length - 3] ^ 1);
        Console.WriteLine(" mine " + pub.VerifyData(msg, mine, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence)
            + " " + pub.VerifyData(msg, p1363, HashAlgorithmName.SHA384) + " " + p1363.Length
            + " " + pub.VerifyData(msg, damaged, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence));

        // The key agreement: both sides have the same secret.
        ECDiffieHellman a = ECDiffieHellman.Create(curve);
        ECDiffieHellman b = ECDiffieHellman.Create(curve);
        UInt8[] s1 = a.DeriveRawSecretAgreement(b.PublicKey);
        UInt8[] s2 = b.DeriveRawSecretAgreement(a.PublicKey);
        Console.WriteLine(" ecdh " + (Hex(s1) == Hex(s2)) + " " + s1.Length);
    }

    [EntryPoint]
    public static void Main()
    {
        UInt8[] msg = Text.Encoding.UTF8.GetBytes("hello rsa world");
        RSA key = RSA.Create(512);
        key.ImportFromPem(RsaKey);
        RSA pub = RSA.Create(512);
        pub.ImportFromPem(RsaPub);
        Console.WriteLine("rsa " + key.KeySize + " " + key.HasPrivateKey + " " + pub.HasPrivateKey
            + " " + (Hex(key.ExportPkcs8PrivateKey()) == "308204bd020100300d06092a864886f70d0101010500048204a7308204a30201000282010100eaf6da301a5e9426d7e04b8535eef8803a86c6430b60068399138460dec64c0c7d87dfa2bad0a8712e2d3b0cdf7c7ba1f0674ddddc9258fd410ea9d6401d51a865881fce1a87ea5092b95e740e42099dc35cb974f65051e9dbe270fb281c9199808de68997eb10ce11c8a6e1b9b2b5d8a1926a177695872797bc971ed0e577a40dbe5aa783689f930ca7ee0eae84c5f95f77b45f89b23e89536b4cf1385f17aca675f455f65dd71b1e87e86dfc38263b1aa46d3b8ff29f7a9d4a1fa5008519a98a94f26ea4ec203e1779b764efc6a047c210cf27aeece071952777b64577e3a186ac5a00bdde7c548d5ae2fbf0accae3f73366457b5474dc4a4dc7dcc8428fdb020301000102820100296b84c11014f626f6cd4a62dc4419387998c2a09503c382355cf46c23396fb48ff880daedf5d48bc729200cbfe4f0e2763fafc1599dcee42e30c88dc555a5cc7ac18961cad984dbd951a62ded4984ea73c307ca6f956f2b3ba0ea6bcc0165455b1d28b3bebd28843b2c5506dbb67e4a0709897c43624ea61320a2bf42f200a9eb68dadf984bfe25d61c0eaa38d113a61734ab2b01dbdefba64b5963a451095406af55ed6bf1a6870ba0f3dc4898f69c1ea493da228cfd967a9a41d478023dee61a75d7e9cee6d2957e6e41d9cd50982e4ff2832a213171ac39b7f76223b6a6ddedda9e9ab4b4bf307f1072437b3afcacbd481629d7aedb0ac121ec2216859c102818100fa973ab0f7fb917df421d441155d2680f80d8632c68c9bc60a73ead0fcd2ebf70f8850a8841a4151f6de359292c980a8b0509490b00d32e3a6e656342b6dd6c83d978a1a9ee5e43ab1c3a799c0df2070762d4740207c9893e2b8a8f36e751962e3634bb8daf3d82b9b205e05aa36963b1065df8ff8dc5baa8765aa3a227cd66102818100f00945500fec1a791202f2bb26c9701d0646b228d6effe335041b047ae83a5c221914a5111c2d513efef05c5167c8ed024ddd70e671b27f422c1e85bb7fb0df38094bf9cac3121b747d603a3b83ad4b03824eac263e0b5d2289f2dbddc67cc0e2b8cc172f55a7896adc1baef6e813528a2099daf5a3d2cae46d283c8179757bb02818100f6f64bb554efecf740be863c8e1d7b70e7060d17c56d95a79b6d9a21d4c8da1c668665576eb9a15e71f994ba9b475330ec72bdb7ca897779bc668cd665669ea24171337e00d3781610534ebdccc319693c4e6b45dbbe6f706fa4a57d2382ec3df4f34b112757e1d737ceb25acae179354477e1d835de95c87e1fc79ffb9524810281800395efde214ec29a7a6566e0dad47983457bbadf974e607abdc12d73f4ac6cc6789fe5ff4e079e0d3d3151e1bed33f82e67a15e35630f6a8d3f817937f2d15e9444b748d4f99304abf9cf7d2f34695b4c831ecfbd8681bef36c221f9cb1815d9445746f083afc54b62ef18eec8b4cf697afa2fcbd5ca42279c513abcbb757c4f02818031ff6667b981e0520d7671ace854fd56455badb6e57d4e52ad9ba5ad5e887d8a6924facd03259c0f59013264efc20b919a576920acc6dc1b991e54ef31ba5afbb5fcaaafb4301dc72261d7f6cad08bac2ae8a375d4576804bd134201d9348bc3c4f11e8abcba9e62f6fd2a486db02db8a4ee457d4f5f586f288211662bb11143") + " " + (Hex(key.ExportSubjectPublicKeyInfo()) == "30820122300d06092a864886f70d01010105000382010f003082010a0282010100eaf6da301a5e9426d7e04b8535eef8803a86c6430b60068399138460dec64c0c7d87dfa2bad0a8712e2d3b0cdf7c7ba1f0674ddddc9258fd410ea9d6401d51a865881fce1a87ea5092b95e740e42099dc35cb974f65051e9dbe270fb281c9199808de68997eb10ce11c8a6e1b9b2b5d8a1926a177695872797bc971ed0e577a40dbe5aa783689f930ca7ee0eae84c5f95f77b45f89b23e89536b4cf1385f17aca675f455f65dd71b1e87e86dfc38263b1aa46d3b8ff29f7a9d4a1fa5008519a98a94f26ea4ec203e1779b764efc6a047c210cf27aeece071952777b64577e3a186ac5a00bdde7c548d5ae2fbf0accae3f73366457b5474dc4a4dc7dcc8428fdb0203010001"));
        Console.WriteLine("rsa-openssl " + key.VerifyData(msg, Convert.FromHexString("266b0026b4a505eb3f5c6693922502aff2208ec64cd2bf8c040fd19b26dfd12cc3c197e4e6cfd56310b1b1f23d58621f4fbed7be220d9f39968c122f0241df963748070e46998d2eacc287d994c0e6f59d48294e7cdc3bfd461e31d8d7246b1c8de45531b8cc527924829278c6b6f1345adb5c6c3b68957fafb09a93d10640f84490d41652e6e9956aafe3b06382fcffaa8e605203d633f456382cdace960456f675a361b8e7442b678f709fb82b75a04fe328eb212bdd4d8cc0956705805400c4ffbd852cb2e2881a5f9b3b0a4950caf016202897f1e84e61ce06e67fee7d9e8f6b06a49ed8d9496baef74ece64746c490818faad7988e36241a7d0cc2f0d13"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            + " " + pub.VerifyData(msg, Convert.FromHexString("5325d1e231bfcb51f67a547da597e220f5a9a909a0bc59ccc191b50b9a8965e4d5b2637fc44a33dc376da87d912ce8ff4ed74743b85a22c6cafc4a00ac510eb08121f0a4679b156b7cc253effcff4009b78d61e7d7f724a3d1eaac48215664e7f29d1f084837b45871eabc1541acb9145d4cf42572f363f2cbd3984811e6946ed3bf3fd55f6ab5e79b1fca7ebdb6216ecc292676e05cf3b6eef7f05f77c1db33f8b4476638466c784f8a9fed4beeeee6b8408f4af2c6d8a9d72d9059dfcf3da4f5abb1faf4bc46050062edb6bb06848dcc23d0441e42f33947f6420c62645be5b56f06a246482443db4e940e4e12882eb45a90cfc6ca5ccc94c5d8516ba8f5c9"), HashAlgorithmName.SHA384, RSASignaturePadding.Pss)
            + " " + key.VerifyData(msg, Convert.FromHexString("266b0026b4a505eb3f5c6693922502aff2208ec64cd2bf8c040fd19b26dfd12cc3c197e4e6cfd56310b1b1f23d58621f4fbed7be220d9f39968c122f0241df963748070e46998d2eacc287d994c0e6f59d48294e7cdc3bfd461e31d8d7246b1c8de45531b8cc527924829278c6b6f1345adb5c6c3b68957fafb09a93d10640f84490d41652e6e9956aafe3b06382fcffaa8e605203d633f456382cdace960456f675a361b8e7442b678f709fb82b75a04fe328eb212bdd4d8cc0956705805400c4ffbd852cb2e2881a5f9b3b0a4950caf016202897f1e84e61ce06e67fee7d9e8f6b06a49ed8d9496baef74ece64746c490818faad7988e36241a7d0cc2f0d13"), HashAlgorithmName.SHA384, RSASignaturePadding.Pkcs1)
            + " " + key.VerifyData(new UInt8[] { 1 }, Convert.FromHexString("266b0026b4a505eb3f5c6693922502aff2208ec64cd2bf8c040fd19b26dfd12cc3c197e4e6cfd56310b1b1f23d58621f4fbed7be220d9f39968c122f0241df963748070e46998d2eacc287d994c0e6f59d48294e7cdc3bfd461e31d8d7246b1c8de45531b8cc527924829278c6b6f1345adb5c6c3b68957fafb09a93d10640f84490d41652e6e9956aafe3b06382fcffaa8e605203d633f456382cdace960456f675a361b8e7442b678f709fb82b75a04fe328eb212bdd4d8cc0956705805400c4ffbd852cb2e2881a5f9b3b0a4950caf016202897f1e84e61ce06e67fee7d9e8f6b06a49ed8d9496baef74ece64746c490818faad7988e36241a7d0cc2f0d13"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
        Console.WriteLine("rsa-decrypt " + Text.Encoding.UTF8.GetString(key.Decrypt(Convert.FromHexString("6cf036d8c0e357396647e21296fa1917f38f64a5004b2ba695e68c9d6133b496ea40154cb9f6becce637f827d3c1d728eed319f7f0759b3deced59b7be100195a889ab73ea3baf438a240ce3e2c38261c5947c053c106522a9e32efbddbf16ba1411798dd0420a69d9849075b71b2bed504d9cfe4d13398cc3a0a64afa0f85d2671862b730f8487435240ed7ec014e9471a4d6e192c8eaccc7a6b527d7f043876fcad82c3a689dff9b404f890787cdd40d24d0d216561359e45fc55005a728752cfba36f6c665b352471815a7583b5c8088b306f9a50cbe778ea300b306fd1f31c7d8984910453c8e439ea49f03372c18d50d3544a6477835f9e93c8018a60c7"), RSAEncryptionPadding.OaepSHA256))
            + " " + Text.Encoding.UTF8.GetString(key.Decrypt(Convert.FromHexString("6838fae156681e200d89affc00179de72e0b3cb3f656c9121726480ff2dc8268619e95624e5acced202b1e483bf4662878f0a99d19f44d5ed9aaf1ae76a0863b516e8653612de02cc1c6da15022d7b1c0feabac039c81df44ffb6ce13ba4304b79e03a9ae38427959ecb831073133181a83820cf7918cfe838b4cee4f4af29b1734900ff0a9ad6c188e58eac4c609de032f9f4a49728e0e5b3250d8e22bb2610eaaab0e957511bff4944f9ae9fc86824ac6a0599639ca8f9b46551e0c2b40d5d79922e2c1c9a429378c985f6afa64acedb5ad7d5900bd843a644266fea9dabfe153ebf21d695436f1a7c7545a0c00244bc2b455d0725c897efcc537bafb4b90a"), RSAEncryptionPadding.Pkcs1)));

        // The signature PKCS#1 is the same bytes as OpenSSL made (there is no random in it); the others, and the encryptions, are made with a small key.
        UInt8[] s256 = key.SignData(msg, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        Console.WriteLine("rsa-mine " + (Hex(s256) == "266b0026b4a505eb3f5c6693922502aff2208ec64cd2bf8c040fd19b26dfd12cc3c197e4e6cfd56310b1b1f23d58621f4fbed7be220d9f39968c122f0241df963748070e46998d2eacc287d994c0e6f59d48294e7cdc3bfd461e31d8d7246b1c8de45531b8cc527924829278c6b6f1345adb5c6c3b68957fafb09a93d10640f84490d41652e6e9956aafe3b06382fcffaa8e605203d633f456382cdace960456f675a361b8e7442b678f709fb82b75a04fe328eb212bdd4d8cc0956705805400c4ffbd852cb2e2881a5f9b3b0a4950caf016202897f1e84e61ce06e67fee7d9e8f6b06a49ed8d9496baef74ece64746c490818faad7988e36241a7d0cc2f0d13") + " " + pub.VerifyData(msg, s256, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

        RSA small = RSA.Create(768);
        UInt8[] s256pss = small.SignData(msg, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        UInt8[] s256pss2 = small.SignData(msg, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        UInt8[] enc = small.Encrypt(msg, RSAEncryptionPadding.OaepSHA1);
        UInt8[] enc2 = small.Encrypt(msg, RSAEncryptionPadding.Pkcs1);
        Boolean refused = false;
        try { key.Decrypt(small.Encrypt(msg, RSAEncryptionPadding.Pkcs1), RSAEncryptionPadding.Pkcs1); } catch (CryptographicException) { refused = true; }
        Console.WriteLine("rsa-small " + small.KeySize + " " + small.HasPrivateKey + " " + small.VerifyData(msg, s256pss, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)
            + " " + small.VerifyData(msg, s256pss2, HashAlgorithmName.SHA256, RSASignaturePadding.Pss) + " " + (Hex(s256pss) != Hex(s256pss2))
            + " " + small.VerifyData(msg, s256pss, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1) + " " + key.VerifyData(msg, s256pss, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)
            + " " + Text.Encoding.UTF8.GetString(small.Decrypt(enc, RSAEncryptionPadding.OaepSHA1)) + " " + Text.Encoding.UTF8.GetString(small.Decrypt(enc2, RSAEncryptionPadding.Pkcs1))
            + " " + enc.Length + " " + (Hex(enc) != Hex(small.Encrypt(msg, RSAEncryptionPadding.OaepSHA1))) + " " + refused);
        RSAParameters parameters = key.ExportParameters(true);
        RSA again = RSA.Create(parameters);
        Console.WriteLine("rsa-parameters " + parameters.Modulus.Length + " " + parameters.Exponent.Length + " " + (parameters.P != null)
            + " " + again.VerifyData(msg, Convert.FromHexString("266b0026b4a505eb3f5c6693922502aff2208ec64cd2bf8c040fd19b26dfd12cc3c197e4e6cfd56310b1b1f23d58621f4fbed7be220d9f39968c122f0241df963748070e46998d2eacc287d994c0e6f59d48294e7cdc3bfd461e31d8d7246b1c8de45531b8cc527924829278c6b6f1345adb5c6c3b68957fafb09a93d10640f84490d41652e6e9956aafe3b06382fcffaa8e605203d633f456382cdace960456f675a361b8e7442b678f709fb82b75a04fe328eb212bdd4d8cc0956705805400c4ffbd852cb2e2881a5f9b3b0a4950caf016202897f1e84e61ce06e67fee7d9e8f6b06a49ed8d9496baef74ece64746c490818faad7988e36241a7d0cc2f0d13"), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));

        Curve("prime256v1", ECCurve.nistP256, "-----BEGIN PRIVATE KEY-----\nMIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQg3HGBPVZQ2JR5zhJI\n8N2Lu6F4oVxnZP37DQBYYJ6hS4+hRANCAAQ1xduKmbErRTYV9Wj6ZuRwm6dueDN/\nGJ76b/IS6h8pIfXwcEEBObJ+DZxg/2aUlExny6X9MC7cj6j2+UzHcdMG\n-----END PRIVATE KEY-----\n", "-----BEGIN PUBLIC KEY-----\nMFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAENcXbipmxK0U2FfVo+mbkcJunbngz\nfxie+m/yEuofKSH18HBBATmyfg2cYP9mlJRMZ8ul/TAu3I+o9vlMx3HTBg==\n-----END PUBLIC KEY-----\n", "304402204982a00ccd8f7a50f831cdb051d1ecc36620496d4fcd94f55df83de9e0b44e7f02202628865be43d92bbfc0ecf44f4991b0cca2e91f2e108d6b36b34df3bfeb763d7", "3059301306072a8648ce3d020106082a8648ce3d0301070342000435c5db8a99b12b453615f568fa66e4709ba76e78337f189efa6ff212ea1f2921f5f070410139b27e0d9c60ff6694944c67cba5fd302edc8fa8f6f94cc771d306", "308187020100301306072a8648ce3d020106082a8648ce3d030107046d306b0201010420dc71813d5650d89479ce1248f0dd8bbba178a15c6764fdfb0d0058609ea14b8fa1440342000435c5db8a99b12b453615f568fa66e4709ba76e78337f189efa6ff212ea1f2921f5f070410139b27e0d9c60ff6694944c67cba5fd302edc8fa8f6f94cc771d306", true);
        Curve("secp384r1", ECCurve.nistP384, "-----BEGIN PRIVATE KEY-----\nMIG2AgEAMBAGByqGSM49AgEGBSuBBAAiBIGeMIGbAgEBBDBVfXopZEYDreH0YOsv\n6VT6STjybQXQAUabUmkk2215vu4dmwUAwoDkDQhcNlTNHFmhZANiAAStjBmy1d0w\n/3AN5dKyD4fepTGCreUndsi1jCrc+cU6Rsb+xn3jc71yBsWnOhl+gwjwwx1T9ldx\np6GzlJbka54HlbLYSPIjOpbN6aFOaS4XsjZqaBckxSFVigGU68xbX0Q=\n-----END PRIVATE KEY-----\n", "-----BEGIN PUBLIC KEY-----\nMHYwEAYHKoZIzj0CAQYFK4EEACIDYgAErYwZstXdMP9wDeXSsg+H3qUxgq3lJ3bI\ntYwq3PnFOkbG/sZ943O9cgbFpzoZfoMI8MMdU/ZXcaehs5SW5GueB5Wy2EjyIzqW\nzemhTmkuF7I2amgXJMUhVYoBlOvMW19E\n-----END PUBLIC KEY-----\n", "3065023100ae77275432273db2cbc74eff386ad1d9c6b0d8bdb6fc90af45ef97dda0e5c9b527b750edacfca40839ab34ee43189e850230632465796d6cc074b3c9d2d710fa3baa7b0ece5abac91a2959b43eed643ffcc5dc15e7a26e8284ddea8bf144bd5f698a", "3076301006072a8648ce3d020106052b8104002203620004ad8c19b2d5dd30ff700de5d2b20f87dea53182ade52776c8b58c2adcf9c53a46c6fec67de373bd7206c5a73a197e8308f0c31d53f65771a7a1b39496e46b9e0795b2d848f2233a96cde9a14e692e17b2366a681724c521558a0194ebcc5b5f44", "3081b6020100301006072a8648ce3d020106052b8104002204819e30819b0201010430557d7a29644603ade1f460eb2fe954fa4938f26d05d001469b526924db6d79beee1d9b0500c280e40d085c3654cd1c59a16403620004ad8c19b2d5dd30ff700de5d2b20f87dea53182ade52776c8b58c2adcf9c53a46c6fec67de373bd7206c5a73a197e8308f0c31d53f65771a7a1b39496e46b9e0795b2d848f2233a96cde9a14e692e17b2366a681724c521558a0194ebcc5b5f44", false);
        Curve("secp521r1", ECCurve.nistP521, "-----BEGIN PRIVATE KEY-----\nMIHuAgEAMBAGByqGSM49AgEGBSuBBAAjBIHWMIHTAgEBBEIBx+t7aRTrYJ8b+6zP\no56O0XqIbE8pja8DIvY+g8mkEhtmBqaVoqrRIDbWUK0JuYBYR8MbH9UpOCknohOG\nn2vHsTmhgYkDgYYABAAdrAt6b/lbiy1HgQTTERPujIPrBPUVCFB4JLDbi9y0tLsJ\nFPecyA2OiyxMjElnO1JAx8Aw/5eHPklosHvEkCtgQwHsd2mcoIKC9SufhYXVq3gC\n5zatn9Pb9SLofcFT2RXHBv0uwGbofhgZXnFdecvKLPh+QbEBmLI+yHyV8h/prJvt\nHg==\n-----END PRIVATE KEY-----\n", "-----BEGIN PUBLIC KEY-----\nMIGbMBAGByqGSM49AgEGBSuBBAAjA4GGAAQAHawLem/5W4stR4EE0xET7oyD6wT1\nFQhQeCSw24vctLS7CRT3nMgNjossTIxJZztSQMfAMP+Xhz5JaLB7xJArYEMB7Hdp\nnKCCgvUrn4WF1at4Auc2rZ/T2/Ui6H3BU9kVxwb9LsBm6H4YGV5xXXnLyiz4fkGx\nAZiyPsh8lfIf6ayb7R4=\n-----END PUBLIC KEY-----\n", "308188024200bd46bd0412144db8b2af86f1599b6b8dd083ab864671eb3ec026b66f16fd3c0262852a8cf329f09c2c27196255188952bc245af7366b222ede2d57b958c6f8e4460242015772206ad540a3469a5a9a448dc8410fe9ad4cb12fc1f472c8b8b37597a7f0e1c53fdfda9b9cd9b0dafe63cd6fd93564718a54e61a398b84f587ae42fff9f5354b", "30819b301006072a8648ce3d020106052b810400230381860004001dac0b7a6ff95b8b2d478104d31113ee8c83eb04f51508507824b0db8bdcb4b4bb0914f79cc80d8e8b2c4c8c49673b5240c7c030ff97873e4968b07bc4902b604301ec77699ca08282f52b9f8585d5ab7802e736ad9fd3dbf522e87dc153d915c706fd2ec066e87e18195e715d79cbca2cf87e41b10198b23ec87c95f21fe9ac9bed1e", "3081ee020100301006072a8648ce3d020106052b810400230481d63081d3020101044201c7eb7b6914eb609f1bfbaccfa39e8ed17a886c4f298daf0322f63e83c9a4121b6606a695a2aad12036d650ad09b9805847c31b1fd529382927a213869f6bc7b139a181890381860004001dac0b7a6ff95b8b2d478104d31113ee8c83eb04f51508507824b0db8bdcb4b4bb0914f79cc80d8e8b2c4c8c49673b5240c7c030ff97873e4968b07bc4902b604301ec77699ca08282f52b9f8585d5ab7802e736ad9fd3dbf522e87dc153d915c706fd2ec066e87e18195e715d79cbca2cf87e41b10198b23ec87c95f21fe9ac9bed1e", false);

        UInt8[] ap = Convert.FromHexString("77076d0a7318a57d3c16c17251b26645df4c2f87ebc0992ab177fba51db92c2a");
        UInt8[] bp = Convert.FromHexString("5dab087e624a8a4b79e17f8b83800ee66f3bb1292618b6fd1c2f8b27ff88e0eb");
        Console.WriteLine("x25519 " + Hex(X25519.PublicKey(ap)) + " " + Hex(X25519.PublicKey(bp)) + " " + Hex(X25519.SharedSecret(ap, X25519.PublicKey(bp)))
            + " " + Hex(X25519.SharedSecret(bp, X25519.PublicKey(ap))));
    }
}

// AES (ECB, CBC with the paddings, the transform, the keys of 128, 192 and 256 bits) against OpenSSL and FIPS 197, AES-GCM against NIST SP 800-38D,
// ChaCha20-Poly1305 against RFC 8439 (the keystream of other keys against OpenSSL); the refusal of the data that was changed.

/* EXPECT

aes0 128 f824fac75540259d7a06cb1ec36689a8 dda0b9cd6b2b433831257a2b098ea8dd True True
aes1 192 6d844f00b0eaa5e34d9c3fe31e09c94b295f675f4d51e2caf26c979f2bac59684ec8038fb35f9097443ab2f767a40da9 e3214ae92c48d292fabeacd00fa942646aaa403082715be3cbebe371a8463d264f46d13a7db0627a1f4b26ea2eae220d True True
aes2 256 d86fafd9177c47229a06c7df8012bc6624af60cdeebf853c79d7d74f514c5ab67ff6cbf646c2befd1ba2c751db3d14db4d12a3e0e70e0314743af8442c3cb8972c9eeda5efbb9afe4516c86c7f020f361e40d53706e296bc003e54e5834f20ee4aa46a4610bbeec67c632c919c58ad9e 78858f0e87b71c09438e0a926cf27a99d73a731892b92db582814adc9a2d56874fb62fb96b2a33783a36a0f58a28c3c74f682985aa803e140fa72321807c7e048331502b28f735aabd5486c23c32e3776363bcaf7254bc3f5a82b5b1c37c8beb4d71a554f535df263b4e432b88e804b3 True True
aes3 128 7b432e593d938b589da7959e6b251427 7d794f2e43cf9d1738a65c3d6aa14024 True True
aes4 256 f24c6956a7baa2ee59f1e9176fe0d2d7 71540dc97e86704fe3210ffbfcf9f057 True True
fips0 69c4e0d86a7b0430d8cdb78070b4c55a
fips1 dda97ca4864cdfe06eaf70a0ec0d7191
fips2 8ea2b7ca516745bfeafc49904b496089
padding ee12b7a08180b1d94ca14cfe2229858f 010203 010203 010203
transform ecc65aa40e08c2cd5580a9ad4b89a657 010203 True True 16 16
gcm0 0388dace60b6a392f328c2b971b2fe78 ab6e47d42cec13bdf53a67b21257bddf True
gcm1 42831ec2217774244b7221b784d0d49ce3aa212f2c02a4e035c17e2329aca12e21d514b25466931c7d8f6a5aac84aa051ba30b396a0aac973d58e091 5bc94fbc3221a5db94fae95ae7121a47 True
gcm2  58e2fccefa7e3061367f1d57a4e7455a True
gcm-auth 4 0102030405060708090a0b0c0d0e0f1011 0102030405060708090a0b0c0d0e0f1011
chacha d31a8d34648e60db7b86afbc53ef7ec2a4aded51296e08fea9e2b5a736ee62d63dbea45e8ca9671282fafb69da92728b1a71de0a9e060b2905d6a5b67ecd3b3692ddbd7f2d778b8c9803aee328091b58fab324e4fad675945585808b4831d7bc3ff4def08e4b7a9de576d26586cec64b6116 1ae10b594f09e26a7e902ecbd0600691 True True
chacha0 
chacha1 10
chacha2 503bb544b44c6d25e7ede363e0371060996a67273f917181801f4491e5042af4e1b72d72d2ed7c87b10990fbc7d4ebe6412d604880fbb87bcba71402b6ac10
chacha3 6c22ba3db0bc8e4371d18babae2e8fc036210b0927d241bdd53247548a1339825212e2db5da999861bb25be171fa7971378662ad07df54a5069152049720f185
chacha4 45c2c4637356a664a61528aafde28abeff10379868a1a98580ee9706f3e56752cb9b4910fe8c2f51966e31f35ea97c06d81df322277cf1af089889a9c0e2fc6e00
chacha5 ada1e958787dcf245bd773edab4eaeec69d53b896d2a58596d01328da8eb9c7472ea9b715420e39ea8e32a1e444bb990c265f6625859a64f0e6d2ad49d2c7e430b35d82b615e58c03d8112c158f1f3629849776a2f4715406ffa8e1f63e11fdc9991767f5c980e0772feef1befd74e6a74a0db6593cc91b7e53cee0ec4ec438c76ec5338f3576b9ea4f13011719c8070f09ce8ab2628074dd4c44e6e844aae5634cb1fd7266be4be9ad6a3403d020a426f14ed3a2fa81bd8ad56a582fb3ff68e97e2b61b30c76ac2

*/

import System;

using System;
using System.Security.Cryptography;

class Program
{
    static UInt8[] Clone(UInt8[] a) { UInt8[] b = new UInt8[a.Length]; for (Int32 i = 0; i < a.Length; i++) b[i] = a[i]; return b; }

    static String Hex(UInt8[] bytes) => Convert.ToHexString(bytes).ToLower();

    [EntryPoint]
    public static void Main()
    {
        Aes a0 = Aes.Create(); a0.Key = Convert.FromHexString("a54dca182530bb1d6d132cded6237b2e"); UInt8[] iv0 = Convert.FromHexString("d91e3f721fcb1971174494d6493c9d5c"); UInt8[] pt0 = Convert.FromHexString("3460be3120");
        UInt8[] e0 = a0.EncryptEcb(pt0, PaddingMode.PKCS7); UInt8[] c0 = a0.EncryptCbc(pt0, iv0, PaddingMode.PKCS7);
        Console.WriteLine("aes0 " + a0.KeySize + " " + Hex(e0) + " " + Hex(c0) + " " + (Hex(a0.DecryptEcb(e0, PaddingMode.PKCS7)) == Hex(pt0)) + " " + (Hex(a0.DecryptCbc(c0, iv0, PaddingMode.PKCS7)) == Hex(pt0)));
        Aes a1 = Aes.Create(); a1.Key = Convert.FromHexString("1e69fedaa0eee8b9997f5c7c2999fdafe593253cd654af4d"); UInt8[] iv1 = Convert.FromHexString("fad71427a0aeb3fee9232f8af2211f9e"); UInt8[] pt1 = Convert.FromHexString("e491c5b10becb5563bfc1e6f93427ecbc8fe2955e5cd8e46dc8ed4b7c2764d2a");
        UInt8[] e1 = a1.EncryptEcb(pt1, PaddingMode.PKCS7); UInt8[] c1 = a1.EncryptCbc(pt1, iv1, PaddingMode.PKCS7);
        Console.WriteLine("aes1 " + a1.KeySize + " " + Hex(e1) + " " + Hex(c1) + " " + (Hex(a1.DecryptEcb(e1, PaddingMode.PKCS7)) == Hex(pt1)) + " " + (Hex(a1.DecryptCbc(c1, iv1, PaddingMode.PKCS7)) == Hex(pt1)));
        Aes a2 = Aes.Create(); a2.Key = Convert.FromHexString("5a4d767706f85d8690024ad6bda3401be9c8cbccc935f6cd1f61226ae15338ae"); UInt8[] iv2 = Convert.FromHexString("1a34004d33ba0d246ac04c81b1baf23e"); UInt8[] pt2 = Convert.FromHexString("3bf9eef5f79f2b4934af87f5520b69b94b0d982e85bb55b672a872637acd7466fcb60e0e8ff18463b0e4b2ba29703474f064ac68f700f5b02b3dc666f45bdeaa2ccaedcd2b5157410e4dee4af2b34f430a073447de636c0e806c957ba684d6431fb5ead7");
        UInt8[] e2 = a2.EncryptEcb(pt2, PaddingMode.PKCS7); UInt8[] c2 = a2.EncryptCbc(pt2, iv2, PaddingMode.PKCS7);
        Console.WriteLine("aes2 " + a2.KeySize + " " + Hex(e2) + " " + Hex(c2) + " " + (Hex(a2.DecryptEcb(e2, PaddingMode.PKCS7)) == Hex(pt2)) + " " + (Hex(a2.DecryptCbc(c2, iv2, PaddingMode.PKCS7)) == Hex(pt2)));
        Aes a3 = Aes.Create(); a3.Key = Convert.FromHexString("424d09e15d024c5848f23d1fa6f7361d"); UInt8[] iv3 = Convert.FromHexString("7f618d1532e70e20e2a6668de7f47e84"); UInt8[] pt3 = Convert.FromHexString("67");
        UInt8[] e3 = a3.EncryptEcb(pt3, PaddingMode.PKCS7); UInt8[] c3 = a3.EncryptCbc(pt3, iv3, PaddingMode.PKCS7);
        Console.WriteLine("aes3 " + a3.KeySize + " " + Hex(e3) + " " + Hex(c3) + " " + (Hex(a3.DecryptEcb(e3, PaddingMode.PKCS7)) == Hex(pt3)) + " " + (Hex(a3.DecryptCbc(c3, iv3, PaddingMode.PKCS7)) == Hex(pt3)));
        Aes a4 = Aes.Create(); a4.Key = Convert.FromHexString("e546d53ec8e2a1257bdb256c9b3e4fbb498146ef7030cbf9537252dcceadd764"); UInt8[] iv4 = Convert.FromHexString("b6a32fbb09adeae109c4a99720397535"); UInt8[] pt4 = Convert.FromHexString("");
        UInt8[] e4 = a4.EncryptEcb(pt4, PaddingMode.PKCS7); UInt8[] c4 = a4.EncryptCbc(pt4, iv4, PaddingMode.PKCS7);
        Console.WriteLine("aes4 " + a4.KeySize + " " + Hex(e4) + " " + Hex(c4) + " " + (Hex(a4.DecryptEcb(e4, PaddingMode.PKCS7)) == Hex(pt4)) + " " + (Hex(a4.DecryptCbc(c4, iv4, PaddingMode.PKCS7)) == Hex(pt4)));
        Aes f0 = Aes.Create(); f0.Key = Convert.FromHexString("000102030405060708090a0b0c0d0e0f"); Console.WriteLine("fips0 " + Hex(f0.EncryptEcb(Convert.FromHexString("00112233445566778899aabbccddeeff"), PaddingMode.None)));
        Aes f1 = Aes.Create(); f1.Key = Convert.FromHexString("000102030405060708090a0b0c0d0e0f1011121314151617"); Console.WriteLine("fips1 " + Hex(f1.EncryptEcb(Convert.FromHexString("00112233445566778899aabbccddeeff"), PaddingMode.None)));
        Aes f2 = Aes.Create(); f2.Key = Convert.FromHexString("000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f"); Console.WriteLine("fips2 " + Hex(f2.EncryptEcb(Convert.FromHexString("00112233445566778899aabbccddeeff"), PaddingMode.None)));
        Aes p = Aes.Create(); p.Key = Convert.FromHexString("000102030405060708090a0b0c0d0e0f"); UInt8[] three = new UInt8[] { 1, 2, 3 };
        Console.WriteLine("padding " + Hex(p.EncryptEcb(three, PaddingMode.Zeros)) + " " + Hex(p.DecryptEcb(p.EncryptEcb(three, PaddingMode.Zeros), PaddingMode.Zeros)) + " " + Hex(p.DecryptEcb(p.EncryptEcb(three, PaddingMode.ANSIX923), PaddingMode.ANSIX923)) + " " + Hex(p.DecryptEcb(p.EncryptEcb(three, PaddingMode.ISO10126), PaddingMode.ISO10126)));
        Boolean bad = false; try { p.DecryptEcb(new UInt8[16], PaddingMode.PKCS7); } catch (CryptographicException) { bad = true; } Boolean badKey = false; try { p.Key = new UInt8[7]; } catch (CryptographicException) { badKey = true; }
        p.IV = Convert.FromHexString("000102030405060708090a0b0c0d0e0f"); ICryptoTransform enc = p.CreateEncryptor(); UInt8[] sealedData = enc.TransformFinalBlock(three, 0, 3); Console.WriteLine("transform " + Hex(sealedData) + " " + Hex(p.CreateDecryptor().TransformFinalBlock(sealedData, 0, sealedData.Length)) + " " + bad + " " + badKey + " " + p.Key.Length + " " + p.IV.Length);
        AesGcm g0 = new AesGcm(Convert.FromHexString("00000000000000000000000000000000")); UInt8[] gp0 = Convert.FromHexString("00000000000000000000000000000000"); UInt8[] gc0 = new UInt8[gp0.Length]; UInt8[] gt0 = new UInt8[16]; g0.Encrypt(Convert.FromHexString("000000000000000000000000"), gp0, gc0, gt0, Convert.FromHexString(""));
        UInt8[] gd0 = new UInt8[gp0.Length]; g0.Decrypt(Convert.FromHexString("000000000000000000000000"), gc0, gt0, gd0, Convert.FromHexString("")); Console.WriteLine("gcm0 " + Hex(gc0) + " " + Hex(gt0) + " " + (Hex(gd0) == Hex(gp0)));
        AesGcm g1 = new AesGcm(Convert.FromHexString("feffe9928665731c6d6a8f9467308308")); UInt8[] gp1 = Convert.FromHexString("d9313225f88406e5a55909c5aff5269a86a7a9531534f7da2e4c303d8a318a721c3c0c95956809532fcf0e2449a6b525b16aedf5aa0de657ba637b39"); UInt8[] gc1 = new UInt8[gp1.Length]; UInt8[] gt1 = new UInt8[16]; g1.Encrypt(Convert.FromHexString("cafebabefacedbaddecaf888"), gp1, gc1, gt1, Convert.FromHexString("feedfacedeadbeeffeedfacedeadbeefabaddad2"));
        UInt8[] gd1 = new UInt8[gp1.Length]; g1.Decrypt(Convert.FromHexString("cafebabefacedbaddecaf888"), gc1, gt1, gd1, Convert.FromHexString("feedfacedeadbeeffeedfacedeadbeefabaddad2")); Console.WriteLine("gcm1 " + Hex(gc1) + " " + Hex(gt1) + " " + (Hex(gd1) == Hex(gp1)));
        AesGcm g2 = new AesGcm(Convert.FromHexString("00000000000000000000000000000000")); UInt8[] gp2 = Convert.FromHexString(""); UInt8[] gc2 = new UInt8[gp2.Length]; UInt8[] gt2 = new UInt8[16]; g2.Encrypt(Convert.FromHexString("000000000000000000000000"), gp2, gc2, gt2, Convert.FromHexString(""));
        UInt8[] gd2 = new UInt8[gp2.Length]; g2.Decrypt(Convert.FromHexString("000000000000000000000000"), gc2, gt2, gd2, Convert.FromHexString("")); Console.WriteLine("gcm2 " + Hex(gc2) + " " + Hex(gt2) + " " + (Hex(gd2) == Hex(gp2)));

        // The authentication: a changed byte, a changed tag, a changed associated data are refused; no associated data is the empty one.
        UInt8[] nonce = Convert.FromHexString("cafebabefacedbaddecaf888");
        UInt8[] aad = Convert.FromHexString("feedface");
        UInt8[] msg = Convert.FromHexString("0102030405060708090a0b0c0d0e0f1011");
        AesGcm gg = new AesGcm(Convert.FromHexString("feffe9928665731c6d6a8f9467308308"));
        UInt8[] cc = new UInt8[msg.Length]; UInt8[] tt = new UInt8[16];
        gg.Encrypt(nonce, msg, cc, tt, aad);
        UInt8[] back = new UInt8[msg.Length];
        Int32 refused = 0;
        UInt8[] cc2 = Clone(cc); cc2[3] = (UInt8)(cc2[3] ^ 1);
        UInt8[] tt2 = Clone(tt); tt2[15] = (UInt8)(tt2[15] ^ 0x80);
        try { gg.Decrypt(nonce, cc2, tt, back, aad); } catch (AuthenticationTagMismatchException) { refused++; }
        try { gg.Decrypt(nonce, cc, tt2, back, aad); } catch (AuthenticationTagMismatchException) { refused++; }
        try { gg.Decrypt(nonce, cc, tt, back, new UInt8[] { 1 }); } catch (CryptographicException) { refused++; }
        try { gg.Decrypt(nonce, cc, tt, back); } catch (AuthenticationTagMismatchException) { refused++; }
        gg.Decrypt(nonce, cc, tt, back, aad);
        UInt8[] t3 = new UInt8[16]; UInt8[] cx = new UInt8[msg.Length];
        gg.Encrypt(nonce, msg, cx, t3);
        UInt8[] back2 = new UInt8[msg.Length];
        gg.Decrypt(nonce, cx, t3, back2, new UInt8[0]);
        Console.WriteLine("gcm-auth " + refused + " " + Hex(back) + " " + Hex(back2));

        UInt8[] ck = new UInt8[32]; for (Int32 i = 0; i < 32; i++) ck[i] = (UInt8)(0x80 + i);
        UInt8[] cn = Convert.FromHexString("070000004041424344454647");
        UInt8[] cp = Text.Encoding.UTF8.GetBytes("Ladies and Gentlemen of the class of '99: If I could offer you only one tip for the future, sunscreen would be it.");
        UInt8[] cca = Convert.FromHexString("50515253c0c1c2c3c4c5c6c7");
        ChaCha20Poly1305 ch = new ChaCha20Poly1305(ck);
        UInt8[] ce = new UInt8[cp.Length]; UInt8[] ct = new UInt8[16];
        ch.Encrypt(cn, cp, ce, ct, cca);
        UInt8[] cd = new UInt8[cp.Length];
        ch.Decrypt(cn, ce, ct, cd, cca);
        Boolean cbad = false; ce[0] = (UInt8)(ce[0] ^ 1); try { ch.Decrypt(cn, ce, ct, cd, cca); } catch (AuthenticationTagMismatchException) { cbad = true; }
        ce[0] = (UInt8)(ce[0] ^ 1);
        Console.WriteLine("chacha " + Hex(ce) + " " + Hex(ct) + " " + (Hex(cd) == Hex(cp)) + " " + cbad);
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("e7eee7615ef35f30e49b482e15cae75007201e12617b0feda7e1647796ff022b")); UInt8[] pp = Convert.FromHexString(""); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("ea8ed02a82a175930f2337cd"), pp, oo, new UInt8[16]); Console.WriteLine("chacha0 " + Hex(oo)); }
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("3794c52208006d6b1af0c0cbd625658aac2c9faa07d13c447e33051eeef95a60")); UInt8[] pp = Convert.FromHexString("0a"); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("e56143d6c43bcad76c008a9b"), pp, oo, new UInt8[16]); Console.WriteLine("chacha1 " + Hex(oo)); }
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("6b5fc933154a6de28404a897c525262e6a7c07bcbee841f745c55d4e9f747f61")); UInt8[] pp = Convert.FromHexString("c883d7fb9659234074f5258f6c68082389d2e47f1e175a90bc432fb946e6a9471109f3b79f110a26f6229fa3452526e7bc1642aeb42bf227d50fff07c3c206"); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("5164c6f728d718353713827a"), pp, oo, new UInt8[16]); Console.WriteLine("chacha2 " + Hex(oo)); }
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("24292e3b83d5a9c6eae1ec2a0f9e2cf60b7539fef88205bc9a496756afe2ff7b")); UInt8[] pp = Convert.FromHexString("44feb314208d5639e6f18c6dd3c3fca1e7a426108e158fb59e0945cfe8610c887948183be437bc276566f3835b05f1125b738bb151c9722cd2c642e6e86403c0"); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("a7cf8065dc666dc470a26b45"), pp, oo, new UInt8[16]); Console.WriteLine("chacha3 " + Hex(oo)); }
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("afeda768323f6d7cc72c9ea48608b22a13e1afd78cf90e6f20db1158ab47f04c")); UInt8[] pp = Convert.FromHexString("488bfe66d23a02c10e16cd3efb2f5521ead3ce897ef2fc41addef3a23762d60f85420b12634f740691a4b57dff35ff3e8065df0bc0d351686f6e4577b15ca1a163"); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("e1fc2c71e09454839fc36a9b"), pp, oo, new UInt8[16]); Console.WriteLine("chacha4 " + Hex(oo)); }
        { ChaCha20Poly1305 c = new ChaCha20Poly1305(Convert.FromHexString("6f6331447a432d84c631ded74066ce093166b7b83baf6024f6360c13f64b615e")); UInt8[] pp = Convert.FromHexString("c8efdab5dc6bbf0614665cd0e8b8bdcf63543007a52bcf61ae848f3b51cf44a8bddd5ccf695e24ae9af03305b619768b99ac6ecf5d27c7fe6d3dca0b3a377983e3cd1964c0053284808daed433e32717c551c5f156fd1ddbfdd791cc9fbb92f78a91970d077d1550d1c71ba1cb19a32572dbf4807c1732ef497d3a19d5e93c681ab64f3fbae247d5e986d6ba4694417af63a9eb78c8b618e7a617f64141f048a84d90d1334718e252c5278bff7f5b56badaffd44263de56de3d984c74dbc4ea6945edabd31eca528"); UInt8[] oo = new UInt8[pp.Length]; c.Encrypt(Convert.FromHexString("3a68585090301f44ec2731a7"), pp, oo, new UInt8[16]); Console.WriteLine("chacha5 " + Hex(oo)); }

    }
}

// The hash functions MD5, SHA1, SHA256, SHA384, SHA512 against the values of Python (hashlib), HMAC, PBKDF2, HKDF, CRC32 and Adler32, the bytes in
// pieces (TransformBlock), the random numbers of the system. The lengths are those of the edges of the blocks (55, 56, 63, 64, 111, 112 ...).

/* EXPECT

0 d41d8cd98f00b204e9800998ecf8427e da39a3ee5e6b4b0d3255bfef95601890afd80709 e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855 38b060a751ac96384cd9327eb1b1e36a21fdb71114be07434c0cc7bf63f6e1da274edebfe76f65fbd51ad2f14898b95b cf83e1357eefb8bdf1542850d66d8007d620e4050b5715dc83f4a921d36ce9ce47d0d13c5d85f2b0ff8318d2877eec2f63b931bd47417a81a538327af927da3e
1 900150983cd24fb0d6963f7d28e17f72 a9993e364706816aba3e25717850c26c9cd0d89d ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad cb00753f45a35e8bb5a03d699ac65007272c32ab0eded1631a8b605a43ff5bed8086072ba1e7cc2358baeca134c825a7 ddaf35a193617abacc417349ae20413112e6fa4e89a97ea20a9eeee64b55d39a2192992a274fc1a836ba3c23a3feebbd454d4423643ce80e2a9ac94fa54ca49f
2 9e107d9d372bb6826bd81d3542a419d6 2fd4e1c67a2d28fced849ee1bb76e7391b93eb12 d7a8fbb307d7809469ca9abcb0082e4f8d5651e46d3cdb762d02d0bf37c9e592 ca737f1014a48f4c0b6dd43cb177b0afd9e5169367544c494011e3317dbf9a509cb1e5dc1e85a941bbee3d7f2afbc9b1 07e547d9586f6a73f73fbac0435ed76951218fb7d0c8d788a309d785436bbb642e93a252a954f23912547d1e8a3b5ed6e1bfd7097821233fa0538f3db854fee6
3 ef1772b6dff9a122358552954ad0df65 c1c8bbdc22796e28c0e15163d20899b65621d65a 9f4390f8d30c2dd92ec9f095b65e2b9ae9b0a925a5258e241c9f1e910f734318 5d91ac7e74e62b5c728904b40f10784d66b7af9cb6302123e48c92f0432ceb8d2a92c02de77dcb29ed75c4b42bde46f4 b0220c772cbf6c1822e2cb38a437d0e1d58772417a4bbb21c961364f8b6143e05aa6316dca8d1d7b19e16448419076395f6086cb55101fbd6d5497b148e1745f
4 3b0c8ac703f828b04c6c197006d17218 c2db330f6083854c99d4b5bfb6e8f29f201be699 b35439a4ac6f0948b6d6f9e3c6af0f5f590ce20f1bde7090ef7970686ec6738a 8a8d9649ea04e993a6ca7135af7e3392cc5fca84f8531cac7aa3feed4eb98f55dcbe0f3284b61c6f35f98b02cc644b4c 962b64aae357d2a4fee3ded8b539bdc9d325081822b0bfc55583133aab44f18bafe11d72a7ae16c79ce2ba620ae2242d5144809161945f1367f41b3972e26e04
5 b06521f39153d618550606be297466d5 03f09f5b158a7a8cdad920bddc29b81c18a551f5 7d3e74a05d7db15bce4ad9ec0658ea98e3f06eeecf16b4c6fff2da457ddc2f34 7e7f097e95b52bb8f53383450ecaf9868187c130981730c03b6d573adfc0b991e365244e5b4bfa082bfb43c517d37120 c1b0f5c6d3b03dfe4a2602e67242f54e344090b66e01100a469b129f583f016c7e27dddeaa438393dcc7ec54b0b57c9ba7af007f9b56db5f6fb677d972a31362
6 014842d480b571495a4a0363793f7367 0098ba824b5c16427bd7a1122a5a442a25ec644d ffe054fe7ae0cb6dc65c3af9b61d5209f439851db43d0ba5997337df154668eb 2e404b9339da795776e510d96930b3be2904c500395b8cb7413334b82d4dec413b4b8113045a05bbbcff846f027423f6 01d35c10c6c38c2dcf48f7eebb3235fb5ad74a65ec4cd016e2354c637a8fb49b695ef3c1d6f7ae4cd74d78cc9c9bcac9d4f23a73019998a7f73038a5c9b2dbde
7 c743a45e0d2e6a95cb859adae0248435 11655326c708d70319be2610e8a57d9a5b959d3b 635361c48bb9eab14198e76ea8ab7f1a41685d6ad62aa9146d301d4f17eb0ae0 a2b797de45aa1d20594e2ea0cb1801d6dd7ffa3a58281c37dde04029f1c98157bb6eb005e90dd76b79a1d6ddd52dd58d b83086cd8494e55708ad7ecd82dfb4bca1bda61ecbb7caf0c68967902e709345e5d8305eb7ac0d588afc6cbb75161aa9c8c7e0ea986bd833dafe5e1ccd37345a
8 089f243d1e831c5879aa375ee364a06e ac877859d427d9192054eea8feb3b8a403ef83a5 6374f73208854473827f6f6a3f43b1f53eaa3b82c21c1a6d69a2110b2a79baad 3c37955051cb5c3026f94d551d5b5e2ac38d572ae4e07172085fed81f8466b8f90dc23a8ffcdea0b8d8e58e8fdacc80a fa9121c7b32b9e01733d034cfc78cbf67f926c7ed83e82200ef86818196921760b4beff48404df811b953828274461673c68d04e297b0eb7b2b4d60fc6b566a2
9 9146ef3527c7cfcc66dc615c3986e391 689993727ba37386bb032495e9dbdfb4dd1ba744 f54353008a2553262ecdc4a34749563ba0950e8b0fc8652780b0a614b99683c1 187d4e07cb306103c69967bf544d0dfbe9042577599c73c330abc0cb64c61236d5ed565ee19119d8c31779a38f791fcd c01d080efd492776a1c43bd23dd99d0a2e626d481e16782e75d54c2503b5dc32bd05f0f1ba33e568b88fd2d970929b719ecbb152f58f130a407c8830604b70ca
10 8a7bd0732ed6a28ce75f6dabc90e1613 ee971065aaa017e0632a8ca6c77bb3bf8b1dfc56 31eba51c313a5c08226adf18d4a359cfdfd8d2e816b13f4af952f7ea6584dcfb c2fbb1911d6889e3db556b482236ab82f3c736f00a22c088641a09fdbbca27e3f1e3b6235bad20aee1ca083c76ac590c 130396a75cb483f2eee8c56d8a668bb3d2641f5243212c0bee2bd33da096ad9eb8179fe18f9eaacf76e09fae9de4c3f14ba13341e345be05bf76c182cc3468cb
11 5f61c0ccad4cac44c75ff505e1f1e537 f34c1488385346a55709ba056ddd08280dd4c6d6 2f3d335432c70b580af0e8e1b3674a7c020d683aa5f73aaaedfdc55af904c21c ca2f7755efa04d43651f9bcb466044511102e472c2a3981c836b487ee4508ca8461f8c396653123400762de4d6d17e63 f241de612b01aa2fa3cf01531d2a8e5e17fc761dfd48a704a834a47f57d6eade7804ecc39be42fdef16ec6adeaf7c01c2fd0c4cc97d3860907cfa4a3b36d0c05
12 020406e1d05cdc2aa287641f7ae2cc39 89d95fa32ed44a7c610b7ee38517ddf57e0bb975 c57e9278af78fa3cab38667bef4ce29d783787a2f731d4e12200270f0c32320a 9bd06b1763c2cf7aef40e795dc65bc96d59c41b537f3ad72ebdefd485476b5717c1aeb37c327fe9c1831b12b9efd08ae 828613968b501dc00a97e08c73b118aa8876c26b8aac93df128502ab360f91bab50a51e088769a5c1eff4782ace147dce3642554199876374291f5d921629502
13 e510683b3f5ffe4093d021808bc6ff70 ad5b3fdbcb526778c2839d2f151ea753995e26a0 6836cf13bac400e9105071cd6af47084dfacad4e5e302c94bfed24e013afb73e edb12730a366098b3b2beac75a3bef1b0969b15c48e2163c23d96994f8d1bef760c7e27f3c464d3829f56c0d53808b0b b73d1929aa615934e61a871596b3f3b33359f42b8175602e89f7e06e5f658a243667807ed300314b95cacdd579f3e33abdfbe351909519a846d465c59582f321
14 b325dc1c6f5e7a2b7cf465b9feab7948 d96debf1bdcbc896e6c134ea76e8141f40d78536 c12cb024a2e5551cca0e08fce8f1c5e314555cc3fef6329ee994a3db752166ae 39b6f5a7b0e781dbc419f72e49b30eaac10f2c98c4403bc610da31067fd1b48f324138c8615d2b496d08d73d5e865326 4f681e0bd53cda4b5a2041cc8a06f2eabde44fb16c951fbd5b87702f07aeab611565b19c47fde30587177ebb852e3971bbd8d3fd30da18d71037dfbd98420429
15 e2c865db4162bed963bfaa9ef6ac18f0 4916d6bdb7f78e6803698cab32d1586ea457dfc8 40aff2e9d2d8922e47afd4648e6967497158785fbd1da870e7110266bf944880 ffdaebff65ed05cf400f0221c4ccfb4b2104fb6a51f87e40be6c4309386bfdec2892e9179b34632331a59592737db5c5 1e7b80bc8edc552c8feeb2780e111477e5bc70465fac1a77b29b35980c3f0ce4a036a6c9462036824bd56801e62af7e9feba5c22ed8a5af877bf7de117dcac6d
16 398533d48111e9f664b1f64cb10c4b63 c3efa690fa3fdd2e2526853eed670538ea127638 44f8354494a5ba03ba1792a8d3e9c534c47a9181980fde7a3f44b06ef2ae7c7f f096805600f4ca46f56b08074af11e7ec1da65cc3a66457c11ae0724d0c2e3912428dbc43d4ebc1cd0d7886109b07580 ae13575c5d98bfa689617bb19f0f55efdd52b39397fd620bcd1fbc03fda979e6b69bfba24698176eafe766d31c48b70273b03198064323082e04cc4eb9126310
hmac0 80070713463e7749b90c2dc24911e275 de7c9b85b8b78aa6bc8a7a36f70a90701c9db4d9 f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8 d7f4727e2c0b39ae0f1e40cc96f60242d5b7801841cea6fc592c5d3e1ae50700582a96cf35e1e554995fe4e03381c237 b42af09057bac1e2d41708e48a902e09b5ff7f12ab428a4fe86653c73dd248fb82f948a549f7b791a5b41915ee4d1ec3935357e4e2317250d0372afa2ebeeb3a
hmac1 74e6f7298a9c2d168935f58c001bad88 fbdb1d1b18aa6c08324b7d64b71fb76370690e1d b613679a0814d9ec772f95d778c35fc5ff1697c493715653c6c712144292c5ad 6c1f2ee938fad2e24bd91298474382ca218c75db3d83e114b3d4367776d14d3551289e75e8209cd4b792302840234adc b936cee86c9f87aa5d3c6f2e84cb5a4239a5fe50480a6ec66b70ab5b1f4ac6730c6c515421b327ec1d69402e53dfb49ad7381eb067b338fd7b0cb22247225d47
hmac2 724bc5854c8911d8221b1b48ac58ffda 25d441286313849e132956d254784282bd8e8afd 0163658d479ec73f2b801df07141db1426aaae2c6b5e8e6d9e6789f92f5e2b4f b43d9b641c5b4566ffa375032128130382b21cd30639b529f1748825aa451da98dc91ad6d023bcb2c81849996cbd05a7 854e242c54ce5f31621a1f809881b3439c0a77fd594dc546b9b3a957cf6f7b5475a1302be9fde1ece18531982eaa2141907c8b2fbd8bec2e5b19b8312ace3f2b
hmac3 7828ce156d996f409a5a98857428baa3 b107fd9281615ae0080f8b9ba417d1f826332b02 5514dd2568ba336bb51eb5fde0faae14fcadce23da3d39c125f75e5a14c0b239 21e1ba56f255586a3ea7d68dcd93a528456172b81017ec05448a47cd4f07555af5a5330ad5825460fe59368ee71699fc b0d973a34efe854209bdfd523ccf4dd54848e015e1882b6731eac329746143425e117e1b4bd38d0afb2e715f45e49d566a73145060b62c2913a1aa6f73dc1629
hmac4 0e4637a633c99d4f8d0c3e2547a185a8 c0a6c0bd568da86aced1f0a03178bf864560fc26 5b88aad7d0abf6f6705a10b52ce5cb0f0e7456ed646b525e4f06dc25c4cedfa9 c0c10aab81db406ea7c554f390b5ea69f08439b6d66168b4b266f9503659a82ee22484ade2e1d4fc071617905643d209 b3327a783059e7fa5af7b4836f7b7d3a9403e96a2cb5fd4dd50a78b3eb9b4e71111fc2286d58ea8f997d4271e709ae184d7d825cbab47c392970b4d84190b9c3
pbkdf2 ea6c014dc72d6f8ccd1ed92ace1d41f0d8de8957 07e6997180cf7f12904f04100d405d34888fdf62af6d506a0ecc23b196fe99d8675294ec5aa7944b6a86c51fd97051bbefad f03104b7e5cd219659352c9311245f41ff1101f5263fc6bd5f251eb185074aff5d10219513114ad16e2a5f2d6d33a1502200ff7d735c6af7a2557fbdc71838117c60ca442d52
pbkdf2-parts 65cc4b332e89aa90252ddca8fd3641d5b830f2216a6ab2669c15f30e652f542c1d55596e5443a6b5cd644c445bb9577fdfe74eab5c3c594b96956c228363c7e9
hkdf 077709362c2e32df0ddc3f0dc47bba6390b6c73bb50f9c3122ec844ad7c2b3e5 3cb25f25faacd57a90434f64d0362f2a2d2d0a90cf1a5a4c5db02d56ecc4c5bf34007208d5b887185865
hkdf2 f5fa02b18298a72a8c23898a8703472c6eb179dc204c03425c970e3b164bf90fff22d04836d0e2343bacc4e7cb6045faaa698e0e3b3eb91331306def1db8319e8a699b5ee45ab993847dc4df75bde023
crc0 00000000 00000001 00000000
crc1 414FA339 5BDC0FDA 39a34f41
crc2 29058C73 ADF67F81 738c0529
crc3 3B41C9E6 AAF4D4D0 e6c9413b
crc-inc 414FA339
pieces True True True
create 256 128 384 True 128
random 32 True True True True 0000
fixed True False False

*/

import System;

using System;
using System.IO.Hashing;
using System.Security.Cryptography;

class Program
{
    static UInt8[] Rep(Int32 value, Int32 count)
    {
        UInt8[] a = new UInt8[count];
        for (Int32 i = 0; i < count; i++)
            a[i] = (UInt8)value;

        return a;
    }

    static UInt8[] Seq()
    {
        UInt8[] a = new UInt8[256];
        for (Int32 i = 0; i < 256; i++)
            a[i] = (UInt8)i;

        return a;
    }

    static String Hex(UInt8[] bytes) => Convert.ToHexString(bytes).ToLower();

    static String H(String name, UInt8[] data) => Hex(HashAlgorithm.Create(name).ComputeHash(data));

    [EntryPoint]
    public static void Main()
    {
        UInt8[] d;
        d = new UInt8[0];
        Console.WriteLine("0 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Text.Encoding.UTF8.GetBytes("abc");
        Console.WriteLine("1 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Text.Encoding.UTF8.GetBytes("The quick brown fox jumps over the lazy dog");
        Console.WriteLine("2 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 55);
        Console.WriteLine("3 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 56);
        Console.WriteLine("4 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 63);
        Console.WriteLine("5 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 64);
        Console.WriteLine("6 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 65);
        Console.WriteLine("7 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 111);
        Console.WriteLine("8 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 112);
        Console.WriteLine("9 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 119);
        Console.WriteLine("10 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 120);
        Console.WriteLine("11 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 127);
        Console.WriteLine("12 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 128);
        Console.WriteLine("13 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(97, 129);
        Console.WriteLine("14 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Seq();
        Console.WriteLine("15 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        d = Rep(120, 1000);
        Console.WriteLine("16 " + H("MD5", d) + " " + H("SHA1", d) + " " + H("SHA256", d) + " " + H("SHA384", d) + " " + H("SHA512", d));
        UInt8[] k;
        k = Text.Encoding.UTF8.GetBytes("key"); d = Text.Encoding.UTF8.GetBytes("The quick brown fox jumps over the lazy dog");
        Console.WriteLine("hmac0 " + Hex(new HMACMD5(k).ComputeHash(d)) + " " + Hex(new HMACSHA1(k).ComputeHash(d)) + " " + Hex(new HMACSHA256(k).ComputeHash(d)) + " " + Hex(new HMACSHA384(k).ComputeHash(d)) + " " + Hex(HMACSHA512.HashData(k, d)));
        k = new UInt8[0]; d = new UInt8[0];
        Console.WriteLine("hmac1 " + Hex(new HMACMD5(k).ComputeHash(d)) + " " + Hex(new HMACSHA1(k).ComputeHash(d)) + " " + Hex(new HMACSHA256(k).ComputeHash(d)) + " " + Hex(new HMACSHA384(k).ComputeHash(d)) + " " + Hex(HMACSHA512.HashData(k, d)));
        k = Rep(107, 200); d = Text.Encoding.UTF8.GetBytes("data");
        Console.WriteLine("hmac2 " + Hex(new HMACMD5(k).ComputeHash(d)) + " " + Hex(new HMACSHA1(k).ComputeHash(d)) + " " + Hex(new HMACSHA256(k).ComputeHash(d)) + " " + Hex(new HMACSHA384(k).ComputeHash(d)) + " " + Hex(HMACSHA512.HashData(k, d)));
        k = Rep(107, 64); d = Rep(120, 300);
        Console.WriteLine("hmac3 " + Hex(new HMACMD5(k).ComputeHash(d)) + " " + Hex(new HMACSHA1(k).ComputeHash(d)) + " " + Hex(new HMACSHA256(k).ComputeHash(d)) + " " + Hex(new HMACSHA384(k).ComputeHash(d)) + " " + Hex(HMACSHA512.HashData(k, d)));
        k = Rep(107, 128); d = Text.Encoding.UTF8.GetBytes("abc");
        Console.WriteLine("hmac4 " + Hex(new HMACMD5(k).ComputeHash(d)) + " " + Hex(new HMACSHA1(k).ComputeHash(d)) + " " + Hex(new HMACSHA256(k).ComputeHash(d)) + " " + Hex(new HMACSHA384(k).ComputeHash(d)) + " " + Hex(HMACSHA512.HashData(k, d)));
        Console.WriteLine("pbkdf2 " + Hex(Rfc2898DeriveBytes.Pbkdf2("password", Text.Encoding.UTF8.GetBytes("salt"), 2, HashAlgorithmName.SHA1, 20)) + " " + Hex(Rfc2898DeriveBytes.Pbkdf2("password", Text.Encoding.UTF8.GetBytes("salt"), 100, HashAlgorithmName.SHA256, 50)) + " " + Hex(Rfc2898DeriveBytes.Pbkdf2("p", Text.Encoding.UTF8.GetBytes("s"), 3, HashAlgorithmName.SHA512, 70)));
        Rfc2898DeriveBytes dk = new Rfc2898DeriveBytes("password", Text.Encoding.UTF8.GetBytes("salt"), 5, HashAlgorithmName.SHA256);
        Console.WriteLine("pbkdf2-parts " + Hex(dk.GetBytes(10)) + Hex(dk.GetBytes(30)) + Hex(dk.GetBytes(24)));
        UInt8[] ikm = Rep(11, 22); UInt8[] salt = new Span<UInt8>(Seq(), 0, 13).ToArray(); UInt8[] info = new UInt8[10]; for (Int32 i = 0; i < 10; i++) info[i] = (UInt8)(0xF0 + i);
        Console.WriteLine("hkdf " + Hex(HKDF.Extract(HashAlgorithmName.SHA256, ikm, salt)) + " " + Hex(HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 42, salt, info)));
        Console.WriteLine("hkdf2 " + Hex(HKDF.DeriveKey(HashAlgorithmName.SHA512, ikm, 80, null, null)));
        d = new UInt8[0];
        Console.WriteLine("crc0 " + Crc32.HashToUInt32(d).ToString("X8") + " " + Adler32.HashToUInt32(d).ToString("X8") + " " + Hex(Crc32.Hash(d)));
        d = Text.Encoding.UTF8.GetBytes("The quick brown fox jumps over the lazy dog");
        Console.WriteLine("crc1 " + Crc32.HashToUInt32(d).ToString("X8") + " " + Adler32.HashToUInt32(d).ToString("X8") + " " + Hex(Crc32.Hash(d)));
        d = Seq();
        Console.WriteLine("crc2 " + Crc32.HashToUInt32(d).ToString("X8") + " " + Adler32.HashToUInt32(d).ToString("X8") + " " + Hex(Crc32.Hash(d)));
        d = Rep(120, 1000);
        Console.WriteLine("crc3 " + Crc32.HashToUInt32(d).ToString("X8") + " " + Adler32.HashToUInt32(d).ToString("X8") + " " + Hex(Crc32.Hash(d)));
        Crc32 inc = new Crc32(); inc.Append(Text.Encoding.UTF8.GetBytes("The quick brown ")); inc.Append(Text.Encoding.UTF8.GetBytes("fox jumps over the lazy dog")); Console.WriteLine("crc-inc " + inc.GetCurrentHashAsUInt32().ToString("X8"));

        // The bytes in pieces are the same hash; the hash can be asked again; the stream.
        SHA256 sha = new SHA256();
        UInt8[] whole = Seq();
        sha.TransformBlock(whole, 0, 100, null, 0);
        sha.TransformBlock(whole, 100, 56, null, 0);
        sha.TransformFinalBlock(whole, 156, 100);
        Console.WriteLine("pieces " + (Hex(sha.Hash) == Hex(SHA256.HashData(whole))) + " " + (Hex(sha.ComputeHash(whole)) == Hex(SHA256.HashData(whole))) + " " + (Hex(sha.ComputeHash(new IO.MemoryStream(whole))) == Hex(SHA256.HashData(whole))));
        Console.WriteLine("create " + HashAlgorithm.Create("sha-256").HashSize + " " + HashAlgorithm.Create("MD5").HashSize + " " + HashAlgorithm.Create(HashAlgorithmName.SHA384).HashSize + " " + (HashAlgorithm.Create("none") == null) + " " + HashAlgorithm.Create("SHA512").BlockSize);

        // The random numbers.
        UInt8[] r1 = RandomNumberGenerator.GetBytes(32);
        UInt8[] r2 = RandomNumberGenerator.GetBytes(32);
        Int32 zeros = 0;
        for (Int32 i = 0; i < 32; i++)
            if (r1[i] == 0) zeros++;
        Boolean inRange = true;
        Int32[] seen = new Int32[6];
        for (Int32 i = 0; i < 300; i++)
        {
            Int32 v = RandomNumberGenerator.GetInt32(3, 9);
            if (v < 3 || v >= 9) inRange = false; else seen[v - 3]++;
        }
        Boolean all = true;
        for (Int32 i = 0; i < 6; i++)
            if (seen[i] == 0) all = false;
        UInt8[] part = new UInt8[10];
        RandomNumberGenerator.Fill(part, 2, 5);
        Console.WriteLine("random " + r1.Length + " " + (zeros < 16) + " " + (Hex(r1) != Hex(r2)) + " " + inRange + " " + all + " " + part[0] + part[1] + part[7] + part[9]);

        Console.WriteLine("fixed " + CryptographicOperations.FixedTimeEquals(Seq(), Seq()) + " " + CryptographicOperations.FixedTimeEquals(Seq(), Rep(1, 256)) + " " + CryptographicOperations.FixedTimeEquals(new UInt8[2], new UInt8[3]));

    }
}

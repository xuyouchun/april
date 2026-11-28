// BitConverter, Convert, Guid, Version, HashCode, Random, and the new members of String and Char.

/* EXPECT

bits 4607182418800017408 3 1065353216 0.5 -4611686018427387904
bytes 01-02-03-04 16909060 -2 1 4 3.5
tostring 1010 ff -ff 255 -255 48879
rounding 2 4 -2 3
hex 0AFF10 3 255
base64 TWFu TWE= TQ== Man 11
guid 6f9619ff-8b86-d011-b42d-00c04fc964ff 6f9619ff8b86d011b42d00c04fc964ff {6f9619ff-8b86-d011-b42d-00c04fc964ff} True True False 36 4
version 1.2.3 1.2 True False 3 True
hashcode True True False
random True True
string 0 True True 1 1 abc a,b,c 3 2
strings 2 ,1,2,3 b|c A 1
char True False True True True False 128512

*/

import System;

using System;
using System.Collections;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("bits " + BitConverter.DoubleToInt64Bits(1.0) + " " + BitConverter.Int64BitsToDouble(4613937818241073152) + " "
                          + BitConverter.SingleToInt32Bits(1.0f) + " " + BitConverter.Int32BitsToSingle(1056964608) + " "
                          + BitConverter.DoubleToInt64Bits(-2.0));

        UInt8[] bytes = BitConverter.GetBytes(67305985);
        Console.WriteLine("bytes " + BitConverter.ToString(new UInt8[] { 1, 2, 3, 4 }) + " " + BitConverter.ToInt32(new UInt8[] { 4, 3, 2, 1 }, 0)
                          + " " + BitConverter.ToInt16(BitConverter.GetBytes((Int16)(-2)), 0) + " " + bytes[0] + " " + bytes[3] + " "
                          + BitConverter.ToDouble(BitConverter.GetBytes(3.5), 0));

        Console.WriteLine("tostring " + Convert.ToString((Int64)10, 2) + " " + Convert.ToString((Int64)255, 16) + " " + Convert.ToString((Int64)(-255), 16) + " "
                          + Convert.ToInt32("ff", 16) + " " + Convert.ToInt64("-ff", 16) + " " + Convert.ToInt32("BEEF", 16));

        Console.WriteLine("rounding " + Convert.ToInt32(2.5) + " " + Convert.ToInt32(3.5) + " " + Convert.ToInt32(-2.5) + " " + Convert.ToInt32(3.2));

        UInt8[] data = new UInt8[] { 10, 255, 16 };
        Console.WriteLine("hex " + Convert.ToHexString(data) + " " + Convert.FromHexString("0AFF10").Length + " " + Convert.FromHexString("0AFF10")[1]);

        UInt8[] man = Convert.FromBase64String("TWFu");
        String manText = String.FromChars(new Char[] { (Char)man[0], (Char)man[1], (Char)man[2] });
        Console.WriteLine("base64 " + Convert.ToBase64String(new UInt8[] { 77, 97, 110 }) + " " + Convert.ToBase64String(new UInt8[] { 77, 97 }) + " "
                          + Convert.ToBase64String(new UInt8[] { 77 }) + " " + manText + " " + Convert.FromBase64String("aGVsbG8gd29ybGQ=").Length);

        Guid g = Guid.Parse("6F9619FF-8B86-D011-B42D-00C04FC964FF");
        Guid fresh = Guid.NewGuid();
        Console.WriteLine("guid " + g + " " + g.ToString("N") + " " + g.ToString("B") + " " + (Guid.Parse(g.ToString()) == g) + " "
                          + (fresh != Guid.Empty) + " " + (fresh == Guid.NewGuid()) + " " + fresh.ToString().Length + " " + fresh.ToString().Substring(14, 1));

        Version v = Version.Parse("1.2.3");
        Console.WriteLine("version " + v + " " + new Version(1, 2) + " " + (v.CompareTo(new Version(1, 2)) > 0) + " " + v.Equals(Version.Parse("1.2")) + " "
                          + v.Build + " " + (Version.Parse("2.0").CompareTo(Version.Parse("10.0")) < 0));

        Console.WriteLine("hashcode " + (HashCode.Combine(1, 2, 3) == HashCode.Combine(1, 2, 3)) + " " + (HashCode.Combine(1, 2) != HashCode.Combine(2, 1)) + " "
                          + (HashCode.Combine(1, 2, 3) == HashCode.Combine(1, 2, 4)));

        Random random = new Random(42);
        Boolean unique = false;
        UInt64 first = random.NextUInt64();
        for (Int32 k = 0; k < 10; k++)
            unique = unique || random.NextUInt64() != first;

        Console.WriteLine("random " + unique + " " + Double.IsFinite(random.NextGaussian()));

        String s = "Hello, World";
        Console.WriteLine("string " + String.Compare("a", "A", StringComparison.OrdinalIgnoreCase) + " " + s.StartsWith("hello", StringComparison.OrdinalIgnoreCase) + " "
                          + s.Contains("WORLD", StringComparison.OrdinalIgnoreCase) + " " + "a,b;c".IndexOfAny(new Char[] { ';', ',' }) + " "
                          + "aab".LastIndexOf('a', 1) + " " + "xxabcxx".Trim('x') + " " + String.Join(",", new String[] { "a", "b", "c" }) + " "
                          + "a,b;c".Split(new Char[] { ',', ';' }).Length + " " + "banana".Count('n'));

        List<String> list = new List<String>();
        list.Add("b"); list.Add("c");
        Console.WriteLine("strings " + "a,,b".Split(',', StringSplitOptions.RemoveEmptyEntries).Length + " " + String.Join(",", new String[] { "", "1", "2", "3" })
                          + " " + String.Join("|", list) + " " + "a".ToUpperInvariant() + " " + "a, b ,c".Split(',', StringSplitOptions.TrimEntries)[1].Length);

        Console.WriteLine("char " + Char.IsPunctuation('!') + " " + Char.IsSymbol('a') + " " + Char.IsControl('\n') + " " + Char.IsAsciiDigit('7') + " "
                          + Char.IsBetween('m', 'a', 'z') + " " + Char.IsSeparator('x') + " " + Char.ConvertToUtf32('\uD83D', '\uDE00'));
    }
}

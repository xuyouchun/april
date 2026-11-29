// XmlConvert: the names (checks, encoding), the values as the schema writes them.

/* EXPECT

-- names
True True True False False False False
True False True False False
True True True False True
True False True False True False True
True True False
a:b XmlException(The 'a b' name is not valid.) XmlException(The empty string '' is not a valid name.)
XmlException(The 'a:b' name is not valid.) 1-a XmlException(The 'a b' name is not valid.)
ok XmlException('0x0002' is an invalid character.) 2 XmlException(The string contains an invalid white space character.)
-1 2 1
-- encoding
a_x0020_b _x0031_a a:b a_x003A_b ok_name é_x0020_中
_x005F_x0041_ a_x003C_b_x003E_ 1_x0020_2
a b 1a _x0041_ a_x00_b _x0041 plain
= = = = = = = 
-- values
true false -12 12345678901 200 x 1.5
2.5 1 NaN INF -INF 1E20 1.5E-07 1.5
True True False False FormatException FormatException
42 -9000000000 7 255 -5 4000000000 18446744073709551615 65535
Infinity -Infinity NaN 1.25 1000 0.5 1.50 z
FormatException FormatException
2024-02-29T13:05:09.0000000Z True
True

*/

import System;

using System;
using System.Text.Xml;

class Program
{
    static String Check(Func<String> f)
    {
        try
        {
            return f();
        }
        catch (XmlException e)
        {
            return "XmlException(" + e.Message + ")";
        }
        catch (FormatException)
        {
            return "FormatException";
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("-- names");
        Console.WriteLine(XmlConvert.IsName("a") + " " + XmlConvert.IsName("a:b") + " " + XmlConvert.IsName("_x-1.2") + " " + XmlConvert.IsName("1a") + " " + XmlConvert.IsName("") + " " + XmlConvert.IsName("a b") + " " + XmlConvert.IsName("-a"));
        Console.WriteLine(XmlConvert.IsNCName("a") + " " + XmlConvert.IsNCName("a:b") + " " + XmlConvert.IsNmToken("1a") + " " + XmlConvert.IsNmToken("a b") + " " + XmlConvert.IsNmToken(""));
        Console.WriteLine(XmlConvert.IsName("été") + " " + XmlConvert.IsName("中文") + " " + XmlConvert.IsName("a·b") + " " + XmlConvert.IsName("·a") + " " + XmlConvert.IsName("à"));
        Console.WriteLine(XmlConvert.IsStartNameChar('a') + " " + XmlConvert.IsStartNameChar('1') + " " + XmlConvert.IsNameChar('1') + " " + XmlConvert.IsNameChar(' ') + " " + XmlConvert.IsXmlChar('\t') + " " + XmlConvert.IsXmlChar('\u0001') + " " + XmlConvert.IsWhitespaceChar('\r'));
        Console.WriteLine(XmlConvert.IsWhitespace("  \t\r\n") + " " + XmlConvert.IsWhitespace("") + " " + XmlConvert.IsWhitespace(" x "));
        Console.WriteLine(Check(() => XmlConvert.VerifyName("a:b")) + " " + Check(() => XmlConvert.VerifyName("a b")) + " " + Check(() => XmlConvert.VerifyName("")));
        Console.WriteLine(Check(() => XmlConvert.VerifyNCName("a:b")) + " " + Check(() => XmlConvert.VerifyNMTOKEN("1-a")) + " " + Check(() => XmlConvert.VerifyNMTOKEN("a b")));
        Console.WriteLine(Check(() => XmlConvert.VerifyXmlChars("ok")) + " " + Check(() => XmlConvert.VerifyXmlChars("a\u0002b")) + " " + Check(() => XmlConvert.VerifyWhitespace(" \n").Length.ToString()) + " " + Check(() => XmlConvert.VerifyWhitespace("x")));
        Console.WriteLine(XmlConvert.FindInvalidChar("abc") + " " + XmlConvert.FindInvalidChar("ab\u0000c") + " " + XmlConvert.FindInvalidChar("a￾"));

        Console.WriteLine("-- encoding");
        Console.WriteLine(XmlConvert.EncodeName("a b") + " " + XmlConvert.EncodeName("1a") + " " + XmlConvert.EncodeName("a:b") + " " + XmlConvert.EncodeLocalName("a:b") + " " + XmlConvert.EncodeName("ok_name") + " " + XmlConvert.EncodeName("é 中"));
        Console.WriteLine(XmlConvert.EncodeName("_x0041_") + " " + XmlConvert.EncodeName("a<b>") + " " + XmlConvert.EncodeNmToken("1 2"));
        Console.WriteLine(XmlConvert.DecodeName("a_x0020_b") + " " + XmlConvert.DecodeName("_x0031_a") + " " + XmlConvert.DecodeName("_x005F_x0041_") + " " + XmlConvert.DecodeName("a_x00_b") + " " + XmlConvert.DecodeName("_x0041") + " " + XmlConvert.DecodeName("plain"));
        String[] names = { "a b", "1x", "x:y z", "_x0020_", "中 é", "<tag>", "a_xyz_b" };

        foreach (String n in names)
            Console.Write(XmlConvert.DecodeName(XmlConvert.EncodeName(n)) == n ? "= " : "! ");

        Console.WriteLine();

        Console.WriteLine("-- values");
        Console.WriteLine(XmlConvert.ToString(true) + " " + XmlConvert.ToString(false) + " " + XmlConvert.ToString(-12) + " " + XmlConvert.ToString(12345678901L) + " " + XmlConvert.ToString((UInt8)200) + " " + XmlConvert.ToString('x') + " " + XmlConvert.ToString(1.5m));
        Console.WriteLine(XmlConvert.ToString(2.5) + " " + XmlConvert.ToString(1.0) + " " + XmlConvert.ToString(Double.NaN) + " " + XmlConvert.ToString(Double.PositiveInfinity) + " " + XmlConvert.ToString(Double.NegativeInfinity) + " " + XmlConvert.ToString(1e20) + " " + XmlConvert.ToString(1.5e-7) + " " + XmlConvert.ToString(1.5f));
        Console.WriteLine(XmlConvert.ToBoolean("true") + " " + XmlConvert.ToBoolean(" 1 ") + " " + XmlConvert.ToBoolean("false") + " " + XmlConvert.ToBoolean("0") + " " + Check(() => XmlConvert.ToBoolean("True").ToString()) + " " + Check(() => XmlConvert.ToBoolean("yes").ToString()));
        Console.WriteLine(XmlConvert.ToInt32(" 42 ") + " " + XmlConvert.ToInt64("-9000000000") + " " + XmlConvert.ToInt16("7") + " " + XmlConvert.ToByte("255") + " " + XmlConvert.ToSByte("-5") + " " + XmlConvert.ToUInt32("4000000000") + " " + XmlConvert.ToUInt64("18446744073709551615") + " " + XmlConvert.ToUInt16("65535"));
        Console.WriteLine(XmlConvert.ToDouble("INF") + " " + XmlConvert.ToDouble("-INF") + " " + XmlConvert.ToDouble("NaN") + " " + XmlConvert.ToDouble(" 1.25 ") + " " + XmlConvert.ToDouble("1E3") + " " + XmlConvert.ToSingle("0.5") + " " + XmlConvert.ToDecimal("1.50") + " " + XmlConvert.ToChar("z"));
        Console.WriteLine(Check(() => XmlConvert.ToInt32("x").ToString()) + " " + Check(() => XmlConvert.ToChar("ab").ToString()));

        DateTime when = new DateTime(2024, 2, 29, 13, 5, 9);
        String text = XmlConvert.ToString(when);
        Console.WriteLine(text + " " + (XmlConvert.ToDateTime(text) == when));
        Guid g = Guid.NewGuid();
        Console.WriteLine(XmlConvert.ToGuid(XmlConvert.ToString(g)) == g);
    }
}

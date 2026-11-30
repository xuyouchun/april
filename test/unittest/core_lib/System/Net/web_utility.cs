// WebUtility (UrlEncode, UrlDecode, HtmlEncode, HtmlDecode), Uri.EscapeDataString / UnescapeDataString and Char.ConvertFromUtf32.

/* EXPECT

urlencode a+b%26c%3Dd%2F%C3%A9%3F -_.!*()%7E  True
urlencode-wide %E4%B8%AD %F0%9F%98%80
urldecode a b&c=d/é? 100% %zz%4 中
roundtrip True
escape a%20b%2Bc%2Fd%3F%C3%A9~ a b+c/d?é AB
htmlencode &lt;a href=&quot;x&quot;&gt;Tom &amp; &#39;Jerry&#39;&lt;/a&gt; plain
htmldecode <b> & "q" 's' ABC | &unknown; &amp &#; &#xZZ; &#0; &
html-wide D83D DE00 A0 <&>"'
utf32 41 D83D DE00 FFFF
range True

*/

import System;

using System;
using System.Net;

class Program
{
    static String Hex(String s)
    {
        String r = "";
        for (Int32 i = 0; i < s.Length; i++)
            r += ((Int32)s[i]).ToString("X") + " ";

        return r.Trim();
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("urlencode " + WebUtility.UrlEncode("a b&c=d/é?") + " " + WebUtility.UrlEncode("-_.!*()~") + " " + WebUtility.UrlEncode("") + " " + (WebUtility.UrlEncode(null) == null));
        Console.WriteLine("urlencode-wide " + WebUtility.UrlEncode("中") + " " + WebUtility.UrlEncode(Char.ConvertFromUtf32(0x1F600)));
        Console.WriteLine("urldecode " + WebUtility.UrlDecode("a+b%26c%3Dd%2F%C3%A9%3F") + " " + WebUtility.UrlDecode("100%") + " " + WebUtility.UrlDecode("%zz%4") + " " + WebUtility.UrlDecode("%e4%b8%ad"));
        Console.WriteLine("roundtrip " + (WebUtility.UrlDecode(WebUtility.UrlEncode("x y+z%é中😀")) == "x y+z%é中😀"));

        Console.WriteLine("escape " + Uri.EscapeDataString("a b+c/d?é~") + " " + Uri.UnescapeDataString("a%20b+c%2Fd%3F%C3%A9") + " " + Uri.UnescapeDataString("%41%42"));

        Console.WriteLine("htmlencode " + WebUtility.HtmlEncode("<a href=\"x\">Tom & 'Jerry'</a>") + " " + WebUtility.HtmlEncode("plain"));
        Console.WriteLine("htmldecode " + WebUtility.HtmlDecode("&lt;b&gt; &amp; &quot;q&quot; &apos;s&#39; &#65;&#x42;&#X43;") + " | " + WebUtility.HtmlDecode("&unknown; &amp &#; &#xZZ; &#0; &"));
        Console.WriteLine("html-wide " + Hex(WebUtility.HtmlDecode("&#128512;&nbsp;")) + " " + WebUtility.HtmlDecode(WebUtility.HtmlEncode("<&>\"'")));

        Console.WriteLine("utf32 " + Hex(Char.ConvertFromUtf32(0x41)) + " " + Hex(Char.ConvertFromUtf32(0x1F600)) + " " + Hex(Char.ConvertFromUtf32(0xFFFF)));
        Boolean threw = false;
        try { Char.ConvertFromUtf32(0xD800); } catch (OutOfRangeException) { threw = true; }
        Console.WriteLine("range " + threw);
    }
}

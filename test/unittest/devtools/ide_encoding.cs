/* EXPECT
detect Utf8 Utf8Bom Utf16LE Utf16BE Utf32LE
read ok ok ok ok ok
bom-kept EFBBBF 
utf8-kept 
utf16-kept FFFE
new-file EFBBBF
untitled EFBBBF
*/

import System;
import System.Forms;
import April.Ide.Core;
import April.DevTools.Workspace;

using System;
using System.IO;
using System.Text;
using April.Ide.Core;
using April.DevTools.Workspace;

// The IDE keeps the encoding of a file that it reads and writes it back in it; the files that it creates are UTF-8 with a byte order mark.
class Program
{
    static String Head(String path, Int32 n)
    {
        UInt8[] bytes = File.ReadAllBytes(path);
        String s = "";
        for (Int32 k = 0; k < n && k < bytes.Length; k++)
            s += bytes[k].ToString("X2");

        return s;
    }

    static Void Put(String path, UInt8[] mark, Encoding e)
    {
        UInt8[] body = e.GetBytes("值=中文\n");
        UInt8[] all = new UInt8[mark.Length + body.Length];
        for (Int32 k = 0; k < mark.Length; k++) all[k] = mark[k];
        for (Int32 k = 0; k < body.Length; k++) all[mark.Length + k] = body[k];
        File.WriteAllBytes(path, all);
    }

    static Void Main()
    {
        String dir = PathUtil.Normalize(Path.GetFullPath("april_ide_encoding_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);

        String[] names = { "a8", "b8", "c16", "d16", "e32" };
        Put(dir + "/a8.txt", new UInt8[0], Encoding.UTF8);
        Put(dir + "/b8.txt", new UInt8[] { 0xEF, 0xBB, 0xBF }, Encoding.UTF8);
        Put(dir + "/c16.txt", new UInt8[] { 0xFF, 0xFE }, new UnicodeEncoding(false));
        Put(dir + "/d16.txt", new UInt8[] { 0xFE, 0xFF }, new UnicodeEncoding(true));
        Put(dir + "/e32.txt", new UInt8[] { 0xFF, 0xFE, 0, 0 }, new UTF32Encoding(false));

        String kinds = "", texts = "";
        for (Int32 k = 0; k < names.Length; k++)
        {
            SourceEncoding kind;
            String text = SourceText.Read(dir + "/" + names[k] + ".txt", out kind);
            kinds += (k > 0 ? " " : "") + kind;
            texts += (k > 0 ? " " : "") + (text.Trim() == "值=中文" ? "ok" : "bad");
        }

        Console.WriteLine("detect " + kinds);
        Console.WriteLine("read " + texts);

        // A document saves in the encoding of its file.
        Document b = Document.Open(dir + "/b8.txt");
        b.Buffer.Insert(0, "x");
        b.Save();
        Console.WriteLine("bom-kept " + Head(dir + "/b8.txt", 3) + " ");

        Document a = Document.Open(dir + "/a8.txt");
        a.Buffer.Insert(0, "x");
        a.Save();
        Console.WriteLine("utf8-kept " + (Head(dir + "/a8.txt", 3) == "EFBBBF" ? "BOM" : ""));

        Document c = Document.Open(dir + "/c16.txt");
        c.Buffer.Insert(0, "x");
        c.Save();
        Console.WriteLine("utf16-kept " + Head(dir + "/c16.txt", 2));

        SourceText.WriteNew(dir + "/n.cs", "class A { }");
        Console.WriteLine("new-file " + Head(dir + "/n.cs", 3));

        Document u = Document.CreateUntitled(1);
        u.Buffer.Insert(0, "hi");
        u.SaveAs(dir + "/u.cs");
        Console.WriteLine("untitled " + Head(dir + "/u.cs", 3));

        Directory.Delete(dir, true);
    }
}

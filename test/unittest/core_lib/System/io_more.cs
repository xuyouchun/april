// TextWriter / TextReader (StringWriter, StringReader, StreamWriter, StreamReader), Console.Out / Error / SetOut, BinaryWriter / BinaryReader,
// FileInfo / DirectoryInfo.

/* EXPECT

stringwriter hello 42 True 3.5 x|y
stringreader a b |  line three| True
console redirect: 3 7 abc|true
streams first second True
binary 1 2 3 4 5 6 7 8.5 9.25 z text with ünï 12 True
fileinfo data.bin .bin True True False True
dirinfo True 2 1 sub True False

*/

import System;

using System;
using System.IO;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        StringWriter sw = new StringWriter();
        sw.Write("hello ");
        sw.Write(42);
        sw.Write(' ');
        sw.Write(true);
        sw.Write(" ");
        sw.Write(3.5);
        sw.WriteLine(" x|y");
        Console.WriteLine("stringwriter " + sw.ToString().TrimEnd('\n'));

        StringReader sr = new StringReader("a b \n line three\r\nlast");
        String l1 = sr.ReadLine();
        String l2 = sr.ReadLine();
        Console.WriteLine("stringreader " + l1 + "| " + l2 + "| " + (sr.Peek() == (Int32)'l') + "");

        StringWriter captured = new StringWriter();
        Console.SetOut(captured);
        Console.Write("redirect: ");
        Console.Write(3);
        Console.Write(' ');
        Console.Write(7L);
        Console.Write(" abc|");
        Console.WriteLine(true.ToString().ToLower());
        Console.SetOut(null);
        Console.Write("console ");
        Console.WriteLine(captured.ToString().TrimEnd('\n'));

        String path = Path.Combine(Directory.GetCurrentDirectory(), "io_more_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(path);

        String text = Path.Combine(path, "text.txt");
        StreamWriter w = new StreamWriter(text);
        w.WriteLine("first");
        w.Write("second");
        w.Close();
        TextReader r = new StreamReader(text);
        String s1 = r.ReadLine();
        String s2 = r.ReadToEnd();
        r.Close();
        Console.WriteLine("streams " + s1 + " " + s2 + " " + (File.ReadAllText(text).Length == 12));

        String bin = Path.Combine(path, "data.bin");
        BinaryWriter bw = new BinaryWriter(new FileStream(bin, FileMode.Create, FileAccess.Write));
        bw.Write((UInt8)1);
        bw.Write((Int16)2);
        bw.Write(3);
        bw.Write((Int64)4);
        bw.Write((UInt16)5);
        bw.Write((UInt32)6);
        bw.Write((UInt64)7);
        bw.Write(8.5f);
        bw.Write(9.25);
        bw.Write('z');
        bw.Write("text with ünï");
        bw.Write(true);
        bw.Close();

        BinaryReader br = new BinaryReader(new FileStream(bin, FileMode.Open, FileAccess.Read));
        Console.WriteLine("binary " + br.ReadByte() + " " + br.ReadInt16() + " " + br.ReadInt32() + " " + br.ReadInt64() + " " + br.ReadUInt16() + " " + br.ReadUInt32() + " "
                          + br.ReadUInt64() + " " + br.ReadSingle() + " " + br.ReadDouble() + " " + br.ReadChar() + " " + br.ReadString() + " " + 12 + " " + br.ReadBoolean());
        br.Close();

        FileInfo info = new FileInfo(bin);
        FileInfo missing = new FileInfo(Path.Combine(path, "nothing.dat"));
        Console.WriteLine("fileinfo " + info.Name + " " + info.Extension + " " + info.Exists + " " + (info.Length > 30) + " " + missing.Exists + " "
                          + (info.LastWriteTimeUtc > DateTime.UtcNow.AddDays(-1)));

        Directory.CreateDirectory(Path.Combine(path, "sub"));
        DirectoryInfo dir = new DirectoryInfo(path);
        Console.WriteLine("dirinfo " + dir.Exists + " " + dir.GetFiles().Length + " " + dir.GetDirectories().Length + " " + dir.GetDirectories()[0].Name + " "
                          + (dir.GetDirectories()[0].Parent.Name == dir.Name) + " " + new DirectoryInfo(Path.Combine(path, "nothing")).Exists);

        Directory.Delete(path, true);
    }
}

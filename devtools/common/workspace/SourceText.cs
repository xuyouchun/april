/*
 *  SourceText: reads and writes the text of the source files with their encoding.
 *
 *  The compiler reads a file by its byte order mark (UTF-8, UTF-16, UTF-32; no mark is UTF-8). The IDE keeps the encoding that it read and writes the
 *  file back in it: a file without a mark keeps having none, and the files that the IDE creates (new items, new projects) are UTF-8 with a mark.
 */

using System;
using System.IO;
using System.Text;

public enum SourceEncoding
{
    Utf8,                   // no byte order mark
    Utf8Bom,
    Utf16LE,
    Utf16BE,
    Utf32LE,
}

public static class SourceText
{
    // The encoding of the new files.
    public const SourceEncoding NewFile = SourceEncoding.Utf8Bom;

    // The encoding that the bytes tell (by their mark).
    public static SourceEncoding Detect(UInt8[] bytes)
    {
        int n = bytes.Length;
        if (n >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return SourceEncoding.Utf8Bom;

        if (n >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0 && bytes[3] == 0)
            return SourceEncoding.Utf32LE;

        if (n >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            return SourceEncoding.Utf16LE;

        if (n >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            return SourceEncoding.Utf16BE;

        return SourceEncoding.Utf8;
    }

    private static Encoding EncodingOf(SourceEncoding kind)
    {
        switch (kind)
        {
            case SourceEncoding.Utf16LE: return new UnicodeEncoding(false);
            case SourceEncoding.Utf16BE: return new UnicodeEncoding(true);
            case SourceEncoding.Utf32LE: return new UTF32Encoding(false);
            default: return Encoding.UTF8;
        }
    }

    // The size of the mark of the encoding.
    private static int MarkLength(SourceEncoding kind)
    {
        switch (kind)
        {
            case SourceEncoding.Utf8Bom: return 3;
            case SourceEncoding.Utf16LE: return 2;
            case SourceEncoding.Utf16BE: return 2;
            case SourceEncoding.Utf32LE: return 4;
            default: return 0;
        }
    }

    // The encoding of a file that exists (UTF-8 without a mark for a file that does not).
    public static SourceEncoding EncodingOfFile(string path)
    {
        if (!File.Exists(path))
            return SourceEncoding.Utf8;

        using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read))
        {
            UInt8[] head = new UInt8[4];
            int n = stream.Read(head, 0, 4);
            UInt8[] bytes = new UInt8[n];
            for (int k = 0; k < n; k++)
                bytes[k] = head[k];

            return Detect(bytes);
        }
    }

    // Reads the text of a file, and tells its encoding.
    public static string Read(string path, out SourceEncoding kind)
    {
        UInt8[] bytes = File.ReadAllBytes(path);
        kind = Detect(bytes);

        int mark = MarkLength(kind);
        return EncodingOf(kind).GetString(bytes, mark, bytes.Length - mark);
    }

    // Writes the text of a file in the encoding.
    public static void Write(string path, string text, SourceEncoding kind)
    {
        UInt8[] body = EncodingOf(kind).GetBytes(text);
        UInt8[] mark;
        switch (kind)
        {
            case SourceEncoding.Utf8Bom: mark = new UInt8[] { 0xEF, 0xBB, 0xBF }; break;
            case SourceEncoding.Utf16LE: mark = new UInt8[] { 0xFF, 0xFE }; break;
            case SourceEncoding.Utf16BE: mark = new UInt8[] { 0xFE, 0xFF }; break;
            case SourceEncoding.Utf32LE: mark = new UInt8[] { 0xFF, 0xFE, 0, 0 }; break;
            default: mark = new UInt8[0]; break;
        }

        UInt8[] all = new UInt8[mark.Length + body.Length];
        for (int k = 0; k < mark.Length; k++)
            all[k] = mark[k];

        for (int k = 0; k < body.Length; k++)
            all[mark.Length + k] = body[k];

        File.WriteAllBytes(path, all);
    }

    // Writes a file that is new: UTF-8 with a byte order mark.
    public static void WriteNew(string path, string text)
    {
        Write(path, text, NewFile);
    }

    // Writes a file that exists again: in the encoding that it has (the one of a new file when it does not exist).
    public static void Rewrite(string path, string text)
    {
        Write(path, text, File.Exists(path) ? EncodingOfFile(path) : NewFile);
    }
}

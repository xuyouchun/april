// XmlReader, XmlWriter and XmlDocument over streams and files: the byte order mark, the encoding of the declaration, saving.

/* EXPECT

-- bytes
None:héllo 中文
None:héllo 中文
None:héllo 中文
None:héllo 中文
None:héllo 中文
None:héllo 中文
None:héllo 中文
None:héllo
None:中文
System does not support 'no-such-encoding' encoding. Line 1, position 21.
-- files
True True 96
True 2 中文
3 Closed
55 233 233
héllo
<?xml version="1.0" encoding="utf-8"?>
<list>
  <v>1</v>
  <v>é</v>
</list>
True True
héllo
True
True

*/

import System;

using System;
using System.IO;
using System.Text;
using System.Text.Xml;

class Program
{
    static String Root(UInt8[] bytes)
    {
        XmlReader r = XmlReader.Create(new MemoryStream(bytes));
        r.MoveToContent();
        String text = r.ReadElementContentAsString();
        return r.NodeType + ":" + text;
    }

    static UInt8[] Join(UInt8[] a, UInt8[] b)
    {
        UInt8[] r = new UInt8[a.Length + b.Length];

        for (Int32 k = 0; k < a.Length; k++)
            r[k] = a[k];

        for (Int32 k = 0; k < b.Length; k++)
            r[a.Length + k] = b[k];

        return r;
    }

    [EntryPoint]
    public static void Main()
    {
        String text = "<r>héllo 中文</r>";

        Console.WriteLine("-- bytes");
        Console.WriteLine(Root(Encoding.UTF8.GetBytes(text)));
        Console.WriteLine(Root(Join(new UInt8[] { 0xEF, 0xBB, 0xBF }, Encoding.UTF8.GetBytes(text))));
        Console.WriteLine(Root(Join(new UInt8[] { 0xFF, 0xFE }, Encoding.Unicode.GetBytes(text))));
        Console.WriteLine(Root(Join(new UInt8[] { 0xFE, 0xFF }, Encoding.BigEndianUnicode.GetBytes(text))));
        Console.WriteLine(Root(Encoding.Unicode.GetBytes(text)));
        Console.WriteLine(Root(Encoding.BigEndianUnicode.GetBytes(text)));
        Console.WriteLine(Root(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?>" + text)));
        Console.WriteLine(Root(Encoding.Latin1.GetBytes("<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><r>héllo</r>")));
        Console.WriteLine(Root(Encoding.GB18030.GetBytes("<?xml version='1.0' encoding='gb18030'?><r>中文</r>")));

        try
        {
            Root(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"no-such-encoding\"?><r/>"));
        }
        catch (XmlException e)
        {
            Console.WriteLine(e.Message);
        }

        Console.WriteLine("-- files");
        String dir = Path.Combine(Directory.GetCurrentDirectory(), "xml_files_test_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(dir);
        String file = Path.Combine(dir, "a.xml");

        XmlDocument doc = new XmlDocument();
        doc.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><root><item n=\"1\">héllo</item><item n=\"2\">中文</item></root>");
        doc.Save(file);

        UInt8[] bytes = File.ReadAllBytes(file);
        Console.WriteLine((bytes.Length > 0) + " " + (bytes[0] == 0x3C) + " " + File.ReadAllText(file).Length);

        XmlDocument back = new XmlDocument();
        back.Load(file);
        Console.WriteLine((back.OuterXml == doc.OuterXml) + " " + back.DocumentElement.ChildNodes.Count + " " + back.DocumentElement.LastChild.InnerText);

        XmlReader reader = XmlReader.Create(file);
        Int32 elements = 0;

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.Element)
                elements++;
        }

        reader.Close();
        Console.WriteLine(elements + " " + reader.ReadState);

        // The encoding of the declaration is the encoding of the file.
        XmlDocument latin = new XmlDocument();
        latin.LoadXml("<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><r>héllo</r>");
        String latinFile = Path.Combine(dir, "latin.xml");
        latin.Save(latinFile);
        UInt8[] latinBytes = File.ReadAllBytes(latinFile);
        Console.WriteLine(latinBytes.Length + " " + latinBytes[latinBytes.Length - 8] + " " + (Int32)Encoding.Latin1.GetString(latinBytes)[latinBytes.Length - 8]);
        XmlDocument latinBack = new XmlDocument();
        latinBack.Load(latinFile);
        Console.WriteLine(latinBack.DocumentElement.InnerText);

        // A writer of a file, a stream, and the declaration that says the encoding.
        String wfile = Path.Combine(dir, "w.xml");
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Indent = true;
        XmlWriter w = XmlWriter.Create(wfile, settings);
        w.WriteStartDocument();
        w.WriteStartElement("list");
        w.WriteElementString("v", "1");
        w.WriteElementString("v", "é");
        w.WriteEndDocument();
        w.Close();
        Console.WriteLine(File.ReadAllText(wfile));

        MemoryStream ms = new MemoryStream();
        XmlWriterSettings utf16 = new XmlWriterSettings();
        utf16.Encoding = Encoding.Unicode;
        XmlWriter sw = XmlWriter.Create(ms, utf16);
        sw.WriteStartDocument();
        sw.WriteElementString("x", "y");
        sw.Close();
        UInt8[] u16 = ms.ToArray();
        Console.WriteLine((u16.Length > 40) + " " + Encoding.Unicode.GetString(u16).Contains("<?xml version=\"1.0\" encoding=\"utf-16\"?><x>y</x>"));

        // A document of a stream and to a stream.
        MemoryStream save = new MemoryStream();
        doc.Save(save);
        XmlDocument fromStream = new XmlDocument();
        fromStream.Load(new MemoryStream(save.ToArray()));
        Console.WriteLine(fromStream.DocumentElement.FirstChild.InnerText);

        // Reading and writing text: the reader of a string, the writer of a builder.
        StringWriter stringWriter = new StringWriter();
        doc.Save(stringWriter);
        Console.WriteLine(stringWriter.ToString().StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?><root>"));
        XmlDocument fromText = new XmlDocument();
        fromText.Load(new StringReader(stringWriter.ToString()));
        Console.WriteLine(fromText.OuterXml == doc.OuterXml);

        Directory.Delete(dir, true);
    }
}

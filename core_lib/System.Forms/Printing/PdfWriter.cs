/*
 *  System.Forms.dll
 *
 *  PdfWriter: a PDF file of pages that are pictures. Every page is one image (RGB, 8 bits, compressed with Flate) that fills a page of the size of the picture at its
 *  resolution (72 points to an inch). The text of the pages is not text in the file: a viewer shows it, a program cannot select it.
 */

using System;
using System.Collections;
using System.Drawing;
using System.IO;
using System.IO.Compression;

public static class PdfWriter
{
    private static void Put(MemoryStream s, string text)
    {
        byte[] b = new byte[text.Length];
        for (int i = 0; i < b.Length; i++)
            b[i] = (byte)text[i];

        s.Write(b, 0, b.Length);
    }

    // The RGB bytes of a bitmap (the pixels are over white where they are not opaque).
    private static byte[] Rgb(Bitmap page)
    {
        uint[] argb = page.ToArgbArray();
        byte[] rgb = new byte[argb.Length * 3];
        for (int i = 0; i < argb.Length; i++)
        {
            uint v = argb[i];
            int a = (int)((v >> 24) & 255);
            int r = (int)((v >> 16) & 255), g = (int)((v >> 8) & 255), b = (int)(v & 255);
            if (a < 255)
            {
                r = (r * a + 255 * (255 - a)) / 255;
                g = (g * a + 255 * (255 - a)) / 255;
                b = (b * a + 255 * (255 - a)) / 255;
            }

            rgb[i * 3] = (byte)r;
            rgb[i * 3 + 1] = (byte)g;
            rgb[i * 3 + 2] = (byte)b;
        }

        return rgb;
    }

    private static byte[] Compress(byte[] data)
    {
        MemoryStream packed = new MemoryStream();
        ZLibStream z = new ZLibStream(packed, CompressionLevel.Fastest, true);
        z.Write(data, 0, data.Length);
        z.Dispose();
        return packed.ToArray();
    }

    private static string Points(int pixels, int dpi)
    {
        double p = pixels * 72.0 / dpi;
        return "" + Math.Round(p * 100) / 100;
    }

    // The file of the pages. The title is the one that a viewer shows.
    public static byte[] Build(List<Bitmap> pages, int dpi, string title)
    {
        MemoryStream s = new MemoryStream();
        List<long> offsets = new List<long>();
        Put(s, "%PDF-1.4\n");

        // objects: 1 the catalog, 2 the page tree, 3 the info, then three for each page (the page, its content, its image)
        int count = pages.Count;
        offsets.Add(s.Position);
        Put(s, "1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        offsets.Add(s.Position);
        string kids = "";
        for (int i = 0; i < count; i++)
            kids += (i > 0 ? " " : "") + (4 + i * 3) + " 0 R";

        Put(s, "2 0 obj\n<< /Type /Pages /Count " + count + " /Kids [" + kids + "] >>\nendobj\n");
        offsets.Add(s.Position);
        string safe = title.Replace("\\", "").Replace("(", "").Replace(")", "");
        Put(s, "3 0 obj\n<< /Title (" + safe + ") /Producer (April System.Forms) >>\nendobj\n");

        for (int i = 0; i < count; i++)
        {
            Bitmap page = pages[i];
            int n = 4 + i * 3;
            string w = Points(page.Width, dpi), h = Points(page.Height, dpi);
            offsets.Add(s.Position);
            Put(s, n + " 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + w + " " + h + "] /Contents " + (n + 1) + " 0 R /Resources << /XObject << /Im0 " + (n + 2) + " 0 R >> >> >>\nendobj\n");

            string content = "q " + w + " 0 0 " + h + " 0 0 cm /Im0 Do Q\n";
            offsets.Add(s.Position);
            Put(s, (n + 1) + " 0 obj\n<< /Length " + content.Length + " >>\nstream\n" + content + "endstream\nendobj\n");

            byte[] data = Compress(Rgb(page));
            offsets.Add(s.Position);
            Put(s, (n + 2) + " 0 obj\n<< /Type /XObject /Subtype /Image /Width " + page.Width + " /Height " + page.Height + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /FlateDecode /Length " + data.Length + " >>\nstream\n");
            s.Write(data, 0, data.Length);
            Put(s, "\nendstream\nendobj\n");
        }

        long xref = s.Position;
        string pad = "0000000000";
        Put(s, "xref\n0 " + (offsets.Count + 1) + "\n0000000000 65535 f \n");
        for (int i = 0; i < offsets.Count; i++)
        {
            string o = "" + offsets[i];
            Put(s, pad.Substring(0, 10 - o.Length) + o + " 00000 n \n");
        }

        Put(s, "trailer\n<< /Size " + (offsets.Count + 1) + " /Root 1 0 R /Info 3 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        return s.ToArray();
    }
}

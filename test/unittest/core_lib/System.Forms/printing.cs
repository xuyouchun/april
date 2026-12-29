/* EXPECT
pages 3 3 100x150 begin,end
margins 100 10 30 70 80
drawn 255/0 255/255 0
resolution 200x300 20 140
landscape 150x100 827x1169 5
empty 0
cancel 2
range 2
copies 4
printers 1 Print to PDF 1
pdf True 82 1417 True
pdf-box 228
pdf-image 45000 255/0/0 255/255
no-file False
print True True True
other False
no-document 0 0
preview 5 0 True True
columns True True True
page-down 2
end 4 True
zoom False 200
drawn True
updated 2
dialog False Print Page Setup Print Preview
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using System.IO.Compression;

// Printing: the pages of a PrintDocument, the settings, the PDF file, and the preview control.
class Program
{
    static PrintDocument Make(Int32 pages)
    {
        PrintDocument doc = new PrintDocument();
        doc.DocumentName = "test (doc)";
        doc.DefaultPageSettings.PaperSize = new PaperSize("Tiny", 100, 150);
        doc.DefaultPageSettings.Margins = new Margins(10, 20, 30, 40);
        doc.PrintPage += (e) =>
        {
            e.Graphics.FillRectangle(Color.FromArgb(255, 0, 0), e.MarginBounds.X, e.MarginBounds.Y, 10, 10);
            e.HasMorePages = e.PageNumber < pages;
        };
        return doc;
    }

    static String Text(byte[] b)
    {
        String s = "";
        for (Int32 i = 0; i < b.Length; i++)
            s += (Char)b[i];

        return s;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("printing", "null");

        // the pages, and the places that the program draws in
        PrintDocument doc = Make(3);
        List<String> events = new List<String>();
        doc.BeginPrint += () => { events.Add("begin"); };
        doc.EndPrint += () => { events.Add("end"); };
        Int32 seenWidth = 0, seenX = 0, seenY = 0, seenW = 0, seenH = 0;
        doc.PrintPage += (e) => { seenWidth = e.PageBounds.Width; seenX = e.MarginBounds.X; seenY = e.MarginBounds.Y; seenW = e.MarginBounds.Width; seenH = e.MarginBounds.Height; };
        List<Bitmap> pages = doc.Render();
        Console.WriteLine("pages " + pages.Count + " " + doc.PageCount + " " + pages[0].Width + "x" + pages[0].Height + " " + String.Join(",", events));
        Console.WriteLine("margins " + seenWidth + " " + seenX + " " + seenY + " " + seenW + " " + seenH);
        Color inside = pages[1].GetPixel(seenX + 2, seenY + 2), outside = pages[1].GetPixel(2, 2);
        Console.WriteLine("drawn " + inside.R + "/" + inside.G + " " + outside.R + "/" + outside.G + " " + pages[2].GetPixel(seenX + 2, seenY + 2).G);

        // the resolution scales everything
        doc.Resolution = 200;
        doc.Render();
        Console.WriteLine("resolution " + doc.Pages[0].Width + "x" + doc.Pages[0].Height + " " + seenX + " " + seenW);
        doc.Resolution = 100;

        // landscape swaps the sides; the paper sizes
        doc.Landscape = true;
        doc.Render();
        Console.WriteLine("landscape " + doc.Pages[0].Width + "x" + doc.Pages[0].Height + " " + PaperSize.A4.Width + "x" + PaperSize.A4.Height + " " + PaperSize.All.Count);
        doc.Landscape = false;

        // no handler, no pages; cancel drops the page
        Console.WriteLine("empty " + new PrintDocument().Render().Count);
        PrintDocument cancelling = Make(5);
        cancelling.PrintPage += (e) => { if (e.PageNumber == 3) e.Cancel = true; };
        Console.WriteLine("cancel " + cancelling.Render().Count);

        // the range and the copies
        doc.Render();
        doc.PrinterSettings.FromPage = 2;
        doc.PrinterSettings.ToPage = 3;
        Console.WriteLine("range " + doc.PagesToPrint().Count);
        doc.PrinterSettings.Copies = 2;
        Console.WriteLine("copies " + doc.PagesToPrint().Count);
        doc.PrinterSettings.FromPage = 0;
        doc.PrinterSettings.ToPage = 0;
        doc.PrinterSettings.Copies = 1;
        Console.WriteLine("printers " + PrinterSettings.InstalledPrinters.Count + " " + PrinterSettings.InstalledPrinters[0] + " " + doc.PrinterSettings.Clone().Copies);

        // the PDF
        byte[] pdf = Make(2).ToPdf();
        String text = Text(pdf);
        Console.WriteLine("pdf " + text.StartsWith("%PDF-1.4") + " " + text.IndexOf("/Count 2") + " " + text.IndexOf("%%EOF") + " " + (text.IndexOf("/Title (test doc)") > 0));
        Console.WriteLine("pdf-box " + text.IndexOf("/MediaBox [0 0 72 108]"));
        // the image of the first page is its pixels
        Int32 at = text.IndexOf("/Subtype /Image");
        Int32 lengthAt = text.IndexOf("/Length ", at) + 8;
        Int32 lengthEnd = text.IndexOf(" ", lengthAt);
        Int32 length = Int32.Parse(text.Substring(lengthAt, lengthEnd - lengthAt));
        Int32 start = text.IndexOf("stream\n", lengthEnd) + 7;
        byte[] packed = new byte[length];
        for (Int32 i = 0; i < length; i++)
            packed[i] = pdf[start + i];

        MemoryStream source = new MemoryStream(packed);
        ZLibStream unz = new ZLibStream(source, CompressionMode.Decompress);
        MemoryStream raw = new MemoryStream();
        unz.CopyTo(raw);
        byte[] rgb = raw.ToArray();
        Int32 pixel = ((30 + 2) * 100 + (10 + 2)) * 3;
        Console.WriteLine("pdf-image " + rgb.Length + " " + rgb[pixel] + "/" + rgb[pixel + 1] + "/" + rgb[pixel + 2] + " " + rgb[0] + "/" + rgb[1]);

        // Print goes to the file of the settings
        String path = "april_print_test.pdf";
        if (File.Exists(path))
            File.Delete(path);

        PrintDocument toFile = Make(1);
        Console.WriteLine("no-file " + toFile.Print());
        toFile.PrinterSettings.PrintToFile = true;
        toFile.PrinterSettings.FileName = path;
        Console.WriteLine("print " + toFile.Print() + " " + File.Exists(path) + " " + (new FileInfo(path).Length > 200));
        File.Delete(path);
        toFile.PrinterSettings.PrinterName = "Other";
        Console.WriteLine("other " + toFile.Print());

        // the preview
        PrintPreviewControl preview = new PrintPreviewControl();
        preview.SetBounds(0, 0, 400, 300);
        Console.WriteLine("no-document " + preview.PageCount + " " + preview.PageBounds(0).Width);
        PrintDocument big = Make(5);
        big.DefaultPageSettings.PaperSize = new PaperSize("Square", 400, 400);
        preview.Document = big;
        Console.WriteLine("preview " + preview.PageCount + " " + preview.StartPage + " " + (preview.PageBounds(0).Width > 100) + " " + (preview.PageBounds(1).Width == 0));
        Rectangle one = preview.PageBounds(0);
        preview.Columns = 2;
        Rectangle two = preview.PageBounds(0), second = preview.PageBounds(1);
        Console.WriteLine("columns " + (two.Width < one.Width) + " " + (second.X > two.X) + " " + (second.Y == two.Y));
        preview.OnKeyDown(new KeyEvent(Key.PageDown, Modifiers.None, false));
        Console.WriteLine("page-down " + preview.StartPage);
        preview.OnKeyDown(new KeyEvent(Key.End, Modifiers.None, false));
        Console.WriteLine("end " + preview.StartPage + " " + (preview.PageBounds(1).Width == 0));
        preview.OnKeyDown(new KeyEvent(Key.Home, Modifiers.None, false));
        preview.Zoom = 0.5;
        Console.WriteLine("zoom " + preview.AutoZoom + " " + preview.PageBounds(0).Width);
        preview.AutoZoom = true;
        Bitmap shot = new Bitmap(400, 300);
        preview.OnPaint(new Graphics(shot));
        Console.WriteLine("drawn " + (shot.GetPixel(preview.PageBounds(0).X + 3, preview.PageBounds(0).Y + 3).R > 0));
        big.PrintPage += (e) => { e.HasMorePages = e.PageNumber < 2; };
        preview.UpdatePreview();
        Console.WriteLine("updated " + preview.PageCount);

        PrintDialog dialog = new PrintDialog();
        Console.WriteLine("dialog " + dialog.ShowDialog() + " " + dialog.Title + " " + new PageSetupDialog().Title + " " + new PrintPreviewDialog().Title);
    }
}

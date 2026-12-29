/*
 *  System.Forms.dll
 *
 *  Printing: a PrintDocument makes the pages of a document with the code of the program, and they go to a preview (PrintPreviewControl), or to a file (a PDF).
 *
 *    PrintDocument doc = new PrintDocument();
 *    doc.PrintPage += (e) => { e.Graphics.DrawString("Hello", font, Color.Black, e.MarginBounds.X, e.MarginBounds.Y); e.HasMorePages = e.PageNumber < 3; };
 *    doc.PrinterSettings.PrintToFile = true;
 *    doc.PrinterSettings.FileName = "out.pdf";
 *    doc.Print();
 *
 *  The sizes of the paper and of the margins are in hundredths of an inch, as they are in Windows Forms. The pages are drawn as pictures of Resolution dots per inch (100 by
 *  default: a unit of the page is a pixel of the picture); a bigger Resolution makes a sharper file, and the bounds that the event gives are in the pixels of it.
 *
 *  Not here: a printer of the system (the only printer is "Print to PDF"), which needs a printing layer in os/.
 */

using System;
using System.Collections;
using System.Drawing;
using System.IO;

public class PaperSize
{
    public string Name;
    public int Width, Height;               // hundredths of an inch, portrait

    public PaperSize(string name, int width, int height)
    {
        Name = name;
        Width = width;
        Height = height;
    }

    public static PaperSize A3 => new PaperSize("A3", 1654, 2339);
    public static PaperSize A4 => new PaperSize("A4", 827, 1169);
    public static PaperSize A5 => new PaperSize("A5", 583, 827);
    public static PaperSize Letter => new PaperSize("Letter", 850, 1100);
    public static PaperSize Legal => new PaperSize("Legal", 850, 1400);

    public static List<PaperSize> All
    {
        get
        {
            List<PaperSize> list = new List<PaperSize>();
            list.Add(A4);
            list.Add(A3);
            list.Add(A5);
            list.Add(Letter);
            list.Add(Legal);
            return list;
        }
    }

    public PaperSize Clone() => new PaperSize(Name, Width, Height);
}

public class Margins
{
    public int Left = 100, Top = 100, Right = 100, Bottom = 100;     // hundredths of an inch

    public Margins() { }

    public Margins(int left, int right, int top, int bottom)
    {
        Left = left;
        Right = right;
        Top = top;
        Bottom = bottom;
    }

    public Margins Clone() => new Margins(Left, Right, Top, Bottom);
}

public class PageSettings
{
    public PaperSize PaperSize = PaperSize.A4;
    public bool Landscape;
    public Margins Margins = new Margins();

    // The size of the page as it is printed (the sides change places on a landscape page), in hundredths of an inch.
    public int Width => Landscape ? PaperSize.Height : PaperSize.Width;
    public int Height => Landscape ? PaperSize.Width : PaperSize.Height;

    public PageSettings Clone()
    {
        PageSettings s = new PageSettings();
        s.PaperSize = PaperSize.Clone();
        s.Landscape = Landscape;
        s.Margins = Margins.Clone();
        return s;
    }
}

public class PrinterSettings
{
    public const string PdfPrinter = "Print to PDF";

    public string PrinterName = PdfPrinter;
    public int Copies = 1;
    // The pages that are printed (1 based; 0: from the first, to the last).
    public int FromPage, ToPage;
    // The pages go to the file FileName.
    public bool PrintToFile;
    public string FileName = "";

    // The printers that a program can send its pages to.
    public static List<string> InstalledPrinters
    {
        get
        {
            List<string> list = new List<string>();
            list.Add(PdfPrinter);
            return list;
        }
    }

    public PrinterSettings Clone()
    {
        PrinterSettings s = new PrinterSettings();
        s.PrinterName = PrinterName;
        s.Copies = Copies;
        s.FromPage = FromPage;
        s.ToPage = ToPage;
        s.PrintToFile = PrintToFile;
        s.FileName = FileName;
        return s;
    }
}

public class PrintPageEventArgs
{
    public Graphics Graphics;
    public Rectangle PageBounds;            // the whole page, in pixels of the picture
    public Rectangle MarginBounds;          // the page without its margins
    public PageSettings PageSettings;
    public int PageNumber;                  // 1 based
    public int Resolution;                  // dots per inch
    public bool HasMorePages;               // set by the handler when there is a page after this one
    public bool Cancel;                     // set by the handler to stop (this page is not kept)

    public PrintPageEventArgs(Graphics graphics, Rectangle pageBounds, Rectangle marginBounds, PageSettings settings, int pageNumber, int resolution)
    {
        Graphics = graphics;
        PageBounds = pageBounds;
        MarginBounds = marginBounds;
        PageSettings = settings;
        PageNumber = pageNumber;
        Resolution = resolution;
    }
}

public class PrintDocument : Component
{
    public override IconKind DefaultIcon => IconKind.CmpPrint;

    private string __name = "document";
    private int __resolution = 100;
    private List<Bitmap> __pages = new List<Bitmap>();

    public event Action BeginPrint;
    public event Action<PrintPageEventArgs> PrintPage;
    public event Action EndPrint;

    public PageSettings DefaultPageSettings = new PageSettings();
    public PrinterSettings PrinterSettings = new PrinterSettings();

    [Property("The name of the document (it is the name of the file when none is given).", Category = "Appearance")]
    public string DocumentName
    {
        get => __name;
        set { __name = value == null ? "" : value; }
    }

    [Property("The dots per inch of the pages.", Category = "Appearance")]
    public int Resolution
    {
        get => __resolution;
        set { __resolution = Math.Max(30, Math.Min(600, value)); }
    }

    [Property("Whether the pages are wider than they are high.", Category = "Appearance")]
    public bool Landscape
    {
        get => DefaultPageSettings.Landscape;
        set { DefaultPageSettings.Landscape = value; }
    }

    // The pages that the last Render made.
    public List<Bitmap> Pages => __pages;

    public int PageCount => __pages.Count;

    private int Dots(int hundredths) => (int)((long)hundredths * __resolution / 100);

    // The pages are made: the program draws each one in PrintPage. A document that has no handler has no page.
    public List<Bitmap> Render()
    {
        __pages.Clear();
        if (BeginPrint != null)
            BeginPrint();

        PageSettings settings = DefaultPageSettings;
        int w = Math.Max(1, Dots(settings.Width)), h = Math.Max(1, Dots(settings.Height));
        Margins m = settings.Margins;
        Rectangle margin = new Rectangle(Dots(m.Left), Dots(m.Top), Math.Max(1, w - Dots(m.Left) - Dots(m.Right)), Math.Max(1, h - Dots(m.Top) - Dots(m.Bottom)));
        int number = 1;
        while (PrintPage != null && number <= 10000)
        {
            Bitmap page = new Bitmap(w, h);
            page.Clear(Color.FromArgb(255, 255, 255));
            Graphics g = new Graphics(page);
            PrintPageEventArgs e = new PrintPageEventArgs(g, new Rectangle(0, 0, w, h), margin, settings, number, __resolution);
            PrintPage(e);
            if (e.Cancel)
                break;

            __pages.Add(page);
            if (!e.HasMorePages)
                break;

            number++;
        }

        if (EndPrint != null)
            EndPrint();

        return __pages;
    }

    // The pages that the printer settings choose (the range, the copies), in the order that they go out.
    public List<Bitmap> PagesToPrint()
    {
        List<Bitmap> list = new List<Bitmap>();
        int first = PrinterSettings.FromPage > 0 ? PrinterSettings.FromPage : 1;
        int last = PrinterSettings.ToPage > 0 ? PrinterSettings.ToPage : __pages.Count;
        for (int c = 0; c < Math.Max(1, PrinterSettings.Copies); c++)
        {
            for (int i = first; i <= last && i <= __pages.Count; i++)
                list.Add(__pages[i - 1]);
        }

        return list;
    }

    // The document as a PDF file (the bytes). The pages are made first.
    public byte[] ToPdf()
    {
        Render();
        return PdfWriter.Build(PagesToPrint(), __resolution, __name);
    }

    public void SaveAsPdf(string path)
    {
        File.WriteAllBytes(path, ToPdf());
    }

    // The document goes to the printer of the settings. Only a file is a place to print to for now: false when there is no file name (the pages are still made).
    public bool Print()
    {
        if (PrinterSettings.PrinterName != PrinterSettings.PdfPrinter)
            return false;

        string path = PrinterSettings.FileName;
        if (path.Length == 0 && PrinterSettings.PrintToFile)
            path = __name + ".pdf";

        if (path.Length == 0)
        {
            Render();
            return false;
        }

        SaveAsPdf(path);
        return true;
    }

    protected override void OnDispose()
    {
        __pages.Clear();
    }
}

/*
 *  System.Forms.dll
 *
 *  PrintDialog: chooses the printer, the copies, the pages and the file of a PrintDocument; PageSetupDialog: chooses the paper, its direction and the margins. They are drawn by
 *  the library, in a modal window, as the dialogs of colors and fonts are; the settings of the document are what the user chose when ShowDialog returns true.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class PrintDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpPrint;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "Print";

    // The document whose PrinterSettings are chosen (they are copied back when the user says OK).
    public PrintDocument? Document;

    public bool ShowDialog(Window? owner)
    {
        if (Document == null)
            return false;

        PrintDialogWindow w = new PrintDialogWindow(Title, Document.PrinterSettings, Document.DocumentName, owner);
        if (w.ShowDialog() != DialogResult.OK)
            return false;

        Document.PrinterSettings = w.Result;
        return true;
    }

    public bool ShowDialog() => ShowDialog(null);
}

internal class PrintDialogWindow : DialogWindow
{
    private ComboBox __printer = new ComboBox();
    private NumericUpDown __copies = new NumericUpDown(), __first = new NumericUpDown(), __last = new NumericUpDown();
    private RadioButton __all = new RadioButton("All pages"), __range = new RadioButton("Pages");
    private TextBox __file = new TextBox();
    private PrinterSettings __settings;

    public PrintDialogWindow(string title, PrinterSettings settings, string documentName, Window? owner) : base(title, 380, 300, owner)
    {
        __settings = settings;
        Theme t = Theme;
        int m = t.Px(12), fh = t.Px(26), w = Width - 2 * m, y = m;

        MakeLabel("Printer", m, y);
        y += t.Px(20);
        __printer.SetBounds(m, y, w, fh);
        List<string> printers = PrinterSettings.InstalledPrinters;
        int at = 0;
        for (int i = 0; i < printers.Count; i++)
        {
            __printer.Add(printers[i]);
            if (printers[i] == settings.PrinterName)
                at = i;
        }

        __printer.SelectedIndex = at;
        Controls.Add(__printer);
        y += fh + m;

        MakeLabel("Copies", m, y + t.Px(4));
        __copies.Minimum = 1;
        __copies.Maximum = 99;
        __copies.Value = Math.Max(1, settings.Copies);
        __copies.SetBounds(m + t.Px(70), y, t.Px(80), fh);
        Controls.Add(__copies);
        y += fh + m;

        bool ranged = settings.FromPage > 0 || settings.ToPage > 0;
        __all.SetBounds(m, y, t.Px(110), fh);
        __range.SetBounds(m, y + fh, t.Px(70), fh);
        Controls.Add(__all);
        Controls.Add(__range);
        __all.Checked = !ranged;
        __range.Checked = ranged;
        __first.Minimum = 1;
        __first.Maximum = 9999;
        __first.Value = Math.Max(1, settings.FromPage);
        __last.Minimum = 1;
        __last.Maximum = 9999;
        __last.Value = Math.Max(1, settings.ToPage > 0 ? settings.ToPage : 9999);
        __first.SetBounds(m + t.Px(80), y + fh, t.Px(80), fh);
        __last.SetBounds(m + t.Px(190), y + fh, t.Px(80), fh);
        Controls.Add(__first);
        Controls.Add(__last);
        MakeLabel("to", m + t.Px(166), y + fh + t.Px(4));
        y += 2 * fh + m;

        MakeLabel("File", m, y + t.Px(4));
        __file.SetBounds(m + t.Px(50), y, w - t.Px(50), fh);
        __file.Text = settings.FileName.Length > 0 ? settings.FileName : documentName + ".pdf";
        Controls.Add(__file);
    }

    // The settings that the user chose.
    public PrinterSettings Result
    {
        get
        {
            PrinterSettings s = __settings.Clone();
            s.PrinterName = __printer.SelectedIndex >= 0 ? __printer.TextAt(__printer.SelectedIndex) : s.PrinterName;
            s.Copies = (int)__copies.Value;
            s.FromPage = __range.Checked ? (int)__first.Value : 0;
            s.ToPage = __range.Checked ? (int)__last.Value : 0;
            s.PrintToFile = true;
            s.FileName = __file.Text;
            return s;
        }
    }
}

public class PageSetupDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpPrint;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "Page Setup";

    // The settings that are shown first, and the ones that were chosen when ShowDialog returned true.
    public PageSettings PageSettings = new PageSettings();

    public bool ShowDialog(Window? owner)
    {
        PageSetupWindow w = new PageSetupWindow(Title, PageSettings, owner);
        if (w.ShowDialog() != DialogResult.OK)
            return false;

        PageSettings = w.Result;
        return true;
    }

    public bool ShowDialog() => ShowDialog(null);
}

internal class PageSetupWindow : DialogWindow
{
    private ComboBox __paper = new ComboBox();
    private RadioButton __portrait = new RadioButton("Portrait"), __landscape = new RadioButton("Landscape");
    private NumericUpDown __left = new NumericUpDown(), __right = new NumericUpDown(), __top = new NumericUpDown(), __bottom = new NumericUpDown();
    private List<PaperSize> __sizes = PaperSize.All;

    public PageSetupWindow(string title, PageSettings settings, Window? owner) : base(title, 380, 320, owner)
    {
        Theme t = Theme;
        int m = t.Px(12), fh = t.Px(26), w = Width - 2 * m, y = m;

        MakeLabel("Paper", m, y);
        y += t.Px(20);
        __paper.SetBounds(m, y, w, fh);
        int at = 0;
        for (int i = 0; i < __sizes.Count; i++)
        {
            __paper.Add(__sizes[i].Name);
            if (__sizes[i].Name == settings.PaperSize.Name)
                at = i;
        }

        __paper.SelectedIndex = at;
        Controls.Add(__paper);
        y += fh + m;

        __portrait.SetBounds(m, y, t.Px(110), fh);
        __landscape.SetBounds(m + t.Px(130), y, t.Px(110), fh);
        Controls.Add(__portrait);
        Controls.Add(__landscape);
        __portrait.Checked = !settings.Landscape;
        __landscape.Checked = settings.Landscape;
        y += fh + m;

        MakeLabel("Margins (hundredths of an inch)", m, y);
        y += t.Px(22);
        NumericUpDown[] boxes = new NumericUpDown[] { __left, __right, __top, __bottom };
        string[] names = new string[] { "Left", "Right", "Top", "Bottom" };
        int[] values = new int[] { settings.Margins.Left, settings.Margins.Right, settings.Margins.Top, settings.Margins.Bottom };
        for (int i = 0; i < 4; i++)
        {
            int col = i % 2, row = i / 2;
            int bx = m + col * t.Px(170);
            int by = y + row * (fh + t.Px(6));
            MakeLabel(names[i], bx, by + t.Px(4));
            boxes[i].Minimum = 0;
            boxes[i].Maximum = 500;
            boxes[i].Value = values[i];
            boxes[i].SetBounds(bx + t.Px(60), by, t.Px(80), fh);
            Controls.Add(boxes[i]);
        }
    }

    // The settings that the user chose.
    public PageSettings Result
    {
        get
        {
            PageSettings s = new PageSettings();
            int at = Math.Max(0, __paper.SelectedIndex);
            s.PaperSize = __sizes[at].Clone();
            s.Landscape = __landscape.Checked;
            s.Margins = new Margins((int)__left.Value, (int)__right.Value, (int)__top.Value, (int)__bottom.Value);
            return s;
        }
    }
}

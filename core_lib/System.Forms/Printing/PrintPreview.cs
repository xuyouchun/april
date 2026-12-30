/*
 *  System.Forms.dll
 *
 *  PrintPreviewControl: shows the pages of a PrintDocument. Columns x Rows pages are seen at once, from StartPage (0 based); with AutoZoom the pages are as big as the control
 *  allows, else they are Zoom times the size of the pages. PageDown, PageUp, Home, End and the wheel go through the pages. UpdatePreview makes the pages again (the document
 *  changed). PrintPreviewDialog is a window with the control and buttons (print, zoom, pages).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class PrintPreviewControl : Control
{
    public override IconKind DefaultIcon => IconKind.CtlPrintPreview;

    private PrintDocument? __document;
    private int __start;
    private int __columns = 1, __rows = 1;
    private bool __autoZoom = true;
    private double __zoom = 1.0;
    private bool __dirty = true;

    public event Action StartPageChanged;

    public PrintPreviewControl()
    {
        Focusable = true;
    }

    [Property("Whether the pages are as big as the control allows.", Category = "Appearance")]
    public bool AutoZoom
    {
        get => __autoZoom;
        set { __autoZoom = value; Invalidate(); }
    }

    [Property("The size of the pages when AutoZoom is off (1: as they are made).", Category = "Appearance")]
    public double Zoom
    {
        get => __zoom;
        set { __zoom = Math.Max(0.1, Math.Min(8, value)); __autoZoom = false; Invalidate(); }
    }

    [Property("How many pages are seen side by side.", Category = "Appearance")]
    public int Columns
    {
        get => __columns;
        set { __columns = Math.Max(1, Math.Min(6, value)); Invalidate(); }
    }

    [Property("How many pages are seen one under the other.", Category = "Appearance")]
    public int Rows
    {
        get => __rows;
        set { __rows = Math.Max(1, Math.Min(6, value)); Invalidate(); }
    }

    public PrintDocument? Document
    {
        get => __document;
        set { __document = value; __start = 0; __dirty = true; Invalidate(); }
    }

    // The first page that is seen (0 based).
    public int StartPage
    {
        get => __start;
        set
        {
            int v = Math.Max(0, Math.Min(Math.Max(0, PageCount - 1), value));
            if (v == __start)
                return;

            __start = v;
            Invalidate();
            if (StartPageChanged != null)
                StartPageChanged();
        }
    }

    public int PageCount
    {
        get
        {
            Prepare();
            return __document == null ? 0 : __document.PageCount;
        }
    }

    // The pages are made again from the document.
    public void UpdatePreview()
    {
        __dirty = true;
        Invalidate();
    }

    private void Prepare()
    {
        if (__dirty && __document != null)
        {
            __dirty = false;
            __document.Render();
            if (__start >= __document.PageCount)
                __start = Math.Max(0, __document.PageCount - 1);
        }
    }

    private int Gap => Theme.Px(12);

    // The scale that the pages are drawn at (a pixel of a page is `scale` pixels of the control).
    public double CurrentScale
    {
        get
        {
            Prepare();
            if (!__autoZoom)
                return __zoom;

            if (__document == null || __document.PageCount == 0)
                return 1.0;

            Bitmap first = __document.Pages[0];
            double sx = (Width - Gap * (__columns + 1)) / (double)(__columns * first.Width);
            double sy = (Height - Gap * (__rows + 1)) / (double)(__rows * first.Height);
            return Math.Max(0.05, Math.Min(sx, sy));
        }
    }

    // The place on the control of the page at the position (0 .. Columns x Rows - 1) of those that are seen; empty when there is no page there.
    public Rectangle PageBounds(int position)
    {
        Prepare();
        if (__document == null || __start + position >= __document.PageCount || position < 0 || position >= __columns * __rows)
            return new Rectangle(0, 0, 0, 0);

        Bitmap page = __document.Pages[__start + position];
        double scale = CurrentScale;
        int w = (int)(page.Width * scale), h = (int)(page.Height * scale);
        Bitmap first = __document.Pages[0];
        int cellW = (int)(first.Width * scale), cellH = (int)(first.Height * scale);
        int gridW = __columns * cellW + (__columns - 1) * Gap, gridH = __rows * cellH + (__rows - 1) * Gap;
        int x0 = Math.Max(Gap, (Width - gridW) / 2), y0 = Math.Max(Gap, (Height - gridH) / 2);
        int col = position % __columns, row = position / __columns;
        return new Rectangle(x0 + col * (cellW + Gap), y0 + row * (cellH + Gap), w, h);
    }

    public override void OnKeyDown(KeyEvent e)
    {
        int step = __columns * __rows;
        switch (e.Key)
        {
            case Key.PageDown:
            case Key.Right:
            case Key.Down:
                StartPage = __start + (e.Key == Key.PageDown ? step : 1);
                break;
            case Key.PageUp:
            case Key.Left:
            case Key.Up:
                StartPage = __start - (e.Key == Key.PageUp ? step : 1);
                break;
            case Key.Home: StartPage = 0; break;
            case Key.End: StartPage = PageCount - 1; break;
            default: return;
        }

        e.Handled = true;
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        StartPage = __start - (e.DeltaY > 0 ? 1 : -1) * __columns;
        e.Handled = true;
    }

    public override void OnMouseDown(MouseEvent e)
    {
        Window? w = Window;
        if (w != null)
            w.SetFocus(this);
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(400), Theme.Px(300));

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(HasBackColor ? BackColor : Color.FromArgb(Math.Max(0, t.Panel.R - 28), Math.Max(0, t.Panel.G - 28), Math.Max(0, t.Panel.B - 28)), 0, 0, Width, Height);
        Prepare();
        if (__document == null || __document.PageCount == 0)
        {
            string none = __document == null ? "No document" : "No pages";
            g.DrawString(none, Font, t.TextDisabled, (Width - Font.MeasureWidth(none)) / 2, (Height - Font.Height) / 2);
            return;
        }

        for (int i = 0; i < __columns * __rows; i++)
        {
            Rectangle r = PageBounds(i);
            if (r.Width == 0)
                continue;

            g.FillRectangle(Color.FromArgb(60, 0, 0, 0), r.X + t.Px(3), r.Y + t.Px(3), r.Width, r.Height);
            g.DrawImage(__document.Pages[__start + i], r, true);
            g.DrawRectangle(new Pen(t.Border, 1), r.X, r.Y, r.Width, r.Height);
        }
    }
}

internal class PreviewWindow : Window
{
    private PrintPreviewControl __view = new PrintPreviewControl();
    private Label __info = new Label("");
    private PrintDocument __document;
    private Button __print = new Button("Print..."), __in = new Button("+"), __out = new Button("-"), __fit = new Button("Fit"), __prev = new Button("<"), __next = new Button(">");
    private Button __one = new Button("1"), __two = new Button("2"), __close = new Button("Close");

    public PrintPreviewControl View => __view;

    public PreviewWindow(string title, PrintDocument document, Window? owner) : base(title, 820, 640, WindowFlags.Resizable | WindowFlags.NoMinimize, owner)
    {
        __document = document;
        Theme t = Theme;
        Panel bar = new Panel();
        bar.SetBounds(0, 0, Width, t.Px(44));
        bar.Dock = System.Forms.Dock.Top;
        Button[] buttons = new Button[] { __print, __out, __in, __fit, __prev, __next, __one, __two, __close };
        int x = t.Px(8), y = t.Px(8), bh = t.Px(28);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = buttons[i];
            b.AutoSize = false;
            int bw = i == 0 || i == buttons.Length - 1 ? t.Px(80) : t.Px(40);
            b.SetBounds(x, y, bw, bh);
            bar.Controls.Add(b);
            x += bw + t.Px(6);
        }

        __info.SetBounds(x + t.Px(6), y + t.Px(6), t.Px(140), t.Px(20));
        bar.Controls.Add(__info);
        __view.Document = document;
        __view.Dock = System.Forms.Dock.Fill;
        Controls.Add(__view);
        Controls.Add(bar);

        __print.Click += () => { PrintNow(); };
        __in.Click += () => { __view.Zoom = __view.CurrentScale * 1.25; };
        __out.Click += () => { __view.Zoom = __view.CurrentScale / 1.25; };
        __fit.Click += () => { __view.AutoZoom = true; };
        __prev.Click += () => { __view.StartPage = __view.StartPage - __view.Columns * __view.Rows; };
        __next.Click += () => { __view.StartPage = __view.StartPage + __view.Columns * __view.Rows; };
        __one.Click += () => { __view.Columns = 1; __view.Rows = 1; };
        __two.Click += () => { __view.Columns = 2; __view.Rows = 1; };
        __close.DialogResult = DialogResult.Cancel;
        CancelButton = __close;
        __view.StartPageChanged += ShowInfo;
        ShowInfo();
    }

    private void ShowInfo()
    {
        __info.Text = "Page " + (__view.StartPage + 1) + " of " + __view.PageCount;
        __info.Invalidate();
    }

    private void PrintNow()
    {
        PrintDialog dialog = new PrintDialog();
        dialog.Document = __document;
        if (dialog.ShowDialog(this))
            __document.Print();
    }

}

// A window that shows what a PrintDocument makes, with a button to print it.
public class PrintPreviewDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpPrint;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "Print Preview";

    public PrintDocument? Document;

    public void ShowDialog(Window? owner)
    {
        if (Document == null)
            return;

        PreviewWindow w = new PreviewWindow(Title, Document, owner);
        w.ShowDialog();
    }

    public void ShowDialog() => ShowDialog(null);
}

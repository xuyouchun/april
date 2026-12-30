/*
 *  System.Forms.dll
 *
 *  Icons: the pictures of the interface, drawn by code on a grid of 16 units (a line of 1.4 units, round ends and corners), so they have the same shape at every
 *  size and in every theme: the lines have the color that is given (the color of the text of the theme), a few icons have colors of their own (a folder is yellow,
 *  an error is red). An icon is drawn once for a kind, a size and a color, and kept as a bitmap.
 */

using System;
using System.Collections;
using System.Drawing;


public enum IconKind
{
    // The files.
    Folder, FolderOpen, Solution, Project, File, FileCs, FileVb, FileApl, FileImage, FileText, FileData,

    // The projects of a language, and what a project uses.
    ProjectCs, ProjectVb, Dependencies, ProjectReference,

    // The templates of a new project.
    TemplateConsole, TemplateForms, TemplateLibrary, TemplateEmpty,

    // The commands.
    NewFile, OpenFolder, Save, SaveAll, Undo, Redo, Cut, Copy, Paste, Find, Replace, FindInFiles, Run, Stop, Build, Check, Settings, Close, Refresh, CollapseAll, Plus, Debug, Locate, Tool, Export,

    // The state of a check.
    Error, Warning, Info, Success,

    // The members of the types (the list of completion).
    Namespace, Class, Struct, Interface, Enum, Delegate, Method, Field, Property, Event, Variable, Constant, Keyword,

    // The controls (the toolbox of a designer shows them): the icon of a control that has none of its own is CtlGeneric.
    CtlPointer, CtlGeneric, CtlButton, CtlCheckBox, CtlRadioButton, CtlComboBox, CtlLabel, CtlPictureBox, CtlTextBox, CtlTreeView, CtlListBox,
    CtlPanel, CtlGrid, CtlStackPanel, CtlSplitContainer, CtlTabControl, CtlToolStrip, CtlStatusBar, CtlScrollView,
    CtlProgressBar, CtlTrackBar, CtlNumericUpDown, CtlGroupBox, CtlLinkLabel, CtlListView, CtlDateTimePicker, CtlMonthCalendar, CtlToolStripContainer, CtlCheckedListBox, CtlMaskedTextBox, CtlFlowPanel, CtlRichTextBox, CtlDataGrid, CtlPropertyGrid, CtlChart, CtlPrintPreview,

    // The components, that have no face (the tray of a designer shows them): the icon of a component that has none of its own is CmpGeneric.
    CmpGeneric, CmpDialog, CmpTimer, CmpMenu, CmpTip, CmpWorker, CmpTray, CmpImages, CmpBindingSource, CmpPrint,

    // The panels, and the program.
    Output, Problems, Search, Pin, Unpin, AppLogo,
}


public static class Icons
{
    private static Dictionary<string, Bitmap> __cache = new Dictionary<string, Bitmap>();

    // The number of kinds.
    public static int Count => (int)IconKind.AppLogo + 1;

    // The icon of a file or a folder by its name: the extension tells the kind of the file (a project, a solution, a source of a language, a library ...).
    public static IconKind ForPath(string path, bool directory)
    {
        int slash = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
        int dot = path.LastIndexOf('.');
        string extension = dot > slash && dot >= 0 ? path.Substring(dot + 1).ToLower() : "";

        switch (extension)
        {
            case "project": return IconKind.Project;
            case "solution": return IconKind.Solution;
            case "cs": return IconKind.FileCs;
            case "vb": return IconKind.FileVb;
            case "apl": return IconKind.FileApl;
            case "png": case "jpg": case "jpeg": case "bmp": case "gif": case "ico": case "svg": return IconKind.FileImage;
            case "txt": case "md": case "log": case "ini": case "cfg": return IconKind.FileText;
            case "json": case "xml": case "html": case "htm": case "yaml": case "yml": case "toml": case "ap": case "lq": case "dialect": case "src": return IconKind.FileData;
        }

        return directory ? IconKind.Folder : IconKind.File;
    }

    // The size of the icons in a row of text of the theme: the height of the text, rounded to a size that is drawn well.
    public static int RowSize(Theme theme) => Math.Max(12, theme.Px(16));

    // The icon as a bitmap of size x size pixels (kept: do not dispose it).
    public static Bitmap Get(IconKind kind, int size, Color color)
    {
        string key = (int)kind + "|" + size + "|" + color.ToArgb();
        Bitmap bitmap;

        if (__cache.TryGetValue(key, out bitmap))
            return bitmap;

        bitmap = new Bitmap(size, size);
        IconCanvas canvas = new IconCanvas(new Graphics(bitmap), 0, 0, size, color);
        canvas.Paint(kind);

        __cache[key] = bitmap;
        return bitmap;
    }

    // The icon in one color (the colors of the icon are not used): for an item that is not available.
    public static Bitmap GetMono(IconKind kind, int size, Color color)
    {
        string key = "m" + (int)kind + "|" + size + "|" + color.ToArgb();
        Bitmap bitmap;

        if (__cache.TryGetValue(key, out bitmap))
            return bitmap;

        bitmap = new Bitmap(size, size);
        IconCanvas canvas = new IconCanvas(new Graphics(bitmap), 0, 0, size, color, true);
        canvas.Paint(kind);

        __cache[key] = bitmap;
        return bitmap;
    }

    // Draws the icon with its upper left corner at (x, y).
    public static void DrawMono(Graphics g, IconKind kind, int x, int y, int size, Color color)
    {
        g.DrawImage(GetMono(kind, size, color), x, y);
    }

    // Draws the icon with its upper left corner at (x, y).
    public static void Draw(Graphics g, IconKind kind, int x, int y, int size, Color color)
    {
        g.DrawImage(Get(kind, size, color), x, y);
    }

    // Draws the icon directly (not kept): for the sizes that are used once.
    public static void DrawDirect(Graphics g, IconKind kind, float x, float y, float size, Color color)
    {
        new IconCanvas(g, x, y, size, color).Paint(kind);
    }

    // Frees the bitmaps that were made.
    public static void ClearCache()
    {
        foreach (Bitmap b in __cache.Values)
            b.Dispose();

        __cache.Clear();
    }
}


// The shapes of an icon in the units of the grid; the canvas puts them on the pixels.
internal class IconShape
{
    private IconCanvas __canvas;
    public GraphicsPath Path = new GraphicsPath();

    public IconShape(IconCanvas canvas) { __canvas = canvas; }

    private float X(float u) => __canvas.X(u);
    private float Y(float v) => __canvas.Y(v);

    public IconShape M(float x, float y) { Path.MoveTo(X(x), Y(y)); return this; }
    public IconShape L(float x, float y) { Path.LineTo(X(x), Y(y)); return this; }
    public IconShape C(float x1, float y1, float x2, float y2, float x3, float y3) { Path.CubicTo(X(x1), Y(y1), X(x2), Y(y2), X(x3), Y(y3)); return this; }
    public IconShape Q(float x1, float y1, float x2, float y2) { Path.QuadTo(X(x1), Y(y1), X(x2), Y(y2)); return this; }
    public IconShape A(float cx, float cy, float r, float start, float sweep) { Path.ArcTo(X(cx), Y(cy), r * __canvas.Scale, start, sweep); return this; }
    public IconShape Z() { Path.Close(); return this; }
    public IconShape Rect(float x, float y, float w, float h) { Path.AddRectangle(X(x), Y(y), w * __canvas.Scale, h * __canvas.Scale); return this; }
    public IconShape RRect(float x, float y, float w, float h, float r) { Path.AddRoundedRectangle(X(x), Y(y), w * __canvas.Scale, h * __canvas.Scale, r * __canvas.Scale); return this; }
    public IconShape Circle(float cx, float cy, float r) { Path.AddEllipse(X(cx), Y(cy), r * __canvas.Scale, r * __canvas.Scale); return this; }

    // Lines through the points (x, y, x, y ...), closed or not.
    public IconShape Poly(bool close, float[] xy)
    {
        for (int i = 0; i + 1 < xy.Length; i += 2)
        {
            if (i == 0)
                M(xy[0], xy[1]);
            else
                L(xy[i], xy[i + 1]);
        }

        if (close)
            Z();

        return this;
    }
}


internal class IconCanvas
{
    private Graphics __g;
    private float __ox, __oy, __scale;
    private Color __line;
    private bool __mono;                // every color is the color of the line (an icon that is not available), the alpha of the shapes stays

    // The colors of the icons that have their own.
    private static Color Amber = Color.FromArgb(226, 167, 38);
    private static Color Red = Color.FromArgb(222, 62, 56);
    private static Color Orange = Color.FromArgb(235, 140, 30);
    private static Color Green = Color.FromArgb(46, 164, 79);
    private static Color Blue = Color.FromArgb(38, 124, 220);
    private static Color Violet = Color.FromArgb(150, 84, 196);
    private static Color Teal = Color.FromArgb(24, 156, 160);
    private static Color Yellow = Color.FromArgb(232, 190, 40);
    private static Color White = Color.FromArgb(255, 255, 255);

    public IconCanvas(Graphics g, float x, float y, float size, Color line, bool mono) : this(g, x, y, size, line)
    {
        __mono = mono;
    }

    public IconCanvas(Graphics g, float x, float y, float size, Color line)
    {
        __g = g;
        __ox = x;
        __oy = y;
        __scale = size / 16.0f;
        __line = line;
    }

    public float Scale => __scale;
    public float X(float u) => __ox + u * __scale;
    public float Y(float v) => __oy + v * __scale;

    private float Width => Math.Max(1.0f, 1.4f * __scale);

    private IconShape S() => new IconShape(this);

    private Color C(Color color) => __mono ? Color.FromArgb(color.A, __line.R, __line.G, __line.B) : color;

    private void Stroke(IconShape s, Color color) => __g.DrawPath(new Pen(C(color), Width), s.Path, true);
    private void Stroke(IconShape s, Color color, float widthUnits) => __g.DrawPath(new Pen(C(color), Math.Max(1.0f, widthUnits * __scale)), s.Path, true);
    private void Fill(IconShape s, Color color) => __g.FillPath(C(color), s.Path);

    // A shape that is filled with a light tone of the color and drawn with the color.
    private void Tone(IconShape s, Color color)
    {
        __g.FillPath(Color.FromArgb(70, C(color)), s.Path);
        __g.DrawPath(new Pen(C(color), Width), s.Path, true);
    }

    private static float[] P(params float[] xy) => xy;

    // The page of a file: a sheet with a folded corner.
    private void Page()
    {
        Stroke(S().Poly(true, P(3.5f, 1.5f, 9.5f, 1.5f, 12.5f, 4.5f, 12.5f, 14.5f, 3.5f, 14.5f)), __line);
        Stroke(S().Poly(false, P(9.5f, 1.5f, 9.5f, 4.5f, 12.5f, 4.5f)), __line);
    }

    private void Floppy(float dx, float dy)
    {
        Stroke(S().Poly(true, P(2.5f + dx, 2.5f + dy, 11.5f + dx, 2.5f + dy, 13.5f + dx, 4.5f + dy, 13.5f + dx, 13.5f + dy, 2.5f + dx, 13.5f + dy)), __line);
        Stroke(S().Poly(false, P(5.0f + dx, 2.5f + dy, 5.0f + dx, 6.0f + dy, 10.0f + dx, 6.0f + dy, 10.0f + dx, 2.5f + dy)), __line);
        Stroke(S().Poly(false, P(4.5f + dx, 13.5f + dy, 4.5f + dx, 9.0f + dy, 11.5f + dx, 9.0f + dy, 11.5f + dx, 13.5f + dy)), __line);
    }

    private void Magnifier(float cx, float cy, float r, float handle)
    {
        Stroke(S().Circle(cx, cy, r), __line);
        float d = r * 0.7071f;
        Stroke(S().M(cx + d, cy + d).L(cx + d + handle, cy + d + handle), __line, 2.0f);
    }

    private void Brace(bool left, float top, float bottom, float spread)
    {
        float mid = (top + bottom) / 2;
        float[] k = P(7.8f, top, 6.4f, top, 6.4f, top + 1.4f, 6.4f, top + 2.2f, 6.4f, mid - 1.4f, 6.4f, mid - 0.5f, 5.2f, mid, 6.4f, mid + 0.5f, 6.4f, mid + 1.4f,
                      6.4f, bottom - 2.2f, 6.4f, bottom - 1.4f, 6.4f, bottom, 7.8f, bottom);

        // k holds the points: start, (c1, c2, end) of the curve to the top of the stem, the end of the stem, then the curves to the middle and back, and to the foot.
        float[] x = new float[k.Length / 2], y = new float[k.Length / 2];
        for (int i = 0; i < x.Length; i++)
        {
            x[i] = left ? k[i * 2] - spread : 16 - (k[i * 2] - spread);
            y[i] = k[i * 2 + 1];
        }

        IconShape shape = S();
        shape.M(x[0], y[0]);
        shape.C(x[1], y[1], x[2], y[2], x[3], y[3]);
        shape.L(x[4], y[4]);
        shape.C(x[5], y[5], x[6], y[6], x[6], y[6]);
        shape.C(x[7], y[7], x[8], y[8], x[8], y[8]);
        shape.L(x[9], y[9]);
        shape.C(x[10], y[10], x[11], y[11], x[12], y[12]);
        Stroke(shape, __line);
    }

    // The head of an arrow (a small triangle) that ends at (x, y) and comes from the direction (dx, dy).
    private void ArrowHead(float x, float y, float dx, float dy, Color color)
    {
        float len = MathF.Sqrt(dx * dx + dy * dy);
        dx /= len;
        dy /= len;
        float size = 3.2f, half = 2.0f;
        float bx = x + dx * size, by = y + dy * size;
        float px = -dy * half, py = dx * half;

        Fill(S().Poly(true, P(x, y, bx + px, by + py, bx - px, by - py)), color);
    }

    public void Paint(IconKind kind)
    {
        switch (kind)
        {
            // ---- The files.
            case IconKind.Folder:
                Tone(S().Poly(true, P(2.0f, 3.5f, 6.2f, 3.5f, 7.7f, 5.2f, 14.0f, 5.2f, 14.0f, 12.5f, 2.0f, 12.5f)), Amber);
                break;

            case IconKind.FolderOpen:
                Stroke(S().Poly(false, P(2.0f, 12.5f, 2.0f, 3.5f, 6.2f, 3.5f, 7.7f, 5.2f, 12.5f, 5.2f, 12.5f, 7.0f)), Amber);
                Tone(S().Poly(true, P(1.8f, 12.5f, 3.8f, 7.0f, 15.0f, 7.0f, 13.0f, 12.5f)), Amber);
                break;

            case IconKind.Solution:
                Stroke(S().Poly(false, P(4.5f, 4.5f, 4.5f, 2.5f, 13.5f, 2.5f, 13.5f, 11.5f, 11.5f, 11.5f)), Violet);
                Tone(S().RRect(2.5f, 4.5f, 9.0f, 9.0f, 1.2f), Violet);
                break;

            case IconKind.Project:
                Tone(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 1.5f), Blue);
                Stroke(S().M(2.5f, 6.2f).L(13.5f, 6.2f), Blue);
                Fill(S().Circle(4.6f, 4.4f, 0.6f), Blue);
                break;

            case IconKind.File:
                Page();
                Stroke(S().M(5.5f, 8.0f).L(10.5f, 8.0f), __line);
                Stroke(S().M(5.5f, 10.5f).L(10.5f, 10.5f), __line);
                break;

            case IconKind.FileCs:
                Page();
                Stroke(S().M(6.6f, 7.4f).L(6.0f, 12.6f), Violet, 1.2f);
                Stroke(S().M(9.2f, 7.4f).L(8.6f, 12.6f), Violet, 1.2f);
                Stroke(S().M(5.0f, 9.0f).L(10.6f, 9.0f), Violet, 1.2f);
                Stroke(S().M(4.7f, 11.0f).L(10.3f, 11.0f), Violet, 1.2f);
                break;

            case IconKind.FileVb:
                Page();
                Stroke(S().Poly(false, P(5.0f, 7.8f, 8.0f, 12.8f, 11.0f, 7.8f)), Blue, 1.6f);
                break;

            case IconKind.FileApl:
                Tone(S().Poly(true, P(8.0f, 1.8f, 13.5f, 4.8f, 13.5f, 11.2f, 8.0f, 14.2f, 2.5f, 11.2f, 2.5f, 4.8f)), Teal);
                Stroke(S().Poly(false, P(2.5f, 4.8f, 8.0f, 7.8f, 13.5f, 4.8f)), Teal);
                Stroke(S().M(8.0f, 7.8f).L(8.0f, 14.2f), Teal);
                break;

            case IconKind.FileImage:
                Page();
                Fill(S().Circle(6.6f, 7.6f, 1.0f), Green);
                Stroke(S().Poly(false, P(4.8f, 13.0f, 7.4f, 10.4f, 9.4f, 12.4f, 10.8f, 11.0f, 11.6f, 12.0f)), Green);
                break;

            case IconKind.FileText:
                Page();
                Stroke(S().M(5.5f, 7.0f).L(10.5f, 7.0f), __line);
                Stroke(S().M(5.5f, 9.3f).L(10.5f, 9.3f), __line);
                Stroke(S().M(5.5f, 11.6f).L(9.0f, 11.6f), __line);
                break;

            case IconKind.FileData:
                Page();
                Brace(true, 6.8f, 13.0f, 0.4f);
                Brace(false, 6.8f, 13.0f, 0.4f);
                break;

            case IconKind.ProjectCs:
                Tone(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 1.5f), Green);
                Stroke(S().M(6.4f, 5.6f).L(5.9f, 10.4f), Green, 1.2f);
                Stroke(S().M(9.2f, 5.6f).L(8.7f, 10.4f), Green, 1.2f);
                Stroke(S().M(4.9f, 7.2f).L(10.6f, 7.2f), Green, 1.2f);
                Stroke(S().M(4.6f, 9.0f).L(10.3f, 9.0f), Green, 1.2f);
                break;

            case IconKind.ProjectVb:
                Tone(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 1.5f), Blue);
                Stroke(S().Poly(false, P(5.2f, 5.8f, 8.0f, 10.4f, 10.8f, 5.8f)), Blue, 1.5f);
                break;

            case IconKind.Dependencies:
                Stroke(S().M(4.5f, 4.5f).L(11.5f, 4.5f).L(8.0f, 11.5f).Z(), __line, 1.1f);
                Fill(S().Circle(4.5f, 4.5f, 1.9f), Blue);
                Fill(S().Circle(11.5f, 4.5f, 1.9f), Blue);
                Fill(S().Circle(8.0f, 11.5f, 1.9f), Blue);
                break;

            case IconKind.TemplateConsole:
                Tone(S().RRect(1.5f, 2.5f, 13.0f, 11.0f, 1.5f), Teal);
                Stroke(S().Poly(false, P(4.5f, 6.0f, 7.0f, 8.0f, 4.5f, 10.0f)), Teal, 1.4f);
                Stroke(S().M(8.5f, 10.5f).L(11.5f, 10.5f), Teal, 1.4f);
                break;

            case IconKind.TemplateForms:
                Tone(S().RRect(1.5f, 2.5f, 13.0f, 11.0f, 1.5f), Blue);
                Stroke(S().M(1.5f, 5.5f).L(14.5f, 5.5f), Blue);
                Stroke(S().RRect(3.5f, 7.5f, 4.0f, 4.0f, 0.6f), Blue, 1.1f);
                Stroke(S().M(9.0f, 8.5f).L(12.5f, 8.5f), Blue, 1.1f);
                Stroke(S().M(9.0f, 10.5f).L(12.5f, 10.5f), Blue, 1.1f);
                break;

            case IconKind.TemplateLibrary:
                Tone(S().RRect(2.0f, 3.0f, 3.2f, 10.0f, 0.6f), Violet);
                Tone(S().RRect(6.4f, 3.0f, 3.2f, 10.0f, 0.6f), Violet);
                Tone(S().Poly(true, P(10.9f, 3.6f, 13.7f, 2.8f, 14.6f, 12.4f, 11.8f, 13.2f)), Violet);
                break;

            case IconKind.TemplateEmpty:
                Stroke(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 1.5f), __line, 1.1f);
                Stroke(S().M(8.0f, 5.5f).L(8.0f, 10.5f), __line, 1.2f);
                Stroke(S().M(5.5f, 8.0f).L(10.5f, 8.0f), __line, 1.2f);
                break;

            case IconKind.ProjectReference:
                Tone(S().RRect(2.0f, 3.0f, 9.0f, 9.0f, 1.4f), Blue);
                Stroke(S().M(7.5f, 12.5f).L(14.0f, 12.5f), __line, 1.3f);
                ArrowHead(14.5f, 12.5f, -1.0f, 0.0f, __line);
                break;

            // ---- The commands.
            case IconKind.NewFile:
                Page();
                Fill(S().Circle(11.6f, 11.6f, 3.4f), Green);
                Stroke(S().M(9.9f, 11.6f).L(13.3f, 11.6f), White, 1.3f);
                Stroke(S().M(11.6f, 9.9f).L(11.6f, 13.3f), White, 1.3f);
                break;

            case IconKind.OpenFolder:
                Paint(IconKind.FolderOpen);
                break;

            case IconKind.Save:
                Floppy(0, 0);
                break;

            case IconKind.SaveAll:
                Stroke(S().Poly(false, P(4.0f, 1.2f, 14.5f, 1.2f, 14.5f, 11.0f)), __line);
                Floppy(-0.5f, 1.0f);
                break;

            case IconKind.Undo:
                Stroke(S().Poly(false, P(5.8f, 3.2f, 3.0f, 6.2f, 5.8f, 9.2f)), __line);
                Stroke(S().M(3.2f, 6.2f).L(8.8f, 6.2f).C(13.4f, 6.2f, 13.4f, 12.4f, 8.8f, 12.4f).L(6.0f, 12.4f), __line);
                break;

            case IconKind.Redo:
                Stroke(S().Poly(false, P(10.2f, 3.2f, 13.0f, 6.2f, 10.2f, 9.2f)), __line);
                Stroke(S().M(12.8f, 6.2f).L(7.2f, 6.2f).C(2.6f, 6.2f, 2.6f, 12.4f, 7.2f, 12.4f).L(10.0f, 12.4f), __line);
                break;

            case IconKind.Cut:
                Stroke(S().Circle(5.0f, 11.8f, 2.0f), __line);
                Stroke(S().Circle(11.0f, 11.8f, 2.0f), __line);
                Stroke(S().M(6.0f, 10.0f).L(11.2f, 2.2f), __line);
                Stroke(S().M(10.0f, 10.0f).L(4.8f, 2.2f), __line);
                break;

            case IconKind.Copy:
                Stroke(S().Poly(false, P(5.5f, 5.0f, 5.5f, 2.5f, 13.5f, 2.5f, 13.5f, 10.5f, 11.0f, 10.5f)), __line);
                Stroke(S().RRect(2.5f, 5.5f, 8.0f, 8.0f, 1.2f), __line);
                break;

            case IconKind.Paste:
                Stroke(S().RRect(3.0f, 3.2f, 10.0f, 11.3f, 1.4f), __line);
                Fill(S().RRect(5.8f, 1.6f, 4.4f, 3.0f, 0.9f), __line);
                Stroke(S().M(5.5f, 8.2f).L(10.5f, 8.2f), __line);
                Stroke(S().M(5.5f, 10.8f).L(9.0f, 10.8f), __line);
                break;

            case IconKind.Find:
            case IconKind.Search:
                Magnifier(6.8f, 6.8f, 4.2f, 3.8f);
                break;

            case IconKind.Replace:
                Stroke(S().M(2.5f, 5.0f).L(12.5f, 5.0f), __line);
                Stroke(S().Poly(false, P(9.8f, 2.4f, 12.6f, 5.0f, 9.8f, 7.6f)), __line);
                Stroke(S().M(13.5f, 11.0f).L(3.5f, 11.0f), __line);
                Stroke(S().Poly(false, P(6.2f, 8.4f, 3.4f, 11.0f, 6.2f, 13.6f)), __line);
                break;

            case IconKind.FindInFiles:
                Stroke(S().Poly(false, P(8.0f, 1.8f, 3.0f, 1.8f, 3.0f, 12.5f, 5.5f, 12.5f)), __line);
                Stroke(S().Poly(false, P(5.5f, 1.8f, 8.2f, 1.8f, 10.0f, 3.6f, 10.0f, 5.2f)), __line);
                Magnifier(9.8f, 9.6f, 2.8f, 2.6f);
                break;

            case IconKind.Run:
                Fill(S().Poly(true, P(4.8f, 2.8f, 13.0f, 8.0f, 4.8f, 13.2f)), Green);
                Stroke(S().Poly(true, P(4.8f, 2.8f, 13.0f, 8.0f, 4.8f, 13.2f)), Green, 1.2f);
                break;

            case IconKind.Stop:
                Fill(S().RRect(3.5f, 3.5f, 9.0f, 9.0f, 1.6f), Red);
                break;

            case IconKind.Debug:
                // Run, hollow.
                Stroke(S().Poly(true, P(4.8f, 2.8f, 13.0f, 8.0f, 4.8f, 13.2f)), Green, 1.5f);
                break;

            case IconKind.Build:
                Stroke(S().M(2.8f, 13.4f).L(8.8f, 7.4f), __line, 2.0f);
                Fill(S().Poly(true, P(6.6f, 5.8f, 9.6f, 2.8f, 13.4f, 6.6f, 10.4f, 9.6f)), __line);
                break;

            case IconKind.Check:
                Stroke(S().Poly(false, P(3.0f, 8.6f, 6.6f, 12.2f, 13.2f, 4.6f)), Green, 1.9f);
                break;

            case IconKind.Settings:
            {
                IconShape gear = S();
                for (int i = 0; i < 8; i++)
                {
                    float t = i * 45.0f;
                    float[] angles = P(t - 15, 5.0f, t - 9, 6.9f, t + 9, 6.9f, t + 15, 5.0f);
                    for (int k = 0; k < 8; k += 2)
                    {
                        float a = angles[k] * 3.14159265f / 180;
                        float r = angles[k + 1];
                        if (i == 0 && k == 0)
                            gear.M(8 + r * MathF.Cos(a), 8 + r * MathF.Sin(a));
                        else
                            gear.L(8 + r * MathF.Cos(a), 8 + r * MathF.Sin(a));
                    }
                }

                Stroke(gear.Z(), __line);
                Stroke(S().Circle(8.0f, 8.0f, 2.2f), __line);
                break;
            }

            case IconKind.Close:
                Stroke(S().M(4.0f, 4.0f).L(12.0f, 12.0f), __line);
                Stroke(S().M(12.0f, 4.0f).L(4.0f, 12.0f), __line);
                break;

            case IconKind.Locate:
                Stroke(S().Circle(8.0f, 8.0f, 4.2f), __line);
                Stroke(S().M(8.0f, 1.5f).L(8.0f, 4.0f), __line);
                Stroke(S().M(8.0f, 12.0f).L(8.0f, 14.5f), __line);
                Stroke(S().M(1.5f, 8.0f).L(4.0f, 8.0f), __line);
                Stroke(S().M(12.0f, 8.0f).L(14.5f, 8.0f), __line);
                Fill(S().Circle(8.0f, 8.0f, 1.3f), Blue);
                break;

            case IconKind.Export:
                Stroke(S().Poly(false, P(2.5f, 9.0f, 2.5f, 13.5f, 13.5f, 13.5f, 13.5f, 9.0f)), __line);
                Stroke(S().M(8.0f, 10.0f).L(8.0f, 2.5f), Blue, 1.4f);
                Stroke(S().Poly(false, P(5.0f, 5.3f, 8.0f, 2.3f, 11.0f, 5.3f)), Blue, 1.4f);
                break;

            case IconKind.Refresh:
            {
                Stroke(S().A(8.0f, 8.0f, 4.8f, -40.0f, 250.0f), __line);

                // The end of the arc is at 210 degrees; the arrow goes on in the direction of the clock.
                float a = 210.0f * 3.14159265f / 180;
                float ex = 8 + 4.8f * MathF.Cos(a), ey = 8 + 4.8f * MathF.Sin(a);
                ArrowHead(ex - MathF.Sin(a) * 1.8f, ey + MathF.Cos(a) * 1.8f, MathF.Sin(a), -MathF.Cos(a), __line);
                break;
            }

            case IconKind.CollapseAll:
                Stroke(S().Poly(false, P(4.0f, 3.2f, 8.0f, 6.8f, 12.0f, 3.2f)), __line);
                Stroke(S().Poly(false, P(4.0f, 12.8f, 8.0f, 9.2f, 12.0f, 12.8f)), __line);
                break;

            // A button that has no meaning of its own yet: a small picture (a sky, a hill and a sun), as the one of the tool strips of Visual Studio.
            case IconKind.Tool:
                Fill(S().RRect(1.5f, 2.5f, 13.0f, 11.0f, 1.2f), Color.FromArgb(94, 170, 232));
                Fill(S().Poly(true, P(1.5f, 13.5f, 1.5f, 10.5f, 5.0f, 7.0f, 8.0f, 10.0f, 10.5f, 8.0f, 14.5f, 11.5f, 14.5f, 13.5f)), Green);
                Fill(S().Circle(11.3f, 5.6f, 1.5f), Color.FromArgb(255, 238, 150));
                Stroke(S().RRect(1.5f, 2.5f, 13.0f, 11.0f, 1.2f), Blue, 1.0f);
                break;

            case IconKind.Plus:
                Stroke(S().M(8.0f, 3.0f).L(8.0f, 13.0f), __line);
                Stroke(S().M(3.0f, 8.0f).L(13.0f, 8.0f), __line);
                break;

            // ---- The state.
            case IconKind.Error:
                Fill(S().Circle(8.0f, 8.0f, 6.3f), Red);
                Stroke(S().M(5.5f, 5.5f).L(10.5f, 10.5f), White, 1.5f);
                Stroke(S().M(10.5f, 5.5f).L(5.5f, 10.5f), White, 1.5f);
                break;

            case IconKind.Warning:
            case IconKind.Problems:
                Fill(S().Poly(true, P(8.0f, 2.0f, 14.6f, 13.6f, 1.4f, 13.6f)), Orange);
                Stroke(S().Poly(true, P(8.0f, 2.0f, 14.6f, 13.6f, 1.4f, 13.6f)), Orange, 1.2f);
                Stroke(S().M(8.0f, 6.0f).L(8.0f, 9.6f), White, 1.5f);
                Fill(S().Circle(8.0f, 11.7f, 0.85f), White);
                break;

            case IconKind.Info:
                Fill(S().Circle(8.0f, 8.0f, 6.3f), Blue);
                Fill(S().Circle(8.0f, 4.9f, 0.9f), White);
                Stroke(S().M(8.0f, 7.2f).L(8.0f, 11.4f), White, 1.6f);
                break;

            case IconKind.Success:
                Fill(S().Circle(8.0f, 8.0f, 6.3f), Green);
                Stroke(S().Poly(false, P(4.8f, 8.3f, 7.0f, 10.5f, 11.3f, 5.8f)), White, 1.6f);
                break;

            // ---- The members.
            case IconKind.Namespace:
                Brace(true, 3.0f, 13.0f, 1.8f);
                Brace(false, 3.0f, 13.0f, 1.8f);
                break;

            case IconKind.Class:
                Tone(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 2.0f), Orange);
                Stroke(S().M(5.5f, 6.0f).L(10.5f, 6.0f), Orange);
                Stroke(S().M(5.5f, 9.5f).L(8.5f, 9.5f), Orange);
                break;

            case IconKind.Struct:
                Tone(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 2.0f), Blue);
                Stroke(S().Poly(true, P(5.5f, 5.5f, 10.5f, 5.5f, 10.5f, 10.5f, 5.5f, 10.5f)), Blue);
                break;

            case IconKind.Interface:
                Stroke(S().Circle(10.0f, 8.0f, 3.6f), Teal);
                Stroke(S().M(2.0f, 8.0f).L(6.4f, 8.0f), Teal);
                break;

            case IconKind.Enum:
                Stroke(S().M(5.5f, 4.5f).L(13.0f, 4.5f), Amber);
                Stroke(S().M(5.5f, 8.0f).L(13.0f, 8.0f), Amber);
                Stroke(S().M(5.5f, 11.5f).L(13.0f, 11.5f), Amber);
                Fill(S().Circle(3.0f, 4.5f, 0.9f), Amber);
                Fill(S().Circle(3.0f, 8.0f, 0.9f), Amber);
                Fill(S().Circle(3.0f, 11.5f, 0.9f), Amber);
                break;

            case IconKind.Delegate:
                Tone(S().RRect(2.0f, 3.5f, 12.0f, 9.0f, 2.0f), Violet);
                Stroke(S().M(4.8f, 8.0f).L(10.8f, 8.0f), Violet);
                Stroke(S().Poly(false, P(8.6f, 5.8f, 11.0f, 8.0f, 8.6f, 10.2f)), Violet);
                break;

            case IconKind.Method:
                Tone(S().Poly(true, P(8.0f, 1.8f, 13.5f, 4.8f, 13.5f, 11.2f, 8.0f, 14.2f, 2.5f, 11.2f, 2.5f, 4.8f)), Violet);
                Stroke(S().Poly(false, P(2.5f, 4.8f, 8.0f, 7.8f, 13.5f, 4.8f)), Violet);
                Stroke(S().M(8.0f, 7.8f).L(8.0f, 14.2f), Violet);
                break;

            case IconKind.Field:
                Tone(S().RRect(2.5f, 4.5f, 11.0f, 7.0f, 1.4f), Blue);
                break;

            case IconKind.Property:
                Stroke(S().M(3.2f, 12.8f).L(8.4f, 7.6f), __line, 2.0f);
                Stroke(S().A(10.4f, 5.6f, 3.2f, -10.0f, 290.0f), __line);
                break;

            case IconKind.Event:
                Fill(S().Poly(true, P(9.4f, 1.6f, 4.0f, 9.2f, 7.6f, 9.2f, 6.4f, 14.4f, 12.0f, 6.4f, 8.4f, 6.4f)), Yellow);
                break;

            case IconKind.Variable:
                Stroke(S().Poly(true, P(8.0f, 2.5f, 13.5f, 8.0f, 8.0f, 13.5f, 2.5f, 8.0f)), Blue);
                break;

            case IconKind.Constant:
                Fill(S().Poly(true, P(8.0f, 2.5f, 13.5f, 8.0f, 8.0f, 13.5f, 2.5f, 8.0f)), Blue);
                break;

            case IconKind.Keyword:
                Stroke(S().Poly(true, P(4.0f, 2.2f, 12.0f, 2.2f, 12.0f, 13.8f, 8.0f, 10.6f, 4.0f, 13.8f)), __line);
                break;

            // ---- The panels, and the program.
            case IconKind.Output:
                Stroke(S().RRect(2.0f, 3.0f, 12.0f, 10.0f, 1.6f), __line);
                Stroke(S().Poly(false, P(4.6f, 6.2f, 7.0f, 8.0f, 4.6f, 9.8f)), __line);
                Stroke(S().M(8.6f, 10.4f).L(11.4f, 10.4f), __line);
                break;

            // The pin of a tool window: upright (the window stays), lying (it hides at the edge).
            case IconKind.Pin:
                Stroke(S().Poly(false, P(6.4f, 9.0f, 6.4f, 2.8f, 9.6f, 2.8f, 9.6f, 9.0f)), __line);
                Stroke(S().M(4.4f, 9.0f).L(11.6f, 9.0f), __line);
                Stroke(S().M(8.0f, 9.0f).L(8.0f, 13.6f), __line);
                break;

            case IconKind.Unpin:
                Stroke(S().Poly(false, P(9.0f, 6.4f, 2.8f, 6.4f, 2.8f, 9.6f, 9.0f, 9.6f)), __line);
                Stroke(S().M(9.0f, 4.4f).L(9.0f, 11.6f), __line);
                Stroke(S().M(9.0f, 8.0f).L(13.6f, 8.0f), __line);
                break;

            // ---- The controls.
            case IconKind.CtlPointer:
                Fill(S().Poly(true, P(4.0f, 2.0f, 4.0f, 12.6f, 6.8f, 10.0f, 8.8f, 14.0f, 10.6f, 13.2f, 8.6f, 9.2f, 12.4f, 9.0f)), __line);
                break;

            case IconKind.CtlGeneric:
                Stroke(S().RRect(2.5f, 3.5f, 11.0f, 9.0f, 1.5f), __line);
                Fill(S().Rect(1.6f, 2.6f, 1.8f, 1.8f), Blue);
                Fill(S().Rect(12.6f, 11.6f, 1.8f, 1.8f), Blue);
                break;

            case IconKind.CtlButton:
                Tone(S().RRect(1.8f, 4.5f, 12.4f, 7.0f, 2.0f), Blue);
                Stroke(S().M(5.0f, 8.0f).L(11.0f, 8.0f), __line);
                break;

            case IconKind.CtlCheckBox:
                Stroke(S().RRect(2.5f, 4.0f, 8.0f, 8.0f, 1.5f), __line);
                Stroke(S().Poly(false, P(4.3f, 8.0f, 6.0f, 9.8f, 8.8f, 6.2f)), Green, 1.6f);
                Stroke(S().M(12.0f, 8.0f).L(14.0f, 8.0f), __line);
                break;

            case IconKind.CtlRadioButton:
                Stroke(S().Circle(5.5f, 8.0f, 3.4f), __line);
                Fill(S().Circle(5.5f, 8.0f, 1.4f), Blue);
                Stroke(S().M(10.6f, 8.0f).L(14.0f, 8.0f), __line);
                break;

            case IconKind.CtlComboBox:
                Stroke(S().RRect(1.8f, 4.5f, 12.4f, 7.0f, 1.5f), __line);
                Stroke(S().M(3.8f, 8.0f).L(7.0f, 8.0f), __line);
                Fill(S().Poly(true, P(9.4f, 6.8f, 12.6f, 6.8f, 11.0f, 9.2f)), __line);
                break;

            case IconKind.CtlLabel:
                Stroke(S().Poly(false, P(3.5f, 13.0f, 8.0f, 3.0f, 12.5f, 13.0f)), __line);
                Stroke(S().M(5.2f, 9.6f).L(10.8f, 9.6f), __line);
                break;

            case IconKind.CtlPictureBox:
                Stroke(S().RRect(1.8f, 2.8f, 12.4f, 10.4f, 1.5f), __line);
                Fill(S().Circle(5.2f, 6.2f, 1.3f), Amber);
                Stroke(S().Poly(false, P(2.6f, 12.2f, 6.4f, 8.2f, 9.0f, 10.6f, 11.0f, 8.6f, 13.4f, 11.4f)), Green);
                break;

            case IconKind.CtlTextBox:
                Stroke(S().RRect(1.8f, 4.5f, 12.4f, 7.0f, 1.5f), __line);
                Stroke(S().M(5.0f, 6.2f).L(5.0f, 9.8f), Blue, 1.6f);
                break;

            case IconKind.CtlTreeView:
                Stroke(S().M(5.0f, 3.5f).L(13.5f, 3.5f), __line);
                Stroke(S().Poly(false, P(3.0f, 5.5f, 3.0f, 12.5f, 6.5f, 12.5f)), __line);
                Stroke(S().M(3.0f, 8.0f).L(6.5f, 8.0f), __line);
                Stroke(S().M(8.0f, 8.0f).L(13.5f, 8.0f), __line);
                Stroke(S().M(8.0f, 12.5f).L(13.5f, 12.5f), __line);
                break;

            case IconKind.CtlListBox:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Fill(S().Rect(3.5f, 4.0f, 9.0f, 2.4f), Blue);
                Stroke(S().M(4.0f, 8.6f).L(12.0f, 8.6f), __line);
                Stroke(S().M(4.0f, 11.2f).L(12.0f, 11.2f), __line);
                break;

            case IconKind.CtlDataGrid:
                Stroke(S().RRect(1.8f, 2.8f, 12.4f, 10.4f, 1.2f), __line);
                Fill(S().Rect(2.4f, 3.4f, 11.2f, 2.4f), Blue);
                Stroke(S().M(1.8f, 8.0f).L(14.2f, 8.0f), __line);
                Stroke(S().M(1.8f, 10.6f).L(14.2f, 10.6f), __line);
                Stroke(S().M(6.0f, 3.4f).L(6.0f, 13.2f), __line);
                Stroke(S().M(10.0f, 3.4f).L(10.0f, 13.2f), __line);
                break;

            case IconKind.CtlPropertyGrid:
                Stroke(S().RRect(1.8f, 2.8f, 12.4f, 10.4f, 1.2f), __line);
                Stroke(S().M(1.8f, 6.2f).L(14.2f, 6.2f), __line);
                Stroke(S().M(1.8f, 9.6f).L(14.2f, 9.6f), __line);
                Stroke(S().M(7.0f, 2.8f).L(7.0f, 13.2f), __line);
                Fill(S().Rect(8.4f, 7.2f, 4.2f, 1.4f), Blue);
                break;

            case IconKind.CtlChart:
                Stroke(S().M(2.4f, 2.4f).L(2.4f, 13.2f).L(14.0f, 13.2f), __line);
                Fill(S().Rect(4.4f, 8.4f, 2.2f, 4.4f), Blue);
                Fill(S().Rect(7.6f, 5.0f, 2.2f, 7.8f), Blue);
                Fill(S().Rect(10.8f, 7.0f, 2.2f, 5.8f), Blue);
                break;

            case IconKind.CtlPrintPreview:
                Stroke(S().RRect(3.4f, 1.8f, 9.2f, 12.4f, 1.0f), __line);
                Stroke(S().M(5.2f, 5.0f).L(10.8f, 5.0f), Blue, 1.4f);
                Stroke(S().M(5.2f, 7.6f).L(10.8f, 7.6f), __line);
                Stroke(S().M(5.2f, 10.2f).L(8.6f, 10.2f), __line);
                break;

            case IconKind.CtlRichTextBox:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Stroke(S().M(4.2f, 5.6f).L(8.4f, 5.6f), Blue, 1.8f);
                Stroke(S().M(4.2f, 8.2f).L(11.8f, 8.2f), __line);
                Stroke(S().M(4.2f, 10.6f).L(9.6f, 10.6f), __line);
                break;

            case IconKind.CtlFlowPanel:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Fill(S().Rect(3.6f, 4.2f, 3.0f, 2.4f), Blue);
                Fill(S().Rect(7.4f, 4.2f, 3.0f, 2.4f), Blue);
                Fill(S().Rect(3.6f, 8.2f, 4.6f, 2.4f), Blue);
                break;

            case IconKind.CtlMaskedTextBox:
                Stroke(S().RRect(1.8f, 4.5f, 12.4f, 7.0f, 1.2f), __line);
                Fill(S().Rect(3.4f, 9.6f, 2.0f, 0.9f), Blue);
                Fill(S().Rect(6.2f, 9.6f, 2.0f, 0.9f), Blue);
                Fill(S().Rect(9.0f, 9.6f, 2.0f, 0.9f), Blue);
                Stroke(S().M(4.4f, 6.2f).L(4.4f, 8.2f), __line);
                break;

            case IconKind.CtlCheckedListBox:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Fill(S().Rect(3.6f, 4.2f, 2.2f, 2.2f), Blue);
                Stroke(S().M(7.4f, 5.3f).L(12.2f, 5.3f), __line);
                Stroke(S().RRect(3.6f, 9.0f, 2.2f, 2.2f, 0.4f), __line);
                Stroke(S().M(7.4f, 10.1f).L(12.2f, 10.1f), __line);
                break;

            case IconKind.CtlPanel:
                Stroke(S().RRect(2.0f, 3.0f, 12.0f, 10.0f, 1.5f), __line);
                Fill(S().Rect(3.6f, 4.6f, 2.4f, 2.4f), Blue);
                break;

            case IconKind.CtlGrid:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.2f), __line);
                Stroke(S().M(2.0f, 8.0f).L(14.0f, 8.0f), __line);
                Stroke(S().M(8.0f, 2.5f).L(8.0f, 13.5f), __line);
                break;

            case IconKind.CtlStackPanel:
                Stroke(S().RRect(2.5f, 2.2f, 11.0f, 3.2f, 1.0f), __line);
                Stroke(S().RRect(2.5f, 6.4f, 11.0f, 3.2f, 1.0f), __line);
                Stroke(S().RRect(2.5f, 10.6f, 11.0f, 3.2f, 1.0f), __line);
                break;

            case IconKind.CtlSplitContainer:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.2f), __line);
                Stroke(S().M(8.0f, 2.5f).L(8.0f, 13.5f), Blue, 2.2f);
                break;

            case IconKind.CtlTabControl:
                Stroke(S().Poly(false, P(2.0f, 6.0f, 2.0f, 3.6f, 7.0f, 3.6f, 7.0f, 6.0f)), __line);
                Stroke(S().RRect(2.0f, 6.0f, 12.0f, 7.5f, 1.2f), __line);
                break;

            case IconKind.CtlToolStrip:
                Stroke(S().RRect(1.8f, 4.8f, 12.4f, 6.4f, 1.2f), __line);
                Fill(S().Rect(3.6f, 6.6f, 2.0f, 2.8f), Blue);
                Fill(S().Rect(7.0f, 6.6f, 2.0f, 2.8f), Blue);
                Fill(S().Rect(10.4f, 6.6f, 2.0f, 2.8f), Blue);
                break;

            case IconKind.CtlToolStripContainer:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.2f), __line);
                Fill(S().Rect(3.4f, 4.0f, 9.2f, 2.2f), Blue);
                Stroke(S().M(2.0f, 7.4f).L(14.0f, 7.4f), __line);
                break;

            case IconKind.CtlStatusBar:
                Stroke(S().RRect(1.8f, 3.5f, 12.4f, 9.0f, 1.2f), __line);
                Stroke(S().M(1.8f, 9.4f).L(14.2f, 9.4f), __line);
                Stroke(S().M(9.0f, 9.4f).L(9.0f, 12.5f), __line);
                break;

            case IconKind.CtlScrollView:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Stroke(S().M(11.6f, 4.8f).L(11.6f, 10.2f), Blue, 1.8f);
                Stroke(S().M(4.4f, 6.0f).L(8.6f, 6.0f), __line);
                Stroke(S().M(4.4f, 9.0f).L(8.6f, 9.0f), __line);
                break;

            case IconKind.CtlProgressBar:
                Stroke(S().RRect(1.8f, 5.5f, 12.4f, 5.0f, 2.0f), __line);
                Fill(S().RRect(2.6f, 6.3f, 6.4f, 3.4f, 1.4f), Green);
                break;

            case IconKind.CtlTrackBar:
                Stroke(S().M(2.0f, 8.0f).L(14.0f, 8.0f), __line);
                Fill(S().RRect(7.0f, 4.5f, 3.0f, 7.0f, 1.2f), Blue);
                break;

            case IconKind.CtlNumericUpDown:
                Stroke(S().RRect(1.8f, 3.5f, 12.4f, 9.0f, 1.5f), __line);
                Stroke(S().M(10.0f, 3.5f).L(10.0f, 12.5f), __line);
                Fill(S().Poly(true, P(11.2f, 7.0f, 13.0f, 7.0f, 12.1f, 5.6f)), __line);
                Fill(S().Poly(true, P(11.2f, 9.0f, 13.0f, 9.0f, 12.1f, 10.4f)), __line);
                Stroke(S().M(3.6f, 8.0f).L(7.6f, 8.0f), __line);
                break;

            case IconKind.CtlGroupBox:
                Stroke(S().Poly(false, P(5.8f, 4.5f, 2.2f, 4.5f, 2.2f, 13.0f, 13.8f, 13.0f, 13.8f, 4.5f, 10.2f, 4.5f)), __line);
                Stroke(S().M(5.8f, 4.5f).L(10.2f, 4.5f), Blue, 1.0f);
                break;

            case IconKind.CtlLinkLabel:
                Stroke(S().Poly(false, P(3.5f, 11.0f, 7.5f, 3.0f, 11.5f, 11.0f)), Blue);
                Stroke(S().M(2.5f, 13.4f).L(13.5f, 13.4f), Blue);
                break;

            case IconKind.CtlListView:
                Stroke(S().RRect(1.8f, 2.8f, 12.4f, 10.4f, 1.2f), __line);
                Fill(S().Rect(2.4f, 3.4f, 11.2f, 2.4f), Blue);
                Stroke(S().M(6.0f, 3.0f).L(6.0f, 13.0f), __line);
                Stroke(S().M(2.0f, 8.4f).L(14.0f, 8.4f), __line);
                Stroke(S().M(2.0f, 10.8f).L(14.0f, 10.8f), __line);
                break;

            case IconKind.CtlDateTimePicker:
                Stroke(S().RRect(1.8f, 3.0f, 12.4f, 10.4f, 1.5f), __line);
                Fill(S().Rect(2.4f, 3.6f, 11.2f, 2.6f), Blue);
                Fill(S().Rect(4.0f, 8.0f, 1.8f, 1.8f), __line);
                Fill(S().Rect(7.1f, 8.0f, 1.8f, 1.8f), __line);
                Fill(S().Rect(10.2f, 8.0f, 1.8f, 1.8f), __line);
                Fill(S().Rect(4.0f, 10.8f, 1.8f, 1.8f), __line);
                break;

            case IconKind.CtlMonthCalendar:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Stroke(S().M(2.0f, 5.5f).L(14.0f, 5.5f), __line);
                Fill(S().Rect(4.0f, 7.2f, 1.6f, 1.6f), __line);
                Fill(S().Rect(7.2f, 7.2f, 1.6f, 1.6f), Blue);
                Fill(S().Rect(10.4f, 7.2f, 1.6f, 1.6f), __line);
                Fill(S().Rect(4.0f, 10.2f, 1.6f, 1.6f), __line);
                Fill(S().Rect(7.2f, 10.2f, 1.6f, 1.6f), __line);
                break;

            // ---- The components.
            case IconKind.CmpGeneric:
                Stroke(S().RRect(2.5f, 2.5f, 11.0f, 11.0f, 2.0f), __line);
                Fill(S().Circle(8.0f, 8.0f, 2.2f), Blue);
                break;

            case IconKind.CmpDialog:
                Stroke(S().RRect(1.8f, 2.5f, 12.4f, 11.0f, 1.5f), __line);
                Fill(S().Rect(2.4f, 3.1f, 11.2f, 2.6f), Blue);
                Stroke(S().M(4.5f, 8.5f).L(11.5f, 8.5f), __line);
                Stroke(S().M(4.5f, 10.8f).L(9.0f, 10.8f), __line);
                break;

            case IconKind.CmpTimer:
                Stroke(S().Circle(8.0f, 8.6f, 5.2f), __line);
                Stroke(S().M(8.0f, 8.6f).L(8.0f, 5.4f), Blue, 1.4f);
                Stroke(S().M(8.0f, 8.6f).L(10.4f, 9.8f), Blue, 1.4f);
                Stroke(S().M(6.4f, 1.8f).L(9.6f, 1.8f), __line);
                break;

            case IconKind.CmpMenu:
                Stroke(S().RRect(2.5f, 1.8f, 11.0f, 12.4f, 1.5f), __line);
                Stroke(S().M(4.5f, 5.0f).L(11.5f, 5.0f), __line);
                Stroke(S().M(4.5f, 8.0f).L(11.5f, 8.0f), Blue, 1.4f);
                Stroke(S().M(4.5f, 11.0f).L(9.0f, 11.0f), __line);
                break;

            case IconKind.CmpTip:
                Stroke(S().RRect(1.8f, 2.5f, 12.4f, 7.5f, 1.5f), __line);
                Fill(S().Poly(true, P(5.0f, 10.0f, 5.0f, 13.5f, 8.5f, 10.0f)), Blue);
                Stroke(S().M(4.5f, 6.2f).L(11.5f, 6.2f), __line);
                break;

            case IconKind.CmpWorker:
                Stroke(S().Circle(8.0f, 8.0f, 5.4f), __line);
                Fill(S().Poly(true, P(6.6f, 5.4f, 6.6f, 10.6f, 10.8f, 8.0f)), Blue);
                break;

            case IconKind.CmpTray:
                Stroke(S().RRect(1.8f, 2.8f, 12.4f, 9.4f, 1.5f), __line);
                Stroke(S().M(1.8f, 10.0f).L(14.2f, 10.0f), __line);
                Fill(S().RRect(9.6f, 10.6f, 3.8f, 2.6f, 0.8f), Blue);
                break;

            case IconKind.CmpImages:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 11.0f, 1.5f), __line);
                Fill(S().Circle(5.6f, 6.0f, 1.3f), Blue);
                Stroke(S().Poly(false, P(3.0f, 12.0f, 7.0f, 8.0f, 9.5f, 10.5f, 11.0f, 9.0f, 13.0f, 11.5f)), Blue, 1.4f);
                break;

            case IconKind.CmpBindingSource:
                Stroke(S().RRect(2.0f, 2.5f, 12.0f, 3.2f, 1.0f), __line);
                Stroke(S().RRect(2.0f, 7.0f, 12.0f, 3.2f, 1.0f), __line);
                Fill(S().RRect(2.0f, 11.5f, 12.0f, 2.6f, 1.0f), Blue);
                break;

            case IconKind.CmpPrint:
                Stroke(S().RRect(2.0f, 6.0f, 12.0f, 5.4f, 1.2f), __line);
                Stroke(S().RRect(4.4f, 2.0f, 7.2f, 4.0f, 0.6f), __line);
                Fill(S().Rect(4.4f, 9.4f, 7.2f, 4.4f), Blue);
                break;

            case IconKind.AppLogo:
                Fill(S().RRect(1.0f, 1.0f, 14.0f, 14.0f, 3.6f), Blue);
                Stroke(S().Poly(false, P(4.4f, 12.0f, 8.0f, 4.0f, 11.6f, 12.0f)), White, 1.7f);
                Stroke(S().M(5.9f, 9.4f).L(10.1f, 9.4f), White, 1.5f);
                break;
        }
    }
}

/*
 *  System.Forms.dll
 *
 *  Chart: lines, bars, areas, points and pies of series of numbers, drawn with System.Drawing (no dependency on anything else).
 *
 *    Chart chart = new Chart();
 *    chart.Title = "Sales";
 *    chart.SetCategories("Q1", "Q2", "Q3");
 *    chart.AddSeries("2025", 4, 7, 5);
 *    chart.AddSeries("2026", 6, 8, 9);
 *    chart.ChartType = ChartType.Bar;
 *
 *  Line, Bar and Area put the numbers of a series on the categories (the x axis), Scatter puts them at XValues (or at their index). A series may have a kind of its own
 *  (OwnKind and Kind: bars with a line over them). Pie shows the numbers of the first series as the parts of a circle, the categories are the names of the parts. The axis is
 *  rounded to numbers that read well unless Minimum and Maximum are given. The pointer shows the value of the point under it (HoverSeries, HoverIndex), a click raises
 *  PointClicked. PointAt gives the point at a place, PointBounds the place of a point.
 *
 *  The series are components: a form file lists them, `Chart c (...) { ChartSeries s1 (title: "2025", values: [4 7 5]) }`.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public enum ChartType { Line, Bar, Area, Scatter, Pie }

public class ChartSeries : Component
{
    private string __title = "";
    private Color __color;
    private bool __hasColor;
    private bool __ownKind;
    private ChartType __kind = ChartType.Line;
    private bool __markers = true;
    private List<double> __values = new List<double>();
    private List<double> __xvalues = new List<double>();
    private Chart? __chart;

    public override IconKind DefaultIcon => IconKind.CtlChart;

    public ChartSeries() { }

    public ChartSeries(string title)
    {
        __title = title;
    }

    internal Chart? Chart
    {
        get => __chart;
        set { __chart = value; }
    }

    private void Changed()
    {
        if (__chart != null)
            __chart.Changed();
    }

    [Property("The name of the series in the legend.", Category = "Appearance")]
    public string Title
    {
        get => __title;
        set { __title = value == null ? "" : value; Changed(); }
    }

    // The color of the series (the chart gives one of its palette when there is none).
    public Color Color
    {
        get => __color;
        set { __color = value; __hasColor = true; Changed(); }
    }

    public bool HasColor => __hasColor;

    [Property("Whether the series is drawn as its own kind and not as the one of the chart.", Category = "Appearance")]
    public bool OwnKind
    {
        get => __ownKind;
        set { __ownKind = value; Changed(); }
    }

    [Property("The kind of the series when OwnKind is on.", Category = "Appearance")]
    public ChartType Kind
    {
        get => __kind;
        set { __kind = value; Changed(); }
    }

    [Property("Whether a line, an area or points have a mark at each value.", Category = "Appearance")]
    public bool Markers
    {
        get => __markers;
        set { __markers = value; Changed(); }
    }

    // The numbers (the y of each point). Call Chart.Changed after the list is changed directly.
    public List<double> Values => __values;

    // The x of each point (Scatter, or a line over numbers): the index of the point is its x when there are none.
    public List<double> XValues => __xvalues;

    public void SetValues(params double[] values)
    {
        __values.Clear();
        for (int i = 0; i < values.Length; i++)
            __values.Add(values[i]);

        Changed();
    }

    public void SetXValues(params double[] values)
    {
        __xvalues.Clear();
        for (int i = 0; i < values.Length; i++)
            __xvalues.Add(values[i]);

        Changed();
    }
}

// A point of a series.
public class ChartPoint
{
    public ChartSeries Series;
    public int Index;

    public ChartPoint(ChartSeries series, int index)
    {
        Series = series;
        Index = index;
    }
}

public class Chart : Control
{
    public override IconKind DefaultIcon => IconKind.CtlChart;

    private List<ChartSeries> __series = new List<ChartSeries>();
    private List<string> __categories = new List<string>();
    private ChartType __type = ChartType.Line;
    private string __title = "", __xTitle = "", __yTitle = "";
    private bool __legend = true, __grid = true;
    private double __min = Double.NaN, __max = Double.NaN;
    private ChartSeries? __hoverSeries;
    private int __hoverIndex = -1;

    // The place of the points, found when the chart is drawn or asked.
    private Rectangle __plot;
    private double __ymin, __ymax, __xmin, __xmax;
    private bool __numeric;
    private int __cats;

    public event Action<ChartSeries, int> PointClicked;

    private static Color[] __palette = new Color[]
    {
        Color.FromArgb(79, 129, 189), Color.FromArgb(192, 80, 77), Color.FromArgb(155, 187, 89), Color.FromArgb(128, 100, 162),
        Color.FromArgb(75, 172, 198), Color.FromArgb(247, 150, 70), Color.FromArgb(120, 120, 120), Color.FromArgb(200, 170, 40)
    };

    public Chart()
    {
        Focusable = false;
    }

    public List<ChartSeries> Series => __series;
    public List<string> Categories => __categories;

    [Property("How the series are drawn.", Category = "Appearance")]
    public ChartType ChartType
    {
        get => __type;
        set { __type = value; Changed(); }
    }

    [Property("The title above the chart.", Category = "Appearance")]
    public string Title
    {
        get => __title;
        set { __title = value == null ? "" : value; Changed(); }
    }

    [Property("The text under the x axis.", Category = "Appearance")]
    public string XTitle
    {
        get => __xTitle;
        set { __xTitle = value == null ? "" : value; Changed(); }
    }

    [Property("The text above the y axis.", Category = "Appearance")]
    public string YTitle
    {
        get => __yTitle;
        set { __yTitle = value == null ? "" : value; Changed(); }
    }

    [Property("Whether the names of the series (of the parts of a pie) are listed under the chart.", Category = "Appearance")]
    public bool ShowLegend
    {
        get => __legend;
        set { __legend = value; Changed(); }
    }

    [Property("Whether the lines of the grid are drawn.", Category = "Appearance")]
    public bool ShowGrid
    {
        get => __grid;
        set { __grid = value; Changed(); }
    }

    // The smallest and the largest value of the y axis (NaN: found from the numbers).
    public double Minimum
    {
        get => __min;
        set { __min = value; Changed(); }
    }

    public double Maximum
    {
        get => __max;
        set { __max = value; Changed(); }
    }

    public ChartSeries? HoverSeries => __hoverSeries;
    public int HoverIndex => __hoverIndex;
    public Rectangle PlotArea => __plot;
    public double AxisMinimum => __ymin;
    public double AxisMaximum => __ymax;

    ////////// ////////// ////////// ////////// //////////
    // The data

    public ChartSeries AddSeries(string title, params double[] values)
    {
        ChartSeries s = new ChartSeries(title);
        s.SetValues(values);
        return AddSeries(s);
    }

    public ChartSeries AddSeries(ChartSeries series)
    {
        series.Chart = this;
        __series.Add(series);
        Changed();
        return series;
    }

    public void ClearSeries()
    {
        for (int i = 0; i < __series.Count; i++)
            __series[i].Chart = null;

        __series.Clear();
        Changed();
    }

    public void SetCategories(params string[] names)
    {
        __categories.Clear();
        for (int i = 0; i < names.Length; i++)
            __categories.Add(names[i]);

        Changed();
    }

    // Call after the series or the categories were changed directly.
    public void Changed()
    {
        __hoverSeries = null;
        __hoverIndex = -1;
        Invalidate();
    }

    // The color of a series (or of a part of a pie): its own, or the one of the palette.
    public Color ColorOf(int index)
    {
        ChartSeries? s = index >= 0 && index < __series.Count ? __series[index] : null;
        if (s != null && s.HasColor)
            return s.Color;

        return __palette[Math.Max(0, index) % __palette.Length];
    }

    private ChartType KindOf(ChartSeries s) => s.OwnKind ? s.Kind : __type;

    // What the chart shows when it is being designed and has no series.
    private bool Sample => DesignMode && __series.Count == 0;

    private List<ChartSeries> Shown()
    {
        if (!Sample)
            return __series;

        List<ChartSeries> list = new List<ChartSeries>();
        ChartSeries a = new ChartSeries("Series 1");
        a.Values.Add(3); a.Values.Add(5); a.Values.Add(4); a.Values.Add(7);
        ChartSeries b = new ChartSeries("Series 2");
        b.Values.Add(2); b.Values.Add(3); b.Values.Add(6); b.Values.Add(4);
        list.Add(a);
        list.Add(b);
        return list;
    }

    ////////// ////////// ////////// ////////// //////////
    // The scale

    private static string Number(double v)
    {
        double r = Math.Round(v * 100) / 100;
        if (r == Math.Floor(r) && Math.Abs(r) < 1e15)
            return "" + (long)r;

        return "" + r;
    }

    // A step that reads well (1, 2, 5 times a power of ten) for about five lines in the range.
    private static double Step(double span)
    {
        double raw = span / 5;
        double mag = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        double norm = raw / mag;
        double nice = norm < 1.5 ? 1 : (norm < 3 ? 2 : (norm < 7 ? 5 : 10));
        return nice * mag;
    }

    private void Scale(List<ChartSeries> shown)
    {
        __numeric = __type == ChartType.Scatter;
        int cats = __categories.Count;
        double lo = Double.MaxValue, hi = -Double.MaxValue, xlo = Double.MaxValue, xhi = -Double.MaxValue;
        bool zero = false;
        for (int i = 0; i < shown.Count; i++)
        {
            ChartSeries s = shown[i];
            ChartType k = KindOf(s);
            if (k == ChartType.Bar || k == ChartType.Area)
                zero = true;

            if (k == ChartType.Scatter || s.XValues.Count > 0)
                __numeric = true;

            cats = Math.Max(cats, s.Values.Count);
            for (int j = 0; j < s.Values.Count; j++)
            {
                lo = Math.Min(lo, s.Values[j]);
                hi = Math.Max(hi, s.Values[j]);
                double x = j < s.XValues.Count ? s.XValues[j] : j;
                xlo = Math.Min(xlo, x);
                xhi = Math.Max(xhi, x);
            }
        }

        __cats = Math.Max(1, cats);
        if (lo > hi)
        {
            lo = 0;
            hi = 1;
            xlo = 0;
            xhi = 1;
        }

        if (zero)
        {
            lo = Math.Min(lo, 0);
            hi = Math.Max(hi, 0);
        }

        if (!Double.IsNaN(__min))
            lo = __min;

        if (!Double.IsNaN(__max))
            hi = __max;

        if (hi <= lo)
            hi = lo + 1;

        double step = Step(hi - lo);
        __ymin = Double.IsNaN(__min) ? Math.Floor(lo / step) * step : lo;
        __ymax = Double.IsNaN(__max) ? Math.Ceiling(hi / step) * step : hi;
        if (__ymax <= __ymin)
            __ymax = __ymin + step;

        if (xhi <= xlo)
            xhi = xlo + 1;

        double xstep = Step(xhi - xlo);
        __xmin = Math.Floor(xlo / xstep) * xstep;
        __xmax = Math.Ceiling(xhi / xstep) * xstep;
        if (__xmax <= __xmin)
            __xmax = __xmin + xstep;
    }

    private double YStep => Step(__ymax - __ymin);

    ////////// ////////// ////////// ////////// //////////
    // The places

    private int Margin => Theme.Px(10);
    private int TitleHeight => __title.Length > 0 ? Font.Height + Theme.Px(8) : 0;
    private int LegendHeight => __legend && (Sample || __series.Count > 0) ? Font.Height + Theme.Px(10) : 0;

    // The names of the legend and their colors.
    private List<string> LegendNames(List<ChartSeries> shown)
    {
        List<string> names = new List<string>();
        if (__type == ChartType.Pie)
        {
            int n = shown.Count > 0 ? shown[0].Values.Count : 0;
            for (int i = 0; i < n; i++)
                names.Add(i < __categories.Count ? __categories[i] : "Item " + (i + 1));
        }
        else
        {
            for (int i = 0; i < shown.Count; i++)
                names.Add(shown[i].Title.Length > 0 ? shown[i].Title : "Series " + (i + 1));
        }

        return names;
    }

    private void Layout(List<ChartSeries> shown)
    {
        Scale(shown);
        int m = Margin;
        int top = m + TitleHeight;
        int bottom = Height - m - LegendHeight;
        if (__type == ChartType.Pie)
        {
            __plot = new Rectangle(m, top, Math.Max(0, Width - 2 * m), Math.Max(0, bottom - top));
            return;
        }

        if (__yTitle.Length > 0)
            top += Font.Height + Theme.Px(4);

        int labelW = 0;
        double step = YStep;
        for (double v = __ymin; v <= __ymax + step / 2; v += step)
            labelW = Math.Max(labelW, Font.MeasureWidth(Number(v)));

        int left = m + labelW + Theme.Px(8);
        int axisH = Font.Height + Theme.Px(6) + (__xTitle.Length > 0 ? Font.Height + Theme.Px(4) : 0);
        __plot = new Rectangle(left, top, Math.Max(0, Width - m - left), Math.Max(0, bottom - axisH - top));
    }

    private int YPixel(double v) => __plot.Bottom - (int)Math.Round((v - __ymin) / (__ymax - __ymin) * __plot.Height);

    // The x of a point of a series: the middle of its category, or its place on the numeric axis.
    private int XPixel(ChartSeries s, int index)
    {
        if (__numeric)
        {
            double x = index < s.XValues.Count ? s.XValues[index] : index;
            return __plot.X + (int)Math.Round((x - __xmin) / (__xmax - __xmin) * __plot.Width);
        }

        return __plot.X + (int)Math.Round((index + 0.5) * __plot.Width / __cats);
    }

    // The kinds of bars: how many series are bars, and the place of one among them.
    private int BarCount(List<ChartSeries> shown)
    {
        int n = 0;
        for (int i = 0; i < shown.Count; i++)
            if (KindOf(shown[i]) == ChartType.Bar)
                n++;

        return Math.Max(1, n);
    }

    private int BarSlot(List<ChartSeries> shown, ChartSeries s)
    {
        int n = 0;
        for (int i = 0; i < shown.Count; i++)
        {
            if (shown[i] == s)
                return n;

            if (KindOf(shown[i]) == ChartType.Bar)
                n++;
        }

        return 0;
    }

    // The place of a bar, or of the mark of a point (a box round it).
    public Rectangle PointBounds(ChartSeries series, int index)
    {
        List<ChartSeries> shown = Shown();
        Layout(shown);
        return Bounds(shown, series, index);
    }

    private Rectangle Bounds(List<ChartSeries> shown, ChartSeries s, int index)
    {
        if (index < 0 || index >= s.Values.Count)
            return new Rectangle(0, 0, 0, 0);

        if (__type == ChartType.Pie)
        {
            double a0, a1;
            if (!Slice(shown, index, out a0, out a1))
                return new Rectangle(0, 0, 0, 0);

            double mid = (a0 + a1) / 2 * Math.PI / 180;
            Rectangle pie = PieBounds();
            int px = pie.X + pie.Width / 2 + (int)(Math.Cos(mid) * pie.Width / 3);
            int py = pie.Y + pie.Height / 2 + (int)(Math.Sin(mid) * pie.Height / 3);
            int r = Theme.Px(4);
            return new Rectangle(px - r, py - r, 2 * r, 2 * r);
        }

        double v = s.Values[index];
        if (KindOf(s) == ChartType.Bar)
        {
            int catW = __plot.Width / __cats;
            int groupW = Math.Max(1, catW * 8 / 10);
            int n = BarCount(shown);
            int barW = Math.Max(1, groupW / n);
            int x0 = __plot.X + index * __plot.Width / __cats + (catW - groupW) / 2 + BarSlot(shown, s) * barW;
            int y0 = YPixel(Math.Max(v, 0)), y1 = YPixel(Math.Min(v, 0));
            if (__ymin > 0)
                y1 = YPixel(__ymin);

            return new Rectangle(x0, y0, Math.Max(1, barW - 1), Math.Max(1, y1 - y0));
        }

        int cx = XPixel(s, index), cy = YPixel(v);
        int h = Theme.Px(4);
        return new Rectangle(cx - h, cy - h, 2 * h, 2 * h);
    }

    // The part of a pie: the angles (degrees, from the top, clockwise on the screen) of the part at the index.
    private bool Slice(List<ChartSeries> shown, int index, out double start, out double end)
    {
        start = 0;
        end = 0;
        if (shown.Count == 0 || index < 0 || index >= shown[0].Values.Count)
            return false;

        double total = 0;
        List<double> v = shown[0].Values;
        for (int i = 0; i < v.Count; i++)
            total += Math.Max(0, v[i]);

        if (total <= 0)
            return false;

        double a = -90;
        for (int i = 0; i < index; i++)
            a += Math.Max(0, v[i]) / total * 360;

        start = a;
        end = a + Math.Max(0, v[index]) / total * 360;
        return true;
    }

    private Rectangle PieBounds()
    {
        int d = Math.Max(0, Math.Min(__plot.Width, __plot.Height) - Theme.Px(8));
        return new Rectangle(__plot.X + (__plot.Width - d) / 2, __plot.Y + (__plot.Height - d) / 2, d, d);
    }

    // The point at a place of the chart (null: none).
    public ChartPoint? PointAt(int x, int y)
    {
        List<ChartSeries> shown = Shown();
        Layout(shown);
        if (__type == ChartType.Pie)
        {
            if (shown.Count == 0)
                return null;

            Rectangle pie = PieBounds();
            double dx = x - (pie.X + pie.Width / 2.0), dy = y - (pie.Y + pie.Height / 2.0);
            if (pie.Width == 0 || Math.Sqrt(dx * dx + dy * dy) > pie.Width / 2.0)
                return null;

            double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
            if (angle < -90)
                angle += 360;

            for (int i = 0; i < shown[0].Values.Count; i++)
            {
                double a0, a1;
                if (Slice(shown, i, out a0, out a1) && angle >= a0 && angle < a1)
                    return new ChartPoint(shown[0], i);
            }

            return null;
        }

        // the bars are the places that they fill; the other points are the nearest one that is close enough
        ChartPoint? best = null;
        int bestDistance = Theme.Px(10) * Theme.Px(10);
        for (int i = shown.Count - 1; i >= 0; i--)
        {
            ChartSeries s = shown[i];
            for (int j = 0; j < s.Values.Count; j++)
            {
                Rectangle r = Bounds(shown, s, j);
                if (KindOf(s) == ChartType.Bar)
                {
                    if (x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom)
                        return new ChartPoint(s, j);
                }
                else
                {
                    int dx = x - (r.X + r.Width / 2), dy = y - (r.Y + r.Height / 2);
                    int d = dx * dx + dy * dy;
                    if (d <= bestDistance)
                    {
                        bestDistance = d;
                        best = new ChartPoint(s, j);
                    }
                }
            }
        }

        return best;
    }

    ////////// ////////// ////////// ////////// //////////
    // The pointer

    public override void OnMouseMove(MouseEvent e)
    {
        ChartPoint? p = PointAt(e.X, e.Y);
        ChartSeries? s = p == null ? null : p.Series;
        int i = p == null ? -1 : p.Index;
        if (s != __hoverSeries || i != __hoverIndex)
        {
            __hoverSeries = s;
            __hoverIndex = i;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        if (__hoverSeries != null)
        {
            __hoverSeries = null;
            __hoverIndex = -1;
            Invalidate();
        }
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        ChartPoint? p = PointAt(e.X, e.Y);
        if (p != null && PointClicked != null)
            PointClicked(p.Series, p.Index);
    }

    public override Size GetPreferredSize() => new Size(Theme.Px(360), Theme.Px(240));

    ////////// ////////// ////////// ////////// //////////
    // Drawing

    private string CategoryText(int i) => i < __categories.Count ? __categories[i] : "" + (i + 1);

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Font f = Font;
        g.FillRectangle(HasBackColor ? BackColor : t.Field, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, Width, Height);
        List<ChartSeries> shown = Shown();
        Layout(shown);
        Color text = Enabled ? ForeColor : t.TextDisabled;

        if (__title.Length > 0)
            g.DrawString(__title, f, text, Math.Max(Margin, (Width - f.MeasureWidth(__title)) / 2), Margin);

        if (__type == ChartType.Pie)
            DrawPie(g, shown, text);
        else
        {
            DrawAxes(g, text);
            for (int i = 0; i < shown.Count; i++)
                DrawSeries(g, shown, i);
        }

        DrawLegend(g, shown, text);
        DrawTip(g, shown, text);
    }

    private void DrawAxes(Graphics g, Color text)
    {
        Theme t = Theme;
        Font f = Font;
        Pen grid = new Pen(Color.FromArgb(70, t.Border.R, t.Border.G, t.Border.B), 1);
        Pen axis = new Pen(t.Border, 1);
        double step = YStep;
        for (double v = __ymin; v <= __ymax + step / 2; v += step)
        {
            int y = YPixel(v);
            if (__grid)
                g.DrawLine(grid, __plot.X, y, __plot.Right, y);

            string s = Number(v);
            g.DrawString(s, f, text, __plot.X - f.MeasureWidth(s) - t.Px(6), y - f.Height / 2);
        }

        if (__yTitle.Length > 0)
            g.DrawString(__yTitle, f, text, __plot.X, __plot.Y - f.Height - t.Px(4));

        g.DrawLine(axis, __plot.X, __plot.Y, __plot.X, __plot.Bottom);
        int zero = YPixel(Math.Max(__ymin, Math.Min(0, __ymax)));
        g.DrawLine(axis, __plot.X, zero, __plot.Right, zero);

        int ly = __plot.Bottom + t.Px(4);
        if (__numeric)
        {
            double xstep = Step(__xmax - __xmin);
            for (double v = __xmin; v <= __xmax + xstep / 2; v += xstep)
            {
                int x = __plot.X + (int)Math.Round((v - __xmin) / (__xmax - __xmin) * __plot.Width);
                if (__grid)
                    g.DrawLine(grid, x, __plot.Y, x, __plot.Bottom);

                string s = Number(v);
                g.DrawString(s, f, text, x - f.MeasureWidth(s) / 2, ly);
            }
        }
        else
        {
            // the names are all shown when they fit, else every second, third...
            int every = 1;
            int widest = 0;
            for (int i = 0; i < __cats; i++)
                widest = Math.Max(widest, f.MeasureWidth(CategoryText(i)));

            int cell = Math.Max(1, __plot.Width / __cats);
            while (widest + t.Px(6) > cell * every)
                every++;

            for (int i = 0; i < __cats; i += every)
            {
                string s = CategoryText(i);
                g.DrawString(s, f, text, __plot.X + i * cell + (cell - f.MeasureWidth(s)) / 2, ly);
            }
        }

        if (__xTitle.Length > 0)
            g.DrawString(__xTitle, f, text, __plot.X + (__plot.Width - f.MeasureWidth(__xTitle)) / 2, ly + f.Height + t.Px(2));
    }

    private void DrawSeries(Graphics g, List<ChartSeries> shown, int index)
    {
        Theme t = Theme;
        ChartSeries s = shown[index];
        Color color = ColorOf(index);
        ChartType kind = KindOf(s);
        int n = s.Values.Count;
        g.Save();
        g.IntersectClip(new Rectangle(__plot.X - t.Px(6), __plot.Y - t.Px(6), __plot.Width + t.Px(12), __plot.Height + t.Px(12)));
        if (kind == ChartType.Bar)
        {
            for (int j = 0; j < n; j++)
            {
                Rectangle r = Bounds(shown, s, j);
                g.FillRectangle(color, r.X, r.Y, r.Width, r.Height);
            }
        }
        else if (kind == ChartType.Area && n > 0)
        {
            GraphicsPath path = new GraphicsPath();
            int baseline = YPixel(Math.Max(__ymin, Math.Min(0, __ymax)));
            path.MoveTo(XPixel(s, 0), baseline);
            for (int j = 0; j < n; j++)
                path.LineTo(XPixel(s, j), YPixel(s.Values[j]));

            path.LineTo(XPixel(s, n - 1), baseline);
            path.Close();
            g.FillPath(Color.FromArgb(90, color.R, color.G, color.B), path);
        }

        if (kind == ChartType.Line || kind == ChartType.Area)
        {
            Pen pen = new Pen(color, Math.Max(2, t.Px(2)));
            for (int j = 1; j < n; j++)
                g.DrawLine(pen, XPixel(s, j - 1), YPixel(s.Values[j - 1]), XPixel(s, j), YPixel(s.Values[j]), true);
        }

        if (kind == ChartType.Scatter || ((kind == ChartType.Line || kind == ChartType.Area) && s.Markers))
        {
            int r = Math.Max(3, t.Px(3));
            for (int j = 0; j < n; j++)
                g.FillEllipse(color, XPixel(s, j) - r, YPixel(s.Values[j]) - r, 2 * r, 2 * r);
        }

        g.Restore();
    }

    private void DrawPie(Graphics g, List<ChartSeries> shown, Color text)
    {
        if (shown.Count == 0)
            return;

        Theme t = Theme;
        Rectangle pie = PieBounds();
        float cx = pie.X + pie.Width / 2.0f, cy = pie.Y + pie.Height / 2.0f, radius = pie.Width / 2.0f;
        int n = shown[0].Values.Count;
        for (int i = 0; i < n; i++)
        {
            double a0, a1;
            if (!Slice(shown, i, out a0, out a1) || a1 <= a0)
                continue;

            GraphicsPath path = new GraphicsPath();
            if (a1 - a0 >= 359.99)
                path.AddEllipse(cx, cy, radius, radius);
            else
            {
                path.MoveTo(cx, cy);
                path.ArcTo(cx, cy, radius, (float)a0, (float)(a1 - a0));
                path.Close();
            }

            g.FillPath(PartColor(i), path);
            if (a1 - a0 < 359.99)
                g.DrawLine(new Pen(t.Field, 2), (int)cx, (int)cy, (int)(cx + radius * Math.Cos(a0 * Math.PI / 180)), (int)(cy + radius * Math.Sin(a0 * Math.PI / 180)), true);

            if (a1 - a0 >= 20)
            {
                double total = 0;
                for (int k = 0; k < n; k++)
                    total += Math.Max(0, shown[0].Values[k]);

                string label = Number(Math.Max(0, shown[0].Values[i]) / total * 100) + "%";
                double mid = (a0 + a1) / 2 * Math.PI / 180;
                int lx = (int)(cx + radius * 0.62 * Math.Cos(mid)) - Font.MeasureWidth(label) / 2;
                int ly = (int)(cy + radius * 0.62 * Math.Sin(mid)) - Font.Height / 2;
                g.DrawString(label, Font, Color.FromArgb(255, 255, 255), lx, ly);
            }
        }

        if (__hoverSeries != null && __hoverIndex >= 0)
        {
            double h0, h1;
            if (Slice(shown, __hoverIndex, out h0, out h1) && h1 - h0 < 359.99)
            {
                GraphicsPath edge = new GraphicsPath();
                edge.MoveTo(cx, cy);
                edge.ArcTo(cx, cy, radius, (float)h0, (float)(h1 - h0));
                edge.Close();
                g.DrawPath(new Pen(text, 2), edge);
            }
        }
    }

    // The color of the part of a pie: the palette, one after the other.
    public Color PartColor(int index) => __palette[Math.Max(0, index) % __palette.Length];

    private void DrawLegend(Graphics g, List<ChartSeries> shown, Color text)
    {
        if (LegendHeight == 0)
            return;

        Theme t = Theme;
        Font f = Font;
        List<string> names = LegendNames(shown);
        int box = Math.Max(8, t.Px(10));
        int total = 0;
        for (int i = 0; i < names.Count; i++)
            total += box + t.Px(4) + f.MeasureWidth(names[i]) + t.Px(14);

        int x = Math.Max(Margin, (Width - total) / 2);
        int y = Height - Margin - LegendHeight + t.Px(5);
        for (int i = 0; i < names.Count; i++)
        {
            g.FillRectangle(__type == ChartType.Pie ? PartColor(i) : ColorOf(i), x, y + (f.Height - box) / 2, box, box);
            g.DrawString(names[i], f, text, x + box + t.Px(4), y);
            x += box + t.Px(4) + f.MeasureWidth(names[i]) + t.Px(14);
        }
    }

    // The text that the pointer has under it: the series, the category and the value.
    public string HoverText
    {
        get
        {
            if (__hoverSeries == null || __hoverIndex < 0 || __hoverIndex >= __hoverSeries.Values.Count)
                return "";

            string name = __type == ChartType.Pie ? CategoryText(__hoverIndex) : (__hoverSeries.Title.Length > 0 ? __hoverSeries.Title : "Series");
            string where = __type == ChartType.Pie ? "" : " (" + (__numeric ? Number(__hoverIndex < __hoverSeries.XValues.Count ? __hoverSeries.XValues[__hoverIndex] : __hoverIndex) : CategoryText(__hoverIndex)) + ")";
            return name + ": " + Number(__hoverSeries.Values[__hoverIndex]) + where;
        }
    }

    private void DrawTip(Graphics g, List<ChartSeries> shown, Color text)
    {
        string tip = HoverText;
        if (tip.Length == 0 || __hoverSeries == null)
            return;

        Theme t = Theme;
        Font f = Font;
        Rectangle r = Bounds(shown, __hoverSeries, __hoverIndex);
        int w = f.MeasureWidth(tip) + t.Px(12), h = f.Height + t.Px(8);
        int x = Math.Max(2, Math.Min(Width - w - 2, r.X + r.Width / 2 - w / 2));
        int y = r.Y - h - t.Px(4);
        if (y < 2)
            y = r.Bottom + t.Px(4);

        if (__type != ChartType.Pie)
            g.DrawRectangle(new Pen(text, 2), r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);

        g.FillRoundedRectangle(t.Panel, x, y, w, h, t.Radius);
        g.DrawRoundedRectangle(new Pen(t.Border, 1), x, y, w, h, t.Radius);
        g.DrawString(tip, f, text, x + t.Px(6), y + t.Px(4));
    }
}

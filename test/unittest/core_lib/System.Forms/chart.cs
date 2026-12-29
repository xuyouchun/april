/* EXPECT
axis 0 50 True
bars True True True True
bar-pixel True True
above-bar False
at 2025 3 True
hover 2026: 45 (Q4)
click 2025#0
leave []
line True True
combo True True
area True True
scatter True 10 1
fixed 0 100
pie-pixels True True True
pie-at 0 1 2 True
pie-hover B: 25
empty 0 1 True
design-sample True
legend-room True
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// Chart: the scale, the places of the points, the pointer, and the pixels of bars, lines, areas, points and pies.
class Program
{
    static String Rgb(Color c) => c.R + "/" + c.G + "/" + c.B;

    static Bitmap Draw(Chart chart)
    {
        Bitmap bitmap = new Bitmap(chart.Width, chart.Height);
        Graphics g = new Graphics(bitmap);
        chart.OnPaint(g);
        return bitmap;
    }

    static Boolean Near(Color a, Color b) => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) < 12;

    static Chart Make(ChartType type)
    {
        Chart chart = new Chart();
        chart.SetBounds(0, 0, 400, 300);
        chart.ChartType = type;
        chart.SetCategories("Q1", "Q2", "Q3", "Q4");
        chart.AddSeries("2025", 10, 20, 30, 40);
        chart.AddSeries("2026", 5, 15, 25, 45);
        return chart;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("chart", "null");

        // bars: the axis is rounded, the bars stand on it, the tallest is the highest
        Chart bars = Make(ChartType.Bar);
        Bitmap b = Draw(bars);
        Console.WriteLine("axis " + bars.AxisMinimum + " " + bars.AxisMaximum + " " + (bars.PlotArea.Width > 200));
        Rectangle r0 = bars.PointBounds(bars.Series[0], 0), r3 = bars.PointBounds(bars.Series[0], 3), s3 = bars.PointBounds(bars.Series[1], 3);
        Console.WriteLine("bars " + (r3.Height > r0.Height) + " " + (s3.Height > r3.Height) + " " + (s3.X > r3.X) + " " + (r0.Bottom == r3.Bottom));
        Console.WriteLine("bar-pixel " + Near(b.GetPixel(r3.X + r3.Width / 2, r3.Y + r3.Height / 2), bars.ColorOf(0)) + " " + Near(b.GetPixel(s3.X + s3.Width / 2, s3.Y + s3.Height / 2), bars.ColorOf(1)));
        Console.WriteLine("above-bar " + Near(b.GetPixel(r0.X + r0.Width / 2, r0.Y - 6), bars.ColorOf(0)));

        // the pointer
        ChartPoint p = bars.PointAt(r3.X + 2, r3.Y + r3.Height / 2)!;
        Console.WriteLine("at " + p.Series.Title + " " + p.Index + " " + (bars.PointAt(bars.PlotArea.X + 2, bars.PlotArea.Y + 2) == null));
        bars.OnMouseMove(new MouseEvent(s3.X + 2, s3.Y + 2, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("hover " + bars.HoverText);
        Draw(bars);
        String clicked = "";
        bars.PointClicked += (s, i) => { clicked = s.Title + "#" + i; };
        bars.OnMouseDown(new MouseEvent(r0.X + 2, r0.Y + 2, MouseButton.Left, 1, Modifiers.None));
        Console.WriteLine("click " + clicked);
        bars.OnMouseLeave();
        Console.WriteLine("leave [" + bars.HoverText + "]");

        // lines: a point is on the line, the marks are the color of the series
        Chart lines = Make(ChartType.Line);
        Bitmap l = Draw(lines);
        Rectangle m = lines.PointBounds(lines.Series[0], 2);
        Console.WriteLine("line " + Near(l.GetPixel(m.X + m.Width / 2, m.Y + m.Height / 2), lines.ColorOf(0)) + " " + (m.Y > lines.PointBounds(lines.Series[0], 3).Y));
        lines.Series[1].OwnKind = true;
        lines.Series[1].Kind = ChartType.Bar;
        Draw(lines);
        Console.WriteLine("combo " + (lines.PointBounds(lines.Series[1], 0).Width > 4) + " " + (lines.PointBounds(lines.Series[0], 0).Width == 8));

        // area: filled between the line and the axis
        Chart area = Make(ChartType.Area);
        Bitmap a = Draw(area);
        Rectangle am = area.PointBounds(area.Series[0], 3);
        Rectangle am2 = area.PointBounds(area.Series[0], 2);
        Color inside = a.GetPixel(am2.X + am2.Width / 2, am2.Y + am2.Height + 40);
        Color outside = a.GetPixel(am2.X + am2.Width / 2, am2.Y - 20);
        Console.WriteLine("area " + (inside.R != 255 || inside.G != 255) + " " + (outside.R == 255 && outside.G == 255));

        // points over numbers
        Chart dots = new Chart();
        dots.SetBounds(0, 0, 400, 300);
        dots.ChartType = ChartType.Scatter;
        ChartSeries ds = dots.AddSeries("d", 1, 4, 9);
        ds.SetXValues(10, 20, 30);
        Draw(dots);
        Console.WriteLine("scatter " + (dots.PointBounds(ds, 2).X > dots.PointBounds(ds, 0).X) + " " + dots.AxisMaximum + " " + dots.PointAt(dots.PointBounds(ds, 1).X + 4, dots.PointBounds(ds, 1).Y + 4)!.Index);

        // fixed axis
        Chart fixedAxis = Make(ChartType.Line);
        fixedAxis.Minimum = 0;
        fixedAxis.Maximum = 100;
        Draw(fixedAxis);
        Console.WriteLine("fixed " + fixedAxis.AxisMinimum + " " + fixedAxis.AxisMaximum);

        // a pie: the parts are by the numbers, from the top, round the clock
        Chart pie = new Chart();
        pie.SetBounds(0, 0, 400, 300);
        pie.ChartType = ChartType.Pie;
        pie.SetCategories("A", "B", "C");
        pie.AddSeries("x", 50, 25, 25);
        Bitmap pb = Draw(pie);
        Rectangle plot = pie.PlotArea;
        Int32 cx = plot.X + plot.Width / 2, cy = plot.Y + plot.Height / 2, rr = Math.Min(plot.Width, plot.Height) / 4;
        // A is the right half (from the top clockwise to the bottom), B the lower left, C the upper left
        Console.WriteLine("pie-pixels " + Near(pb.GetPixel(cx + rr, cy), pie.PartColor(0)) + " " + Near(pb.GetPixel(cx - rr, cy + rr), pie.PartColor(1)) + " " + Near(pb.GetPixel(cx - rr, cy - rr), pie.PartColor(2)));
        Console.WriteLine("pie-at " + pie.PointAt(cx + rr, cy)!.Index + " " + pie.PointAt(cx - rr, cy + rr)!.Index + " " + pie.PointAt(cx - rr, cy - rr)!.Index + " " + (pie.PointAt(2, 2) == null));
        pie.OnMouseMove(new MouseEvent(cx - rr, cy + rr, MouseButton.Left, 0, Modifiers.None));
        Console.WriteLine("pie-hover " + pie.HoverText);

        // nothing to show, a title and a legend
        Chart empty = new Chart();
        empty.SetBounds(0, 0, 300, 200);
        empty.Title = "None";
        empty.XTitle = "x";
        empty.YTitle = "y";
        Draw(empty);
        Console.WriteLine("empty " + empty.AxisMinimum + " " + empty.AxisMaximum + " " + (empty.PointAt(10, 10) == null));
        empty.DesignMode = true;
        Bitmap sample = Draw(empty);
        Console.WriteLine("design-sample " + (empty.PlotArea.Width > 0));
        Chart noLegend = Make(ChartType.Line);
        Rectangle with = Make(ChartType.Line).PlotArea;
        noLegend.ShowLegend = false;
        Draw(noLegend);
        Console.WriteLine("legend-room " + (noLegend.PlotArea.Height > lines.PlotArea.Height));
    }
}

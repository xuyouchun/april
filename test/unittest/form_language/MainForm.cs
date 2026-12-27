using System;
using System.Forms;

namespace Demo;

public partial class MainForm
{
    int clicks;

    void Changed() { }

    public string Describe()
    {
        return Controls.Count + " " + top.Controls.Count + " " + top.Dock + " " + top.Padding.Left + "," + top.Padding.Top + " " + top.Margin.Top + " " + name.Placeholder
            + " " + level.Count + " " + level.SelectedIndex + " " + check.Checked + " " + check.Anchor + " " + grid.Rows + "|" + grid.Columns;
    }

    public int ClickTwice() { ok.OnClick(); ok.OnClick(); return clicks; }
}

public partial class Frame
{
    public Frame() { InitializeComponent(); }
    public int Count => Controls.Count;
}

public static class Program
{
    [EntryPoint]
    public static int Main(string[] args)
    {
        MainForm f = new MainForm();
        Console.WriteLine(f.Describe());
        Console.WriteLine("clicks " + f.ClickTwice());
        Console.WriteLine("frame " + new Frame().Count);
        return 0;
    }
}

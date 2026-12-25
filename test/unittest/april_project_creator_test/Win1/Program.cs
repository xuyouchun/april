using System;
using System.Forms;

public static class Program
{
    [EntryPoint]
    public static int Main(string[] args)
    {
        if (!Application.Initialize("Win1"))
        {
            Console.WriteLine("Win1: cannot start (no window system)");
            return 1;
        }

        Window window = new Window("Win1", 800, 600);
        Label hello = new Label("Hello, April!");
        hello.Dock = System.Forms.Dock.Top;
        window.Controls.Add(hello);

        Application.Run(window);
        return 0;
    }
}

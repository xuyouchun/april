/* EXPECT
name  ok
tag 5
disposed 1 True
place 1 1 False
timer False True False
dialog True Open
control-is-component True True
menu 2 Cut True 1 Cut
tip 300 hello
tray 1 1 1 0 False 1 1
images 2 1 16 Logo True
worker True 100 done False
*/

import System;
import System.Drawing;
import System.Forms;

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

// Component is the base of the controls and of what has no face (the dialogs, the timers): Name, Tag, Dispose; FormBuilder.Place gives a control to Controls, a component to Components.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("components", "null");

        Button b = new Button("x");
        Console.Write("name " + b.Name + " ");
        b.Name = "ok";
        Console.WriteLine(b.Name);
        b.Tag = 5;
        Console.WriteLine("tag " + b.Tag);

        Int32 disposed = 0;
        b.Disposed += () => { disposed++; };
        b.Dispose();
        b.Dispose();
        Console.WriteLine("disposed " + disposed + " " + b.IsDisposed);

        Panel panel = new Panel();
        Button child = new Button("c");
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Title = "Open";
        FormBuilder.Place(panel, child);
        FormBuilder.Place(panel, dialog);
        Console.WriteLine("place " + panel.Controls.Count + " " + panel.Components.Count + " " + (panel.Components[0] == child));

        Timer timer = new Timer();
        timer.Interval = 1000;
        Console.Write("timer " + timer.Enabled + " ");
        timer.Enabled = true;
        Console.Write(timer.Enabled + " ");
        timer.Dispose();
        Console.WriteLine(timer.Enabled);

        Console.WriteLine("dialog " + (dialog is Component) + " " + dialog.Title);
        Component c = panel;
        Console.WriteLine("control-is-component " + (c is Control) + " " + (timer is Component));

        ContextMenu menu = new ContextMenu();
        Int32 clicks = 0;
        menu.ItemClick += () => { clicks++; };
        menu.Add("Cut");
        menu.Add("-");
        menu.Add("Paste");
        menu.Items[0].PerformClick();
        Console.WriteLine("menu " + (menu.Items.Count - 1) + " " + menu.ClickedText + " " + (menu is Component) + " " + clicks + " " + menu.ClickedText);
        b.ContextMenu = menu;

        ToolTip tip = new ToolTip();
        tip.Delay = 300;
        tip.SetToolTip(b, "hello");
        Console.WriteLine("tip " + Window.ToolTipDelay + " " + b.ToolTipText);

        NotifyIcon tray = new NotifyIcon();
        Int32 clicks1 = 0, rights = 0, doubles = 0;
        tray.Click += () => { clicks1++; };
        tray.RightClick += () => { rights++; };
        tray.DoubleClick += () => { doubles++; };
        ContextMenu trayMenu = new ContextMenu();
        Int32 opened = 0;
        trayMenu.Opening += () => { opened++; };
        trayMenu.Add("Quit", () => { });
        tray.ContextMenu = trayMenu;
        tray.Text = "tip";
        tray.Visible = true;
        for (Int32 action = 0; action < 3; action++)
        {
            PlatformEvent pe = new PlatformEvent();
            pe.Kind = EventKind.Tray;
            pe.Id = tray.Id;
            pe.A = action;
            Host.PostEvent(pe);
        }
        Application.Step(50);
        Application.Step(0);
        Application.Step(0);
        tray.Visible = false;
        Console.WriteLine("tray " + clicks1 + " " + rights + " " + doubles + " " + (tray.Visible ? 1 : 0) + " " + tray.IsDisposed + " " + opened + " " + (tray.ContextMenu == trayMenu ? 1 : 0));

        ImageList list = new ImageList();
        Bitmap big = new Bitmap(32, 32);
        list.Add("Logo", big);
        list.Add(new Bitmap(16, 16));
        Console.WriteLine("images " + list.Count + " " + list.IndexOf("") + " " + list[0].Width + " " + list.NameAt(0) + " " + list.Contains("Logo"));

        BackgroundWorker worker = new BackgroundWorker();
        Int32 got = 0;
        String phase = "";
        worker.DoWork += () => { worker.ReportProgress(100); worker.Result = "done"; };
        worker.ProgressChanged += () => { got = worker.Progress; };
        worker.RunWorkerCompleted += () => { phase = "" + worker.Result; Application.Exit(); };
        worker.RunWorkerAsync();
        Console.Write("worker " + worker.IsBusy + " ");
        Application.Run(new Window("w", 100, 100));
        Console.WriteLine(got + " " + phase + " " + worker.IsBusy);
    }
}

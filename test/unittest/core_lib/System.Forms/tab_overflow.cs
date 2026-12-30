/* EXPECT
fit False 6 True
narrow True True
selected True
recent True False
choose True True
list True
*/

import System;
import System.Forms;

using System;
using System.Forms;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("t", "null");
        Window w = new Window("t", 800, 300);
        TabControl tabs = new TabControl();
        tabs.ShowCloseButtons = true;
        w.Controls.Add(tabs);
        tabs.SetBounds(0, 0, 1400, 200);
        for (Int32 i = 0; i < 6; i++)
            tabs.AddPage(new TabPage("document number " + i));
        Application.Step(0);
        Console.WriteLine("fit " + tabs.HasOverflow + " " + tabs.PageCount + " " + tabs.IsTabShown(5));

        // a narrow strip: not all the tabs are shown, the chosen one always is
        tabs.SetBounds(0, 0, 330, 200);
        Application.Step(0);
        tabs.SelectedIndex = 1;
        tabs.SelectedIndex = 2;
        tabs.SelectedIndex = 5;
        Console.WriteLine("narrow " + tabs.HasOverflow + " " + !tabs.IsTabShown(0));
        Console.WriteLine("selected " + tabs.IsTabShown(5));

        // the page that was used longest ago leaves when another one comes
        tabs.SelectedIndex = 4;
        tabs.SelectedIndex = 3;
        Boolean zeroGone = !tabs.IsTabShown(0);
        tabs.SelectedIndex = 0;
        Console.WriteLine("recent " + tabs.IsTabShown(0) + " " + tabs.IsTabShown(5));
        Console.WriteLine("choose " + zeroGone + " " + tabs.IsTabShown(0));

        // the list of the windows
        tabs.ShowWindowList();
        Console.WriteLine("list " + tabs.WindowListOpen);
    }
}

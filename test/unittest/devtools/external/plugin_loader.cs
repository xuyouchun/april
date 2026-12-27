// Loads a plugin (PluginService): args are the folder of the plugins.

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Settings;
import April.DevTools.Processes;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Shell;

using System;
using System.Drawing;
using System.Forms;
using System.IO;
using April.DevTools.Settings;
using April.Ide.Core;
using April.Ide.Shell;

class Program
{
    [EntryPoint]
    public static void Main(String[] args)
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("plugin-loader", "null");

        String home = Path.GetFullPath("april_plugin_home");
        IdeOptions options = new IdeOptions(SettingsStore.Load(home + "/settings.json"));
        IdeShell shell = new IdeShell(options, new ShellDialogs());
        shell.RunToolsInBackground = false;
        options.AutoCheck = false;

        Console.WriteLine("before " + shell.Plugins.Loaded.Count + " " + (shell.Commands.Find("demo.hello") == null));
        Console.WriteLine("loaded " + shell.Plugins.Load(args[0]) + " " + shell.Plugins.Loaded[0]);
        Console.WriteLine("command " + shell.Commands.Find("demo.hello")!.Title);
        shell.Commands.Execute("demo.hello");
        Console.WriteLine("message [" + shell.Message + "]");
    }
}

/*
 *  april-ide: the IDE of April, written in April.
 *
 *    april-ide [folder or file ...]
 *
 *  Without arguments the folder and the files of the last session are opened.
 */

using System;
using System.Forms;
using April.DevTools.Settings;
using April.DevTools.Processes;
using April.Ide.Core;
using April.Ide.Designer;
using April.Ide.Shell;

public static class Program
{
    [EntryPoint]
    public static int Main(string[] args)
    {
        if (!Application.Initialize("April IDE"))
        {
            Console.WriteLine("april-ide: cannot start (no window system)");
            return 1;
        }

        // The languages that libraries write in April tell the IDE what it needs (colors, completion).
        try { ExternalLanguages.Load(""); } catch (Exception e) { IdeLog.Write("languages", e); }

        FormDesigner.Register();

        // A mistake in a handler is written in the log (the IDE goes on).
        Application.ErrorHandler = (e) => { IdeLog.Write("unhandled", e); };

        IdeOptions options = new IdeOptions(SettingsStore.Load(IdeOptions.DefaultPath()));
        Application.SetDarkMode(options.Theme == "dark");

        IdeShell shell = new IdeShell(options, new ShellDialogs());
        if (args.Length == 0)
            shell.RestoreSession();
        else
            for (int i = 0; i < args.Length; i++)
                shell.OpenPath(args[i]);

        Application.Run(shell.Window);
        return 0;
    }
}

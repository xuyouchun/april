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
using April.Ide.Core;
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

        IdeOptions options = new IdeOptions(SettingsStore.Load(IdeOptions.DefaultPath()));
        Application.SetDarkMode(options.Theme == "dark");

        // The languages of the blocks (<%lq ... %>) are read in the background, the editors offer them after "<%".
        IdeShell.PreloadLanguages();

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

/*
 *  April.Ide.Shell.dll
 *
 *  PluginService: finds the plugins (the files `*.plugin` of the folder `plugins` that is beside the assemblies of the IDE), loads them (Assembly.Load) and gives them
 *  the host (IIdeHost, see April.Ide.Api). A plugin that cannot be loaded is told in the log of the IDE, and the IDE goes on without it.
 */

using System;
using System.Collections;
using System.Forms;
using System.IO;
using System.Reflection;
using April.DevTools.Processes;
using April.Ide.Api;
using April.DevTools.Controls;
using April.Ide.Core;

public class PluginService : IIdeHost
{
    private IdeShell __shell;

    // The plugins that were started (their names).
    public List<string> Loaded = new List<string>();

    // The commands that plugins added: the ids, in the order.
    public List<string> CommandIds = new List<string>();

    public PluginService(IdeShell shell)
    {
        __shell = shell;
    }

    // The folder of the plugins: `plugins` beside the assemblies of the IDE (bin/devtools/plugins, found from the april executable: bin/april.exe).
    public static string DefaultFolder()
    {
        string tool = AprilTool.Path;
        int slash = Math.Max(tool.LastIndexOf('/'), tool.LastIndexOf('\\'));
        string bin = slash > 0 ? tool.Substring(0, slash) : ".";
        return bin + "/devtools/plugins";
    }

    // Loads the plugins of the folder; returns how many were started.
    public int Load(string folder)
    {
        if (!Directory.Exists(folder))
            return 0;

        string[] files = Directory.GetFiles(folder);
        Array.Sort(files);
        int count = 0;
        for (int i = 0; i < files.Length; i++)
        {
            if (!files[i].EndsWith(".plugin"))
                continue;

            try
            {
                if (LoadOne(folder, files[i]))
                    count++;
            }
            catch (Exception e)
            {
                IdeLog.Write("plugins: " + files[i] + " cannot be started: " + e.Message);
            }
        }

        return count;
    }

    private bool LoadOne(string folder, string file)
    {
        string line = File.ReadAllText(file).Trim();
        int colon = line.LastIndexOf(':');
        if (colon < 2)
        {
            IdeLog.Write("plugins: " + file + " is not \"File.apl:ClassName\"");
            return false;
        }

        Assembly assembly = Assembly.Load(folder + "/" + line.Substring(0, colon));
        Type? type = assembly.GetType(line.Substring(colon + 1));
        if (type == null)
        {
            IdeLog.Write("plugins: the class of " + file + " is not found");
            return false;
        }

        IdePlugin? plugin = Activator.NewInstance(type.GetDefaultConstructor(), new Object?[0]) as IdePlugin;
        if (plugin == null)
        {
            IdeLog.Write("plugins: the class of " + file + " is not an IdePlugin");
            return false;
        }

        plugin.Start(this);
        Loaded.Add(plugin.Name);
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // IIdeHost

    public Int32 ApiVersion => IdePlugin.CurrentApiVersion;

    public void ShowMessage(String text)
    {
        __shell.Message = text;
    }

    public String ActiveFile
    {
        get
        {
            Document? d = __shell.Documents.Active;
            return d == null || d.IsUntitled ? "" : d.Path;
        }
    }

    public String WorkspaceFolder
    {
        get
        {
            WorkspaceModel? w = __shell.Workspace;
            return w == null ? "" : w.Root;
        }
    }

    public void OpenFile(String path)
    {
        __shell.OpenPath(path);
    }

    public void OpenFileAs(String path, String editor)
    {
        __shell.OpenFileWith(path, editor);
    }

    public void ShowProperties(Object target, String title, Action<String> onEvent)
    {
        ObjectPropertySource source = PropertyHub.ShowObject(target, title);
        source.EventActivated += onEvent;
    }

    public void AddCommand(String id, String title, Action run)
    {
        __shell.Commands.Register(id, title, "", run);
        CommandIds.Add(id);
    }
}

/*
 *  April.Ide.Core.dll
 *
 *  IdeOptions: the settings of the IDE as properties (over the SettingsStore with the keys and the defaults), the recent lists and the session (what was open).
 */

using System;
using System.Collections;
using System.Text.Json.Nodes;
using April.DevTools.Settings;
using April.DevTools.Workspace;

public class IdeOptions
{
    public SettingsStore Store;
    public RecentList RecentFiles = new RecentList(12);
    public RecentList RecentFolders = new RecentList(8);
    // The project that run and debug start, for each solution (its path as the key); "" when none was chosen.
    public string GetStartup(string solution) => Store.GetString("startup." + solution, "");
    public void SetStartup(string solution, string project) { Store.SetString("startup." + solution, project); }

    // The nodes of the explorer that were open, for each solution or folder (and view); one path in each line.
    public string GetExpanded(string key) => Store.GetString("expanded." + key, "");
    public void SetExpanded(string key, string paths) { Store.SetString("expanded." + key, paths); }

    public RecentList RecentTemplates = new RecentList(6);      // the ids of the templates of the wizard of a new project

    public IdeOptions(SettingsStore store)
    {
        Store = store;
        RecentFiles = RecentList.Parse(store.GetString("recent.files", ""), 12);
        RecentFolders = RecentList.Parse(store.GetString("recent.folders", ""), 8);
        RecentTemplates = RecentList.Parse(store.GetString("recent.templates", ""), 6);
    }

    // The file of the settings of the user: .april-ide/settings.json in the home folder.
    public static string DefaultPath()
    {
        string? home = Environment.GetEnvironmentVariable("USERPROFILE");
        if (string.IsNullOrEmpty(home))
            home = Environment.GetEnvironmentVariable("HOME");

        if (string.IsNullOrEmpty(home))
            home = ".";

        return PathUtil.Normalize(home) + "/.april-ide/settings.json";
    }

    // The folder that the wizard of a new project proposes ("" until a project is made).
    public string WizardLocation
    {
        get => Store.GetString("wizard.location", "");
        set { Store.SetString("wizard.location", value); }
    }

    // The edge of the window that the toolbar is docked to: top, bottom, left or right.
    public string ToolBarDock
    {
        get => Store.GetString("toolbar.dock", "top");
        set { Store.SetString("toolbar.dock", value); }
    }

    // The folder of the templates of the user: .april-ide/templates in the home folder, next to the settings.
    public static string UserTemplatesPath()
    {
        string settings = DefaultPath();
        return settings.Substring(0, settings.LastIndexOf('/')) + "/templates";
    }

    public string Theme
    {
        get => Store.GetString("theme", "light");
        set { Store.SetString("theme", value); }
    }

    public ColorScheme Scheme => ColorScheme.ByName(Theme);

    public int TabSize
    {
        get => Math.Max(1, Math.Min(16, Store.GetInt("editor.tabSize", 4)));
        set { Store.SetInt("editor.tabSize", value); }
    }

    public bool UseSpaces
    {
        get => Store.GetBool("editor.useSpaces", true);
        set { Store.SetBool("editor.useSpaces", value); }
    }

    public bool ShowLineNumbers
    {
        get => Store.GetBool("editor.lineNumbers", true);
        set { Store.SetBool("editor.lineNumbers", value); }
    }

    // The explorer shows the solution (its projects and their files) instead of the folders, when the folder has projects.
    public bool SolutionView
    {
        get => Store.GetBool("explorer.solutionView", true);
        set { Store.SetBool("explorer.solutionView", value); }
    }

    // The code is checked while it is written (after a stop of the typing, when a file is opened or saved): the errors are underlined.
    public bool AutoCheck
    {
        get => Store.GetBool("editor.autoCheck", true);
        set { Store.SetBool("editor.autoCheck", value); }
    }

    public bool HighlightCurrentLine
    {
        get => Store.GetBool("editor.highlightLine", true);
        set { Store.SetBool("editor.highlightLine", value); }
    }

    public bool AutoComplete
    {
        get => Store.GetBool("editor.autoComplete", true);
        set { Store.SetBool("editor.autoComplete", value); }
    }

    // The keys of the user: { "file.save": "Ctrl+Alt+S" }; an empty object when there are none.
    public JsonObject Keys
    {
        get
        {
            JsonNode? n = Store.Root["keys"];
            return n == null || n.GetValueKind() != System.Text.Json.JsonValueKind.Object ? new JsonObject() : n.AsObject();
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // The session

    // The folder, the files that were open and the active one, as of the last Save.
    public string SessionFolder => Store.GetString("session.folder", "");

    public string[] SessionFiles
    {
        get
        {
            string s = Store.GetString("session.files", "");
            return s.Length == 0 ? new string[0] : s.Split('\n');
        }
    }

    public string SessionActive => Store.GetString("session.active", "");

    public void SaveSession(string folder, string[] files, string active)
    {
        Store.SetString("session.folder", folder);
        Store.SetString("session.files", string.Join("\n", files));
        Store.SetString("session.active", active);
    }

    // The layout of the tool windows (DockLayout.Serialize); empty when none was saved.
    public string DockLayout => Store.GetString("layout.dock", "");

    public void SaveDockLayout(string text)
    {
        Store.SetString("layout.dock", text);
    }

    // Writes the recent lists into the store and the store into its file.
    public void Save()
    {
        Store.SetString("recent.files", RecentFiles.Serialize());
        Store.SetString("recent.folders", RecentFolders.Serialize());
        Store.SetString("recent.templates", RecentTemplates.Serialize());
        Store.Save();
    }
}

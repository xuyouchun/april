/*
 *  April.Ide.Shell.dll
 *
 *  IdeShell: the main window of the IDE: the menus, the explorer at the left, the tabs of the editors, the output at the bottom, the status bar; and the
 *  commands that make them work together (open, save, close, find, build, run). The session (what was open) is kept when the window closes.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Forms.ToolItems;
using System.IO;
using System.Threading;
using April.DevTools.Controls;
using April.DevTools.Languages;
using April.DevTools.Processes;
using April.DevTools.Settings;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Editor;
using April.Ide.Explorer;
using April.Ide.Output;
using April.Ide.Wizard;

public partial class IdeShell
{
    private IdeOptions __options;
    private ShellDialogs __dialogs;
    private Window __window;
    private DocumentManager __documents = new DocumentManager();
    private CommandRegistry __commands = new CommandRegistry();
    private BuildService __build = new BuildService();
    private CheckService __check = new CheckService(CheckService.DefaultOverlayDirectory());
    private SymbolIndex __symbols = new SymbolIndex();
    private bool __symbolsDirty = true;
    private long __checkTimer;
    private bool __checking, __checkAgain;

    // How long the typing stops before the code is checked (ms).
    public int CheckDelay = 800;
    private EditorTabs __tabs;
    private ExplorerPanel __explorer;
    private OutputPanel __output;
    private Breakpoints __breakpoints = new Breakpoints();
    private DebugService __debug;
    private DebugPanel __debugPanel;
    private StatusBar __status;
    private GoToBar __goTo;
    private PromptBar __prompt;
    private DockHost __dock;
    private DockPanel __explorerDock;
    private DockPanel __propertiesDock;
    private Dictionary<string, DockPanel> __toolPanels = new Dictionary<string, DockPanel>();
    private PropertyGrid __properties;
    private WorkspaceModel? __workspace;
    private MenuBar __menu = new MenuBar();
    private List<MenuItem> __menuItems = new List<MenuItem>();
    private List<string> __menuIds = new List<string>();
    private ToolStrip __toolBar = new ToolStrip();
    private List<ToolItem> __toolItems = new List<ToolItem>();
    private List<string> __toolIds = new List<string>();
    private bool __closing;
    private string __title = "";

    // The tools run on a thread of their own; the tests run them on the thread of the caller.
    public bool RunToolsInBackground = true;

    public IdeShell(IdeOptions options, ShellDialogs dialogs)
    {
        __options = options;
        __dialogs = dialogs;
        IdeLog.Write("IDE starts; args " + string.Join(" ", Environment.GetCommandLineArgs()) + "; APRIL_EXE [" + Environment.GetEnvironmentVariable("APRIL_EXE") + "]; april " + AprilTool.Path + "; libraries" + AprilTool.Libraries());

        __window = new Window("April IDE", 1100, 720);

        __status = new StatusBar();
        __status.AddSection("Ln 1, Col 1", 110);
        __status.AddSection("", 90);
        __status.AddSection("LF", 40);
        __status.Dock = System.Forms.Dock.Bottom;

        __goTo = new GoToBar();
        __goTo.Dock = System.Forms.Dock.Bottom;

        __prompt = new PromptBar();
        __prompt.Dock = System.Forms.Dock.Bottom;

        __explorer = new ExplorerPanel();
        __explorer.FileOpenRequested += OpenFileRequested;
        __explorer.NewFileRequested += NewFileIn;
        __explorer.NewFolderRequested += NewFolderIn;
        __explorer.NewItemRequested += NewItemInFolder;
        __explorer.ExistingItemRequested += ExistingItemInFolder;
        __explorer.RenameRequested += RenamePath;
        __explorer.RenameCommitted += RenameTo;
        __explorer.DeleteRequested += DeletePath;
        __explorer.RefreshRequested += RefreshExplorer;
        __explorer.SyncRequested += RevealActiveDocument;
        __explorer.SolutionViewChanged += OnExplorerViewChanged;
        __explorer.CommandRequested += OnExplorerCommand;

        __tabs = new EditorTabs(__documents, options);
        __tabs.CloseRequested += OnTabCloseRequested;
        __explorer.Tree.IsCurrentEditor = IsCurrentEditor;
        __tabs.PageAdded += OnPageAdded;
        __tabs.ActivePageChanged += OnPageChanged;
        EditorHost.Opener = (string path, string kind, int line) => { OpenFileWith(path, kind, line); };
        EditorHost.TextEditor = (string path, Func<string, string> change) => EditFileText(path, change);
        EditorHost.FileCreated = (string path, string beside) => { AddCreatedFile(path, beside); };

        __output = new OutputPanel();
        __output.LocationActivated += OpenLocation;

        __debug = new DebugService(__breakpoints, PostToWindow);
        __debug.Changed += OnDebugChanged;
        __debug.Output += OnDebugOutput;
        __breakpoints.Changed += OnBreakpointsChanged;
        __breakpoints.StatusChanged += OnBreakpointsChanged;
        __debugPanel = new DebugPanel(__debug);
        __debugPanel.FrameActivated += OnFrameActivated;

        // The tool windows: the explorer, and the output, the problems and the search; the documents are in the middle.
        __dock = new DockHost(__tabs);
        __tabs.Attach(__dock);
        __dock.Dock = System.Forms.Dock.Fill;
        __explorerDock = new DockPanel("explorer", "Explorer", __explorer);
        __explorerDock.Icon = IconKind.Folder;
        __dock.Register(__explorerDock);
        __properties = new PropertyGrid();
        __propertiesDock = new DockPanel("properties", "Properties", __properties);
        __propertiesDock.Icon = IconKind.Settings;
        __dock.Register(__propertiesDock);

        // the windows that the libraries added
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            ToolWindowKind kind = ToolWindows.Kinds[i];
            DockPanel tool = new DockPanel(kind.Id, kind.Title, kind.Create());
            tool.Icon = kind.Icon;
            __dock.Register(tool);
            __toolPanels[kind.Id] = tool;
        }

        __output.Attach(__dock);
        __debugPanel.Attach(__dock);

        __window.Controls.Add(__status);
        __window.Controls.Add(__goTo);
        __window.Controls.Add(__prompt);
        __toolBar.Draggable = true;
        __toolBar.Dock = ToolBarEdge(options.ToolBarDock);
        __toolBar.DockChanged += OnToolBarDocked;
        __window.Controls.Add(__toolBar);
        __window.Controls.Add(__dock);

        if (!__dock.Restore(options.DockLayout))
            ResetLayout();
        else
            AddNewToolWindows(options.DockLayout);

        __dock.LayoutChanged += UpdateCommandStates;

        __documents.Opened += OnDocumentOpened;
        __documents.Closed += OnDocumentClosed;
        __documents.ActiveChanged += OnActiveChanged;
        __build.Started += UpdateCommandStates;
        __build.Finished += UpdateCommandStates;
        __window.Closing += OnClosing;

        RegisterCommands();
        __plugins = new PluginService(this);
        try { __plugins.Load(PluginService.DefaultFolder()); } catch (Exception e) { IdeLog.Write("plugins", e); }
        BuildMenu();
        BuildToolBar();
        __window.MenuBar = __menu;
        ApplyCommandKeys();
        UpdateAll();
    }

    private PluginService __plugins;

    public PluginService Plugins => __plugins;

    public Window Window => __window;

    // The title that the window has now.
    public string Title => __title;
    public DocumentManager Documents => __documents;
    public CommandRegistry Commands => __commands;
    public IdeOptions Options => __options;
    public EditorTabs Tabs => __tabs;
    public ExplorerPanel Explorer => __explorer;
    public OutputPanel Output => __output;
    public StatusBar Status => __status;
    public GoToBar GoTo => __goTo;
    public PromptBar Prompt => __prompt;
    public BuildService Build => __build;
    public MenuBar Menu => __menu;
    public ToolStrip ToolStrip => __toolBar;
    public DockHost Docking => __dock;

    // The dock panel that a registered tool window (ToolWindows) has; null: there is none of the id.
    public DockPanel? ToolPanel(string id)
    {
        DockPanel? tool;
        return __toolPanels.TryGetValue(id, out tool) ? tool : null;
    }
    public DockPanel ExplorerDock => __explorerDock;
    public DockPanel PropertiesDock => __propertiesDock;
    public PropertyGrid PropertyEditor => __properties;
    public WorkspaceModel? Workspace => __workspace;

    public string Message
    {
        get => __status.Text;
        set { __status.Text = value; }
    }

    ////////// ////////// ////////// ////////// //////////
    // Commands

    private void RegisterCommands()
    {
        CommandRegistry c = __commands;
        c.Register("file.new", "New File", "Ctrl+N", NewFile);
        c.Register("file.newProject", "New Project...", "Ctrl+Shift+N", NewProject);
        c.Register("file.open", "Open File...", "Ctrl+O", OpenFileDialog_);
        c.Register("file.openSolution", "Open Project/Solution...", "Ctrl+Shift+O", OpenSolutionDialog);
        c.Register("file.openFolder", "Open Folder...", "Ctrl+Shift+Alt+O", OpenFolderDialog);
        c.Register("file.closeSolution", "Close Solution", "", CloseSolution, HasWorkspace);
        c.Register("file.addNewProject", "New Project...", "", AddNewProjectCommand, HasSolution);
        c.Register("file.addExistingProject", "Existing Project...", "", AddExistingProjectCommand, HasSolution);
        c.Register("file.addNewItem", "New Item...", "", AddNewItemCommand, HasSolution);
        c.Register("file.addExistingItem", "Existing Item...", "Shift+Alt+A", AddExistingItemCommand, HasSolution);
        c.Register("file.addSolutionFolder", "New Solution Folder", "", AddSolutionFolderCommand, HasSolution);
        c.Register("file.save", "Save", "Ctrl+S", SaveActive, HasDocument);
        c.Register("file.saveAs", "Save As...", "Ctrl+Shift+S", SaveActiveAs, HasDocument);
        c.Register("file.saveAll", "Save All", "Ctrl+Alt+S", SaveAll, HasDocument);
        c.Register("file.close", "Close", "Ctrl+W", CloseActive, HasDocument);
        c.Register("file.exit", "Exit", "Ctrl+Q", Exit);

        c.Register("edit.undo", "Undo", "Ctrl+Z", Undo, HasDocument);
        c.Register("edit.redo", "Redo", "Ctrl+Y", Redo, HasDocument);
        c.Register("edit.find", "Find...", "Ctrl+F", Find, HasDocument);
        c.Register("edit.replace", "Replace...", "Ctrl+H", Replace, HasDocument);
        c.Register("edit.findInFiles", "Find in Files...", "Ctrl+Shift+F", FindInFiles, HasWorkspace);
        c.Register("edit.goToDefinition", "Go to Definition", "F12", GoToDefinition, HasDocument);
        c.Register("edit.goToSymbol", "Go to Symbol...", "Ctrl+T", GoToSymbol, HasWorkspace);
        c.Register("edit.goToLine", "Go to Line...", "Ctrl+G", GoToLine, HasDocument);

        c.Register("view.explorer", "Explorer", "Ctrl+B", ToggleExplorer);
        c.Register("view.output", "Output", "Ctrl+J", ToggleOutput);
        c.Register("view.properties", "Properties", "F4", ToggleProperties);
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            string toolId = ToolWindows.Kinds[i].Id;
            c.Register("view." + toolId, ToolWindows.Kinds[i].Title, "", () => { ToggleTool(toolId); });
        }

        c.Register("view.problems", "Problems", "", ToggleProblems);
        c.Register("view.search", "Search Results", "", ToggleSearch);
        c.Register("view.resetLayout", "Reset Layout", "", ResetLayout);
        c.Register("view.theme", "Dark Theme", "", ToggleTheme);
        c.Register("view.lineNumbers", "Line Numbers", "", ToggleLineNumbers);
        c.Register("view.solutionView", "Solution View", "", ToggleSolutionView);
        c.Register("view.refreshExplorer", "Refresh Explorer", "", RefreshExplorer);

        c.Register("build.check", "Check", "F6", CheckCommand);
        c.Register("build.build", "Build", "F7", BuildTarget, CanBuild);
        c.Register("build.rebuild", "Rebuild", "", RebuildTarget, CanBuild);
        c.Register("build.run", "Run", "F5", RunTarget, CanBuild);

        c.Register("debug.start", "Start Debugging", "Alt+F5", StartDebugging, CanStartDebugging);
        c.Register("debug.stop", "Stop Debugging", "Shift+F5", StopDebugging, IsDebugging);
        c.Register("debug.continue", "Continue", "", ContinueDebugging, IsPaused);
        c.Register("debug.stepOver", "Step Over", "F10", StepOver, IsPaused);
        c.Register("debug.stepIn", "Step Into", "F11", StepIn, IsPaused);
        c.Register("debug.stepOut", "Step Out", "Shift+F11", StepOut, IsPaused);
        c.Register("debug.toggleBreakpoint", "Toggle Breakpoint", "F9", ToggleBreakpoint, HasDocument);
        c.Register("debug.breakOnThrown", "Break When an Exception Is Thrown", "", ToggleBreakOnThrown);
        c.Register("help.shortcuts", "Keyboard Shortcuts", "", ShowShortcuts);
        c.Register("help.about", "About April IDE", "", ShowAbout);
        c.Register("view.callStack", "Call Stack", "", ToggleCallStack);
        c.Register("view.variables", "Variables", "", ToggleVariables);
    }

    private bool HasDocument() => __documents.Active != null;

    private bool HasWorkspace() => __workspace != null;
    private bool HasSolution() => __workspace != null && __workspace.SolutionPath.Length > 0;

    private string __lastSearch = "";

    // Find in Files: asks the text (the selection of the editor at first), searches the files of the folder and lists the places in the Search tab.
    public void FindInFiles()
    {
        if (__workspace == null)
            return;

        string seed = __lastSearch;
        DocumentView? v = __tabs.ActiveView;
        if (v != null && v.Editor.HasSelection && v.Editor.SelectedText.IndexOf('\n') < 0)
            seed = v.Editor.SelectedText;

        __prompt.Return = v != null ? (Control)v.Editor : (Control)__explorer.Tree;
        __prompt.Ask("Find in files:", seed, RunSearch);
    }

    // Searches the workspace for the text and shows the places.
    public void RunSearch(string query)
    {
        if (__workspace == null || query.Length == 0)
            return;

        __lastSearch = query;
        SearchResult r = FileSearch.Find(__workspace.Tree, query, false);
        __output.ShowSearch(query, r.Hits, __workspace.Root, r.Truncated);
        Message = r.Hits.Count + " places in " + r.FilesSearched + " files";
    }

    private bool CanBuild() => !__build.Running;

    // The icons of the menu items.
    private static Dictionary<string, IconKind> MenuIcons = MakeMenuIcons();

    private static Dictionary<string, IconKind> MakeMenuIcons()
    {
        Dictionary<string, IconKind> d = new Dictionary<string, IconKind>();
        d["file.new"] = IconKind.NewFile;
        d["file.open"] = IconKind.File;
        d["file.openFolder"] = IconKind.OpenFolder;
        d["file.save"] = IconKind.Save;
        d["file.saveAll"] = IconKind.SaveAll;
        d["file.close"] = IconKind.Close;
        d["edit.undo"] = IconKind.Undo;
        d["edit.redo"] = IconKind.Redo;
        d["edit.find"] = IconKind.Find;
        d["edit.replace"] = IconKind.Replace;
        d["edit.findInFiles"] = IconKind.FindInFiles;
        d["edit.goToSymbol"] = IconKind.Method;
        d["view.explorer"] = IconKind.Folder;
        d["view.output"] = IconKind.Output;
        d["view.properties"] = IconKind.Settings;
        d["view.problems"] = IconKind.Problems;
        d["view.search"] = IconKind.Search;
        d["view.callStack"] = IconKind.Method;
        d["view.variables"] = IconKind.Variable;
        d["view.refreshExplorer"] = IconKind.Refresh;
        d["build.check"] = IconKind.Check;
        d["build.build"] = IconKind.Build;
        d["build.run"] = IconKind.Run;
        d["debug.start"] = IconKind.Debug;
        d["debug.stop"] = IconKind.Stop;
        d["debug.continue"] = IconKind.Run;
        d["help.shortcuts"] = IconKind.Settings;
        d["help.about"] = IconKind.Info;
        return d;
    }

    private void AddMenuItem(MenuItem parent, string id)
    {
        AddMenuItem(parent, id, "");
    }

    private MenuItem AddSubMenu(MenuItem parent, string text, IconKind icon)
    {
        MenuItem item = new MenuItem(text);
        item.Icon = icon;
        parent.Add(item);
        return item;
    }

    // title: the text of the item when it is not the one of the command.
    private void AddMenuItem(MenuItem parent, string id, string title)
    {
        Command? cmd = __commands.Find(id);
        if (cmd == null)
            return;

        string commandId = id;
        MenuItem item = new MenuItem(title.Length > 0 ? title : cmd.Title, () => { __commands.Execute(commandId); });
        IconKind icon;
        if (MenuIcons.TryGetValue(id, out icon))
            item.Icon = icon;

        parent.Add(item);
        __menuItems.Add(item);
        __menuIds.Add(id);
    }

    private void BuildMenu()
    {
        MenuItem file = __menu.Add("File");
        MenuItem newMenu = AddSubMenu(file, "New", IconKind.NewFile);
        AddMenuItem(newMenu, "file.newProject", "Project...");
        AddMenuItem(newMenu, "file.new", "File");
        MenuItem openMenu = AddSubMenu(file, "Open", IconKind.OpenFolder);
        AddMenuItem(openMenu, "file.openSolution", "Project/Solution...");
        AddMenuItem(openMenu, "file.openFolder", "Folder...");
        AddMenuItem(openMenu, "file.open", "File...");
        MenuItem addMenu = AddSubMenu(file, "Add", IconKind.Plus);
        AddMenuItem(addMenu, "file.addNewProject");
        AddMenuItem(addMenu, "file.addExistingProject");
        addMenu.AddSeparator();
        AddMenuItem(addMenu, "file.addNewItem");
        AddMenuItem(addMenu, "file.addExistingItem");
        addMenu.AddSeparator();
        AddMenuItem(addMenu, "file.addSolutionFolder");
        file.AddSeparator();
        AddMenuItem(file, "file.close");
        AddMenuItem(file, "file.closeSolution");
        file.AddSeparator();
        AddMenuItem(file, "file.save");
        AddMenuItem(file, "file.saveAs");
        AddMenuItem(file, "file.saveAll");
        file.AddSeparator();
        __recentFilesMenu = AddSubMenu(file, "Recent Files", IconKind.File);
        __recentProjectsMenu = AddSubMenu(file, "Recent Projects and Solutions", IconKind.Solution);
        RebuildRecentMenus();
        file.AddSeparator();
        AddMenuItem(file, "file.exit");

        MenuItem edit = __menu.Add("Edit");
        AddMenuItem(edit, "edit.undo");
        AddMenuItem(edit, "edit.redo");
        edit.AddSeparator();
        AddMenuItem(edit, "edit.find");
        AddMenuItem(edit, "edit.replace");
        AddMenuItem(edit, "edit.findInFiles");
        AddMenuItem(edit, "edit.goToDefinition");
        AddMenuItem(edit, "edit.goToSymbol");
        AddMenuItem(edit, "edit.goToLine");

        MenuItem view = __menu.Add("View");
        AddMenuItem(view, "view.explorer");
        AddMenuItem(view, "view.output");
        AddMenuItem(view, "view.properties");
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            // (the icons of the tool windows are not in the static table: the order that statics are made in is not known)
            AddMenuItem(view, "view." + ToolWindows.Kinds[i].Id);
            __menuItems[__menuItems.Count - 1].Icon = ToolWindows.Kinds[i].Icon;
        }

        AddMenuItem(view, "view.problems");
        AddMenuItem(view, "view.search");
        AddMenuItem(view, "view.resetLayout");
        view.AddSeparator();
        AddMenuItem(view, "view.theme");
        AddMenuItem(view, "view.lineNumbers");
        AddMenuItem(view, "view.solutionView");
        AddMenuItem(view, "view.refreshExplorer");

        MenuItem build = __menu.Add("Build");
        AddMenuItem(build, "build.check");
        AddMenuItem(build, "build.build");
        AddMenuItem(build, "build.rebuild");
        AddMenuItem(build, "build.run");

        MenuItem debug = __menu.Add("Debug");
        AddMenuItem(debug, "debug.start");
        AddMenuItem(debug, "debug.stop");
        AddMenuItem(debug, "debug.continue");
        debug.AddSeparator();
        AddMenuItem(debug, "debug.stepOver");
        AddMenuItem(debug, "debug.stepIn");
        AddMenuItem(debug, "debug.stepOut");
        debug.AddSeparator();
        AddMenuItem(debug, "debug.toggleBreakpoint");
        AddMenuItem(debug, "debug.breakOnThrown");
        debug.AddSeparator();
        AddMenuItem(debug, "view.callStack");
        AddMenuItem(debug, "view.variables");

        // The commands that the plugins added.
        if (__plugins.CommandIds.Count > 0)
        {
            MenuItem plugins = __menu.Add("Plugins");
            for (int i = 0; i < __plugins.CommandIds.Count; i++)
                AddMenuItem(plugins, __plugins.CommandIds[i]);
        }

        MenuItem help = __menu.Add("Help");
        AddMenuItem(help, "help.shortcuts");
        AddMenuItem(help, "help.about");
    }

    private void ShowShortcuts()
    {
        string text = "Keyboard shortcuts\n";
        for (int i = 0; i < __commands.Count; i++)
        {
            string key = __commands.KeyOf(__commands[i].Id);
            if (key.Length > 0)
                text += "\n" + __commands[i].Title + "    " + key;
        }

        __dialogs.ShowMessage(__window, text);
    }

    private void ShowAbout()
    {
        __dialogs.ShowMessage(__window, "April IDE\nAn editor, build tools and a debugger for the April language, written in April.");
    }

    private void AddTool(string id, IconKind icon, bool split = false)
    {
        Command? cmd = __commands.Find(id);
        if (cmd == null)
            return;

        string commandId = id;
        ToolItem item = split ? (ToolItem)new ToolSplitButton(icon, cmd.Title) : new ToolButton(icon, cmd.Title);
        item.Click += () => { __commands.Execute(commandId); };
        __toolBar.Add(item);
        __toolItems.Add(item);
        __toolIds.Add(id);
    }

    // An item of a menu that opens from a button of the toolbar: it does the command (the enabled state is not followed).
    private void AddDropItem(MenuItem parent, string id, string title)
    {
        Command? cmd = __commands.Find(id);
        if (cmd == null)
            return;

        string commandId = id;
        MenuItem item = new MenuItem(title, () => { __commands.Execute(commandId); });
        IconKind icon;
        if (MenuIcons.TryGetValue(id, out icon))
            item.Icon = icon;

        parent.Add(item);
        __menuItems.Add(item);
        __menuIds.Add(id);
    }

    private static System.Forms.Dock ToolBarEdge(string name)
    {
        switch (name)
        {
            case "bottom": return System.Forms.Dock.Bottom;
            case "left": return System.Forms.Dock.Left;
            case "right": return System.Forms.Dock.Right;
        }

        return System.Forms.Dock.Top;
    }

    // The toolbar was dragged to another edge: it stays there the next time.
    private void OnToolBarDocked()
    {
        switch (__toolBar.Dock)
        {
            case System.Forms.Dock.Bottom: __options.ToolBarDock = "bottom"; break;
            case System.Forms.Dock.Left: __options.ToolBarDock = "left"; break;
            case System.Forms.Dock.Right: __options.ToolBarDock = "right"; break;
            default: __options.ToolBarDock = "top"; break;
        }
    }

    private void BuildToolBar()
    {
        AddTool("file.new", IconKind.NewFile, true);

        // The button is New File; its arrow opens the items of File > New.
        ToolSplitButton newItem = (ToolSplitButton)__toolItems[__toolItems.Count - 1];
        ContextMenu newDrop = new ContextMenu();
        AddDropItem(newDrop.Items, "file.newProject", "Project...");
        AddDropItem(newDrop.Items, "file.new", "File");
        newItem.DropDown = newDrop;
        AddTool("file.open", IconKind.OpenFolder);
        AddTool("file.save", IconKind.Save);
        AddTool("file.saveAll", IconKind.SaveAll);
        __toolBar.AddSeparator();
        AddTool("edit.undo", IconKind.Undo);
        AddTool("edit.redo", IconKind.Redo);
        __toolBar.AddSeparator();
        AddTool("edit.find", IconKind.Find);
        AddTool("edit.findInFiles", IconKind.FindInFiles);
        __toolBar.AddSeparator();
        AddTool("build.build", IconKind.Build);
        AddTool("build.run", IconKind.Run);
        __toolBar.AddSeparator();
        AddTool("debug.start", IconKind.Debug);
        AddTool("debug.stop", IconKind.Stop);
    }

    // The keys of the user over the default ones; the shortcuts of the menu items follow.
    public void ApplyCommandKeys()
    {
        __commands.ResetKeys();
        __commands.ApplyKeys(__options.Keys);

        for (int i = 0; i < __menuItems.Count; i++)
        {
            KeyGesture g = __commands.Bindings.GestureOf(__menuIds[i]);
            __menuItems[i].SetShortcut(g.Code, g.Mods);
        }
    }

    // The enabled state and the check marks of the menu items.
    public void UpdateCommandStates()
    {
        for (int i = 0; i < __menuItems.Count; i++)
        {
            Command? c = __commands.Find(__menuIds[i]);
            if (c != null)
                __menuItems[i].Enabled = c.Enabled;
        }

        for (int i = 0; i < __toolItems.Count; i++)
        {
            Command? c = __commands.Find(__toolIds[i]);
            if (c != null)
                __toolItems[i].Enabled = c.Enabled;
        }

        SetChecked("view.theme", __options.Theme == "dark");
        SetChecked("view.lineNumbers", __options.ShowLineNumbers);
        SetChecked("view.solutionView", __options.SolutionView);
        SetChecked("view.explorer", __dock.IsShown(__explorerDock));
        SetChecked("view.output", __dock.IsShown(__output.OutputDock));
        SetChecked("view.properties", __dock.IsShown(__propertiesDock));
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            DockPanel? tool;
            if (__toolPanels.TryGetValue(ToolWindows.Kinds[i].Id, out tool))
                SetChecked("view." + ToolWindows.Kinds[i].Id, __dock.IsShown(tool));
        }
        SetChecked("view.problems", __dock.IsShown(__output.ProblemsDock));
        SetChecked("view.search", __dock.IsShown(__output.SearchDock));
        SetChecked("view.callStack", __dock.IsShown(__debugPanel.CallStackDock));
        SetChecked("view.variables", __dock.IsShown(__debugPanel.VariablesDock));
        SetChecked("debug.breakOnThrown", __breakOnThrown);
    }

    private void SetChecked(string id, bool value)
    {
        for (int i = 0; i < __menuIds.Count; i++)
            if (__menuIds[i] == id)
                __menuItems[i].Checked = value;
    }

    ////////// ////////// ////////// ////////// //////////
    // Documents and the workspace

    public void OpenFolder(string path)
    {
        OpenFolder(path, "");
    }

    // pinned: the solution or project file of the folder that is the target (""; the one that is found).
    public void OpenFolder(string path, string pinned)
    {
        if (!Directory.Exists(path))
        {
            __dialogs.ShowMessage(__window, "The folder does not exist: " + path);
            return;
        }

        SaveExpanded();
        __workspace = WorkspaceModel.Open(path, pinned);
        ApplyStartup();
        __symbolsDirty = true;
        __explorer.SolutionView = __options.SolutionView;
        RestoreExpanded();
        __explorer.Load(__workspace);
        __options.RecentFolders.Add(pinned.Length > 0 ? __workspace.Pinned : __workspace.Root);
        RebuildRecentMenus();
        UpdateAll();
        Message = "Opened " + __workspace.Root;
    }

    // The file in the editor that its kind opens by default (a form: the designer; the others: the code).
    public Document? OpenFile(string path)
    {
        return OpenFileWith(path, "");
    }

    // The file in the kind of editor (EditorKinds.Code: the text; "": the default one of the file), at a line when it is one of the code (1 based; 0: where it is). The
    // tab of the document in that kind is shown, made when the document has none.
    public Document? OpenFileWith(string path, string kind, int line)
    {
        Document? d = OpenFileWith(path, kind);
        DocumentView? v = d == null ? null : __tabs.ViewOf(d);
        if (v != null && line > 0 && kind == EditorKinds.Code)
            v.Editor.GoTo(line, 1);

        return d;
    }

    public Document? OpenFileWith(string path, string kind)
    {
        string full = PathUtil.Normalize(Path.GetFullPath(path));
        if (!File.Exists(full))
        {
            __dialogs.ShowMessage(__window, "The file does not exist: " + full);
            return null;
        }

        if (kind.Length == 0 || !EditorKinds.Takes(kind, full))
            kind = EditorKinds.DefaultFor(full);

        IdeLog.Write("open file: " + full + " as " + kind);
        Document? d = __documents.Find(full);
        if (d == null)
        {
            __tabs.PendingKind = kind;
            d = __documents.Open(full);
            __tabs.PendingKind = "";
        }

        EditorPage? page = __tabs.Show(d, kind);
        IdeLog.Write("open file: document made, language " + d.Language.Name);
        __options.RecentFiles.Add(full);
        RebuildRecentMenus();
        if (page != null)
        {
            if (page.Code != null)
                page.Code!.FocusEditor();
            else
                page.Content.Focus();
        }

        return d;
    }

    // A path from the command line or the session: a folder or a file.
    public void OpenPath(string path)
    {
        if (Directory.Exists(path))
            OpenFolder(path);
        else if (path.ToLower().EndsWith(".solution") || path.ToLower().EndsWith(".project"))
            OpenSolution(path);
        else
            OpenFile(path);
    }

    // Whether the editor that is shown is the one that a double click on the file in the explorer opens (the designer of a form, the code of another file).
    private bool IsCurrentEditor(string path)
    {
        EditorPage? page = __tabs.ActivePage;
        if (page == null || page.Document.Path.Length == 0)
            return false;

        string full = PathUtil.Normalize(Path.GetFullPath(path));
        return string.Equals(PathUtil.Normalize(page.Document.Path), full, StringComparison.OrdinalIgnoreCase) && page.Kind == EditorKinds.DefaultFor(full);
    }

    private void OpenFileRequested(string path)
    {
        OpenFile(path);
    }

    // The place of a diagnostic (from the output): the file at its line and column.
    public void OpenLocation(Diagnostic d)
    {
        if (!d.HasLocation)
            return;

        string path = PathUtil.Normalize(d.Path);
        if (!File.Exists(path))
            return;

        // (a place is a place of the text: the code)
        Document? doc = OpenFileWith(path, EditorKinds.Code);
        DocumentView? v = doc == null ? null : __tabs.ViewOf(doc);
        if (v != null)
            v.Editor.GoTo(d.Line, d.Column);
    }

    private void OnDocumentOpened(Document d)
    {
        IdeLog.Write("document opened: " + d.Path);
        d.Changed += UpdateAll;
        d.Changed += ScheduleCheck;
        d.TextEdited += ScheduleCheck;
        UpdateAll();
        ScheduleCheck();
    }

    // A tab was made: when it is the code of a document, the editor gets what the IDE gives it (the caret, the breakpoints, the debugger, the members).
    private void OnPageAdded(EditorPage page)
    {
        Document d = page.Document;
        DocumentView? v = page.Code;
        if (v != null)
        {
            v.Editor.CaretMoved += UpdateStatus;
            Document opened = d;
            v.Editor.BreakpointToggled += (int line) => { if (!opened.IsUntitled) __breakpoints.Toggle(opened.Path, line + 1); };
            ShowDebugMarks(d);
            v.Editor.DebugHoverActive = IsPaused;
            v.Editor.DebugHover = (string expression, Action<string> done) =>
            {
                __debug.Evaluate(expression, (DebugVariable? value, string error) =>
                {
                    done(value == null ? null : expression + " = " + value.Value + (value.Type.Length > 0 ? "    (" + value.Type + ")" : ""));
                });
            };
            v.Editor.MemberQuery = QueryMembers;
            if (RunToolsInBackground)
            {
                v.Editor.MemberRequest = RequestMembers;
                v.Editor.ContextRequest = RequestContext;
            }
        }
    }

    private void OnDocumentClosed(Document d)
    {
        d.Changed -= UpdateAll;
        UpdateAll();
    }

    private void OnActiveChanged()
    {
        OnPageChanged();
    }

    // The tab that is shown changed (or the document of it): the commands, the bar of go to, and the property editor follow it.
    private void OnPageChanged()
    {
        UpdateAll();
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            __goTo.Editor = v.Editor;

        // the property editor shows what the tab has to edit (the designer of a form); a tab without it has none
        EditorPage? page = __tabs.ActivePage;
        IPropertyProvider? provider = page == null ? null : page.Content as IPropertyProvider;
        PropertyHub.Show(provider == null ? null : provider.Properties);
        EditorHost.SetActive(page == null ? null : page.Content);

        // the explorer follows the tab: the file of it is the selected one (a form, its code and its resources are tabs of the files that the tree shows)
        if (page != null && !page.Document.IsUntitled)
            __explorer.Reveal(PathUtil.Normalize(page.Document.Path));

        // A tab that is clicked takes the keyboard: the text can be typed at once.
        if (page != null && Window != null)
        {
            if (page.Code != null)
                page.Code!.FocusEditor();
            else
                page.Content.Focus();
        }
    }

    public DocumentView? ActiveView => __tabs.ActiveView;

    // A change of the text of a file by a library (the designer adds a handler to the code): in the document when it is open, else in the file.
    private bool EditFileText(string path, Func<string, string> change)
    {
        Document? open = __documents.Find(path);
        if (open != null)
        {
            string before = open.Text;
            string after = change(before);
            if (after != before)
            {
                open.Buffer.BreakUndo();
                open.Buffer.Replace(0, before.Length, after);
            }

            return true;
        }

        if (!System.IO.File.Exists(path))
            return false;

        string text = System.IO.File.ReadAllText(path);
        string changed = change(text);
        if (changed != text)
            SourceText.Rewrite(path, changed);

        return true;
    }

    // New File: the dialog of the new items (in the project that is current, else in the folder that is open); with no folder open, an empty document.
    private void NewFile()
    {
        if (__workspace != null)
        {
            string project = CurrentProject();
            if (project.Length > 0)
            {
                AddNewItem(project);
                return;
            }

            if (__workspace.Root.Length > 0)
            {
                AddNewItemIn("", __workspace.Root);
                return;
            }
        }

        __documents.New();
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.FocusEditor();
    }

    private string Directory_()
    {
        if (__workspace != null)
            return __workspace.Root;

        Document? d = __documents.Active;
        if (d != null && !d.IsUntitled)
            return PathUtil.Normalize(Path.GetDirectoryName(d.Path) ?? "");

        return "";
    }

    private void OpenFileDialog_()
    {
        string? p = __dialogs.ChooseOpenFile(__window, Directory_());
        if (p != null)
            OpenFile(p);
    }

    private void OpenFolderDialog()
    {
        string? p = __dialogs.ChooseFolder(__window, Directory_());
        if (p != null)
            OpenFolder(p);
    }

    // Saves the document; an untitled one asks for a name. false when the user cancelled.
    public bool Save(Document d)
    {
        if (d.IsUntitled)
            return SaveAs(d);

        try
        {
            d.Save();
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot save " + d.Path + ": " + e.Message);
            return false;
        }

        __symbols.UpdateFile(d.Path, d.Text);
        Message = "Saved " + d.Path;
        return true;
    }

    public bool SaveAs(Document d)
    {
        string? p = __dialogs.ChooseSaveFile(__window, Directory_(), d.IsUntitled ? "" : Path.GetFileName(d.Path));
        if (p == null)
            return false;

        try
        {
            d.SaveAs(p);
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot save " + p + ": " + e.Message);
            return false;
        }

        __options.RecentFiles.Add(d.Path);
        RebuildRecentMenus();
        Message = "Saved " + d.Path;
        return true;
    }

    private void SaveActive()
    {
        Document? d = __documents.Active;
        if (d != null)
            Save(d);
    }

    private void SaveActiveAs()
    {
        Document? d = __documents.Active;
        if (d != null)
            SaveAs(d);
    }

    private void SaveAll()
    {
        try
        {
            int n = __documents.SaveAll();
            Message = n == 1 ? "Saved 1 file" : "Saved " + n + " files";
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot save: " + e.Message);
        }
    }

    // Closes the document; when it is modified the user is asked first. false when the user cancelled.
    public bool Close(Document d)
    {
        if (d.Modified)
        {
            DialogResult r = __dialogs.AskSave(__window, d.Title);
            if (r == DialogResult.Cancel)
                return false;

            if (r == DialogResult.Yes && !Save(d))
                return false;
        }

        __documents.Close(d);
        return true;
    }

    private void OnTabCloseRequested(Document d)
    {
        Close(d);
    }

    private void CloseActive()
    {
        Document? d = __documents.Active;
        if (d != null)
            Close(d);
    }

    // Closes all the documents (asking for the modified ones); false when the user cancelled.
    public bool CloseAll()
    {
        while (__documents.Count > 0)
        {
            Document d = __documents[__documents.Count - 1];
            __documents.Active = d;
            if (!Close(d))
                return false;
        }

        return true;
    }

    private void Exit()
    {
        __window.Close();
    }

    private void OnClosing(CloseEvent e)
    {
        if (__closing)
            return;

        if (__checkTimer != 0)
        {
            Application.StopTimer(__checkTimer);
            __checkTimer = 0;
        }

        // The session is of the documents that are open now.
        List<string> files = new List<string>();
        string active = "";
        for (int i = 0; i < __documents.Count; i++)
            if (!__documents[i].IsUntitled)
            {
                // a tab of the kind that the file opens by default is its path; the others are `path|kind`
                List<EditorPage> pages = __tabs.PagesOf(__documents[i]);
                for (int k = 0; k < pages.Count; k++)
                    files.Add(pages[k].Kind == EditorKinds.DefaultFor(__documents[i].Path) ? __documents[i].Path : __documents[i].Path + "|" + pages[k].Kind);
            }

        if (__documents.Active != null && !__documents.Active.IsUntitled)
            active = __documents.Active.Path;

        if (!CloseAll())
        {
            e.Cancel = true;
            return;
        }

        __closing = true;
        SaveExpanded();

        // A program that is being debugged (and its reader threads) would keep the IDE and itself alive.
        __debug.Stop();
        ToolRunner.KillAll();
        __options.SaveDockLayout(__dock.Serialize());
        __options.SaveSession(__workspace == null ? "" : __workspace.Root, files.ToArray(), active);
        try
        {
            __options.Save();
        }
        catch (Exception)
        {
        }
    }

    // The folder and the files of the last session.
    public void RestoreSession()
    {
        string folder = __options.SessionFolder;
        if (folder.Length > 0 && Directory.Exists(folder))
            OpenFolder(folder);

        string[] files = __options.SessionFiles;
        for (int i = 0; i < files.Length; i++)
        {
            string entry = files[i];
            int bar = entry.IndexOf('|');
            string kind = bar >= 0 ? entry.Substring(bar + 1) : "";
            string file = bar >= 0 ? entry.Substring(0, bar) : entry;
            if (file.Length > 0 && File.Exists(file))
                OpenFileWith(file, kind);
        }

        string active = __options.SessionActive;
        if (active.Length > 0)
        {
            Document? d = __documents.Find(active);
            if (d != null)
                __documents.Active = d;
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Edit and view

    private void Undo()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.Editor.Undo();
        else
        {
            // a designer: the edits that it made are in the text of the document
            EditorPage? page = __tabs.ActivePage;
            if (page != null)
                page.Document.Buffer.Undo();
        }
    }

    private void Redo()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.Editor.Redo();
        else
        {
            EditorPage? page = __tabs.ActivePage;
            if (page != null)
                page.Document.Buffer.Redo();
        }
    }

    private void Find()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.OpenFind(false);
    }

    private void Replace()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.OpenFind(true);
    }

    private void GoToLine()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
        {
            __goTo.Editor = v.Editor;
            __goTo.Open();
        }
    }

    private void ToggleExplorer()
    {
        __dock.Toggle(__explorerDock);
        UpdateCommandStates();
    }

    private void ToggleProperties()
    {
        __dock.Toggle(__propertiesDock);
        UpdateCommandStates();
    }

    private void ToggleTool(string id)
    {
        DockPanel? tool;
        if (__toolPanels.TryGetValue(id, out tool))
        {
            __dock.Toggle(tool);
            UpdateCommandStates();
        }
    }

    // A layout that was saved before a window was known has none of it: the window is put where it is at the start (a window that the layout lists, shown or not, stays).
    private void AddNewToolWindows(string saved)
    {
        DockLayout l = __dock.Layout;
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            ToolWindowKind kind = ToolWindows.Kinds[i];
            DockPanel? tool;
            if (saved.IndexOf(kind.Id) < 0 && __toolPanels.TryGetValue(kind.Id, out tool))
                l.AddToEdge(tool, kind.Side, kind.Size);
        }
    }

    private void ToggleOutput()
    {
        __dock.Toggle(__output.OutputDock);
        UpdateCommandStates();
    }

    private void ToggleProblems()
    {
        __dock.Toggle(__output.ProblemsDock);
        UpdateCommandStates();
    }

    private void ToggleSearch()
    {
        __dock.Toggle(__output.SearchDock);
        UpdateCommandStates();
    }

    // The tool windows where they are at the start: the explorer at the left (the whole height), the output, the problems and the search as tabs under the documents.
    public void ResetLayout()
    {
        DockLayout l = __dock.Layout;
        l.Restore("D|", __dock.Panels);
        l.AddToEdge(__explorerDock, DockSide.Left, 0.2f);
        l.AddToEdge(__propertiesDock, DockSide.Right, 0.2f);
        for (int i = 0; i < ToolWindows.Kinds.Count; i++)
        {
            DockPanel? tool;
            if (__toolPanels.TryGetValue(ToolWindows.Kinds[i].Id, out tool))
                l.AddToEdge(tool, ToolWindows.Kinds[i].Side, ToolWindows.Kinds[i].Size);
        }
        l.Dock(__output.OutputDock, l.Documents, DockPosition.Bottom, 0.3f);
        l.Dock(__output.ProblemsDock, l.GroupOf(__output.OutputDock)!, DockPosition.Center, 0.5f);
        l.Dock(__output.SearchDock, l.GroupOf(__output.OutputDock)!, DockPosition.Center, 0.5f);
        l.Dock(__debugPanel.CallStackDock, l.GroupOf(__output.OutputDock)!, DockPosition.Center, 0.5f);
        l.Dock(__debugPanel.VariablesDock, l.GroupOf(__output.OutputDock)!, DockPosition.Center, 0.5f);
        l.GroupOf(__output.OutputDock)!.Active = 0;
        __dock.Activate(__output.OutputDock);
    }

    private void ToggleTheme()
    {
        __options.Theme = __options.Theme == "dark" ? "light" : "dark";
        __tabs.ApplyOptions();
        UpdateCommandStates();
    }

    private NewProjectWizard? __wizard;
    private WizardInput? __wizardInput;

    // The wizard of a new project (null before the first time).
    public NewProjectWizard? Wizard => __wizard;

    // The wizard of a new project: the templates, the name and the place, the languages. The project is opened when it is made.
    public void NewProject()
    {
        NewProjectIn("", false);
    }

    // solutionFolder: the folder of the view of the solution that the project goes in; inSolution: the place is the folder of the solution.
    public void NewProjectIn(string solutionFolder, bool inSolution)
    {
        if (__wizard != null && __wizard.IsOpen)
            return;

        if (__wizardInput == null)
        {
            __wizardInput = new WizardInput();
            __wizardInput.Templates = BuiltinTemplates.All();
            __wizardInput.Templates.AddRange(ProjectTemplate.LoadFolder(IdeOptions.UserTemplatesPath()));
        }

        __wizardInput.RecentTemplates = __options.RecentTemplates;
        string location = __options.WizardLocation;
        if (location.Length == 0 || !Directory.Exists(location))
            location = __workspace != null ? __workspace.Root : "";

        if (location.Length == 0)
            location = IdeOptions.DefaultPath().Substring(0, IdeOptions.DefaultPath().IndexOf("/.april-ide"));

        if (inSolution && __workspace != null && __workspace.SolutionPath.Length > 0)
            location = PathUtil.Normalize(Path.GetDirectoryName(__workspace.SolutionPath)!);

        __wizardInput.Location = location;
        __wizardInput.SolutionPath = "";
        __wizardInput.SolutionName = "";
        __wizardInput.SolutionFolder = solutionFolder;
        if (__workspace != null && __workspace.SolutionPath.Length > 0)
        {
            __wizardInput.SolutionPath = __workspace.SolutionPath;
            string n = Path.GetFileNameWithoutExtension(__workspace.SolutionPath);
            try
            {
                SolutionInfo s = SolutionInfo.Load(__workspace.SolutionPath);
                if (s.Name.Length > 0)
                    n = s.Name;
            }
            catch (Exception)
            {
            }

            __wizardInput.SolutionName = n;
        }

        NewProjectWizard wizard = new NewProjectWizard(__wizardInput);
        __wizard = wizard;
        wizard.Created += OnProjectCreated;
        wizard.BrowseRequested += () =>
        {
            string? p = __dialogs.ChooseFolder(__window, wizard.LocationBox.Text);
            if (p != null)
                wizard.SetLocation(PathUtil.Normalize(p));
        };

        wizard.Show(__window);
    }

    // The project was made: it is in the explorer, its first file is open.
    private void OnProjectCreated(NewProjectResult r)
    {
        __options.WizardLocation = __wizardInput!.Location;

        string root = r.SolutionFile.Length > 0 ? Path.GetDirectoryName(r.SolutionFile)! : r.Directory;
        root = PathUtil.Normalize(root);
        bool inOpenFolder = __workspace != null && (root == __workspace.Root || root.StartsWith(__workspace.Root + "/"));
        if (inOpenFolder)
        {
            RefreshExplorer();
            __explorer.Reveal(r.ProjectFile);
        }
        else
            OpenFolder(root);

        if (r.EntryFile.Length > 0)
            OpenFile(r.EntryFile);

        Message = "Created " + r.ProjectFile;
    }

    // The buttons of the explorer chose a view.
    private void OnExplorerViewChanged()
    {
        __options.SolutionView = __explorer.SolutionView;
        UpdateCommandStates();
    }

    // The file of the active document is selected in the explorer.
    private void RevealActiveDocument()
    {
        Document? d = __documents.Active;
        if (d != null && !d.IsUntitled)
            __explorer.Reveal(d.Path);
    }

    private void ToggleSolutionView()
    {
        __options.SolutionView = !__options.SolutionView;
        __explorer.SolutionView = __options.SolutionView;
        UpdateCommandStates();
    }

    private void ToggleLineNumbers()
    {
        __options.ShowLineNumbers = !__options.ShowLineNumbers;
        __tabs.ApplyOptions();
        UpdateCommandStates();
    }

    private void RefreshExplorer()
    {
        __symbolsDirty = true;
        __explorer.Refresh();
    }

    ////////// ////////// ////////// ////////// //////////
    // Symbols

    public SymbolIndex Symbols => __symbols;

    // The index is made from the files of the workspace when it is needed (and again after the files changed); the texts of the documents that are changed are taken.
    private void PrepareSymbols()
    {
        if (__symbolsDirty && __workspace != null)
        {
            __symbols.Build(__workspace.Tree);
            __symbolsDirty = false;
        }

        for (int i = 0; i < __documents.Count; i++)
        {
            Document d = __documents[i];
            if (!d.IsUntitled && d.Modified)
                __symbols.UpdateFile(d.Path, d.Text);
        }
    }

    // The word at the caret: its declaration is shown (one place: the editor goes there; more: they are listed in Search).
    public void GoToDefinition()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v == null)
            return;

        string word = v.Editor.WordAtCaret;
        if (word.Length == 0)
            return;

        // What the compiler said about the name is the declaration that the name means.
        SemanticUse? use = v.Editor.UseAtCaret();
        IdeLog.Write("go to definition: word [" + word + "] semantic " + (v.Editor.Semantic == null ? "none" : "yes") + " use " + (use == null ? "none" : use.Text + (use.HasDefinition ? " -> " + use.DefPath + ":" + use.DefLine : " (no declaration in the code)")));
        if (use != null && use.HasDefinition)
        {
            Diagnostic place = new Diagnostic();
            place.Path = use.DefPath;
            place.Line = use.DefLine;
            place.Column = use.DefColumn;
            OpenLocation(place);
            return;
        }

        // The file that is open and not in a workspace is in the index too.
        PrepareSymbols();
        Document? d = __documents.Active;
        if (d != null && !d.IsUntitled)
            __symbols.UpdateFile(d.Path, d.Text);

        ShowSymbols(word, __symbols.Find(word));
    }

    public void GoToSymbol()
    {
        __prompt.Return = __tabs.ActiveView != null ? (Control)__tabs.ActiveView.Editor : (Control)__explorer.Tree;
        __prompt.Ask("Go to symbol:", "", FindSymbols);
    }

    // The symbols whose name has the text.
    public void FindSymbols(string query)
    {
        if (query.Trim().Length == 0)
            return;

        PrepareSymbols();
        ShowSymbols(query.Trim(), __symbols.Search(query.Trim(), 500));
    }

    private void ShowSymbols(string query, List<Symbol> list)
    {
        if (list.Count == 0)
        {
            Message = "No declaration of " + query;
            return;
        }

        if (list.Count == 1)
        {
            ShowSymbol(list[0]);
            return;
        }

        List<SearchHit> hits = new List<SearchHit>();
        for (int i = 0; i < list.Count; i++)
        {
            Symbol s = list[i];
            SearchHit h = new SearchHit();
            h.Path = s.Path;
            h.Line = s.Line;
            h.Column = s.Column;
            h.Length = s.Name.Length;
            h.Text = s.Kind + " " + (s.Container.Length > 0 ? s.Container + "." : "") + s.Name;
            hits.Add(h);
        }

        __output.ShowSearch(query, hits, __workspace != null ? __workspace.Root : "", false);
        Message = list.Count + " declarations of " + query;
    }

    private void ShowSymbol(Symbol s)
    {
        Diagnostic d = new Diagnostic();
        d.Path = s.Path;
        d.Line = s.Line;
        d.Column = s.Column;
        OpenLocation(d);
    }

    ////////// ////////// ////////// ////////// //////////
    // Members after a point

    // The text of the document with the marker name instead of the word that is typed after the point (and the ";" that a statement that ends there needs), the
    // texts of the other changed documents, and the target. Null when there is nothing to ask.
    private List<string[]> MarkedTexts(CodeEditor editor, int start, out string target, out int line, string marker)
    {
        target = "";
        line = 0;

        Document? d = __documents.Active;
        if (d == null || d.IsUntitled)
            return null;

        target = CheckService.ChooseTarget(__workspace, d);
        if (target.Length == 0)
            return null;

        int caret = editor.CaretPosition;
        string text = d.Text;
        line = editor.Buffer.LineOfOffset(start);
        int lineEnd = text.IndexOf('\n', caret);
        if (lineEnd < 0)
            lineEnd = text.Length;

        // A statement that ends after the point has its ";" (it is not there yet when the line is being written).
        string rest = text.Substring(caret, lineEnd - caret).Trim();
        string marked = text.Substring(0, start) + marker + (rest.Length == 0 ? ";" : "") + text.Substring(caret);

        List<string[]> texts = CheckService.Snapshot(__documents);
        for (int i = texts.Count - 1; i >= 0; i--)
            if (PathUtil.Normalize(texts[i][0]) == PathUtil.Normalize(d.Path))
                texts.RemoveAt(i);

        texts.Add(new string[] { d.Path, marked });
        return texts;
    }

    // The members that can be written after the point before `start`: the compiler runs on another thread with the marker name instead of the word that is typed, and tells
    // what the object is; the editor gets the answer when it comes.
    private void RequestMembers(CodeEditor editor, int start)
    {
        string target;
        int line;
        List<string[]> texts = MarkedTexts(editor, start, out target, out line, SemanticMap.Marker);
        Document? d = __documents.Active;
        if (texts == null || d == null)
        {
            IdeLog.Write("members: nothing to ask (no target)");
            editor.ProvideMembers(null, start);
            return;
        }

        string path = d.Path;
        Message = "Looking for members...";
        CheckService service = new CheckService(CheckService.DefaultOverlayDirectory());
        service.Interest = CheckService.OpenPaths(__documents);
        IdeLog.Write("members: asking the compiler, target [" + target + "] marker line " + (line + 1));

        Thread t = new Thread(() =>
        {
            MemberList? list = null;
            try
            {
                ToolResult r = service.Check(target, texts);
                list = r.Semantic == null ? null : r.Semantic.MembersAt(path, line + 1);
            }
            catch (Exception e)
            {
                IdeLog.Write("members thread", e);
            }

            Application.Invoke(() =>
            {
                Message = "";
                editor.ProvideMembers(list, start);
            });
        });
        t.IsBackground = true;
        t.Start();
    }

    // What can be written at the place where the word starts at `start`: the compiler runs on another thread with the marker name there, and the languages that have the
    // place tell what their grammar takes (a language of April can change it). The editor gets the answer when it comes.
    private void RequestContext(CodeEditor editor, int start)
    {
        string target;
        int line;
        List<string[]> texts = MarkedTexts(editor, start, out target, out line, SemanticMap.PlainMarker);
        Document? d = __documents.Active;
        if (texts == null || d == null)
        {
            editor.ProvideContext(null, start);
            return;
        }

        string path = d.Path;
        CheckService service = new CheckService(CheckService.DefaultOverlayDirectory());
        service.Interest = CheckService.OpenPaths(__documents);
        IdeLog.Write("context: asking the compiler, target [" + target + "] marker line " + (line + 1));

        string scopeTarget = "";
        int scopeLine = 0;
        List<string[]>? scopeTexts = ContextCompletion.InsideBody(editor.Text, start) ? MarkedTexts(editor, start, out scopeTarget, out scopeLine, SemanticMap.Marker) : null;

        Thread t = new Thread(() =>
        {
            CompletionContext? context = null;
            try
            {
                ToolResult r = service.Check(target, texts);
                context = new CompletionContext();
                context.Start = start;
                if (r.Semantic != null)
                {
                    context.Members = r.Semantic.MembersAt(path, line + 1);
                    context.Expected = r.Semantic.ExpectedAt(path, line + 1);
                    context.Types = r.Semantic.TypesOf(path);
                }

                // In a body the names that the code can write are asked too: the marker is a name (not what the grammar takes) in a text of its own.
                if (context.Members == null && scopeTexts != null)
                {
                    ToolResult sr = service.Check(scopeTarget, scopeTexts);
                    if (sr.Semantic != null)
                        context.Scope = sr.Semantic.ScopeAt(path, scopeLine + 1);
                }
            }
            catch (Exception e)
            {
                IdeLog.Write("context thread", e);
            }

            Application.Invoke(() =>
            {
                editor.ProvideContext(context, start);
            });
        });
        t.IsBackground = true;
        t.Start();
    }

    // The same, waiting for the answer (the tests, and when the tools are not run in the background).
    private MemberList? QueryMembers(CodeEditor editor, int start)
    {
        string target;
        int line;
        List<string[]> texts = MarkedTexts(editor, start, out target, out line, SemanticMap.Marker);
        Document? d = __documents.Active;
        if (texts == null || d == null || __checking)
            return null;

        Message = "Looking for members...";
        __check.Interest = CheckService.OpenPaths(__documents);
        ToolResult r = __check.Check(target, texts);
        Message = "";
        return r.Semantic == null ? null : r.Semantic.MembersAt(d.Path, line + 1);
    }

    ////////// ////////// ////////// ////////// //////////
    // Check while writing

    private void ScheduleCheck()
    {
        if (!__options.AutoCheck)
            return;

        if (__checkTimer != 0)
            Application.StopTimer(__checkTimer);

        __checkTimer = Application.StartTimer(CheckDelay, false, OnCheckTimer);
    }

    private void OnCheckTimer()
    {
        __checkTimer = 0;
        CheckNow(false);
    }

    private void CheckCommand()
    {
        CheckNow(true);
    }

    public bool Checking => __checking;

    // Checks the code of the workspace (or of the active file) with the texts of the editors; the errors are underlined and listed in Problems. report: tells the count in the status.
    public void CheckNow(bool report)
    {
        if (__checking)
        {
            __checkAgain = true;
            return;
        }

        string target = CheckService.ChooseTarget(__workspace, __documents.Active);
        IdeLog.Write("check now: target [" + target + "] report " + report);
        if (target.Length == 0)
        {
            ApplyDiagnostics(new ToolResult());
            return;
        }

        List<string[]> texts = CheckService.Snapshot(__documents);
        __check.Interest = CheckService.OpenPaths(__documents);
        __checking = true;

        if (!RunToolsInBackground)
        {
            CheckFinished(__check.Check(target, texts), report);
            return;
        }

        Thread t = new Thread(() =>
        {
            ToolResult r;
            try
            {
                r = __check.Check(target, texts);
            }
            catch (Exception e)
            {
                IdeLog.Write("check thread", e);
                r = new ToolResult();
                r.Error = "the check failed: " + e.Message;
            }

            Application.Invoke(() => { CheckFinished(r, report); });
        });
        t.IsBackground = true;
        t.Start();
    }

    private void CheckFinished(ToolResult r, bool report)
    {
        __checking = false;
        IdeLog.Write("check finished: started " + r.Started + " exit " + r.ExitCode + " errors " + r.ErrorCount + " semantic " + (r.Semantic == null ? "none" : r.Semantic.Uses.Count + " uses"));

        if (r.Started)
        {
            ApplyDiagnostics(r);
            if (report)
                Message = r.ErrorCount == 0 ? "No errors" : r.ErrorCount + (r.ErrorCount == 1 ? " error" : " errors");
        }
        else if (report)
        {
            Message = r.Error;
        }

        if (__checkAgain)
        {
            __checkAgain = false;
            ScheduleCheck();
        }
    }

    private void ApplyDiagnostics(ToolResult r)
    {
        for (int i = 0; i < __documents.Count; i++)
        {
            Document d = __documents[i];
            DocumentView? v = __tabs.ViewOf(d);
            if (v != null)
            {
                v.Editor.SetDiagnostics(d.IsUntitled ? new List<Diagnostic>() : CheckService.For(r, d.Path));
                if (r.Semantic != null)
                {
                    r.Semantic.KeepNamespacesFrom(v.Editor.Semantic);
                    v.Editor.Semantic = r.Semantic;
                    v.Editor.SemanticPath = d.IsUntitled ? "" : d.Path;
                    IdeLog.Write("semantic map given to " + d.Path);
                }
            }
        }

        __output.SetProblems(r.Diagnostics);
    }

    ////////// ////////// ////////// ////////// //////////
    // Files and folders of the explorer

    private void FocusAfterPrompt()
    {
        __prompt.Return = __explorer.Tree;
    }

    // New File in a folder: asks the name, makes the file and opens it.
    public void NewFileIn(string directory)
    {
        FocusAfterPrompt();
        __prompt.Ask("New file in " + System.IO.Path.GetFileName(directory) + ":", "", (name) =>
        {
            string path;
            string? problem = FileOps.CreateFile(directory, name, out path);
            if (problem != null)
            {
                __dialogs.ShowMessage(__window, problem);
                return;
            }

            RefreshExplorer();
            __explorer.Tree.Select(path);
            OpenFile(path);
        });
    }

    public void NewFolderIn(string directory)
    {
        string? entered = __dialogs.AskName(__window, "New Folder", "Name of the new folder in " + System.IO.Path.GetFileName(directory) + ":", "", (string text) => FileOps.CheckFolderName(directory, text));
        if (entered == null)
            return;

        string path;
        string? problem = FileOps.CreateFolder(directory, entered, out path);
        if (problem != null)
        {
            __dialogs.ShowMessage(__window, problem);
            return;
        }

        AddFolderToProjects(path);
        RefreshExplorer();
        __explorer.Tree.Select(path);
    }

    // Whether a document is open for the path, or for a file in it (when it is a folder).
    private bool HasOpenDocumentIn(string path)
    {
        for (int i = 0; i < __documents.Count; i++)
        {
            string p = __documents[i].Path;
            if (p.Length > 0 && (string.Equals(p, path, StringComparison.OrdinalIgnoreCase) || p.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)))
                return true;
        }

        return false;
    }

    // Whether the path or a file below it in the solution view is open.
    private bool HasOpenDocumentInOrBelow(string path)
    {
        if (HasOpenDocumentIn(path))
            return true;

        if (!__explorer.ShowsSolution)
            return false;

        List<string> below = SolutionTree.Dependents(path);
        for (int i = 0; i < below.Count; i++)
            if (HasOpenDocumentIn(below[i]))
                return true;

        return false;
    }

    // The name is asked in the bar of the prompt (the in-place edit of the explorer is the other way: RenameTo).
    public void RenamePath(string path)
    {
        FocusAfterPrompt();
        __prompt.Ask("Rename to:", System.IO.Path.GetFileName(path), (name) => { RenameTo(path, name); });
    }

    // A word of an identifier: letters, digits and _ .
    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    // The text with the whole word `oldWord` (not a part of a longer name) written as `newWord`.
    public static string ReplaceWord(string text, string oldWord, string newWord)
    {
        if (oldWord.Length == 0 || oldWord == newWord)
            return text;

        System.Text.StringBuilder result = new System.Text.StringBuilder();
        int at = 0;
        while (at < text.Length)
        {
            int found = text.IndexOf(oldWord, at);
            if (found < 0)
                break;

            bool before = found > 0 && IsWordChar(text[found - 1]);
            bool after = found + oldWord.Length < text.Length && IsWordChar(text[found + oldWord.Length]);
            result.Append(text.Substring(at, found - at));
            result.Append(before || after ? oldWord : newWord);
            at = found + oldWord.Length;
        }

        result.Append(text.Substring(at));
        return result.ToString();
    }

    // Writes the file with the word changed (the encoding is kept); false when it has no such word.
    private bool ChangeWordIn(string file, string oldWord, string newWord)
    {
        try
        {
            SourceEncoding kind;
            string text = SourceText.Read(file, out kind);
            string changed = ReplaceWord(text, oldWord, newWord);
            if (changed == text)
                return false;

            SourceText.Write(file, changed, kind);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // The nodes that are open now stay open under the new names (the tree is made again after a rename, and it finds its open nodes by their paths).
    private List<string> OpenPathsAfterRename(List<string[]> pairs)
    {
        List<string> open = __explorer.Tree.OpenPaths();
        for (int i = 0; i < open.Count; i++)
            for (int k = 0; k < pairs.Count; k++)
            {
                string old = pairs[k][0];
                string p = open[i];
                if (string.Equals(p, old, StringComparison.OrdinalIgnoreCase))
                    open[i] = pairs[k][1];
                else if (p.StartsWith(old + "/", StringComparison.OrdinalIgnoreCase) || p.StartsWith(old + "#", StringComparison.OrdinalIgnoreCase))
                    open[i] = pairs[k][1] + p.Substring(old.Length);
            }

        return open;
    }

    // The name that the user typed for a file or a folder: the files that go with it (A.form.cs of A.form) get it too, each keeps the end of its name (the extension is not
    // changed). The open documents are closed and opened again; the projects follow; for a form the name of the class is changed in the files and in the code that uses it.
    public void RenameTo(string path, string typed)
    {
        string full = PathUtil.Normalize(path);
        if (System.IO.Directory.Exists(full))
        {
            RenameFolder(full, typed);
            return;
        }

        string? problem;
        List<string[]> plan = FileFamily.Plan(full, typed, out problem);
        if (problem == null && plan.Count > 0)
            for (int i = 0; i < plan.Count; i++)
            {
                problem = FileOps.CheckName(System.IO.Path.GetFileName(plan[i][1]));
                if (problem == null && (System.IO.File.Exists(plan[i][1]) || System.IO.Directory.Exists(plan[i][1])) && !string.Equals(plan[i][0], plan[i][1], StringComparison.OrdinalIgnoreCase))
                    problem = "'" + System.IO.Path.GetFileName(plan[i][1]) + "' exists already.";

                if (problem != null)
                    break;
            }

        if (problem != null)
        {
            __dialogs.ShowMessage(__window, problem);
            return;
        }

        if (plan.Count == 0)
            return;

        // the documents of the files: changes that were not saved are not lost, so they are asked for first
        List<Document> open = new List<Document>();
        for (int i = 0; i < plan.Count; i++)
        {
            List<Document> here = OpenDocumentsIn(plan[i][0]);
            for (int k = 0; k < here.Count; k++)
                if (!open.Contains(here[k]))
                    open.Add(here[k]);
        }

        for (int i = 0; i < open.Count; i++)
            if (open[i].Modified)
            {
                __dialogs.ShowMessage(__window, "Save the changes of " + open[i].Title + " before renaming.");
                return;
            }

        List<string> stayOpen = OpenPathsAfterRename(plan);

        // what is open (the files, the kinds of editors) and what is shown: it is made again under the new names
        List<string[]> reopen = new List<string[]>();
        string shownPath = "", shownKind = "";
        EditorPage? active = __tabs.ActivePage;
        for (int i = 0; i < open.Count; i++)
        {
            string newPath = open[i].Path;
            for (int k = 0; k < plan.Count; k++)
                if (string.Equals(PathUtil.Normalize(open[i].Path), plan[k][0], StringComparison.OrdinalIgnoreCase))
                    newPath = plan[k][1];

            List<EditorPage> pages = __tabs.PagesOf(open[i]);
            for (int k = 0; k < pages.Count; k++)
            {
                reopen.Add(new string[] { newPath, pages[k].Kind });
                if (active == pages[k])
                {
                    shownPath = newPath;
                    shownKind = pages[k].Kind;
                }
            }
        }

        for (int i = 0; i < open.Count; i++)
            __documents.Close(open[i]);

        // the files (the ones that were moved are moved back when one cannot be)
        for (int i = 0; i < plan.Count; i++)
        {
            string moved;
            string? failed = FileOps.Rename(plan[i][0], System.IO.Path.GetFileName(plan[i][1]), out moved);
            if (failed != null)
            {
                for (int k = i - 1; k >= 0; k--)
                {
                    string ignored;
                    FileOps.Rename(plan[k][1], System.IO.Path.GetFileName(plan[k][0]), out ignored);
                }

                __dialogs.ShowMessage(__window, failed);
                RefreshExplorer();
                return;
            }
        }

        // a form: its class has the name of the file
        string oldTop = System.IO.Path.GetFileName(plan[0][0]), newTop = System.IO.Path.GetFileName(plan[0][1]);
        for (int i = 1; i < plan.Count; i++)
            if (System.IO.Path.GetFileName(plan[i][0]).Length < oldTop.Length)
            {
                oldTop = System.IO.Path.GetFileName(plan[i][0]);
                newTop = System.IO.Path.GetFileName(plan[i][1]);
            }

        int stemLength = FileFamily.StemLength(oldTop);
        string oldStem = oldTop.Substring(0, stemLength);
        string newStem = newTop.Substring(0, Math.Max(0, newTop.Length - (oldTop.Length - stemLength)));
        if (oldTop.EndsWith(".form", StringComparison.OrdinalIgnoreCase) && oldStem != newStem)
            ChangeClassName(plan, oldStem, newStem);

        // the projects have the new names
        for (int i = 0; i < plan.Count; i++)
        {
            ForgetInProjects(plan[i][0]);
            string project = ProjectOfFolder(System.IO.Path.GetDirectoryName(plan[i][1])!);
            if (project.Length > 0)
                EnsureInProject(project, plan[i][1]);
        }

        for (int i = 0; i < reopen.Count; i++)
            OpenFileWith(reopen[i][0], reopen[i][1]);

        if (shownPath.Length > 0)
            OpenFileWith(shownPath, shownKind);

        __explorer.Tree.InitialOpen = stayOpen;
        RefreshExplorer();
        string selected = full;
        for (int i = 0; i < plan.Count; i++)
            if (string.Equals(plan[i][0], full, StringComparison.OrdinalIgnoreCase))
                selected = plan[i][1];

        __explorer.Tree.Select(selected);
    }

    // The class of a form was `oldName`, it is `newName`: the files that go with the form, and the other source files of its projects that use it.
    private void ChangeClassName(List<string[]> plan, string oldName, string newName)
    {
        List<string> done = new List<string>();
        for (int i = 0; i < plan.Count; i++)
        {
            ChangeWordIn(plan[i][1], oldName, newName);
            done.Add(PathUtil.Normalize(plan[i][1]));
        }

        string project = ProjectOfFolder(System.IO.Path.GetDirectoryName(plan[0][1])!);
        if (project.Length == 0)
            return;

        try
        {
            ProjectInfo info = ProjectInfo.Load(project);
            List<string> files = SolutionTree.Expand(info);
            for (int i = 0; i < files.Count; i++)
            {
                string f = PathUtil.Normalize(files[i]);
                if (done.Contains(f))
                    continue;

                string ext = System.IO.Path.GetExtension(f).ToLower();
                if (ext == ".cs" || ext == ".vb" || ext == ".form" || ext == ".res" || ext == ".c")
                    if (ChangeWordIn(f, oldName, newName))
                    {
                        // an open document shows the text of the file: it is read again
                        Document? d = __documents.Find(f);
                        if (d != null)
                            d.Reload();
                    }
            }
        }
        catch (Exception)
        {
        }
    }

    private void RenameFolder(string full, string typed)
    {
        if (HasOpenDocumentIn(full))
        {
            __dialogs.ShowMessage(__window, "Close the files that are open in it before renaming.");
            return;
        }

        string moved;
        string? problem = FileOps.Rename(full, typed, out moved);
        if (problem != null)
        {
            __dialogs.ShowMessage(__window, problem);
            return;
        }

        List<string[]> pairs = new List<string[]>();
        pairs.Add(new string[] { full, moved });
        List<string> stayOpen = OpenPathsAfterRename(pairs);

        // the projects name the folder and its files: the new name takes the place of the old one
        if (moved != full)
        {
            ForgetInProjects(full);
            AddFolderToProjects(moved);
            string project = ProjectOfFolder(moved);
            if (project.Length > 0)
            {
                string[] files = System.IO.Directory.GetFiles(moved, "*");
                for (int i = 0; i < files.Length; i++)
                    EnsureInProject(project, PathUtil.Normalize(files[i]));
            }
        }

        __explorer.Tree.InitialOpen = stayOpen;
        RefreshExplorer();
        __explorer.Tree.Select(moved);
    }

    // The open documents of the file or of the files in the folder.
    private List<Document> OpenDocumentsIn(string path)
    {
        List<Document> found = new List<Document>();
        for (int i = 0; i < __documents.Count; i++)
        {
            string p = __documents[i].Path;
            if (p.Length > 0 && (string.Equals(p, path, StringComparison.OrdinalIgnoreCase) || p.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)))
                found.Add(__documents[i]);
        }

        return found;
    }

    public void DeletePath(string path)
    {
        List<string> below = __explorer.ShowsSolution ? SolutionTree.Dependents(path) : new List<string>();

        // the documents that are open in what is deleted: they are closed with it, the changes that were not saved too
        List<Document> open = OpenDocumentsIn(path);
        for (int i = 0; i < below.Count; i++)
        {
            List<Document> more = OpenDocumentsIn(below[i]);
            for (int k = 0; k < more.Count; k++)
                if (!open.Contains(more[k]))
                    open.Add(more[k]);
        }

        int unsaved = 0;
        for (int i = 0; i < open.Count; i++)
            if (open[i].Modified)
                unsaved++;

        string question = "Delete " + System.IO.Path.GetFileName(path) + "?";
        if (below.Count > 0)
            question = "Delete " + System.IO.Path.GetFileName(path) + " and the " + below.Count + " file(s) below it?";
        else if (System.IO.Directory.Exists(path))
        {
            question = "Delete the folder " + System.IO.Path.GetFileName(path) + " and everything in it? It is also taken out of the projects.";
        }

        if (open.Count > 0)
            question += "\n" + (open.Count == 1 ? "It is open: it is closed" : open.Count + " of them are open: they are closed") + (unsaved > 0 ? ", and the changes that are not saved (" + unsaved + ") are lost." : ".");

        if (!__dialogs.Confirm(__window, question))
            return;

        for (int i = 0; i < open.Count; i++)
            __documents.Close(open[i]);

        for (int i = 0; i < below.Count; i++)
        {
            string? failed = FileOps.Delete(below[i]);
            if (failed != null)
                __dialogs.ShowMessage(__window, failed);
        }

        string? problem = FileOps.Delete(path);
        if (problem != null)
            __dialogs.ShowMessage(__window, problem);

        // what was deleted is not a file of the projects any more
        for (int i = 0; i < below.Count; i++)
            if (!System.IO.File.Exists(below[i]))
                ForgetInProjects(below[i]);

        if (!System.IO.File.Exists(path) && !System.IO.Directory.Exists(path))
            ForgetInProjects(path);

        RefreshExplorer();
    }

    ////////// ////////// ////////// ////////// //////////
    // Build and run

    ////////// ////////// ////////// ////////// //////////
    // Debugging

    private bool __breakOnThrown;

    private void PostToWindow(Action a)
    {
        if (RunToolsInBackground)
            Application.Invoke(a);
        else
            a();
    }

    public DebugService Debug => __debug;
    public Breakpoints Breakpoints => __breakpoints;
    public DebugPanel DebugPanel => __debugPanel;

    private bool IsDebugging() => __debug.IsActive;

    private bool IsPaused() => __debug.State == DebugState.Paused;

    private bool CanStartDebugging() => !__debug.IsActive && !__build.Running && CanBuild();

    // The marks of the breakpoints and of the line that the program is at, in the editor of a document.
    private void ShowDebugMarks(Document d)
    {
        DocumentView? v = __tabs.ViewOf(d);
        if (v == null)
            return;

        // The breakpoints: the statement that the debugger bound them to (it can be below the line that was clicked), hollow when there is no code.
        List<DebugMark> marks = new List<DebugMark>();
        if (!d.IsUntitled)
        {
            List<int> all = __breakpoints.Lines(d.Path);
            for (int i = 0; i < all.Count; i++)
            {
                BreakpointStatus? s = __debug.State != DebugState.Idle ? __breakpoints.StatusOf(d.Path, all[i]) : null;
                if (s == null)
                    marks.Add(new DebugMark(all[i] - 1, 0, all[i] - 1, 0, false));
                else if (s.Verified)
                    marks.Add(new DebugMark(s.Line - 1, s.Column, s.EndLine - 1, s.EndColumn, false));
                else
                    marks.Add(new DebugMark(all[i] - 1, 0, all[i] - 1, 0, true));
            }
        }

        v.Editor.SetBreakpointMarks(marks);

        DebugFrame? f = __debug.Frame;
        bool here = __debug.State == DebugState.Paused && f != null && f.Line > 0 && !d.IsUntitled
                    && Breakpoints.Key(PathUtil.Normalize(f.Source)) == Breakpoints.Key(PathUtil.Normalize(d.Path));
        if (!here)
        {
            v.Editor.ExecutionLine = -1;
            v.Editor.ExecutionHint = "";
            return;
        }

        if (f!.EndLine > 0 && f.Column > 0)
            v.Editor.SetExecutionRange(f.Line - 1, f.Column, f.EndLine - 1, f.EndColumn);
        else
            v.Editor.ExecutionLine = f.Line - 1;

        v.Editor.ExecutionHint = DebugHint(v.Editor, f.Line - 1);
    }

    // At the end of the line of execution: the values of the variables that the line names, and the time that a step took.
    private string DebugHint(CodeEditor editor, int line)
    {
        string text = editor.Buffer.GetLine(line);
        List<string> words = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsLetter(text[i]) || text[i] == '_')
            {
                int begin = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
                    i++;

                // A member (a.b) is not a variable of the frame.
                if (begin == 0 || text[begin - 1] != '.')
                    words.Add(text.Substring(begin, i - begin));
            }
            else
                i++;
        }

        string result = "";
        int count = 0;
        List<DebugVariable> all = new List<DebugVariable>();
        all.AddRange(__debug.Arguments);
        all.AddRange(__debug.Locals);
        for (int k = 0; k < all.Count && count < 4; k++)
        {
            DebugVariable v = all[k];
            if (!words.Contains(v.Name))
                continue;

            string value = v.Value.Length > 40 ? v.Value.Substring(0, 40) + "..." : v.Value;
            result += (result.Length > 0 ? "  " : "") + v.Name + ": " + value;
            count++;
        }

        if (__debug.StepMilliseconds >= 0)
            result += (result.Length > 0 ? "    " : "") + "<= " + __debug.StepMilliseconds + " ms elapsed";

        return result;
    }

    private void ShowAllDebugMarks()
    {
        for (int i = 0; i < __documents.Count; i++)
            ShowDebugMarks(__documents[i]);
    }

    private void OnBreakpointsChanged(string path)
    {
        ShowAllDebugMarks();
    }

    private void OnDebugOutput(string line)
    {
        __output.AddLine(line);
    }

    private void OnDebugChanged()
    {
        ShowAllDebugMarks();
        UpdateCommandStates();

        if (__debug.State == DebugState.Paused)
        {
            DebugFrame? f = __debug.Frame;
            Message = "Stopped (" + __debug.StopReason + (__debug.StopText.Length > 0 ? ": " + __debug.StopText : "") + ")";
            if (f != null && f.Line > 0 && __debugShown != __debug.SelectedFrame + 1000 * __stopCount)
            {
                __debugShown = __debug.SelectedFrame + 1000 * __stopCount;
                ShowFrame(f);
            }
        }
        else if (__debug.State == DebugState.Running)
            Message = "Running...";
        else if (__debugWas)
            Message = "The program ended with code " + __debug.ExitCode;

        __debugWas = __debug.IsActive;
    }

    private bool __debugWas;
    private int __debugShown = -1;
    private int __stopCount;

    private void ShowFrame(DebugFrame f)
    {
        Diagnostic d = new Diagnostic();
        d.Path = f.Source;
        d.Line = f.Line;
        d.Column = 1;
        OpenLocation(d);
        ShowAllDebugMarks();
    }

    private void OnFrameActivated(DebugFrame f)
    {
        if (f.Line > 0)
            ShowFrame(f);
    }

    private void StartDebugging()
    {
        if (__debug.IsActive || __build.Running)
            return;

        try
        {
            __documents.SaveAll();
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot save: " + e.Message);
            return;
        }

        string target = BuildService.ChooseTarget(__workspace, __documents.Active);
        UpdateStartupAssembly(target);
        if (target.Length == 0)
        {
            Message = "Nothing to debug";
            return;
        }

        __output.Clear();
        __output.ShowOutput();
        __output.AddLine("> april debug " + target);
        Message = "Starting the debugger...";
        __stopCount++;
        __debugShown = -1;
        __dock.Show(__debugPanel.CallStackDock);
        __dock.Show(__debugPanel.VariablesDock);
        __dock.Activate(__debugPanel.VariablesDock);

        if (!RunToolsInBackground)
        {
            DebugFinishedStart(__debug.Start(target, "", "", false));
            return;
        }

        Thread t = new Thread(() =>
        {
            bool ok = __debug.Start(target, "", "", false);
            Application.Invoke(() => { DebugFinishedStart(ok); });
        });
        t.IsBackground = true;
        t.Start();
    }

    private void DebugFinishedStart(bool ok)
    {
        if (!ok)
        {
            __output.AddLine(__debug.Error);
            Message = __debug.Error;
        }

        UpdateCommandStates();
    }

    private void StopDebugging()
    {
        __debug.Stop();
    }

    private void ContinueDebugging()
    {
        __stopCount++;
        __debug.Continue();
    }

    private void StepOver()
    {
        __stopCount++;
        __debug.StepOver();
    }

    private void StepIn()
    {
        __stopCount++;
        __debug.StepIn();
    }

    private void StepOut()
    {
        __stopCount++;
        __debug.StepOut();
    }

    private void ToggleBreakpoint()
    {
        DocumentView? v = __tabs.ActiveView;
        Document? d = __documents.Active;
        if (v == null || d == null || d.IsUntitled)
            return;

        __breakpoints.Toggle(d.Path, v.Editor.CurrentLine);
    }

    private void ToggleBreakOnThrown()
    {
        __breakOnThrown = !__breakOnThrown;
        __debug.BreakOnThrown(__breakOnThrown);
        UpdateCommandStates();
    }

    private void ToggleCallStack()
    {
        __dock.Toggle(__debugPanel.CallStackDock);
        UpdateCommandStates();
    }

    private void ToggleVariables()
    {
        __dock.Toggle(__debugPanel.VariablesDock);
        UpdateCommandStates();
    }

    private void BuildTarget()
    {
        StartTool(false, "", false);
    }

    private void RebuildTarget()
    {
        StartTool(false, "", true);
    }

    // Builds a project or the solution (from its context menu); rebuild: the caches of its projects are cleared first.
    public void BuildTargetOf(string target, bool rebuild)
    {
        StartTool(false, target, rebuild);
    }

    private void RunTarget()
    {
        // F5 goes on when the program of the debugger is stopped.
        if (__debug.State == DebugState.Paused)
        {
            ContinueDebugging();
            return;
        }

        StartTool(true, "", false);
    }

    private void StartTool(bool run, string chosen, bool rebuild)
    {
        if (__build.Running)
            return;

        // What is built is what is saved.
        try
        {
            __documents.SaveAll();
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot save: " + e.Message);
            return;
        }

        string target = chosen.Length > 0 ? chosen : BuildService.ChooseTarget(__workspace, __documents.Active);
        UpdateStartupAssembly(target);
        if (target.Length == 0)
        {
            Message = "Nothing to " + (run ? "run" : "build");
            return;
        }

        __output.Clear();
        __output.ShowOutput();
        __output.AddLine("> april " + (run ? "run " : rebuild ? "rebuild " : "build ") + target);
        Message = run ? "Running..." : rebuild ? "Rebuilding..." : "Building...";

        if (!RunToolsInBackground)
        {
            ToolResult r = run ? __build.Run(target, "", AddOutputLine) : rebuild ? __build.Rebuild(target, AddOutputLine) : __build.Build(target, AddOutputLine);
            ToolFinished(r, run);
            return;
        }

        Thread t = new Thread(() =>
        {
            ToolResult r = run ? __build.Run(target, "", AddOutputLineFromThread) : rebuild ? __build.Rebuild(target, AddOutputLineFromThread) : __build.Build(target, AddOutputLineFromThread);
            Application.Invoke(() => { ToolFinished(r, run); });
        });
        t.IsBackground = true;
        t.Start();
    }

    private void AddOutputLine(string line)
    {
        __output.AddLine(line);
    }

    private void AddOutputLineFromThread(string line)
    {
        Application.Invoke(() => { __output.AddLine(line); });
    }

    private void ToolFinished(ToolResult r, bool run)
    {
        if (!r.Started)
        {
            __output.AddLine(r.Error);
            Message = r.Error;
            UpdateCommandStates();
            return;
        }

        __output.ShowDiagnostics(r);
        if (run)
            Message = "Exited with code " + r.ExitCode;
        else
            Message = r.Succeeded ? "Build succeeded" : "Build failed: " + r.ErrorCount + (r.ErrorCount == 1 ? " error" : " errors");

        UpdateCommandStates();
    }

    ////////// ////////// ////////// ////////// //////////
    // The status and the title

    private void UpdateAll()
    {
        UpdateStatus();
        UpdateTitle();
        UpdateCommandStates();
    }

    private void UpdateStatus()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v == null)
        {
            __status.SetSection(0, "");
            __status.SetSection(1, "");
            __status.SetSection(2, "");
            return;
        }

        __status.SetSection(0, "Ln " + v.Editor.CurrentLine + ", Col " + v.Editor.CurrentColumn);
        __status.SetSection(1, v.Document.Language.Name);
        __status.SetSection(2, v.Document.LineEnding == "\r\n" ? "CRLF" : "LF");
    }

    private void UpdateTitle()
    {
        string title = "April IDE";
        Document? d = __documents.Active;
        if (d != null)
            title = d.Title + (d.Modified ? "*" : "") + " - " + title;

        if (__workspace != null)
            title = __workspace.Name + " - " + title;

        if (__title != title)
        {
            __title = title;
            __window.Title = title;
        }
    }
}

/*
 *  April.Ide.Shell.dll
 *
 *  IdeShell: the main window of the IDE: the menus, the explorer at the left, the tabs of the editors, the output at the bottom, the status bar; and the
 *  commands that make them work together (open, save, close, find, build, run). The session (what was open) is kept when the window closes.
 */

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Processes;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Editor;
import April.Ide.Explorer;
import April.Ide.Output;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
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

public class IdeShell
{
    private IdeOptions __options;
    private ShellDialogs __dialogs;
    private Window __window;
    private DocumentManager __documents = new DocumentManager();
    private CommandRegistry __commands = new CommandRegistry();
    private BuildService __build = new BuildService();
    private EditorTabs __tabs;
    private ExplorerPanel __explorer;
    private OutputPanel __output;
    private StatusBar __status;
    private GoToBar __goTo;
    private SplitContainer __outer;
    private SplitContainer __inner;
    private WorkspaceModel? __workspace;
    private MenuBar __menu = new MenuBar();
    private List<MenuItem> __menuItems = new List<MenuItem>();
    private List<string> __menuIds = new List<string>();
    private bool __closing;
    private string __title = "";

    // The tools run on a thread of their own; the tests run them on the thread of the caller.
    public bool RunToolsInBackground = true;

    public IdeShell(IdeOptions options, ShellDialogs dialogs)
    {
        __options = options;
        __dialogs = dialogs;

        __window = new Window("April IDE", 1100, 720);

        __status = new StatusBar();
        __status.AddSection("Ln 1, Col 1", 110);
        __status.AddSection("", 90);
        __status.AddSection("LF", 40);
        __status.Dock = System.Forms.Dock.Bottom;

        __goTo = new GoToBar();
        __goTo.Dock = System.Forms.Dock.Bottom;

        __outer = new SplitContainer();
        __outer.Dock = System.Forms.Dock.Fill;
        __outer.Orientation = Orientation.Vertical;

        __inner = new SplitContainer();
        __inner.Dock = System.Forms.Dock.Fill;
        __inner.Orientation = Orientation.Horizontal;

        __explorer = new ExplorerPanel();
        __explorer.Dock = System.Forms.Dock.Fill;
        __explorer.FileOpenRequested += OpenFileRequested;

        __tabs = new EditorTabs(__documents, options);
        __tabs.Dock = System.Forms.Dock.Fill;

        __output = new OutputPanel();
        __output.Dock = System.Forms.Dock.Fill;
        __output.LocationActivated += OpenLocation;

        __outer.Panel1.Controls.Add(__explorer);
        __outer.Panel2.Controls.Add(__inner);
        __inner.Panel1.Controls.Add(__tabs);
        __inner.Panel2.Controls.Add(__output);

        __window.Controls.Add(__status);
        __window.Controls.Add(__goTo);
        __window.Controls.Add(__outer);

        __outer.SplitterDistance = __window.Theme.Px(240);
        __inner.SplitterDistance = __window.Theme.Px(480);

        __documents.Opened += OnDocumentOpened;
        __documents.Closed += OnDocumentClosed;
        __documents.ActiveChanged += OnActiveChanged;
        __build.Started += UpdateCommandStates;
        __build.Finished += UpdateCommandStates;
        __window.Closing += OnClosing;

        RegisterCommands();
        BuildMenu();
        __window.MenuBar = __menu;
        ApplyCommandKeys();
        UpdateAll();
    }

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
    public BuildService Build => __build;
    public MenuBar Menu => __menu;
    public SplitContainer OuterSplit => __outer;
    public SplitContainer InnerSplit => __inner;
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
        c.Register("file.new", "New", "Ctrl+N", NewFile);
        c.Register("file.open", "Open File...", "Ctrl+O", OpenFileDialog_);
        c.Register("file.openFolder", "Open Folder...", "Ctrl+Shift+O", OpenFolderDialog);
        c.Register("file.save", "Save", "Ctrl+S", SaveActive, HasDocument);
        c.Register("file.saveAs", "Save As...", "Ctrl+Shift+S", SaveActiveAs, HasDocument);
        c.Register("file.saveAll", "Save All", "Ctrl+Alt+S", SaveAll, HasDocument);
        c.Register("file.close", "Close", "Ctrl+W", CloseActive, HasDocument);
        c.Register("file.exit", "Exit", "Ctrl+Q", Exit);

        c.Register("edit.undo", "Undo", "Ctrl+Z", Undo, HasDocument);
        c.Register("edit.redo", "Redo", "Ctrl+Y", Redo, HasDocument);
        c.Register("edit.find", "Find...", "Ctrl+F", Find, HasDocument);
        c.Register("edit.replace", "Replace...", "Ctrl+H", Replace, HasDocument);
        c.Register("edit.goToLine", "Go to Line...", "Ctrl+G", GoToLine, HasDocument);

        c.Register("view.explorer", "Explorer", "Ctrl+B", ToggleExplorer);
        c.Register("view.output", "Output", "Ctrl+J", ToggleOutput);
        c.Register("view.theme", "Dark Theme", "", ToggleTheme);
        c.Register("view.lineNumbers", "Line Numbers", "", ToggleLineNumbers);
        c.Register("view.refreshExplorer", "Refresh Explorer", "F2", RefreshExplorer);

        c.Register("build.build", "Build", "F7", BuildTarget, CanBuild);
        c.Register("build.run", "Run", "F5", RunTarget, CanBuild);
    }

    private bool HasDocument() => __documents.Active != null;

    private bool CanBuild() => !__build.Running;

    private void AddMenuItem(MenuItem parent, string id)
    {
        Command? cmd = __commands.Find(id);
        if (cmd == null)
            return;

        string commandId = id;
        MenuItem item = new MenuItem(cmd.Title, () => { __commands.Execute(commandId); });
        parent.Add(item);
        __menuItems.Add(item);
        __menuIds.Add(id);
    }

    private void BuildMenu()
    {
        MenuItem file = __menu.Add("File");
        AddMenuItem(file, "file.new");
        AddMenuItem(file, "file.open");
        AddMenuItem(file, "file.openFolder");
        file.AddSeparator();
        AddMenuItem(file, "file.save");
        AddMenuItem(file, "file.saveAs");
        AddMenuItem(file, "file.saveAll");
        file.AddSeparator();
        AddMenuItem(file, "file.close");
        AddMenuItem(file, "file.exit");

        MenuItem edit = __menu.Add("Edit");
        AddMenuItem(edit, "edit.undo");
        AddMenuItem(edit, "edit.redo");
        edit.AddSeparator();
        AddMenuItem(edit, "edit.find");
        AddMenuItem(edit, "edit.replace");
        AddMenuItem(edit, "edit.goToLine");

        MenuItem view = __menu.Add("View");
        AddMenuItem(view, "view.explorer");
        AddMenuItem(view, "view.output");
        view.AddSeparator();
        AddMenuItem(view, "view.theme");
        AddMenuItem(view, "view.lineNumbers");
        AddMenuItem(view, "view.refreshExplorer");

        MenuItem build = __menu.Add("Build");
        AddMenuItem(build, "build.build");
        AddMenuItem(build, "build.run");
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

        SetChecked("view.theme", __options.Theme == "dark");
        SetChecked("view.lineNumbers", __options.ShowLineNumbers);
        SetChecked("view.explorer", __outer.SplitterDistance > 0);
        SetChecked("view.output", __inner.Panel2.Visible);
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
        if (!Directory.Exists(path))
        {
            __dialogs.ShowMessage(__window, "The folder does not exist: " + path);
            return;
        }

        __workspace = WorkspaceModel.Open(path);
        __explorer.Load(__workspace);
        __options.RecentFolders.Add(__workspace.Root);
        UpdateAll();
        Message = "Opened " + __workspace.Root;
    }

    public Document? OpenFile(string path)
    {
        string full = PathUtil.Normalize(Path.GetFullPath(path));
        if (!File.Exists(full))
        {
            __dialogs.ShowMessage(__window, "The file does not exist: " + full);
            return null;
        }

        Document d = __documents.Open(full);
        __options.RecentFiles.Add(full);
        DocumentView? v = __tabs.ViewOf(d);
        if (v != null)
            v.FocusEditor();

        return d;
    }

    // A path from the command line or the session: a folder or a file.
    public void OpenPath(string path)
    {
        if (Directory.Exists(path))
            OpenFolder(path);
        else
            OpenFile(path);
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

        Document? doc = OpenFile(path);
        DocumentView? v = doc == null ? null : __tabs.ViewOf(doc);
        if (v != null)
            v.Editor.GoTo(d.Line, d.Column);
    }

    private void OnDocumentOpened(Document d)
    {
        DocumentView? v = __tabs.ViewOf(d);
        if (v != null)
            v.Editor.CaretMoved += UpdateStatus;

        d.Changed += UpdateAll;
        UpdateAll();
    }

    private void OnDocumentClosed(Document d)
    {
        d.Changed -= UpdateAll;
        UpdateAll();
    }

    private void OnActiveChanged()
    {
        UpdateAll();
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            __goTo.Editor = v.Editor;
    }

    public DocumentView? ActiveView => __tabs.ActiveView;

    private void NewFile()
    {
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

        // The session is of the documents that are open now.
        List<string> files = new List<string>();
        string active = "";
        for (int i = 0; i < __documents.Count; i++)
            if (!__documents[i].IsUntitled)
                files.Add(__documents[i].Path);

        if (__documents.Active != null && !__documents.Active.IsUntitled)
            active = __documents.Active.Path;

        if (!CloseAll())
        {
            e.Cancel = true;
            return;
        }

        __closing = true;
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
            if (files[i].Length > 0 && File.Exists(files[i]))
                OpenFile(files[i]);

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
    }

    private void Redo()
    {
        DocumentView? v = __tabs.ActiveView;
        if (v != null)
            v.Editor.Redo();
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
        if (__outer.SplitterDistance > 0 && __outer.Panel1.Visible)
        {
            __outer.Panel1.Visible = false;
            __outer.SplitterDistance = 0;
        }
        else
        {
            __outer.Panel1.Visible = true;
            __outer.SplitterDistance = __window.Theme.Px(240);
        }

        UpdateCommandStates();
    }

    private void ToggleOutput()
    {
        __inner.Panel2.Visible = !__inner.Panel2.Visible;
        __inner.RequestLayout();
        UpdateCommandStates();
    }

    private void ToggleTheme()
    {
        __options.Theme = __options.Theme == "dark" ? "light" : "dark";
        __tabs.ApplyOptions();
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
        __explorer.Refresh();
    }

    ////////// ////////// ////////// ////////// //////////
    // Build and run

    private void BuildTarget()
    {
        StartTool(false);
    }

    private void RunTarget()
    {
        StartTool(true);
    }

    private void StartTool(bool run)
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

        string target = BuildService.ChooseTarget(__workspace, __documents.Active);
        if (target.Length == 0)
        {
            Message = "Nothing to " + (run ? "run" : "build");
            return;
        }

        __output.Clear();
        __output.ShowOutput();
        __output.AddLine("> april " + (run ? "run " : "build ") + target);
        Message = run ? "Running..." : "Building...";

        if (!RunToolsInBackground)
        {
            ToolResult r = run ? __build.Run(target, "", AddOutputLine) : __build.Build(target, AddOutputLine);
            ToolFinished(r, run);
            return;
        }

        Thread t = new Thread(() =>
        {
            ToolResult r = run ? __build.Run(target, "", AddOutputLineFromThread) : __build.Build(target, AddOutputLineFromThread);
            Application.Invoke(() => { ToolFinished(r, run); });
        });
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

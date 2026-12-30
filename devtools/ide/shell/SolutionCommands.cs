/*
 *  April.Ide.Shell.dll
 *
 *  IdeShell, the part of the solution: open and close a solution, the recent lists of the File menu, and the commands of the menu of the right button of the explorer (build,
 *  rebuild, add and remove projects, folders, items and references, the startup project). The files of the solution and of the projects are changed in place (ProjectEditor).
 */

using System;
using System.Collections;
using System.Diagnostics;
using System.Forms;
using System.Forms.Platform;
using System.IO;
using April.DevTools.Languages;
using April.DevTools.Processes;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Wizard;

public partial class IdeShell
{
    private MenuItem __recentFilesMenu;
    private MenuItem __recentProjectsMenu;

    ////////// ////////// ////////// ////////// //////////
    // Open and close

    private void OpenSolutionDialog()
    {
        string? p = __dialogs.ChooseProjectFile(__window, Directory_());
        if (p != null)
            OpenSolution(p);
    }

    // A solution or project file: its folder is the workspace, and the file is the target of build and run.
    public void OpenSolution(string path)
    {
        string full = PathUtil.Normalize(Path.GetFullPath(path));
        if (!File.Exists(full))
        {
            __dialogs.ShowMessage(__window, "The file does not exist: " + full);
            return;
        }

        OpenFolder(PathUtil.Normalize(Path.GetDirectoryName(full)!), full);
    }

    // The folder and the solution are closed (the documents stay).
    public void CloseSolution()
    {
        if (__workspace == null)
            return;

        SaveExpanded();
        __workspace = null;
        __symbolsDirty = true;
        __explorer.Clear();
        AprilTool.StartupAssembly = "";
        UpdateAll();
        Message = "Closed";
    }

    // The startup project of the solution: the one that was chosen (when it is still in it).
    private void ApplyStartup()
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string chosen = __options.GetStartup(__workspace.SolutionPath);
        __workspace.StartupPath = "";
        for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
            if (chosen.Length > 0 && string.Equals(__workspace.ProjectPaths[i], chosen, StringComparison.OrdinalIgnoreCase))
                __workspace.StartupPath = __workspace.ProjectPaths[i];
    }

    // The key of the open nodes of the explorer: the solution (or the folder) and the view.
    private string ExpandedKey()
    {
        string root = __workspace!.SolutionPath.Length > 0 ? __workspace.SolutionPath : __workspace.Root;
        return root + (__explorer.SolutionView && __workspace.ProjectPaths.Count > 0 ? "|solution" : "|folder");
    }

    // The nodes that are open are kept, the next time that the same solution is opened they are open again.
    private void SaveExpanded()
    {
        if (__workspace == null)
            return;

        List<string> open = __explorer.Tree.OpenPaths();
        __options.SetExpanded(ExpandedKey(), string.Join("\n", open));
    }

    private void RestoreExpanded()
    {
        if (__workspace == null)
            return;

        string text = __options.GetExpanded(ExpandedKey());
        List<string>? open = null;
        if (text.Length > 0)
        {
            open = new List<string>();
            open.AddRange(text.Split('\n'));
        }

        __explorer.Tree.InitialOpen = open;
    }

    // Run and debug start the project that was chosen when they are about to run the solution.
    private void UpdateStartupAssembly(string target)
    {
        AprilTool.StartupAssembly = "";
        if (__workspace == null || target.Length == 0 || target != __workspace.SolutionPath)
            return;

        // The project that is shown in bold: the chosen one, or else the first program of the solution.
        string startup = __workspace.StartupPath;
        if (startup.Length == 0)
            startup = April.DevTools.Workspace.SolutionTree.FindStartup(__workspace.SolutionTree());

        if (startup.Length > 0)
            AprilTool.StartupAssembly = BuildService.ProjectName(startup);
    }

    ////////// ////////// ////////// ////////// //////////
    // The recent lists

    // The items of the two menus are made again (after a file or a folder was opened).
    private void RebuildRecentMenus()
    {
        if (__recentFilesMenu == null || __recentProjectsMenu == null)
            return;

        __recentFilesMenu.Clear();
        for (int i = 0; i < __options.RecentFiles.Count; i++)
        {
            string path = __options.RecentFiles[i];
            MenuItem item = new MenuItem(NativePath(path), () => { OpenFile(path); });
            item.Icon = Icons.ForPath(path, false);
            __recentFilesMenu.Add(item);
        }

        if (__options.RecentFiles.Count == 0)
            __recentFilesMenu.Add(DisabledItem("(none)"));

        __recentProjectsMenu.Clear();
        for (int i = 0; i < __options.RecentFolders.Count; i++)
        {
            string path = __options.RecentFolders[i];
            MenuItem item = new MenuItem(NativePath(path), () => { OpenPath(path); });
            item.Icon = Icons.ForPath(path, true);
            __recentProjectsMenu.Add(item);
        }

        if (__options.RecentFolders.Count == 0)
            __recentProjectsMenu.Add(DisabledItem("(none)"));
    }

    // A path as the system writes it (the IDE keeps "/"): "\\" on Windows.
    private static string NativePath(string path)
    {
        char sep = Path.DirectorySeparatorChar;
        return sep == '/' ? path : path.Replace('/', sep);
    }

    private static MenuItem DisabledItem(string text)
    {
        MenuItem item = new MenuItem(text);
        item.Enabled = false;
        return item;
    }

    ////////// ////////// ////////// ////////// //////////
    // The commands of the File menu: they work on the solution, and on the project that is selected in the explorer (else the startup one, else the first one)

    private string CurrentProject()
    {
        if (__workspace == null)
            return "";

        FileNode? n = __explorer.Tree.SelectedFileNode;
        if (n != null && (n.Kind == NodeKind.Project || (n.Kind == NodeKind.Plain && n.Path.EndsWith(".project"))))
            return n.Path;

        string? selected = __explorer.Tree.SelectedPath;
        if (selected != null)
            for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
            {
                string dir = PathUtil.Normalize(Path.GetDirectoryName(__workspace.ProjectPaths[i])!);
                if (selected.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase))
                    return __workspace.ProjectPaths[i];
            }

        if (__workspace.StartupPath.Length > 0)
            return __workspace.StartupPath;

        return __workspace.ProjectPaths.Count > 0 ? __workspace.ProjectPaths[0] : "";
    }

    // The folder of the view of the solution that is selected ("" at the top).
    private string CurrentSolutionFolder()
    {
        FileNode? n = __explorer.Tree.SelectedFileNode;
        return n != null && n.Kind == NodeKind.SolutionFolder ? FolderPathOf(n) : "";
    }

    private static string FolderPathOf(FileNode folder)
    {
        int h = folder.Path.IndexOf("#folder/");
        return h < 0 ? folder.Name : folder.Path.Substring(h + 8);
    }

    private void AddNewProjectCommand()
    {
        NewProjectIn(CurrentSolutionFolder(), true);
    }

    private void AddExistingProjectCommand()
    {
        AddExistingProject(CurrentSolutionFolder());
    }

    private void AddNewItemCommand()
    {
        string project = CurrentProject();
        if (project.Length > 0)
            AddNewItem(project);
    }

    private void AddExistingItemCommand()
    {
        string project = CurrentProject();
        if (project.Length > 0)
            AddExistingItem(project);
    }

    // A library wrote a file beside another one (the code beside a form): it is a file of the project of that one, and the explorer shows it.
    private void AddCreatedFile(string path, string beside)
    {
        string project = "";
        if (__workspace != null)
        {
            string normal = PathUtil.Normalize(beside);
            for (int i = 0; i < __workspace.ProjectPaths.Count && project.Length == 0; i++)
            {
                string dir = PathUtil.Normalize(Path.GetDirectoryName(__workspace.ProjectPaths[i])!);
                if (normal.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase))
                    project = __workspace.ProjectPaths[i];
            }
        }

        if (project.Length > 0)
            EnsureInProject(project, path);

        RefreshExplorer();
        __explorer.Reveal(PathUtil.Normalize(path));
    }

    // A file (or a folder) was deleted: the projects that have it in a <file> do not have it any more (what a pattern selects needs no change).
    private void ForgetInProjects(string path)
    {
        if (__workspace == null)
            return;

        string normal = PathUtil.Normalize(path);
        for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
        {
            string project = __workspace.ProjectPaths[i];
            string dir = PathUtil.Normalize(Path.GetDirectoryName(project)!);
            if (!normal.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase))
                continue;

            string relative = PathUtil.Relative(dir, normal);
            try
            {
                EditFile(project, (text) => ProjectEditor.RemoveDirectory(ProjectEditor.RemoveFile(text, relative)!, relative));
            }
            catch (Exception e)
            {
                __dialogs.ShowMessage(__window, "Cannot take the file out of the project: " + e.Message);
            }
        }
    }

    // A folder that was made is a folder of the projects that it is in: the project names it, so that it is shown while it is empty.
    private void AddFolderToProjects(string path)
    {
        if (__workspace == null)
            return;

        string normal = PathUtil.Normalize(path);
        for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
        {
            string project = __workspace.ProjectPaths[i];
            string dir = PathUtil.Normalize(Path.GetDirectoryName(project)!);
            if (!normal.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase))
                continue;

            string relative = PathUtil.Relative(dir, normal);
            try
            {
                EditFile(project, (text) => ProjectEditor.AddDirectory(text, relative));
            }
            catch (Exception e)
            {
                __dialogs.ShowMessage(__window, "Cannot add the folder to the project: " + e.Message);
            }
        }
    }

    private AddItemDialog? __itemDialog;
    private string __itemProject = "";

    // A file that was added to a project is one of its files: when the patterns of the project do not select it, the project gets a <file> for it.
    private bool EnsureInProject(string projectFile, string file)
    {
        try
        {
            ProjectInfo info = ProjectInfo.Load(projectFile);
            string normal = PathUtil.Normalize(file);
            List<string> files = SolutionTree.Expand(info);
            for (int i = 0; i < files.Count; i++)
            {
                if (string.Equals(files[i], normal, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            string relative = PathUtil.Relative(PathUtil.Normalize(info.Directory), normal);
            return EditFile(projectFile, (text) => ProjectEditor.AddFile(text, relative));
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot add the file to the project: " + e.Message);
            return false;
        }
    }

    // The dialog of the dialog "Add New Item" (null before the first time).
    public AddItemDialog? ItemDialog => __itemDialog;

    // Add New Item to a project: the dialog of the templates that the languages offer; the files that the chosen one makes are written, shown and opened.
    public void AddNewItem(string projectFile)
    {
        AddNewItemIn(projectFile, PathUtil.Normalize(Path.GetDirectoryName(projectFile)!));
    }

    public void AddNewItemIn(string projectFile, string folder)
    {
        if (__itemDialog != null && __itemDialog.IsOpen)
            return;

        // projectFile "": the item goes into a folder that has no project.
        __itemProject = projectFile;
        string projectDir = projectFile.Length > 0 ? PathUtil.Normalize(Path.GetDirectoryName(projectFile)!) : folder;
        ItemContext context = new ItemContext(projectFile.Length > 0 ? BuildService.ProjectName(projectFile) : Path.GetFileName(folder), projectDir, folder);
        AddItemInput input = new AddItemInput(context);
        input.Languages.AddRange(Languages.All);
        AddItemDialog dialog = new AddItemDialog(input);
        if (dialog.Offered.Count == 0)
        {
            __dialogs.ShowMessage(__window, "No language offers a template for an item.");
            return;
        }

        __itemDialog = dialog;
        dialog.Chosen += OnItemChosen;
        dialog.Show(__window);
    }

    // The chosen template has made its files: they are written under the folder (the folders of their paths are made), shown in the explorer, the first is opened.
    private void OnItemChosen(AddItemResult r)
    {
        string folder = __itemDialog!.TargetFolder;
        string first = "";
        for (int i = 0; i < r.Files.Count; i++)
        {
            string path = PathUtil.Normalize(Path.Combine(folder, r.Files[i].Path));
            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (dir != null && dir.Length > 0)
                    Directory.CreateDirectory(dir);

                SourceText.WriteNew(path, r.Files[i].Content);
            }
            catch (Exception e)
            {
                __dialogs.ShowMessage(__window, "Cannot write " + path + ": " + e.Message);
                return;
            }

            if (__itemProject.Length > 0)
                EnsureInProject(__itemProject, path);
            if (first.Length == 0)
                first = path;
        }

        if (__itemProject.Length > 0)
        {
            List<string> imports = r.Language.GetItemImports(r.Template.Id);
            for (int i = 0; i < imports.Count; i++)
            {
                string name = imports[i];
                EditFile(__itemProject, (text) => ProjectEditor.AddImport(text, name));
            }
        }

        RefreshExplorer();
        if (first.Length > 0)
        {
            __explorer.Reveal(first);
            OpenFile(first);
        }

        Message = "Added " + r.Files[0].Path;
    }

    private void AddSolutionFolderCommand()
    {
        AddSolutionFolder(CurrentSolutionFolder());
    }

    ////////// ////////// ////////// ////////// //////////
    // The menu of the right button

    private void OnExplorerCommand(string action, FileNode node)
    {
        string solutionFile = __workspace == null ? "" : __workspace.SolutionPath;
        switch (action)
        {
            case "build":
                BuildTargetOf(node.Path, false);
                break;

            case "rebuild":
                BuildTargetOf(node.Path, true);
                break;

            case "addNewProject":
                NewProjectIn(node.Kind == NodeKind.SolutionFolder ? FolderPathOf(node) : "", true);
                break;

            case "addExistingProject":
                AddExistingProject(node.Kind == NodeKind.SolutionFolder ? FolderPathOf(node) : "");
                break;

            case "addSolutionFolder":
                AddSolutionFolder(node.Kind == NodeKind.SolutionFolder ? FolderPathOf(node) : "");
                break;

            case "addNewItem":
                AddNewItem(node.Path);
                break;

            case "addExistingItem":
                AddExistingItem(node.Path);
                break;

            case "addNewDirectory":
                NewFolderIn(PathUtil.Normalize(Path.GetDirectoryName(node.Path)!));
                break;

            case "addReference":
                AddReference(ProjectOfNode(node));
                break;

            case "removeReference":
                RemoveReference(node);
                break;

            case "addLanguage":
                AddLanguage(ProjectOfNode(node));
                break;

            case "removeLanguage":
                EditLanguage(node, 0);
                break;

            case "moveLanguageUp":
                EditLanguage(node, -1);
                break;

            case "moveLanguageDown":
                EditLanguage(node, 1);
                break;

            case "setStartup":
                SetStartup(node.Path);
                break;

            case "openFolder":
                OpenInFileExplorer(node);
                break;

            case "copyPath":
                Host.SetClipboardText(node.Path.IndexOf('#') >= 0 ? node.Path.Substring(0, node.Path.IndexOf('#')) : node.Path);
                Message = "Copied the path";
                break;

            case "remove":
                if (node.Kind == NodeKind.SolutionFolder)
                    RemoveSolutionFolder(node);
                else if (node.Kind == NodeKind.Project)
                    RemoveProjectFromSolution(node);

                break;

            case "rename":
                RenameNode(node);
                break;
        }
    }

    // The project file of a node: the node of the project, or the one of its dependencies.
    private static string ProjectOfNode(FileNode node)
    {
        int h = node.Path.IndexOf('#');
        return h < 0 ? node.Path : node.Path.Substring(0, h);
    }

    // The solution file was changed: the explorer and the symbols are made again.
    private void SolutionChanged(string? reveal)
    {
        RefreshExplorer();
        if (reveal != null)
            __explorer.Reveal(reveal);
    }

    // The text of the file is changed with the edit; the message is shown when the place was not there.
    private bool EditFile(string path, Func<string, string?> edit)
    {
        try
        {
            if (ProjectEditor.Apply(path, edit))
                return true;

            __dialogs.ShowMessage(__window, "Cannot change " + path + ": the file has not the usual shape.");
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot change " + path + ": " + e.Message);
        }

        return false;
    }

    // The path of the project as it is written in the solution.
    private string? WrittenPath(string solutionFile, string projectFile)
    {
        SolutionInfo info = SolutionInfo.Load(solutionFile);
        for (int i = 0; i < info.Projects.Count; i++)
            if (string.Equals(info.ProjectPath(i), projectFile, StringComparison.OrdinalIgnoreCase))
                return info.Projects[i];

        return null;
    }

    private void AddExistingProject(string folder)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string solutionFile = __workspace.SolutionPath;
        string? p = __dialogs.ChooseProjectFile(__window, PathUtil.Normalize(Path.GetDirectoryName(solutionFile)!));
        if (p == null)
            return;

        string project = PathUtil.Normalize(Path.GetFullPath(p));
        if (!project.ToLower().EndsWith(".project"))
        {
            __dialogs.ShowMessage(__window, "Choose a project file (.project).");
            return;
        }

        if (WrittenPath(solutionFile, project) != null)
        {
            __dialogs.ShowMessage(__window, "The solution has the project already.");
            return;
        }

        string rel = ProjectCreator.Relative(Path.GetDirectoryName(solutionFile)!, project);
        if (EditFile(solutionFile, (string text) => ProjectEditor.AddProject(text, rel, folder)))
        {
            SolutionChanged(project);
            Message = "Added " + project;
        }
    }

    private void AddSolutionFolder(string parent)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string solutionFile = __workspace.SolutionPath;
        FocusAfterPrompt();
        __prompt.Ask("New solution folder:", "", (string name) =>
        {
            string? problem = FileOps.CheckName(name);
            if (problem != null)
            {
                __dialogs.ShowMessage(__window, problem);
                return;
            }

            string text = File.ReadAllText(solutionFile);
            if (ProjectEditor.HasFolder(text, parent, name))
            {
                __dialogs.ShowMessage(__window, "The folder exists already.");
                return;
            }

            if (EditFile(solutionFile, (string t) => ProjectEditor.AddFolder(t, parent, name)))
                SolutionChanged(null);
        });
    }

    // The file is copied into the folder of the project (the patterns of the project take it).
    private void AddExistingItem(string projectFile)
    {
        AddExistingItemIn(projectFile, PathUtil.Normalize(Path.GetDirectoryName(projectFile)!));
    }

    // The project (file) that a folder is in; "" when none.
    private string ProjectOfFolder(string folder)
    {
        if (__workspace == null)
            return "";

        string normal = PathUtil.Normalize(folder);
        string best = "";
        for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
        {
            string dir = PathUtil.Normalize(Path.GetDirectoryName(__workspace.ProjectPaths[i])!);
            if ((string.Equals(normal, dir, StringComparison.OrdinalIgnoreCase) || normal.StartsWith(dir + "/", StringComparison.OrdinalIgnoreCase)) && (best.Length == 0 || dir.Length > Path.GetDirectoryName(best)!.Length))
                best = __workspace.ProjectPaths[i];
        }

        return best;
    }

    // The menu of a folder: a new item (the dialog of the templates) and existing files go in the folder, and in its project.
    public void NewItemInFolder(string folder)
    {
        AddNewItemIn(ProjectOfFolder(folder), PathUtil.Normalize(folder));
    }

    public void ExistingItemInFolder(string folder)
    {
        AddExistingItemIn(ProjectOfFolder(folder), PathUtil.Normalize(folder));
    }

    private void AddExistingItemIn(string projectFile, string directory)
    {
        string[] chosen = __dialogs.ChooseOpenFiles(__window, directory);
        if (chosen.Length == 0)
            return;

        // Each file is copied (one that is in the folder already stays); a file that cannot be added is told, and the others go on.
        string last = "";
        for (int i = 0; i < chosen.Length; i++)
        {
            string source = PathUtil.Normalize(Path.GetFullPath(chosen[i]));
            string target = directory + "/" + Path.GetFileName(source);
            try
            {
                if (!string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
                {
                    if (File.Exists(target))
                    {
                        __dialogs.ShowMessage(__window, "The project folder has a file with this name already: " + Path.GetFileName(source));
                        continue;
                    }

                    File.Copy(source, target);
                }
            }
            catch (Exception e)
            {
                __dialogs.ShowMessage(__window, "Cannot copy the file: " + e.Message);
                continue;
            }

            if (projectFile.Length > 0)
                EnsureInProject(projectFile, target);

            last = target;
        }

        if (last.Length == 0)
            return;

        SolutionChanged(last);
        OpenFile(last);
    }

    // The names that a project can reference: the other projects of the solution and the libraries of april.
    private List<string> ReferenceCandidates(string projectFile)
    {
        List<string> names = new List<string>();
        if (__workspace != null)
            for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
                if (!string.Equals(__workspace.ProjectPaths[i], projectFile, StringComparison.OrdinalIgnoreCase))
                {
                    string n = BuildService.ProjectName(__workspace.ProjectPaths[i]);
                    if (!names.Contains(n))
                        names.Add(n);
                }

        string[] libs = AprilTool.LibraryFiles();
        for (int i = 0; i < libs.Length; i++)
        {
            string n = Path.GetFileNameWithoutExtension(libs[i]);
            if (!names.Contains(n))
                names.Add(n);
        }

        return names;
    }

    private void AddReference(string projectFile)
    {
        if (projectFile.Length == 0 || !projectFile.ToLower().EndsWith(".project"))
            return;

        List<string> candidates = ReferenceCandidates(projectFile);
        string own = BuildService.ProjectName(projectFile);
        FocusAfterPrompt();
        __prompt.Ask("Add reference (" + string.Join(", ", candidates.ToArray()) + "):", "", (string name) =>
        {
            string n = name.Trim();
            if (n.Length == 0)
                return;

            if (!candidates.Contains(n))
            {
                __dialogs.ShowMessage(__window, "There is no project or library with this name.");
                return;
            }

            if (n == own)
            {
                __dialogs.ShowMessage(__window, "A project cannot reference itself.");
                return;
            }

            if (EditFile(projectFile, (string text) => ProjectEditor.AddImport(text, n)))
            {
                SolutionChanged(null);
                Message = "Added the reference " + n;
            }
        });
    }

    // The languages that a project can be given: the small ones that the wizard knows (the main languages are the ones of the files).
    private List<string> LanguageCandidates(string projectFile)
    {
        List<string> names = new List<string>();
        List<ProjectLanguage> all = ProjectLanguage.All();
        for (int i = 0; i < all.Count; i++)
            if (!all[i].Main)
                names.Add(all[i].Key);

        ProjectInfo? info = null;
        try
        {
            info = ProjectInfo.Load(projectFile);
        }
        catch (Exception)
        {
        }

        if (info != null)
            for (int i = 0; i < info.Languages.Count; i++)
                names.Remove(info.Languages[i]);

        return names;
    }

    private void AddLanguage(string projectFile)
    {
        if (projectFile.Length == 0 || !projectFile.ToLower().EndsWith(".project"))
            return;

        List<string> candidates = LanguageCandidates(projectFile);
        if (candidates.Count == 0)
        {
            __dialogs.ShowMessage(__window, "The project has all the languages.");
            return;
        }

        FocusAfterPrompt();
        __prompt.Ask("Add language (" + string.Join(", ", candidates.ToArray()) + "):", "", (string name) =>
        {
            string n = name.Trim();
            if (n.Length == 0)
                return;

            if (!candidates.Contains(n))
            {
                __dialogs.ShowMessage(__window, "The project cannot get this language.");
                return;
            }

            if (EditFile(projectFile, (string text) => ProjectEditor.AddLanguage(text, n)))
            {
                SolutionChanged(null);
                Message = "Added the language " + n;
            }
        });
    }

    // delta 0: remove; -1, 1: move up, down.
    private void EditLanguage(FileNode node, int delta)
    {
        int h = node.Path.IndexOf("#lang/");
        if (h < 0)
            return;

        string projectFile = node.Path.Substring(0, h);
        string name = node.Path.Substring(h + 6);
        if (EditFile(projectFile, (string text) => delta == 0 ? ProjectEditor.RemoveLanguage(text, name) : ProjectEditor.MoveLanguage(text, name, delta)))
            SolutionChanged(null);
    }

    private void RemoveReference(FileNode node)
    {
        int h = node.Path.IndexOf("#ref/");
        if (h < 0)
            return;

        string projectFile = node.Path.Substring(0, h);
        string name = node.Path.Substring(h + 5);
        if (EditFile(projectFile, (string text) => ProjectEditor.RemoveImport(text, name)))
            SolutionChanged(null);
    }

    private void SetStartup(string projectFile)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        __options.SetStartup(__workspace.SolutionPath, projectFile);
        ApplyStartup();
        SolutionChanged(projectFile);
        Message = BuildService.ProjectName(projectFile) + " is the startup project";
    }

    private void OpenInFileExplorer(FileNode node)
    {
        string path = ProjectOfNode(node);
        string dir = Directory.Exists(path) ? path : (Path.GetDirectoryName(path) ?? path);
        try
        {
            string shown = dir.Replace('/', Path.DirectorySeparatorChar);
            if (Path.DirectorySeparatorChar == '\\')
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + shown + "\""));
            else
                Process.Start(new ProcessStartInfo("xdg-open", "\"" + shown + "\""));
        }
        catch (Exception e)
        {
            __dialogs.ShowMessage(__window, "Cannot open the folder: " + e.Message);
        }
    }

    private void RemoveSolutionFolder(FileNode node)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string folder = FolderPathOf(node);
        if (!__dialogs.Confirm(__window, "Remove the solution folder " + node.Name + "? Its projects stay in the solution."))
            return;

        if (EditFile(__workspace.SolutionPath, (string text) => ProjectEditor.RemoveFolder(text, folder)))
            SolutionChanged(null);
    }

    private void RemoveProjectFromSolution(FileNode node)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string solutionFile = __workspace.SolutionPath;
        string? written = WrittenPath(solutionFile, node.Path);
        if (written == null)
            return;

        if (!__dialogs.Confirm(__window, "Remove the project " + node.Name + " from the solution? Its files stay on the disk."))
            return;

        if (EditFile(solutionFile, (string text) => ProjectEditor.RemoveProject(text, written)))
        {
            if (string.Equals(__workspace.StartupPath, node.Path, StringComparison.OrdinalIgnoreCase))
                __options.SetStartup(solutionFile, "");

            SolutionChanged(null);
            ApplyStartup();
        }
    }

    private void RenameNode(FileNode node)
    {
        if (__workspace == null || __workspace.SolutionPath.Length == 0)
            return;

        string solutionFile = __workspace.SolutionPath;
        string current = node.Kind == NodeKind.SolutionFolder ? node.Name : node.Kind == NodeKind.Project ? BuildService.ProjectName(node.Path) : node.Name;
        if (node.Kind == NodeKind.Solution)
        {
            try
            {
                current = SolutionInfo.Load(solutionFile).Name;
            }
            catch (Exception)
            {
            }
        }

        FocusAfterPrompt();
        __prompt.Ask("Rename to:", current, (string name) =>
        {
            string n = name.Trim();
            string? problem = FileOps.CheckName(n);
            if (problem != null)
            {
                __dialogs.ShowMessage(__window, problem);
                return;
            }

            if (n == current)
                return;

            if (node.Kind == NodeKind.Solution)
            {
                if (EditFile(solutionFile, (string text) => ProjectEditor.RenameSolution(text, n)))
                    SolutionChanged(null);
            }
            else if (node.Kind == NodeKind.SolutionFolder)
            {
                string folder = FolderPathOf(node);
                int cut = folder.LastIndexOf('/');
                string parent = cut < 0 ? "" : folder.Substring(0, cut);
                if (ProjectEditor.HasFolder(File.ReadAllText(solutionFile), parent, n))
                {
                    __dialogs.ShowMessage(__window, "The folder exists already.");
                    return;
                }

                if (EditFile(solutionFile, (string text) => ProjectEditor.RenameFolder(text, folder, n)))
                    SolutionChanged(null);
            }
            else if (node.Kind == NodeKind.Project)
            {
                RenameProject(node.Path, current, n);
            }
        });
    }

    // The name of the project is the name of its assembly: the projects that import it get the new name.
    private void RenameProject(string projectFile, string oldName, string newName)
    {
        if (__workspace == null)
            return;

        List<string> others = new List<string>();
        for (int i = 0; i < __workspace.ProjectPaths.Count; i++)
        {
            string name = BuildService.ProjectName(__workspace.ProjectPaths[i]);
            if (name == newName)
            {
                __dialogs.ShowMessage(__window, "The solution has a project with this name.");
                return;
            }

            if (!string.Equals(__workspace.ProjectPaths[i], projectFile, StringComparison.OrdinalIgnoreCase))
                others.Add(__workspace.ProjectPaths[i]);
        }

        if (!EditFile(projectFile, (string text) => ProjectEditor.RenameProject(text, newName)))
            return;

        for (int i = 0; i < others.Count; i++)
            EditFile(others[i], (string text) => ProjectEditor.ReplaceImport(text, oldName, newName));

        SolutionChanged(projectFile);
    }
}

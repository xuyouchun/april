/*
 *  April.Ide.Explorer.dll
 *
 *  ExplorerPanel: the files of the workspace: a title (the name of the folder) and the file tree. A double click on a file asks to open it.
 */

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Languages;
import April.DevTools.Settings;
import April.DevTools.Workspace;
import April.Ide.Core;

using System;
using System.Forms;
using April.DevTools.Controls;
using April.Ide.Core;

public class ExplorerPanel : Panel
{
    private Label __title;
    private FileTreeView __tree;
    private WorkspaceModel? __workspace;

    public event Action<string> FileOpenRequested;

    public ExplorerPanel()
    {
        __title = new Label("No folder");
        __title.Dock = System.Forms.Dock.Top;

        __tree = new FileTreeView();
        __tree.Dock = System.Forms.Dock.Fill;
        __tree.FileActivated += OnFileActivated;

        Controls.Add(__title);
        Controls.Add(__tree);
    }

    public FileTreeView Tree => __tree;

    public WorkspaceModel? Workspace => __workspace;

    public string Title => __title.Text;

    public void Load(WorkspaceModel workspace)
    {
        __workspace = workspace;
        __title.Text = workspace.Name;
        __tree.Load(workspace.Tree);
    }

    // Scans the folder again; the open folders and the selection stay.
    public void Refresh()
    {
        if (__workspace == null)
            return;

        __workspace.Refresh();
        __tree.Load(__workspace.Tree);
    }

    public void Clear()
    {
        __workspace = null;
        __title.Text = "No folder";
        __tree.Nodes.Clear();
    }

    private void OnFileActivated(string path)
    {
        if (FileOpenRequested != null)
            FileOpenRequested(path);
    }
}

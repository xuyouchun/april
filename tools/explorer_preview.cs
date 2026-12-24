// Draws the explorer of the IDE (solution view) to a PNG file: no OS window.
//
//     april run tools/explorer_preview.cs <the apls of devtools> bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -- <solution folder> out.png [dark] [filter]

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Workspace;
import April.Ide.Core;
import April.Ide.Explorer;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Workspace;
using April.Ide.Core;
using April.Ide.Explorer;

class ExplorerPreview
{
    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        Boolean dark = args.Length > 2 && args[2] == "dark";
        Application.SetDarkMode(dark);
        Application.Initialize("explorerpreview", "null");
        Window w = new Window("Explorer", 420, 640);
        ExplorerPanel explorer = new ExplorerPanel();
        explorer.Dock = System.Forms.Dock.Fill;
        w.Controls.Add(explorer);
        explorer.Load(WorkspaceModel.Open(args[0]));
        Application.Step(0);

        // open the first project and its dependencies
        TreeNode top = explorer.Tree.Nodes[0];
        for (Int32 i = 0; i < top.Count; i++)
        {
            TreeNode n = top[i];
            n.Expanded = true;
            for (Int32 k = 0; k < n.Count; k++)
                if (n[k].Count > 0 && n[k].Text != "Properties")
                    n[k].Expanded = k == 0;
        }

        if (args.Length > 3)
            explorer.Tree.Filter = args[3];

        Application.Step(0);
        Png.Save(w.BackBuffer, args[1]);
        return 0;
    }
}

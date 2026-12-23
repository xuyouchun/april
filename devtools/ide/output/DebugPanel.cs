/*
 *  April.Ide.Output.dll
 *
 *  DebugPanel: the two tool windows of the debugger: the Call Stack (the frames of the program that is stopped; a double click chooses one and tells its place) and the
 *  Variables (the locals and the arguments of the frame that is chosen; an object or an array opens to its fields or its items).
 */

using System;
using System.Collections;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.Ide.Core;

public class DebugPanel
{
    private DebugService __service;
    private OutputView __stack;
    private TreeView __variables;
    private DockPanel __stackPanel;
    private DockPanel __variablesPanel;

    // A frame was chosen (the shell shows its place).
    public event Action<DebugFrame> FrameActivated;

    public DebugPanel(DebugService service)
    {
        __service = service;

        __stack = new OutputView();
        __stack.AutoScroll = false;
        __stack.LineActivated += OnStackActivated;
        __stackPanel = new DockPanel("callstack", "Call Stack", __stack);
        __stackPanel.Icon = IconKind.Method;

        __variables = new TreeView();
        __variables.NodeExpanded += OnNodeExpanded;
        __variablesPanel = new DockPanel("variables", "Variables", __variables);
        __variablesPanel.Icon = IconKind.Variable;

        service.Changed += Refresh;
    }

    public DockPanel CallStackDock => __stackPanel;
    public DockPanel VariablesDock => __variablesPanel;
    public OutputView CallStack => __stack;
    public TreeView Variables => __variables;

    public void Attach(DockHost host)
    {
        host.Register(__stackPanel);
        host.Register(__variablesPanel);
    }

    public static string FileName(string path)
    {
        int i = Math.Max(path.LastIndexOf('/'), path.LastIndexOf('\\'));
        return i < 0 ? path : path.Substring(i + 1);
    }

    // The text of a frame: "Name  (file.cs:12)".
    public static string FrameText(DebugFrame f)
    {
        return f.Line > 0 ? f.Name + "  (" + FileName(f.Source) + ":" + f.Line + ")" : f.Name;
    }

    // The text of a variable: "name = value".
    public static string VariableText(DebugVariable v)
    {
        return v.Name + " = " + v.Value + (v.Type.Length > 0 ? "    " + v.Type : "");
    }

    private void Refresh()
    {
        __stack.Clear();
        if (__service.State == DebugState.Paused)
            for (int i = 0; i < __service.Frames.Count; i++)
                __stack.Add((i == __service.SelectedFrame ? "> " : "  ") + FrameText(__service.Frames[i]), OutputKind.Normal);

        __variables.Nodes.Clear();
        if (__service.State == DebugState.Paused)
        {
            AddScope("Locals", __service.Locals);
            AddScope("Arguments", __service.Arguments);
        }
    }

    private void AddScope(string name, List<DebugVariable> list)
    {
        TreeNode scope = new TreeNode(name);
        for (int i = 0; i < list.Count; i++)
            scope.Add(MakeNode(list[i]));

        __variables.Nodes.Add(scope);
        scope.Expanded = true;
    }

    private TreeNode MakeNode(DebugVariable v)
    {
        TreeNode node = new TreeNode(VariableText(v), v);
        if (v.Reference != 0)
            node.Add(new TreeNode("..."));

        return node;
    }

    private void OnNodeExpanded(TreeNode node)
    {
        DebugVariable? v = node.Tag as DebugVariable;
        if (v == null || v.Reference == 0 || node.Count != 1 || node[0].Tag != null)
            return;

        __service.Expand(v.Reference, (List<DebugVariable> children) =>
        {
            node.Clear();
            for (int i = 0; i < children.Count; i++)
                node.Add(MakeNode(children[i]));
        });
    }

    private void OnStackActivated(OutputLine line)
    {
        for (int i = 0; i < __stack.Count; i++)
            if (__stack[i] == line)
            {
                __service.SelectFrame(i);
                if (FrameActivated != null && i < __service.Frames.Count)
                    FrameActivated(__service.Frames[i]);

                return;
            }
    }
}

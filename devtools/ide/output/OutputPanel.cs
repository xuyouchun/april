/*
 *  April.Ide.Output.dll
 *
 *  OutputPanel: the two lists under the editor: Output (the lines of the tools) and Problems (the errors and warnings with their places). A double click on a line
 *  that has a place tells it (LocationActivated).
 */

using System;
using System.Collections;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Processes;
using April.Ide.Core;

public class OutputPanel
{
    private OutputView __output;
    private OutputView __problems;
    private OutputView __search;
    private DockPanel __outputPanel;
    private DockPanel __problemsPanel;
    private DockPanel __searchPanel;
    private DockHost? __host;
    private int __selected;

    public event Action<Diagnostic> LocationActivated;

    public OutputPanel()
    {
        __output = new OutputView();
        __output.LineActivated += OnLineActivated;
        __outputPanel = new DockPanel("output", "Output", __output);
        __outputPanel.Icon = IconKind.Output;

        __problems = new OutputView();
        __problems.AutoScroll = false;
        __problems.LineActivated += OnLineActivated;
        __problemsPanel = new DockPanel("problems", "Problems", __problems);
        __problemsPanel.Icon = IconKind.Problems;

        __search = new OutputView();
        __search.AutoScroll = false;
        __search.LineActivated += OnLineActivated;
        __searchPanel = new DockPanel("search", "Search", __search);
        __searchPanel.Icon = IconKind.Search;
    }

    // The three tool windows: Output, Problems and Search (the shell puts them in the layout).
    public DockPanel OutputDock => __outputPanel;
    public DockPanel ProblemsDock => __problemsPanel;
    public DockPanel SearchDock => __searchPanel;

    // The host that shows the panels: choosing a tab makes the panel the active one (and shows it when it was hidden).
    public void Attach(DockHost host)
    {
        __host = host;
        host.Register(__outputPanel);
        host.Register(__problemsPanel);
        host.Register(__searchPanel);
    }

    // The tab that was chosen last: 0 Output, 1 Problems, 2 Search.
    public int SelectedIndex
    {
        get => __selected;
        set
        {
            __selected = value;
            if (__host != null)
                __host.Activate(value == 0 ? __outputPanel : (value == 1 ? __problemsPanel : __searchPanel));
        }
    }

    // The results of Find in Files.
    public OutputView Search => __search;

    public string SearchTitle => __searchPanel.Title;

    // Shows the places of a search: one line each (the path relative to the root, the place, the text); a double click on a line tells its place.
    public void ShowSearch(string query, List<SearchHit> hits, string root, bool truncated)
    {
        __search.Clear();
        string prefix = root.EndsWith("/") ? root : root + "/";

        for (int i = 0; i < hits.Count; i++)
        {
            SearchHit h = hits[i];
            string shown = h.Path.StartsWith(prefix) ? h.Path.Substring(prefix.Length) : h.Path;
            OutputLine line = __search.Add(shown + ":" + h.Line + ":" + h.Column + "  " + h.Text, OutputKind.Normal);

            Diagnostic d = new Diagnostic();
            d.Path = h.Path;
            d.Line = h.Line;
            d.Column = h.Column;
            d.Message = h.Text;
            line.Diagnostic = d;
        }

        if (truncated)
            __search.Add("(more places, the search stopped at " + hits.Count + ")", OutputKind.Info);
        else if (hits.Count == 0)
            __search.Add("No place has \"" + query + "\".", OutputKind.Info);

        __searchPanel.Title = hits.Count == 0 ? "Search" : "Search (" + hits.Count + ")";
        SelectedIndex = 2;
    }

    public OutputView Output => __output;

    public OutputView Problems => __problems;

    public string ProblemsTitle => __problemsPanel.Title;

    // The output and the problems are empty.
    public void Clear()
    {
        __output.Clear();
        __problems.Clear();
        __problemsPanel.Title = "Problems";
    }

    // A line while the tool runs.
    public void AddLine(string text)
    {
        __output.AddToolLine(text);
    }

    // The tool is done: the lines that were not added yet are not added again; the problems are made from the diagnostics.
    public void ShowDiagnostics(ToolResult result)
    {
        __problems.Clear();

        // The lines of the output that start a diagnostic have it, so that the output can jump too.
        int d = 0;
        for (int i = 0; i < __output.Count && d < result.Diagnostics.Count; i++)
        {
            OutputLine line = __output[i];
            if (line.Kind != OutputKind.Normal)
                line.Diagnostic = result.Diagnostics[d++];
        }

        for (int i = 0; i < result.Diagnostics.Count; i++)
        {
            Diagnostic g = result.Diagnostics[i];
            string place = g.HasLocation ? g.Path + ":" + g.Line + ":" + g.Column + " " : "";
            OutputLine p = __problems.Add(place + g.Text, g.Severity == Severity.Error ? OutputKind.Error : OutputKind.Warning);
            p.Diagnostic = g;
        }

        __problemsPanel.Title = result.Diagnostics.Count == 0 ? "Problems" : "Problems (" + result.Diagnostics.Count + ")";
        if (result.ErrorCount > 0)
            SelectedIndex = 1;
    }

    // The problems of a check of the code (not of a build): the list is the one of the diagnostics, the tab is not changed.
    public void SetProblems(List<Diagnostic> diagnostics)
    {
        __problems.Clear();
        for (int i = 0; i < diagnostics.Count; i++)
        {
            Diagnostic g = diagnostics[i];
            string place = g.HasLocation ? g.Path + ":" + g.Line + ":" + g.Column + " " : "";
            OutputLine p = __problems.Add(place + g.Text, g.Severity == Severity.Error ? OutputKind.Error : OutputKind.Warning);
            p.Diagnostic = g;
        }

        __problemsPanel.Title = diagnostics.Count == 0 ? "Problems" : "Problems (" + diagnostics.Count + ")";
    }

    public void ShowOutput()
    {
        SelectedIndex = 0;
    }

    private void OnLineActivated(OutputLine line)
    {
        if (line.Diagnostic != null && line.Diagnostic.HasLocation && LocationActivated != null)
            LocationActivated(line.Diagnostic);
    }
}

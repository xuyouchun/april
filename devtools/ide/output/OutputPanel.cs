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

public class OutputPanel : TabControl
{
    private OutputView __output;
    private OutputView __problems;
    private TabPage __outputPage;
    private TabPage __problemsPage;
    private OutputView __search;
    private TabPage __searchPage;

    public event Action<Diagnostic> LocationActivated;

    public OutputPanel()
    {
        __output = new OutputView();
        __output.Dock = System.Forms.Dock.Fill;
        __output.LineActivated += OnLineActivated;
        __outputPage = new TabPage("Output");
        __outputPage.Icon = IconKind.Output;
        __outputPage.Controls.Add(__output);

        __problems = new OutputView();
        __problems.Dock = System.Forms.Dock.Fill;
        __problems.AutoScroll = false;
        __problems.LineActivated += OnLineActivated;
        __problemsPage = new TabPage("Problems");
        __problemsPage.Icon = IconKind.Problems;
        __problemsPage.Controls.Add(__problems);

        __search = new OutputView();
        __search.Dock = System.Forms.Dock.Fill;
        __search.AutoScroll = false;
        __search.LineActivated += OnLineActivated;
        __searchPage = new TabPage("Search");
        __searchPage.Icon = IconKind.Search;
        __searchPage.Controls.Add(__search);

        AddPage(__outputPage);
        AddPage(__problemsPage);
        AddPage(__searchPage);
    }

    // The results of Find in Files.
    public OutputView Search => __search;

    public string SearchTitle => __searchPage.Text;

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

        __searchPage.Text = hits.Count == 0 ? "Search" : "Search (" + hits.Count + ")";
        SelectedIndex = 2;
    }

    public OutputView Output => __output;

    public OutputView Problems => __problems;

    public string ProblemsTitle => __problemsPage.Text;

    // The output and the problems are empty.
    public void Clear()
    {
        __output.Clear();
        __problems.Clear();
        __problemsPage.Text = "Problems";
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

        __problemsPage.Text = result.Diagnostics.Count == 0 ? "Problems" : "Problems (" + result.Diagnostics.Count + ")";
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

        __problemsPage.Text = diagnostics.Count == 0 ? "Problems" : "Problems (" + diagnostics.Count + ")";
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

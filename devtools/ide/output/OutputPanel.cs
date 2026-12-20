/*
 *  April.Ide.Output.dll
 *
 *  OutputPanel: the two lists under the editor: Output (the lines of the tools) and Problems (the errors and warnings with their places). A double click on a line
 *  that has a place tells it (LocationActivated).
 */

import System;
import System.Forms;
import April.DevTools.Controls;
import April.DevTools.Processes;

using System;
using System.Forms;
using April.DevTools.Controls;
using April.DevTools.Processes;

public class OutputPanel : TabControl
{
    private OutputView __output;
    private OutputView __problems;
    private TabPage __outputPage;
    private TabPage __problemsPage;

    public event Action<Diagnostic> LocationActivated;

    public OutputPanel()
    {
        __output = new OutputView();
        __output.Dock = System.Forms.Dock.Fill;
        __output.LineActivated += OnLineActivated;
        __outputPage = new TabPage("Output");
        __outputPage.Controls.Add(__output);

        __problems = new OutputView();
        __problems.Dock = System.Forms.Dock.Fill;
        __problems.AutoScroll = false;
        __problems.LineActivated += OnLineActivated;
        __problemsPage = new TabPage("Problems");
        __problemsPage.Controls.Add(__problems);

        AddPage(__outputPage);
        AddPage(__problemsPage);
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

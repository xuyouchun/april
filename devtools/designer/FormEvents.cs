/*
 *  April.Ide.Designer.dll
 *
 *  FormEvents: the events that the designer lists for a control (the group Events of the property editor): each one is a property `onName: handler` in the form file, and
 *  the handler is a method of the code of the form. A table, not the reflection of the control: the table does not need the types of the program to be known.
 */

using System;
using System.Collections;

public static class FormEvents
{
    // The names of the events (Click, TextChanged ...) of a control type, the common ones first.
    public static List<string> For(string type, bool isForm)
    {
        List<string> list = new List<string>();
        if (type == "PrintDocument")
        {
            list.Add("BeginPrint");
            list.Add("PrintPage");
            list.Add("EndPrint");
            return list;
        }

        if (type == "Timer")
        {
            list.Add("Tick");
            return list;
        }

        if (type == "ContextMenu")
        {
            list.Add("Opening");
            list.Add("ItemClick");
            return list;
        }

        if (type == "MenuItem" || FormKnown.IsToolItem(type))
        {
            list.Add("Click");
            return list;
        }

        if (type == "MenuBar" || type == "StatusSection" || type == "DataGridColumn" || type == "ListViewColumn" || type == "TreeNode" || type == "ChartSeries")
            return list;

        if (type == "NotifyIcon")
        {
            list.Add("Click");
            list.Add("DoubleClick");
            list.Add("RightClick");
            return list;
        }

        if (type == "BackgroundWorker")
        {
            list.Add("DoWork");
            list.Add("ProgressChanged");
            list.Add("RunWorkerCompleted");
            return list;
        }

        if (type == "ToolTip" || type == "ImageList" || type == "BindingSource" || type.EndsWith("Dialog"))
            return list;

        list.Add("Click");
        list.Add("GotFocus");
        list.Add("LostFocus");
        list.Add("TextChanged");
        list.Add("Resized");
        if (isForm)
            list.Add("Closing");

        switch (type)
        {
            case "CheckBox":
            case "RadioButton":
                list.Add("CheckedChanged");
                break;
            case "ComboBox":
                list.Add("SelectionChanged");
                break;
            case "TextBox":
                list.Add("EnterPressed");
                list.Add("CaretMoved");
                break;
            case "Chart":
                list.Add("PointClicked");
                break;
            case "PropertyGrid":
                list.Add("ValueChanged");
                break;
            case "DataGrid":
                list.Add("SelectionChanged");
                list.Add("CellValueChanged");
                list.Add("ColumnClick");
                list.Add("Sorted");
                break;
            case "RichTextBox":
                list.Add("CaretMoved");
                break;
            case "MaskedTextBox":
                list.Add("EnterPressed");
                list.Add("CaretMoved");
                list.Add("MaskCompletedChanged");
                break;
            case "TrackBar":
            case "NumericUpDown":
            case "DateTimePicker":
            case "MonthCalendar":
                list.Add("ValueChanged");
                break;
            case "ListBox":
                list.Add("SelectionChanged");
                list.Add("ItemActivated");
                break;
            case "CheckedListBox":
                list.Add("SelectionChanged");
                list.Add("ItemActivated");
                list.Add("ItemCheck");
                break;
            case "ListView":
                list.Add("SelectionChanged");
                list.Add("ItemActivated");
                break;
            case "SplitContainer":
                list.Add("SplitterMoved");
                break;
        }

        return list;
    }

    // The method that handles an event of a control: `ok_Click` (the name of the form for the form itself).
    public static string HandlerName(string controlName, string eventName)
    {
        return (controlName.Length == 0 ? "Form" : controlName) + "_" + eventName;
    }

    // The code of a form with the method added (`void ok_Click() { }`); the text is the same when the method is there already. language: "cs" or "vb".
    public static string AddHandler(string code, string handler, string language)
    {
        if (code.IndexOf(handler + "(") >= 0)
            return code;

        string nl = code.IndexOf("\r\n") >= 0 ? "\r\n" : "\n";
        if (language == "vb")
        {
            int end = code.LastIndexOf("End Class");
            if (end < 0)
                return code;

            return code.Substring(0, end) + "    Sub " + handler + "()" + nl + "    End Sub" + nl + code.Substring(end);
        }

        int close = code.LastIndexOf('}');
        if (close < 0)
            return code;

        // the closing bracket of the class: the method goes before it
        int at = close;
        while (at > 0 && (code[at - 1] == ' ' || code[at - 1] == '\t'))
            at--;

        return code.Substring(0, at) + nl + "    void " + handler + "()" + nl + "    {" + nl + "    }" + nl + code.Substring(at);
    }

    // The line (from 1) of the method in the code; 1 when it is not there.
    public static int LineOf(string code, string handler)
    {
        int at = code.IndexOf(handler + "(");
        if (at < 0)
            return 1;

        int line = 1;
        for (int i = 0; i < at; i++)
            if (code[i] == '\n')
                line++;

        return line;
    }
}

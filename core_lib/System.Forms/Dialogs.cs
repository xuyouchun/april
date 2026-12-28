/*
 *  System.Forms.dll
 *
 *  The dialogs of the system: MessageBox, OpenFileDialog, SaveFileDialog, FolderBrowserDialog. They are modal: the call returns when the user ends the dialog. With the backend
 *  without a screen they answer what Host.SetTestDialogAnswer says.
 */

using System;
using System.Forms.Platform;

public enum DialogResult : int
{
    None = 0,
    OK = 1,
    Cancel = 2,
    Yes = 3,
    No = 4,
    Retry = 5,
}

public enum MessageBoxButtons : int
{
    OK = 0,
    OKCancel = 1,
    YesNo = 2,
    YesNoCancel = 3,
    RetryCancel = 4,
}

public enum MessageBoxIcon : int
{
    None = 0,
    Information = 1,
    Warning = 2,
    Error = 3,
    Question = 4,
}

public static class MessageBox
{
    public static DialogResult Show(Window? owner, string text, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        Application.EnsureInitialized();
        return (DialogResult)Host.ShowMessage(owner == null ? 0 : owner.Handle, title, text, (int)buttons, (int)icon);
    }

    public static DialogResult Show(Window? owner, string text, string title) => Show(owner, text, title, MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(Window? owner, string text) => Show(owner, text, Application.Name, MessageBoxButtons.OK, MessageBoxIcon.None);
    public static DialogResult Show(string text) => Show(null, text, Application.Name, MessageBoxButtons.OK, MessageBoxIcon.None);
}

// The base of the dialogs of files.
public class FileDialog : Component
{
    public override IconKind DefaultIcon => IconKind.CmpDialog;

    [Property("The text in the title bar of the form or of the dialog.", Category = "Appearance")]
    public string Title { get; set; } = "";

    // "C# files|*.cs|All files|*.*" (names and patterns, separated by |).
    [Property("The kinds of files that the dialog lists: names and patterns, separated by |  (\"Images|*.png;*.bmp|All files|*.*\").", Category = "Behavior")]
    public string Filter { get; set; } = "";

    [Property("The folder that the dialog shows first.", Category = "Behavior")]
    public string InitialDirectory { get; set; } = "";
    [Property("The file that the dialog has chosen, or shows first.", Category = "Behavior")]
    public string FileName { get; set; } = "";

    protected virtual int Mode => 0;

    // The paths that the user chose (after ShowDialog returned true).
    public string[] FileNames = new string[0];

    // Shows the dialog; true if the user chose something (FileName and FileNames have it).
    public bool ShowDialog(Window? owner)
    {
        Application.EnsureInitialized();

        string? result = Host.ShowFileDialog(owner == null ? 0 : owner.Handle, Mode, Title, Filter, InitialDirectory, FileName);
        if (result == null)
        {
            FileNames = new string[0];
            return false;
        }

        FileNames = result.Split('\n');
        FileName = FileNames[0];
        return true;
    }

    public bool ShowDialog() => ShowDialog(null);
}

public class OpenFileDialog : FileDialog
{
    // More than one file can be chosen.
    public bool Multiselect;

    protected override int Mode => Multiselect ? 3 : 0;
}

public class SaveFileDialog : FileDialog
{
    protected override int Mode => 1;
}

public class FolderBrowserDialog : FileDialog
{
    protected override int Mode => 2;

    public string SelectedPath => FileName;
}

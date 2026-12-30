/*
 *  April.Ide.Shell.dll
 *
 *  ShellDialogs: the questions that the IDE asks the user (files, folders, save changes). The methods are virtual: the tests give answers instead of a dialog.
 */

using System;
using System.Forms;

public class ShellDialogs
{
    public virtual string? ChooseOpenFile(Window owner, string directory)
    {
        OpenFileDialog d = new OpenFileDialog();
        d.Title = "Open";
        d.Filter = "Source files|*.cs;*.c;*.h;*.cpp;*.vb;*.json;*.xml;*.project;*.solution|All files|*.*";
        d.InitialDirectory = directory;
        return d.ShowDialog(owner) ? d.FileName : null;
    }

    // Several files can be chosen (Existing Item): none when the user cancels.
    public virtual string[] ChooseOpenFiles(Window owner, string directory)
    {
        OpenFileDialog d = new OpenFileDialog();
        d.Title = "Add Existing Item";
        d.Multiselect = true;
        d.Filter = "All files|*.*|Source files|*.cs;*.c;*.h;*.cpp;*.vb;*.json;*.xml";
        d.InitialDirectory = directory;
        return d.ShowDialog(owner) ? d.FileNames : new string[0];
    }

    public virtual string? ChooseProjectFile(Window owner, string directory)
    {
        OpenFileDialog d = new OpenFileDialog();
        d.Title = "Open Project/Solution";
        d.Filter = "Solutions and projects|*.solution;*.project|All files|*.*";
        d.InitialDirectory = directory;
        return d.ShowDialog(owner) ? d.FileName : null;
    }

    public virtual string? ChooseSaveFile(Window owner, string directory, string name)
    {
        SaveFileDialog d = new SaveFileDialog();
        d.Title = "Save as";
        d.Filter = "All files|*.*";
        d.InitialDirectory = directory;
        d.FileName = name;
        return d.ShowDialog(owner) ? d.FileName : null;
    }

    public virtual string? ChooseFolder(Window owner, string directory)
    {
        FolderBrowserDialog d = new FolderBrowserDialog();
        d.Title = "Open folder";
        d.InitialDirectory = directory;
        return d.ShowDialog(owner) ? d.SelectedPath : null;
    }

    // Yes: save; No: do not save; Cancel: stop.
    public virtual DialogResult AskSave(Window owner, string name)
    {
        return MessageBox.Show(owner, "Save the changes of " + name + "?", "April IDE", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
    }

    // true when the user says yes.
    public virtual bool Confirm(Window owner, string text)
    {
        return MessageBox.Show(owner, text, "April IDE", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    // A window that asks for a name; `check` says what is wrong with it (null: good) and the window stays open until the name is good. null: cancelled.
    public virtual string? AskName(Window owner, string title, string label, string initial, Func<string, string?> check)
    {
        NameDialog d = new NameDialog(owner, title, label, initial, check);
        return d.ShowDialog() == DialogResult.OK ? d.NameText : null;
    }

    public virtual void ShowMessage(Window owner, string text)
    {
        MessageBox.Show(owner, text, "April IDE", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

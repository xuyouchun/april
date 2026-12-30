/*
 *  April.Ide.Shell.dll
 *
 *  NameDialog: a small window that asks for a name (of a folder, a file). `check` tells what is wrong with a name (null: it is good); a name that is not good is said in
 *  the window, which stays open.
 */

using System;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;

public class NameDialog : Window
{
    private Label __label;
    private TextBox __name = new TextBox();
    private Label __warning = new Label("");
    private Button __ok = new Button("OK");
    private Button __cancel = new Button("Cancel");
    private Func<string, string?> __check;

    public NameDialog(Window? owner, string title, string label, string initial, Func<string, string?> check)
        : base(title, 420, 140, WindowFlags.NoMinimize, owner)
    {
        __check = check;
        __label = new Label(label);
        __name.Text = initial;
        __ok.Click += Accept;
        __cancel.DialogResult = System.Forms.DialogResult.Cancel;
        __name.EnterPressed += Accept;
        Controls.Add(__label);
        Controls.Add(__name);
        Controls.Add(__warning);
        Controls.Add(__ok);
        Controls.Add(__cancel);

        Theme t = Theme;
        int pad = t.Px(8);
        int rowH = t.Font.Height + 2 * t.Px(5);
        int bw = t.Px(80);
        __label.SetBounds(pad, pad, Math.Max(0, Width - 2 * pad), rowH);
        __name.SetBounds(pad, 2 * pad + rowH, Math.Max(0, Width - 2 * pad), rowH);
        int by = Height - rowH - t.Px(18);
        __warning.SetBounds(pad, by, Math.Max(0, Width - 3 * pad - 2 * bw), rowH);
        __cancel.SetBounds(Width - pad - bw, by, bw, rowH);
        __ok.SetBounds(Width - 2 * pad - 2 * bw, by, bw, rowH);
        AcceptButton = __ok;
        CancelButton = __cancel;
        __name.SelectAll();
        __name.Focus();
    }

    private void Accept()
    {
        string? problem = __check(__name.Text);
        if (problem != null)
        {
            __warning.Text = problem;
            __name.Focus();
            return;
        }

        DialogResult = System.Forms.DialogResult.OK;
    }

    public string NameText => __name.Text;
    public string Warning => __warning.Text;
}

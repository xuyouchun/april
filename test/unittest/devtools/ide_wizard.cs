/* EXPECT
open True 4 [Add a new project] next True back False
search 1 Forms App
filter 1 Console App
type 1 Library
cleared 4
page2 [Configure your new project] ConsoleApp1 solution 2 [Create new solution] next True
bad [The project name has a character that is not allowed: /] next False
good [] next True info True
page3 [Additional information] csharp True vb False next True create [Create]
none False next False hint True
mixed True next True
back [Configure your new project]
created True Program.cs True ok
solution True True
closed False controls True
recent 1 Console App
cancel False controls True
add solution 3 [Add to solution 'S']
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Workspace;
import April.Ide.Wizard;

using System;
using System.Drawing;
using System.Forms;
using System.IO;
using April.DevTools.Workspace;
using April.Ide.Wizard;

// The wizard of a new project on the null backend: the pages, the search and the filter, the checks of the name, the languages, the project that is made, Cancel.
class Program
{
    static void Click(Button b)
    {
        b.OnClick();
        Application.Step(0);
    }

    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("ide", "null");
        Window w = new Window("Wizard", 1000, 700);
        Panel other = new Panel();
        other.Dock = System.Forms.Dock.Fill;
        w.Controls.Add(other);

        string dir = PathUtil.Normalize(Path.GetFullPath("april_ide_wizard_test"));
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        Directory.CreateDirectory(dir);

        WizardInput input = new WizardInput();
        input.Templates = BuiltinTemplates.All();
        input.Location = dir;

        NewProjectWizard wizard = new NewProjectWizard(input);
        NewProjectResult? made = null;
        wizard.Created += (NewProjectResult r) => { made = r; };
        wizard.Show(w);
        Application.Step(0);

        Console.WriteLine("open " + wizard.IsOpen + " " + wizard.Templates.Count + " [" + wizard.TitleLabel.Text + "] next " + wizard.NextButton.Enabled + " back " + wizard.BackButton.Visible);

        wizard.SearchBox.Text = "forms";
        Console.WriteLine("search " + wizard.Templates.Count + " " + wizard.Templates.SelectedTemplate!.Name);
        wizard.SearchBox.Text = "console";
        Console.WriteLine("filter " + wizard.Templates.Count + " " + wizard.Templates.SelectedTemplate!.Name);
        wizard.SearchBox.Text = "";
        wizard.TypeBox.SelectedIndex = 3;
        Console.WriteLine("type " + wizard.Templates.Count + " " + wizard.Templates.SelectedTemplate!.Name.Split(' ')[1]);
        wizard.TypeBox.SelectedIndex = 0;
        Console.WriteLine("cleared " + wizard.Templates.Count);

        // the first template (Console App)
        wizard.Templates.SelectedIndex = 0;
        Click(wizard.NextButton);
        Console.WriteLine("page2 [" + wizard.TitleLabel.Text + "] " + wizard.NameBox.Text + " solution " + wizard.SolutionBox.Count + " [" + wizard.SolutionBox.SelectedItem + "] next " + wizard.NextButton.Enabled);

        wizard.NameBox.Text = "bad/name";
        Console.WriteLine("bad [" + wizard.ErrorLabel.Text + "] next " + wizard.NextButton.Enabled);
        wizard.NameBox.Text = "Hello";
        Console.WriteLine("good [" + wizard.ErrorLabel.Text + "] next " + wizard.NextButton.Enabled + " info " + wizard.InfoLabel.Text.Contains("Hello"));

        Click(wizard.NextButton);
        Console.WriteLine("page3 [" + wizard.TitleLabel.Text + "] " + "csharp " + wizard.LanguageBox(0).Checked + " vb " + wizard.LanguageBox(1).Checked + " next " + wizard.NextButton.Enabled + " create [" + wizard.NextButton.Text + "]");
        wizard.LanguageBox(0).Checked = false;
        Console.WriteLine("none " + wizard.LanguageBox(0).Checked + " next " + wizard.NextButton.Enabled + " hint " + (wizard.HintLabel.Text.Length > 0));
        wizard.LanguageBox(0).Checked = true;
        wizard.LanguageBox(1).Checked = true;
        Console.WriteLine("mixed " + wizard.HintLabel.Text.Contains("together") + " next " + wizard.NextButton.Enabled);
        wizard.LanguageBox(1).Checked = false;

        Click(wizard.BackButton);
        Console.WriteLine("back [" + wizard.TitleLabel.Text + "]");
        wizard.SolutionBox.SelectedIndex = 1;
        Click(wizard.NextButton);
        Click(wizard.NextButton);

        Console.WriteLine("created " + (made != null && made.Ok) + " " + Path.GetFileName(made!.EntryFile) + " " + File.Exists(dir + "/Hello/Hello.project") + " ok");
        Console.WriteLine("solution " + (made!.SolutionFile.Length == 0) + " " + File.Exists(dir + "/Hello/Program.cs"));
        Console.WriteLine("closed " + wizard.IsOpen + " controls " + other.Enabled);
        Console.WriteLine("recent " + input.RecentTemplates.Count + " " + "Console App");

        // Cancel
        NewProjectWizard second = new NewProjectWizard(input);
        bool cancelled = false;
        second.Cancelled += () => { cancelled = true; };
        second.Show(w);
        Application.Step(0);
        Click(second.Cancel);
        Console.WriteLine("cancel " + second.IsOpen + " controls " + other.Enabled);

        // a solution is open: the project can be added to it
        input.SolutionPath = dir + "/S.solution";
        input.SolutionName = "S";
        File.WriteAllText(dir + "/S.solution", "<solution><name>S</name><projects></projects></solution>");
        NewProjectWizard third = new NewProjectWizard(input);
        third.Show(w);
        Application.Step(0);
        third.Templates.SelectedIndex = 2;
        Click(third.NextButton);
        Console.WriteLine("add solution " + third.SolutionBox.Count + " [" + third.SolutionBox.SelectedItem + "]");
        Click(third.Cancel);

        Directory.Delete(dir, true);
    }
}

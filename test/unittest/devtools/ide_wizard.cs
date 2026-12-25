/* EXPECT
open True 4 [Add a new project] next True back False
search 1 Forms App
filter 1 Console App
type 1 Library
cleared 4
page2 [Configure your new project] ConsoleApp1 solution 2 [Create new solution] next True
bad [The project name has a character that is not allowed: /] next False
good [] next True info True
create [Create] main 2 [C#] more True
page3 [Additional information] languages 10 on 10 create [Create] next True
back [Configure your new project]
created True Program.cs True ok
solution True True
languages True True False False
closed False controls True
recent 1 Console App
cancel False controls True
add solution 3 [Add to solution 'S']
big window bars False False
small window bars True True
icons True 6x4 True True
*/

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Workspace;
import April.Ide.Wizard;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using System.IO;
using April.DevTools.Languages;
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

        // page 2 makes the project (no page of languages): the language of the sources is a box, the small languages are all on, the page of options is optional
        Console.WriteLine("create [" + wizard.NextButton.Text + "] main " + wizard.MainBox.Count + " [" + wizard.MainBox.SelectedItem + "] more " + wizard.MoreButton.Visible);
        Click(wizard.MoreButton);
        int on = 0;
        for (int i = 0; i < wizard.LanguageCount; i++)
            if (wizard.LanguageBox(i).Checked)
                on++;

        Console.WriteLine("page3 [" + wizard.TitleLabel.Text + "] languages " + wizard.LanguageCount + " on " + on + " create [" + wizard.NextButton.Text + "] next " + wizard.NextButton.Enabled);
        wizard.LanguageBox(wizard.LanguageCount - 1).Checked = false;

        Click(wizard.BackButton);
        Console.WriteLine("back [" + wizard.TitleLabel.Text + "]");
        wizard.SolutionBox.SelectedIndex = 1;
        Click(wizard.NextButton);

        Console.WriteLine("created " + (made != null && made.Ok) + " " + Path.GetFileName(made!.EntryFile) + " " + File.Exists(dir + "/Hello/Hello.project") + " ok");
        Console.WriteLine("solution " + (made!.SolutionFile.Length == 0) + " " + File.Exists(dir + "/Hello/Program.cs"));
        string projectText = File.ReadAllText(dir + "/Hello/Hello.project");
        Console.WriteLine("languages " + projectText.Contains("<language>csharp</language>") + " " + projectText.Contains("<language>linq</language>") + " " + projectText.Contains("<language>dynamic</language>") + " " + projectText.Contains("science"));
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
        Console.WriteLine("big window bars " + third.HasVerticalBar + " " + third.HasHorizontalBar);
        Click(third.Cancel);

        // a window that is smaller than the dialog needs: the dialog has bars; the big one has none
        Window small = new Window("Small", 420, 300);
        NewProjectWizard fourth = new NewProjectWizard(input);
        fourth.Show(small);
        Application.Step(0);
        Console.WriteLine("small window bars " + fourth.HasVerticalBar + " " + fourth.HasHorizontalBar);
        Click(fourth.Cancel);

        // the icon of a template of Add New Item: its own image (PNG) when it has one, else null (the dialog draws the icon of the kind of file)
        ItemTemplate plain = new ItemTemplate("x", "X", "", "Code", "X.cs");
        ItemTemplate drawn = new ItemTemplate("x", "X", "", "Code", "X.cs");
        Bitmap bmp = new Bitmap(6, 4);
        drawn.Icon = Png.Encode(bmp);
        ItemTemplate broken = new ItemTemplate("x", "X", "", "Code", "X.cs");
        broken.Icon = new byte[] { 1, 2, 3 };
        Bitmap? image = ItemTemplateList.ImageOf(drawn);
        Console.WriteLine("icons " + (ItemTemplateList.ImageOf(plain) == null) + " " + (image != null ? image.Width + "x" + image.Height : "none") + " " + (ItemTemplateList.ImageOf(drawn) == image) + " " + (ItemTemplateList.ImageOf(broken) == null));

        Directory.Delete(dir, true);
    }
}

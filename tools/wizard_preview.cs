// Draws the wizard of a new project to PNG files (no OS window): the three pages.
//
//     april run tools/wizard_preview.cs <the apls of devtools> bin/lib/System.Drawing.apl bin/lib/System.Forms.apl -- out-prefix [dark] [error]

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Workspace;
import April.Ide.Wizard;

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Forms;
using April.DevTools.Workspace;
using April.Ide.Wizard;

class WizardPreview
{
    [EntryPoint]
    public static Int32 Main(String[] args)
    {
        String prefix = args[0];
        Boolean dark = args.Length > 1 && args[1] == "dark";
        Application.SetDarkMode(dark);
        Application.Initialize("wizardpreview", "null");
        Window w = new Window("April IDE", 1080, 700);

        WizardInput input = new WizardInput();
        input.Templates = BuiltinTemplates.All();
        input.Location = "C:/Work/src";
        input.RecentTemplates.Add("console");
        input.SolutionPath = "C:/Work/src/S/S.solution";
        input.SolutionName = "S";

        NewProjectWizard wizard = new NewProjectWizard(input);
        wizard.Show(w);
        Application.Step(0);
        Png.Save(w.BackBuffer, prefix + "-1.png");

        wizard.NextButton.OnClick();
        Application.Step(0);
        if (args.Length > 2)
            wizard.NameBox.Text = "bad/name";

        Application.Step(0);
        Png.Save(w.BackBuffer, prefix + "-2.png");

        if (args.Length <= 2)
        {
            wizard.NextButton.OnClick();
            Application.Step(0);
            wizard.LanguageBox(1).Checked = true;
            wizard.LanguageBox(3).Checked = true;
            Application.Step(0);
            Png.Save(w.BackBuffer, prefix + "-3.png");
        }

        return 0;
    }
}

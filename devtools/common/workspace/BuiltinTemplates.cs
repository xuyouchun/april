/*
 *  April.DevTools.Workspace.dll
 *
 *  BuiltinTemplates: the templates that the IDE has: Console App, Class Library, Forms App and an empty project. They have no sources: the language that the user chooses
 *  finishes the project (LanguageSupport.FinishProject) and writes the first one (Program.cs, Program.vb).
 */

using System;
using System.Collections;
using April.DevTools.Languages;

public static class BuiltinTemplates
{
    public static List<ProjectTemplate> All()
    {
        List<ProjectTemplate> r = new List<ProjectTemplate>();
        r.Add(Console());
        r.Add(Forms());
        r.Add(Library());
        r.Add(Empty());
        return r;
    }

    private static ProjectTemplate Console()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "console";
        t.Kind = ProjectKinds.Console;
        t.Name = "Console App";
        t.Description = "A project for creating a command-line application that writes to and reads from the console.";
        t.Type = "console";
        t.Icon = "console";
        t.Tags.Add("Console");
        return t;
    }

    private static ProjectTemplate Forms()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "forms";
        t.Kind = ProjectKinds.Forms;
        t.Name = "Forms App";
        t.Description = "A project for creating an application that has a window (System.Forms).";
        t.Type = "forms";
        t.Icon = "forms";
        t.Tags.Add("Windows");
        t.Tags.Add("Forms");
        t.Tags.Add("Desktop");
        t.Imports.Add("System.Forms");
        return t;
    }

    private static ProjectTemplate Library()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "library";
        t.Kind = ProjectKinds.Library;
        t.Name = "Class Library";
        t.Description = "A project for creating a library of classes that other projects use.";
        t.Type = "library";
        t.Icon = "library";
        t.Tags.Add("Library");
        return t;
    }

    private static ProjectTemplate Empty()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "empty";
        t.Kind = ProjectKinds.Empty;
        t.Name = "Empty Project";
        t.Description = "A project that has no files: the project file only.";
        t.Type = "console";
        t.Icon = "empty";
        t.Tags.Add("Empty");
        return t;
    }
}

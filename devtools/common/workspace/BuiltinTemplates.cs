/*
 *  April.DevTools.Workspace.dll
 *
 *  BuiltinTemplates: the templates that the IDE has: Console App, Class Library, Forms App and an empty project.
 */

using System;
using System.Collections;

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
        t.Name = "Console App";
        t.Description = "A project for creating a command-line application that writes to and reads from the console.";
        t.Type = "console";
        t.Icon = "console";
        t.Tags.Add("Console");
        t.Add("csharp", "Program.cs",
            "using System;\n\npublic static class Program\n{\n    [EntryPoint]\n    public static int Main(string[] args)\n    {\n        Console.WriteLine(\"Hello, April!\");\n        return 0;\n    }\n}\n");
        t.Add("vb", "Program.vb",
            "Imports Package System\nImports System\n\nModule Program\n    <EntryPoint>\n    Public Function Main(args As String()) As Integer\n        Console.WriteLine(\"Hello, April!\")\n        Return 0\n    End Function\nEnd Module\n");
        return t;
    }

    private static ProjectTemplate Forms()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "forms";
        t.Name = "Forms App";
        t.Description = "A project for creating an application that has a window (System.Forms).";
        t.Type = "forms";
        t.Icon = "forms";
        t.Tags.Add("Windows");
        t.Tags.Add("Forms");
        t.Tags.Add("Desktop");
        t.Imports.Add("System.Forms");
        t.Add("csharp", "Program.cs",
            "using System;\nusing System.Forms;\n\npublic static class Program\n{\n    [EntryPoint]\n    public static int Main(string[] args)\n    {\n        if (!Application.Initialize(\"$name$\"))\n        {\n            Console.WriteLine(\"$name$: cannot start (no window system)\");\n            return 1;\n        }\n\n"
            + "        Window window = new Window(\"$name$\", 800, 600);\n        Label hello = new Label(\"Hello, April!\");\n        hello.Dock = System.Forms.Dock.Top;\n        window.Controls.Add(hello);\n\n        Application.Run(window);\n        return 0;\n    }\n}\n");
        t.Add("vb", "Program.vb",
            "Imports Package System\nImports Package System.Forms\nImports System\nImports System.Forms\n\nModule Program\n    <EntryPoint>\n    Public Function Main(args As String()) As Integer\n        If Not Application.Initialize(\"$name$\") Then\n            Console.WriteLine(\"$name$: cannot start (no window system)\")\n            Return 1\n        End If\n\n"
            + "        Dim window As New Window(\"$name$\", 800, 600)\n        Dim hello As New Label(\"Hello, April!\")\n        hello.Dock = System.Forms.Dock.Top\n        window.Controls.Add(hello)\n\n        Application.Run(window)\n        Return 0\n    End Function\nEnd Module\n");
        return t;
    }

    private static ProjectTemplate Library()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "library";
        t.Name = "Class Library";
        t.Description = "A project for creating a library of classes that other projects use.";
        t.Type = "library";
        t.Icon = "library";
        t.Tags.Add("Library");
        t.Add("csharp", "Class1.cs",
            "using System;\n\npublic class Class1\n{\n    public string Greeting()\n    {\n        return \"Hello from $name$\";\n    }\n}\n");
        t.Add("vb", "Class1.vb",
            "Imports Package System\nImports System\n\nPublic Class Class1\n    Public Function Greeting() As String\n        Return \"Hello from $name$\"\n    End Function\nEnd Class\n");
        return t;
    }

    private static ProjectTemplate Empty()
    {
        ProjectTemplate t = new ProjectTemplate();
        t.Id = "empty";
        t.Name = "Empty Project";
        t.Description = "A project that has no files: the project file only.";
        t.Type = "console";
        t.Icon = "empty";
        t.Tags.Add("Empty");
        return t;
    }
}

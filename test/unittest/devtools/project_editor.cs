/* EXPECT
== folder
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

    </projects>

    <folders>
        <folder>
            <name>G1</name>
        </folder>
    </folders>
</solution>

== subfolder
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

    </projects>

    <folders>
        <folder>
            <name>G1</name>
            <folders>
                <folder>
                    <name>Inner</name>
                </folder>
            </folders>
        </folder>
    </folders>
</solution>

== project in folder
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

        <project>
            <path>b/B.project</path>
        </project>

    </projects>

    <folders>
        <folder>
            <name>G1</name>
            <folders>
                <folder>
                    <name>Inner</name>
                    <projects>
                        <project>
                            <path>b/B.project</path>
                        </project>
                    </projects>
                </folder>
            </folders>
        </folder>
    </folders>
</solution>

has True False
== renamed
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

        <project>
            <path>b/B.project</path>
        </project>

    </projects>

    <folders>
        <folder>
            <name>G1</name>
            <folders>
                <folder>
                    <name>Deep</name>
                    <projects>
                        <project>
                            <path>b/B.project</path>
                        </project>
                    </projects>
                </folder>
            </folders>
        </folder>
    </folders>
</solution>

== project removed
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

    </projects>

    <folders>
        <folder>
            <name>G1</name>
            <folders>
                <folder>
                    <name>Deep</name>
                    <projects>
                    </projects>
                </folder>
            </folders>
        </folder>
    </folders>
</solution>

== folders removed
<?xml version="1.0" ?>

<solution>

    <name>S</name>
    <projects>

        <!-- first -->
        <project>
            <path>a/A.project</path>
        </project>

    </projects>

</solution>

same True
== import
<project>

    <name>P</name>

    <type>library</type>

    <imports>
        <import>Lib.One</import>
    </imports>

    <languages>
        <language>c</language>
    </languages>

</project>

== imports
<project>

    <name>P</name>

    <type>library</type>

    <imports>
        <import>Lib.One</import>
        <import>System.Forms</import>
    </imports>

    <languages>
        <language>c</language>
    </languages>

</project>

== imports removed
<project>

    <name>P</name>

    <type>library</type>

    <languages>
        <language>c</language>
    </languages>

</project>

same True
== renamed
<project>

    <name>Q</name>

    <type>library</type>

    <languages>
        <language>c</language>
    </languages>

</project>
*/

import System;
import April.DevTools.Workspace;

using System;
using April.DevTools.Workspace;

// ProjectEditor: the text of solutions and projects is changed in place (comments and empty lines stay).
class Program
{
    static void Show(string title, string? text)
    {
        Console.WriteLine("== " + title);
        Console.WriteLine(text == null ? "(null)" : text);
    }

    [EntryPoint]
    public static void Main()
    {
        string sol = "<?xml version=\"1.0\" ?>\n\n<solution>\n\n    <name>S</name>\n    <projects>\n\n        <!-- first -->\n        <project>\n            <path>a/A.project</path>\n        </project>\n\n    </projects>\n\n</solution>\n";

        string? s1 = ProjectEditor.AddFolder(sol, "", "G1");
        Show("folder", s1);
        string? s2 = ProjectEditor.AddFolder(s1!, "G1", "Inner");
        Show("subfolder", s2);
        string? s3 = ProjectEditor.AddProject(s2!, "b/B.project", "G1/Inner");
        Show("project in folder", s3);
        Console.WriteLine("has " + ProjectEditor.HasFolder(s3!, "G1", "Inner") + " " + ProjectEditor.HasFolder(s3!, "", "Inner"));

        SolutionInfo info = new SolutionInfo();
        string? s4 = ProjectEditor.RenameFolder(s3!, "G1/Inner", "Deep");
        Show("renamed", s4);
        string? s5 = ProjectEditor.RemoveProject(s4!, "b/B.project");
        Show("project removed", s5);
        string? s6 = ProjectEditor.RemoveFolder(s5!, "G1/Deep");
        string? s7 = ProjectEditor.RemoveFolder(s6!, "G1");
        Show("folders removed", s7);
        Console.WriteLine("same " + (s7 == sol));

        string proj = "<project>\n\n    <name>P</name>\n\n    <type>library</type>\n\n    <languages>\n        <language>c</language>\n    </languages>\n\n</project>\n";
        string? p1 = ProjectEditor.AddImport(proj, "Lib.One");
        Show("import", p1);
        string? p2 = ProjectEditor.AddImport(p1!, "System.Forms");
        string? p3 = ProjectEditor.AddImport(p2!, "System.Forms");
        Show("imports", p3);
        string? p4 = ProjectEditor.RemoveImport(p3!, "Lib.One");
        string? p5 = ProjectEditor.RemoveImport(p4!, "System.Forms");
        Show("imports removed", p5);
        Console.WriteLine("same " + (p5 == proj));
        Show("renamed", ProjectEditor.RenameProject(proj, "Q"));
    }
}

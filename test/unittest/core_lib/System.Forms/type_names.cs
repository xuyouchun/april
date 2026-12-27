// The types of a library that is linked in the program (System.Forms) are found by their names: the full name has the assembly, Type.GetType reads "System.Forms.Dock"
// and "Button, System.Forms", and Assembly.GetLoaded lists the assemblies (the interpreter and the native programs have the tables).

/* EXPECT

System.Forms.Dock System.Forms.Button Dock
True True True True
True True
True True

*/

import System;
import System.Forms;

using System;
using System.Reflection;
using System.Forms;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(typeof(Dock).FullName + " " + typeof(Button).FullName + " " + typeof(Dock).NameInAssembly);
        Console.WriteLine((Type.GetType("System.Forms.Dock") == typeof(Dock)) + " " + (Type.GetType("Button, System.Forms") == typeof(Button)) + " " + (Type.GetType("System.Forms.Button") == typeof(Button)) + " " + (Type.GetType("Forms.Dock") == null));
        Console.WriteLine((Assembly.Find("System.Forms") != null) + " " + (Assembly.Find("System.Drawing") != null));
        Assembly? forms = Assembly.Find("System.Forms");
        Console.WriteLine((forms!.GetTypes().Length > 50) + " " + (forms.GetType("Dock") == typeof(Dock)));
    }
}

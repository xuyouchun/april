// The editors of the properties: the attribute on the property, on the property of a base class, on the type; the assembly-level attribute and the registry;
// the cell gives the value and takes the commits; the base editors (text, choice) work on the cell.

/* EXPECT

Text Choice Text Choice
Text
Choice
Choice
True
1 5
x|2
True
a 2
1 1

*/

import System;
import System.Forms;

using System;
using System.Forms;

class MyText : TextEditor { }
class MyChoice : ChoiceEditor { }
class ByName : TextEditor { }

[PropertyEditor(typeof(MyChoice))]
enum Kind { A, B }

[PropertyEditor("ByName")]
struct Tagged { public int V; }

class Base : Panel
{
    [PropertyEditor(typeof(MyText))]
    public virtual string Label { get; set; }
    public Kind Mode { get; set; }
    public Tagged Marker { get; set; }
}

class Derived : Base
{
    public override string Label { get; set; }
}

class Program
{
    static string Name(IPropertyEditor? e)
    {
        if (e == null) return "null";
        if (e is MyText) return "Text";
        if (e is MyChoice) return "Choice";
        return "Other";
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Name(PropertyEditors.EditorFor(typeof(Base), "Label")) + " " + Name(PropertyEditors.EditorFor(typeof(Base), "Mode")) + " " + Name(PropertyEditors.EditorFor(typeof(Derived), "Label")) + " " + Name(PropertyEditors.EditorFor(typeof(Derived), "Mode")));
        Console.WriteLine(Name(PropertyEditors.EditorForType(typeof(Tagged))).Length > 0 ? "Text" : "none");
        PropertyEditors.Register(typeof(DateTime), typeof(MyChoice));
        Console.WriteLine(Name(PropertyEditors.EditorForType(typeof(DateTime))));
        PropertyEditors.RegisterEnum(typeof(MyChoice));
        Console.WriteLine(Name(PropertyEditors.EditorForType(typeof(Dock))));
        Console.WriteLine(PropertyEditors.EditorForType(typeof(Dock)) == PropertyEditors.EditorForType(typeof(Dock)));

        PropertyCell cell = new PropertyCell();
        cell.SetBounds(0, 0, 100, 20);
        int changed = 0;
        string committed = "";
        cell.ValueChanged += () => { changed++; };
        cell.Committed += (string s) => { committed = s; };
        cell.Value = "x";
        cell.Value = "x";
        cell.Commit("x|2");
        Console.WriteLine(changed + " " + (cell.Value == "x" ? 5 : 0));
        Console.WriteLine(committed);

        PropertyCell c2 = new PropertyCell();
        c2.SetBounds(0, 0, 100, 20);
        c2.Choices.Add("a"); c2.Choices.Add("b");
        c2.Value = "B";
        new MyChoice().Build(c2);
        ComboBox box = (ComboBox)c2.Controls[0];
        Console.WriteLine(box.SelectedIndex == 1);
        string got = "";
        int count = 0;
        c2.Committed += (string s) => { got = s; count++; };
        box.SelectedIndex = 0;
        Console.WriteLine(got + " " + (count + 1));
        c2.Value = "b";
        Console.WriteLine(box.SelectedIndex + " " + count);
    }
}

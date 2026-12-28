/* EXPECT
listed Name Width Count Tag2
hidden none
text Name: The name.
group Name Names | Width Sizes | Count Properties
display Width Wide
readonly Name False | Width False | Count True | Locked True | Forced False
auto-from-base True
override-text Overrides the width.
modified Name False | Width False
modified-after True
numeric-default Ratio False
set-readonly False 1
set-ok True 8
*/

import System;
import System.Forms;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Forms;
using April.DevTools.Controls;

class Base
{
    [Property("The name.", Category = "Names", Default = "box")]
    public String Name { get; set; } = "box";

    [Property(Visible = false)]
    public Object Hidden { get; set; }

    [Property("The width.", Category = "Sizes", DisplayName = "Wide", Default = 10)]
    public virtual Int32 Width { get; set; } = 10;

    // no setter: read only by itself
    public Int32 Count => 3;

    [Property("Set by the system.", ReadOnly = ReadOnlyMode.Yes)]
    public Int32 Locked { get; set; } = 1;

    [Property("It has no setter, and it can be edited.", ReadOnly = ReadOnlyMode.No)]
    public Int32 Forced => 4;

    [Property("A ratio.", Default = 2)]
    public Double Ratio { get; set; } = 2.0;

    public Int32 Tag2 { get; set; }
}

class Derived : Base
{
    [Property("Overrides the width.")]
    public override Int32 Width { get; set; } = 10;
}

class Program
{
    static PropertyItem? Find(List<PropertyItem> items, String key)
    {
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == key)
                return items[i];

        return null;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("property-attribute", "null");

        Derived thing = new Derived();
        ObjectPropertySource source = new ObjectPropertySource(thing, "t");
        List<PropertyItem> items = source.GetItems();

        String listed = "";
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == "Name" || items[i].Key == "Width" || items[i].Key == "Count" || items[i].Key == "Speed" || items[i].Key == "Tag2")
                listed += " " + items[i].Key;
        Console.WriteLine("listed" + listed);
        Console.WriteLine("hidden " + (Find(items, "Hidden") == null ? "none" : "listed"));
        Console.WriteLine("text Name: " + Find(items, "Name")!.Description);
        Console.WriteLine("group Name " + Find(items, "Name")!.Group + " | Width " + Find(items, "Width")!.Group + " | Count " + Find(items, "Count")!.Group);
        Console.WriteLine("display Width " + Find(items, "Width")!.DisplayName);
        Console.WriteLine("readonly Name " + Find(items, "Name")!.ReadOnly + " | Width " + Find(items, "Width")!.ReadOnly + " | Count " + Find(items, "Count")!.ReadOnly
                          + " | Locked " + Find(items, "Locked")!.ReadOnly + " | Forced " + Find(items, "Forced")!.ReadOnly);
        Console.WriteLine("auto-from-base " + Find(items, "Count")!.ReadOnly);
        Console.WriteLine("override-text " + Find(items, "Width")!.Description);

        Console.WriteLine("modified Name " + Find(items, "Name")!.Modified + " | Width " + Find(items, "Width")!.Modified);
        thing.Width = 12;
        Console.WriteLine("modified-after " + Find(source.GetItems(), "Width")!.Modified);
        Console.WriteLine("numeric-default Ratio " + Find(items, "Ratio")!.Modified);

        Console.WriteLine("set-readonly " + source.Set(Find(items, "Locked")!, "5") + " " + thing.Locked);
        Console.WriteLine("set-ok " + source.Set(Find(items, "Width")!, "8") + " " + thing.Width);
    }
}

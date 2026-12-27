/* EXPECT
title Sample thing
items Name=Box Size=3 Ratio=1.5 Big=False Mode=Fast
events Changed
readonly False False False False False
set True 7
bad False 7
bool True True
mode True Slow
event-button ... Changed
grid rows 9
*/

import System;
import System.Forms;
import April.DevTools.Controls;

using System;
using System.Collections;
using System.Forms;
using April.DevTools.Controls;

enum Speed { Fast, Slow }

class Thing
{
    public String Name { get; set; } = "Box";
    public Int32 Size { get; set; } = 3;
    public Single Ratio { get; set; } = 1.5f;
    public Boolean Big { get; set; }
    public Speed Mode { get; set; } = Speed.Fast;
    public Int32 Computed => 42;
    public event Action Changed;
}

// The property editor of the IDE takes any object: the properties of its type and the ones above, and its events.
class Program
{
    static PropertyItem Find(List<PropertyItem> items, String key)
    {
        for (Int32 i = 0; i < items.Count; i++)
            if (items[i].Key == key)
                return items[i];

        return null!;
    }

    [EntryPoint]
    public static void Main()
    {
        Theme.UseBuiltinFont = true;
        Application.SetDarkMode(false);
        Application.Initialize("object-properties", "null");

        Thing thing = new Thing();
        ObjectPropertySource source = PropertyHub.ShowObject(thing, "Sample thing");
        Console.WriteLine("title " + source.Title);
        List<PropertyItem> items = source.GetItems();
        String text = "";
        String events = "";
        for (Int32 i = 0; i < items.Count; i++)
        {
            if (items[i].Group == "Events")
                events += items[i].Key;
            else if (items[i].Key != "Computed")
                text += (text.Length > 0 ? " " : "") + items[i].Key + "=" + items[i].Value;
        }

        Console.WriteLine("items " + text);
        Console.WriteLine("events " + events);
        Console.WriteLine("readonly " + Find(items, "Name").ReadOnly + " " + Find(items, "Size").ReadOnly + " " + Find(items, "Ratio").ReadOnly + " " + Find(items, "Big").ReadOnly + " " + Find(items, "Mode").ReadOnly);

        Console.WriteLine("set " + source.Set(Find(items, "Size"), "7") + " " + thing.Size);
        Console.WriteLine("bad " + source.Set(Find(items, "Size"), "x") + " " + thing.Size);
        Console.WriteLine("bool " + source.Set(Find(items, "Big"), "True") + " " + thing.Big);
        Console.WriteLine("mode " + source.Set(Find(items, "Mode"), "Slow") + " " + thing.Mode);

        Int32 activated = 0;
        String which = "";
        source.EventActivated += (String name) => { which = name; };
        PropertyItem ev = Find(source.GetItems(), "Changed");
        source.Invoke(ev);
        Console.WriteLine("event-button " + ev.Button + " " + which);

        PropertyGrid grid = new PropertyGrid();
        grid.SetBounds(0, 0, 300, 300);
        Console.WriteLine("grid rows " + grid.RowCount);
    }
}

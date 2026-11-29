// The items of an array initializer are converted to the type of the elements: by the operator of the user (new Node[] { 1, "a" }), and the type
// of the elements is the one of the array that the variable or the field is ({ "a", null } of a Node?[]).

/* EXPECT

True 2 True
3 1 s b 2
two 2 2 x

*/

import System;

using System;

class Node
{
    public String Text = "";

    public static implicit operator Node(Int32 value)
    {
        Node n = new Node();
        n.Text = "i" + value;
        return n;
    }

    public static implicit operator Node(String? value)
    {
        Node n = new Node();
        n.Text = value == null ? "null" : "s" + value;
        return n;
    }
}

class Holder
{
    public Node[] Items = { "x", 2 };
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Node?[] items = { "a", null, 3 };
        Console.WriteLine((items[0].Text == "sa") + " " + items[2].Text.Length + " " + (items[1] == null));
        Int64[] longs = { 1, 2, 3 };
        Double[] doubles = { 1, 2.5 };
        Object[] objects = { 1, "s", null };
        String[] strings = { "a", "b" };
        Console.WriteLine(longs[2] + " " + doubles[0] + " " + objects[1] + " " + strings[1] + " " + new Holder().Items[1].Text.Length);

        Node[] made = new Node[] { 1, "two" };
        Console.WriteLine(made[1].Text.Substring(1) + " " + made[0].Text.Length + " " + new Holder().Items[1].Text.Substring(1) + " " + new Holder().Items[0].Text.Substring(1));
    }
}

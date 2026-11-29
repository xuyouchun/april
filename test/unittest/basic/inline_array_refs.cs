// Inline arrays of references: strings, objects, structs that have references. The collector finds them in the objects, in the
// local variables (an inline array is the only owner of what it holds), and in the arrays that are the items of other inline arrays.

/* EXPECT

locals 0
tree 341
slots slot2 n406_0 22 5

*/

import System;
using System;

class Node
{
    public String Name;
    public Node Kids[4];
}

struct Slot { public String Text; public Node Link; public Int32 N; }

class Holder { public Slot Slots[3]; }

class Program
{
    static Int32 Count(Node n)
    {
        Int32 c = 1;
        for (Int32 i = 0; i < n.Kids.Length; i++)
            if (n.Kids[i] != null)
                c += Count(n.Kids[i]);

        return c;
    }

    static Node Build(Int32 depth, Int32 seed)
    {
        Node n = new Node();
        n.Name = "n" + seed + "_" + depth;
        if (depth > 0)
        {
            for (Int32 i = 0; i < 4; i++)
                n.Kids[i] = Build(depth - 1, seed * 4 + i);
        }

        return n;
    }

    [EntryPoint]
    public static void Main()
    {
        // 1. A local inline array is the only owner of fresh strings and objects.
        Int32 bad = 0;
        for (Int32 k = 0; k < 200; k++)
        {
            String loc[4];
            Node held[2];
            loc[k % 4] = "keep" + k;
            held[k % 2] = Build(1, k);
            GC.Collect();
            if (loc[k % 4] != "keep" + k) bad++;
            if (held[k % 2].Kids[3].Name != "n" + (k * 4 + 3) + "_0") bad++;
        }

        Console.WriteLine("locals " + bad);

        // 2. A tree whose children are in inline arrays of the objects, collected while it is built.
        Node root = Build(4, 1);
        GC.Collect();
        Console.WriteLine("tree " + Count(root));

        // 3. Structs with references in an inline array of an object.
        Holder h = new Holder();
        for (Int32 i = 0; i < 3; i++)
        {
            h.Slots[i].Text = "slot" + i;
            h.Slots[i].Link = Build(1, 100 + i);
            h.Slots[i].N = i * 11;
        }

        for (Int32 r = 0; r < 5; r++)
        {
            Build(3, r);
            GC.Collect();
        }

        Console.WriteLine("slots " + h.Slots[2].Text + " " + h.Slots[1].Link.Kids[2].Name + " " + h.Slots[2].N + " " + Count(h.Slots[0].Link));
    }
}

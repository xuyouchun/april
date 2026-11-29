// Inline arrays of references that are initialized, spans over them, and items that are structs with a reference.

/* EXPECT

7 leaf2 b kid1
p q - tail 
left 7 True

*/

import System;
using System;

class Node
{
    public String Name;
    public Node Kids[3];
    public String Tags[2] = { "a", "b" };
    public Int32 Value;
}

struct Pair { public String Left; public Int32 N; }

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

    [EntryPoint]
    public static void Main()
    {
        Node root = new Node();
        root.Name = "root";
        for (Int32 i = 0; i < 3; i++)
        {
            Node kid = new Node();
            kid.Name = "kid" + i;
            kid.Kids[i % 3] = new Node();
            kid.Kids[i % 3].Name = "leaf" + i;
            root.Kids[i] = kid;
        }

        for (Int32 k = 0; k < 20; k++)
        {
            String junk[8];
            junk[k % 8] = "x" + k;
            Node trash = new Node();
            trash.Tags[1] = "t" + k;
            GC.Collect();
        }

        GC.Collect();
        Console.WriteLine(Count(root) + " " + root.Kids[2].Kids[2].Name + " " + root.Tags[1] + " " + root.Kids[1].Name);

        String names[4] = { "p", "q" };
        Span<String> sp = names.AsSpan();
        sp[3] = "tail";
        GC.Collect();
        foreach (String s in names)
            Console.Write((s == null? "-" : s) + " ");
        Console.WriteLine();

        Pair pairs[2];
        pairs[1].Left = "left";
        pairs[1].N = 7;
        GC.Collect();
        Console.WriteLine(pairs[1].Left + " " + pairs[1].N + " " + (pairs[0].Left == null));
    }
}

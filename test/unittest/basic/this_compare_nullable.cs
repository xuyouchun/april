// this is compared with a member that may be null: node.Parent != this (the type of this was not an object for the operator).

/* EXPECT

True False True
True False

*/

import System;

using System;

class Node
{
    public Node? Parent;

    public Boolean IsChildOf(Node other) => Parent == other;

    public Boolean Owns(Node child) => child.Parent == this;

    public Boolean NotOwns(Node child) => child.Parent != this;

    public Boolean Same(Node other) => this == other;

    public Boolean Differs(Node other) => other != this;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Node a = new Node();
        Node b = new Node();
        b.Parent = a;

        Console.WriteLine(a.Owns(b) + " " + b.Owns(a) + " " + a.NotOwns(a));
        Console.WriteLine(a.Same(a) + " " + a.Same(b));
    }
}

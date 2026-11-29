// base.Property in a property that overrides it calls the property of the base class (it was a call of the override: a stack overflow).

/* EXPECT

b+a-text
B+A
set B(5)
log 5 5

*/

import System;

using System;

class A
{
    public String Log = "";
    public Int32 Stored;

    public virtual String Name { get { return "A"; } set { } }

    public virtual String Text => "a-text";

    public virtual Int32 Value
    {
        get { return Stored; }
        set { Stored = value; Log += "A" + value; }
    }
}

class B : A
{
    public override String Name { get { return "B+" + base.Name; } set { } }

    public override String Text => "b+" + base.Text;

    public override Int32 Value
    {
        get { return base.Value; }
        set { base.Value = value; Log = "B(" + value + ")"; }
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        B b = new B();
        Console.WriteLine(b.Text);
        Console.WriteLine(b.Name);
        b.Value = 5;
        Console.WriteLine("set " + b.Log);
        Console.WriteLine("log " + b.Value + " " + b.Stored);
    }
}

// An event of a base class is subscribed by its simple name in the derived class (E += H;), as this.E += H; is.

/* EXPECT
H1
H2
H1
*/

import System;

using System;

class Base
{
    public event Action E;

    public void Fire()
    {
        if (E != null)
            E();
    }
}

class Derived : Base
{
    void H1() { Console.WriteLine("H1"); }
    void H2() { Console.WriteLine("H2"); }

    public void Sub()
    {
        E += H1;
        E += H2;
    }

    public void Unsub()
    {
        E -= H2;
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Derived d = new Derived();
        d.Sub();
        d.Fire();
        d.Unsub();
        d.Fire();
    }
}

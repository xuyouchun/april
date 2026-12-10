// Delegates of any kind: += -= + - == != null, ?.Invoke(), and the events with their own add / remove.

/* EXPECT

null
a1
a1
a1
b1
1
True
False
True
-
ev1
ev2
2

*/

import System;

using System;
using language csharp;

class Button
{
    private Action __handlers;
    public Int32 AddCount;

    public event Action Click
    {
        add { __handlers += value; AddCount++; }
        remove { __handlers -= value; }
    }

    public void Fire()
    {
        __handlers?.Invoke();
    }
}

class Program
{
    static void A() { Console.WriteLine("a1"); }
    static void B() { Console.WriteLine("b1"); }

    [EntryPoint]
    public static void Main()
    {
        Action d = null;
        Console.WriteLine(d == null? "null" : "not null");

        d += A;
        d();
        d?.Invoke();

        d += B;
        d();

        Action e = A + B;
        Func<Int32> f = () => 1;
        Console.WriteLine(f());
        Console.WriteLine(e != null);

        d -= A;
        d -= B;
        Console.WriteLine(d != null);
        Console.WriteLine(d == null);
        d?.Invoke();
        Console.WriteLine("-");

        Button button = new Button();
        button.Click += () => Console.WriteLine("ev1");
        button.Click += () => Console.WriteLine("ev2");
        button.Fire();

        Console.WriteLine(button.AddCount);
    }
}

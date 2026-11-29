// The functions of any object are in System.Utilities.ObjectUtility, not in Object: ReferenceEquals is a static function; Equals, HashOf,
// Format and ToString are extension methods (a method that the type of the variable has is the one that is called).

/* EXPECT

True False True
True True
True False True
Plain ,
7 3.50 [5]
True a
True

*/

import System;

using System;
using System.Utilities;

class Plain { }

class Named : IStringable
{
    public String ToString() => "named";
}

class Key : IEquality
{
    public Int32 K;
    public Key(Int32 k) { K = k; }
    public Boolean Equals(Object? other) => other is Key && ((Key)other).K == K;
    public Int32 GetHashCode() => K;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Plain a = new Plain();
        Plain b = new Plain();
        Console.WriteLine(ObjectUtility.ReferenceEquals(a, a) + " " + ObjectUtility.ReferenceEquals(a, b) + " " + ObjectUtility.ReferenceEquals(null, null));

        Object? none = null;
        Console.WriteLine(none.Equals(null) + " " + new Key(4).Equals(new Key(4)));
        Object ka = new Key(5);
        Object kb = new Key(6);
        Console.WriteLine(ka.Equals(new Key(5)) + " " + ka.Equals(kb) + " " + (ka.HashOf() == 5));

        Object plain = a;
        Console.WriteLine(plain.ToString() + " " + none.ToString() + ",");

        Object seven = 7;
        Object num = 3.5;
        Console.WriteLine(seven.HashOf() + " " + num.Format("F2") + " [" + new Named().ToString().Length + "]");

        Object text = "a";
        Console.WriteLine((text.HashOf() == "a".HashOf()) + " " + text.Format(null));
        Console.WriteLine(ObjectUtility.ToString(new Named()) == "named");
    }
}

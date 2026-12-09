// Records that derive from records: the equality is by type and by the values of all the properties, the text has the properties of the base.

/* EXPECT

Student { Name = ann, Age = 20, School = MIT }
True
False
True
False
False
ann 20
Person { Name = ann, Age = 20 }
True
7

*/

import System;

using System;
using language modern; using language csharp;

record Person(String Name, Int32 Age);

record Student(String Name, Int32 Age, String School) : Person(Name, Age);

record Tagged(Int32 Id) : System.IComparable<Tagged>
{
    public Int32 CompareTo(Tagged other) => Id - other.Id;
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Student a = new Student("ann", 20, "MIT");
        Student b = new Student("ann", 20, "MIT");
        Student c = new Student("ann", 20, "CMU");
        Console.WriteLine(a);
        Console.WriteLine(a == b);
        Console.WriteLine(a == c);

        Person p = a;
        Console.WriteLine(p.Equals((Object)b));
        Console.WriteLine(p.Equals((Object)c));
        Console.WriteLine(new Person("ann", 20).Equals(a));

        Console.WriteLine(a.Name + " " + a.Age);
        Console.WriteLine(new Person("ann", 20));
        Console.WriteLine(new Person("ann", 20) == new Person("ann", 20));
        Console.WriteLine(new Tagged(10).CompareTo(new Tagged(3)));
    }
}

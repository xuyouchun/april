// The variance of a delegate is that of the interfaces too: a delegate of a list of dogs is a delegate of a sequence of animals.

/* EXPECT

2
dog

*/

import System;

using System;
using System.Collections;

class Animal { public virtual String Name() { return "animal"; } }
class Dog : Animal { public override String Name() { return "dog"; } }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Func<IEnumerable<Dog>> dogs = () => { List<Dog> l = new List<Dog>(); l.Add(new Dog()); l.Add(new Dog()); return l; };
        Func<IEnumerable<Animal>> animals = dogs;
        Int32 n = 0;
        String name = "";
        foreach (Animal a in animals()) { n++; name = a.Name(); }
        Console.WriteLine(n);
        Console.WriteLine(name);
    }
}

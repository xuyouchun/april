/* EXPECT_ERROR cannot implicitly convert type */
import System;
using System;
using language csharp;

class Animal { }
class Dog : Animal { }

class Program
{
    [EntryPoint]
    public static void Main()
    {
        // The return type is out: a Func<Animal> is not a Func<Dog>.
        Func<Animal> animals = () => new Animal();
        Func<Dog> dogs = animals;
    }
}

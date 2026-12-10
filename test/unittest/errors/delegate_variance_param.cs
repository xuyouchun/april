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
        // The param is in: an Action<Dog> is not an Action<Animal>.
        Action<Dog> on_dog = (Dog d) => { };
        Action<Animal> on_animal = on_dog;
    }
}

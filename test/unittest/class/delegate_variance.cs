// Delegate<out TReturn, in TArgs ...>: a delegate is used as another one when its return type is a type that the other one returns (or a sub type),
// and the types of its params are those that the other one takes (or super types). The types are references.

/* EXPECT

fish
animal
dog
cat
cat
x y
7

*/

import System;

using System;

class Animal { public virtual String Name() { return "animal"; } }
class Dog : Animal { public override String Name() { return "dog"; } }
class Cat : Animal { public override String Name() { return "cat"; } }

class Program
{
    static Animal MakeAnimal() { return new Animal(); }
    static Dog MakeDog() { return new Dog(); }
    static String Describe(Animal a) { return a.Name(); }

    static Animal Call(Func<Animal> f) { return f(); }

    static Delegate<Animal, Animal> Pick() { return (Animal a) => a; }

    class Holder { public Func<Animal> Maker; }

    [EntryPoint]
    public static void Main()
    {
        // The return type is out: Func<Dog> is a Func<Animal>.
        Func<Dog> dogs = MakeDog;
        Func<Animal> animals = dogs;
        Console.WriteLine("fish");
        Console.WriteLine(MakeAnimal().Name());
        Console.WriteLine(animals().Name());

        // It is passed as an argument, and it is a field.
        Console.WriteLine(Call(MakeDog).Name() == "dog"? "cat" : "no");
        Holder h = new Holder();
        Func<Cat> cats = () => new Cat();
        h.Maker = cats;
        Console.WriteLine(h.Maker().Name());

        // The type of a param is in: an Action<Animal> is an Action<Dog>, a Func<Animal, String> takes a Dog.
        Func<String, Animal> describe = Describe;
        Func<String, Dog> describe_dog = describe;
        Console.WriteLine(describe_dog(new Dog()) == "dog"? "x y" : "no");

        // Both of them.
        Func<Animal, Animal> any = (Animal a) => a;
        Func<Animal, Dog> narrow = any;
        Console.WriteLine(narrow(new Dog()).Name() == "dog"? 7 : 0);
    }
}

// The params of the host of a definition: inside the host they are the same (`where Rule<K>` with `K : T`), outside it the host's arguments come first
// (`where Outer<A>.Rule<B>`).

/* EXPECT

hi
ok

*/

import System;

using System;

class Base { public String Hi() { return "hi"; } }
class Derived : Base { }

class Outer<T>
{
    public static Void Rule<K>() where K : T { }

    public class Nest<K> where Rule<K>
    {
        public K Item;
    }
}

class User<A, B> where Outer<A>.Rule<B>
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Outer<Base>.Nest<Derived> n = new Outer<Base>.Nest<Derived>();
        n.Item = new Derived();
        Console.WriteLine(n.Item.Hi());
        User<Base, Derived> u = new User<Base, Derived>();
        Console.WriteLine("ok");
    }
}

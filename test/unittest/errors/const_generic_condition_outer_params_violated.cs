/* EXPECT_ERROR cannot be used as type parameter */

import System;

using System;

class Base { }
class Derived : Base { }

class Outer<T>
{
    public static Void Rule<K>() where K : T { }
}

class User<A, B> where Outer<A>.Rule<B>
{
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        User<Derived, Base> u = new User<Derived, Base>();
    }
}

// The language extensions: extension(String s) { members } gives the methods and the properties of the block to the type of the receiver. A method is a
// static method of the class with (this String s) as its first parameter, a property that has a getter only is the method get_Name(this ...) that x.Name calls
// when the type of x has no member Name. The generic parameters and the constraints of the block are those of each member.

/* EXPECT

blank True False
len 5
twice abab
repeat x-x-x
chain 6
list first 10
list last 30
count of 2
sum 60
sum of ints 6
pair 3 4
property in a call 10
property in an expression 8
own generic 3
inside the class 4
size 3
strings a 2

*/

import System;

using System;
using System.Collections;
using language extensions;
using language csharp;

public static class StringExt
{
    extension(String s)
    {
        public Boolean IsBlank() => s.Length == 0;

        public Int32 Len => s.Length;

        public String Twice() { return s + s; }

        public String Repeat(Int32 count, String separator)
        {
            String result = s;
            for (Int32 k = 1; k < count; k++)
                result = result + separator + s;

            return result;
        }
    }

    public static Int32 UseInside(String s) => s.Len;
}

public static class ListExt
{
    extension<T>(List<T> list)
    {
        public T First() => list[0];

        public T Last => list[list.Count - 1];

        public Int32 CountOf(Func<Boolean, T> match)
        {
            Int32 n = 0;
            for (Int32 k = 0; k < list.Count; k++)
            {
                if (match(list[k]))
                    n++;
            }

            return n;
        }

        public R Pick<R>(Func<R, T> f) => f(list[0]);
    }

    extension<T>(List<T> list) where T : struct
    {
        public Int32 Size => list.Count;
    }
}

public static class IntExt
{
    extension(Int32 value)
    {
        public Int32 Doubled => value * 2;

        public Int32 Plus(Int32 other) => value + other;
    }

    extension(Int32[] values)
    {
        public Int32 Sum()
        {
            Int32 total = 0;
            for (Int32 k = 0; k < values.Length; k++)
                total += values[k];

            return total;
        }
    }
}

class Program
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("blank " + "".IsBlank() + " " + "a".IsBlank());
        Console.WriteLine("len " + "hello".Len);
        Console.WriteLine("twice " + "ab".Twice());
        Console.WriteLine("repeat " + "x".Repeat(3, "-"));
        Console.WriteLine("chain " + "abc".Twice().Len);

        List<Int32> list = new List<Int32>();
        list.Add(10);
        list.Add(20);
        list.Add(30);
        Console.WriteLine("list first " + list.First());
        Console.WriteLine("list last " + list.Last);

        List<Int32> pairs = new List<Int32>();
        pairs.Add(2);
        pairs.Add(2);
        pairs.Add(5);
        Console.WriteLine("count of " + pairs.CountOf(x => x == 2));

        Int32[] values = new Int32[] { 10, 20, 30 };
        Console.WriteLine("sum " + values.Sum());
        Console.WriteLine("sum of ints " + new Int32[] { 1, 2, 3 }.Sum());

        Console.WriteLine("pair " + 3.Plus(0) + " " + 3.Plus(1));
        Console.WriteLine("property in a call " + Math.Abs(5.Doubled));
        Console.WriteLine("property in an expression " + (3.Doubled + 2));
        Console.WriteLine("own generic " + list.Pick<Int32, Int32>(x => x - 7));
        Console.WriteLine("inside the class " + StringExt.UseInside("four"));
        Console.WriteLine("size " + list.Size);

        List<String> names = new List<String>();
        names.Add("a");
        names.Add("b");
        Console.WriteLine("strings " + names.First() + " " + names.CountOf(x => x.Length == 1));
    }
}

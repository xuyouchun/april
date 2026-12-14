<!-- test: import System; using System; using language extensions; using language csharp; using System.Collections; -->

# The language extensions {#summary}

`extensions` (the alias is `ext`) adds the extension blocks of C# 14 to C#: a block `extension(String s) { ... }` in a static class holds methods and properties that belong to the type of the receiver `s`, and they are called as if the type had them: `"abc".Twice()`, `"abc".Len`. The compiler makes the methods static methods of the class with the receiver as the first parameter (`this String s`); a property becomes the method `get_Len`, which the compiler calls for `x.Len`.

Names: `extensions` (the name), `ext` (the alias), `System.Compiler.Languages.Extensions` (the full name); the package is `modern`. Read this document with `april lang document extensions`, one part of it with `april lang document extensions --section limits`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Put the block in a static class. The receiver is written like a parameter, and its name is the variable that the members use for the value. A block must be in a top-level static class of the file (see the limits); the examples of this document use these classes, which are top-level types of the program that runs them:

```types
public static class StringExt
{
    extension(String s)
    {
        public Boolean IsBlank() => s.Length == 0;
        public String Twice() { return s + s; }
        public Int32 Len => s.Length;
    }
}
```

```csharp
Console.WriteLine("".IsBlank() + " " + "a".IsBlank());
Console.WriteLine("ab".Twice());
Console.WriteLine("hello".Len);
```
```output
True False
abab
5
```

## Syntax {#syntax}

```text
extension [ < T, ... > ] ( Type name ) [ where T : constraint ... ]
{
    member*
}
```

`extension` is a contextual word: it starts a block where a member of a class can start, and is a name everywhere else. The block is a member of a static class; the receiver, the generic parameters, the constraints and the members are those of C#.

A method of the block becomes an extension method: `public T M(args)` becomes `public static T M(this Receiver name, args)`. A property that has a getter only, `public T P => ...;` or `public T P { get { ... } }`, becomes the method `get_P`; `x.P` calls it when the type of `x` has no member `P` (a member of the type wins over the extension, as it does for methods).

The generic parameters and the constraints of the block are those of each member, so a method can also have generic parameters of its own (the ones of the block come first when the type arguments are written):

```types
public static class ListExt
{
    extension<T>(List<T> list)
    {
        public T First() => list[0];
        public T Last => list[list.Count - 1];
        public R Pick<R>(Func<R, T> f) => f(list[0]);
    }

    extension<T>(List<T> list) where T : struct
    {
        public Int32 Size => list.Count;
    }
}
```

```csharp
List<Int32> list = new List<Int32>();
list.Add(10);
list.Add(20);
list.Add(30);
Console.WriteLine(list.First() + " " + list.Last + " " + list.Size);
Console.WriteLine(list.Pick<Int32, Int32>(x => x - 7));
```
```output
10 30 3
3
```

The receiver can be a value type, an array or a generic type:

```types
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
```

```csharp
Console.WriteLine(3.Doubled + 2);
Console.WriteLine(3.Plus(4));
Console.WriteLine(new Int32[] { 1, 2, 3 }.Sum());
```
```output
8
7
6
```

## The host {#host}

C# reads `extension(...) { }` as a constructor, so the language must come before `csharp` in the file:

```text
using language extensions;
using language csharp;
```

The language fills the public rule `$member` (a member of a type: `$ext_decl`), and uses `$parameter`, `$generic_parameters`, `$generic_constraint_list` and `$member` of C# for the parts of the block. The members of the block are put in the static class that holds it. The extensions are found as ordinary extension methods are, in the top-level static classes of the namespaces that are used (`using`), so a library that has them is used with `using Namespace;`. The class itself can use them too (`Inside` below calls `s.Words`).

## Examples {#examples}

Extensions chain, and can call each other inside their class:

```types
public static class TextExt
{
    extension(String s)
    {
        public String Repeat(Int32 count, String separator)
        {
            String result = s;
            for (Int32 k = 1; k < count; k++)
                result = result + separator + s;

            return result;
        }

        public Int32 Words => s.Split(' ').Length;
    }

    public static Int32 Inside(String s) => s.Words;
}
```

```csharp
Console.WriteLine("x".Repeat(3, "-"));
Console.WriteLine("abc".Repeat(2, "").Words);
Console.WriteLine(TextExt.Inside("one two three"));
Console.WriteLine("ab".Repeat(2, "+").Repeat(2, "|"));
```
```output
x-x-x
1
3
ab+ab|ab+ab
```

A method that takes a delegate, on a generic receiver:

```types
public static class CountExt
{
    extension<T>(List<T> list)
    {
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
    }
}
```

```csharp
List<Int32> a = new List<Int32>();
a.Add(2); a.Add(2); a.Add(5);
List<String> b = new List<String>();
b.Add("a"); b.Add("bb");
Console.WriteLine(a.CountOf(x => x == 2));
Console.WriteLine(b.CountOf(x => x.Length == 1));
```
```output
2
1
```

A member of the type wins over the extension: `"abc".Length` is the property of `String`, whatever a block says.

```csharp
String s = "abc";
Console.WriteLine(s.Length + " " + s.Len + " " + s.Twice().Len);
```
```output
3 3 6
```

## Errors {#errors}

A property that no static class has gives the usual error of a missing member:

```text
Console.WriteLine("abc".Missing);
error AP3206: member "Missing" is not defined in type "System.String"
```

What a block does not support is an error AP3233:

```text
public Int32 Len { get => s.Length; set { } }
error AP3233: a setter is not supported in an extension block: the property of an extension block has a getter only

public static String Make() => "x";
error AP3233: a static member is not supported in an extension block: the members of the block are those of the receiver
```

A block that is not in a top-level static class (for example in a plain class) gives the error of extension methods:

```text
error AP2313: an extension method must be a static method of a static class that is not generic
```

## Limits {#limits}

- Not supported (AP3233): a static member of the block, a setter, an indexer, a property that has an initial value or no body, a field, an event, a nested type, a generic parameter that is a constant, a condition on values in the constraints.
- `x?.P` is not the call of a property (the member of a nullable receiver): it gives AP3206.
- The extensions are found only in top-level static classes. A static class nested in another class is not searched: even `this` extension methods written in the classic way are not found there (AP3207), so the classes of this document are declared at the top of the file.
- The block must be in a static class that is not generic.

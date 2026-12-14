<!-- test: import System; using System; using language records; using language csharp; -->
# The language records {#summary}

`records` (alias `rec`) is the language of the declarations that are made from their parameters: `record Point(Int32 X, Int32 Y);` is a class that has the properties `X` and `Y`, a constructor, `Deconstruct`, `Equals`, `GetHashCode`, `ToString`, `==` and `!=`, and it can be copied with `with`. A `record struct` is the same for a struct. The language also reads a `class` or a `struct` that has parameters after its name (a primary constructor). It makes the nodes of the class itself; the parts that you write (modifiers, types, values, members) are read by the language of the file (C#).

Names: `records` (the name), `rec` (the alias), `System.Compiler.Languages.Records` (the full name). Read this document with `april lang document records`, one part of it with `april lang document records --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

A record is a type declaration, so it is a member of the program, not a statement. The declarations of this document are in blocks `members`; the examples are the bodies of methods that use them.

```members
public record class Point(Int32 X, Int32 Y);
```

```csharp
Point p = new Point(1, 2);
Console.WriteLine(p);
Console.WriteLine(p.X + p.Y);
Console.WriteLine(p == new Point(1, 2));
```
```output
Point { X = 1, Y = 2 }
3
True
```

## Syntax {#syntax}

```text
[attributes] [modifiers] record [class | struct] Name [<T, ...>] [(parameters)] [: Base(arguments), Interface, ...] [where ...] ;
[attributes] [modifiers] record [class | struct] Name [<T, ...>] [(parameters)] [: ...] [where ...] { members }
[attributes] [modifiers] class  Name [<T, ...>] (parameters) [: ...] { members }
[attributes] [modifiers] struct Name [<T, ...>] (parameters) [: ...] { members }
```

`record` is a contextual word: it is a name everywhere else. `record Name(...)` is a class; `record class` is the same; `record struct` is a struct, and `readonly record struct` has `get` and `init` only. A parameter is `Type Name` or `Type Name = value`.

| The record has | When |
|---|---|
| a property `public T P { get; init; }` for each parameter (`get; set;` in a `record struct` that is not readonly) | not made when the body declares a member of that name |
| the constructor `Name(T P, ...)`, the values of the parameters are kept | when there are parameters |
| `Deconstruct(out T P, ...)` | when there are parameters |
| `Equals(Name)`, `Equals(Object?)`, `GetHashCode()`, `ToString()`, `==`, `!=` | the ones that the body declares are not made |
| `with` copy | `record with { P = 1 }` |

`ToString` is `Name { P = 1, Q = 2 }`; a record that has no parameters is `Name { }`. Two records are equal when they have the same type and the same values.

`class` or `struct` with parameters is a type with a primary constructor: the parameters are visible in the whole body, and they are not properties.

## Using it with C# and the other languages {#host}

The language starts a declaration at three places: an item of a namespace, an item of the file and a member of a type (the public rules `$namespace_item`, `$declaration` and `$member`, which it extends with `$rec_decl`). The types, the values of the parameters, the arguments of the base and the members of the body are the public rules `$type_name`, `$parameter`, `$argument_list` and `$member` of `modules/compile/common.src`, which C# gives. So the language needs a language that gives them.

```text
using language records;
using language csharp;
```

Write `records` before `csharp`. `using language modern;` is the package that has the languages for the newer forms of C# and it includes `records`. A record can be at the top of the file, in a namespace and in a class. In a class write `record class Name(...)` or `record struct Name(...)` (generic or not): `record Name(...)` there is read as a method by C#. A nested record that has no modifier is private to the class, as every nested type is; the examples write `public`, which makes them usable from outside.

## Examples {#examples}

Equality is by value, and `with` makes a copy that changes some properties.

```members
public record class Person(String Name, Int32 Age);
```

```csharp
Person a = new Person("Ann", 30);
Person b = a with { Age = 31 };
Console.WriteLine(a);
Console.WriteLine(b);
Console.WriteLine(a == b);
Console.WriteLine(a.Equals(new Person("Ann", 30)));
Console.WriteLine(a.GetHashCode() == new Person("Ann", 30).GetHashCode());
```
```output
Person { Name = Ann, Age = 30 }
Person { Name = Ann, Age = 31 }
False
True
True
```

Deconstruction.

```csharp
var (name, age) = new Person("Bob", 40);
Console.WriteLine(name + " " + age);
```
```output
Bob 40
```

A parameter can have a default value, and the body can have members.

```members
public record class Item(String Name, Int32 Price = 5)
{
    public Int32 Double => Price * 2;

    public static Item Free(String name) => new Item(name, 0);
}
```

```csharp
Item pen = new Item("pen");
Console.WriteLine(pen);
Console.WriteLine(pen.Double);
Console.WriteLine(Item.Free("air"));
```
```output
Item { Name = pen, Price = 5 }
10
Item { Name = air, Price = 0 }
```

A record can hold another record; the equality goes into it.

```members
public record class Line(Point From, Point To);
```

```csharp
Line l = new Line(new Point(0, 0), new Point(3, 4));
Console.WriteLine(l);
Console.WriteLine(l == new Line(new Point(0, 0), new Point(3, 4)));
Console.WriteLine(l == new Line(new Point(0, 0), new Point(3, 5)));
```
```output
Line { From = Point { X = 0, Y = 0 }, To = Point { X = 3, Y = 4 } }
True
False
```

A `record struct` is a struct: its properties have `set`, and `readonly record struct` has `init`.

```members
public record struct Cell(Int32 Row, Int32 Col);

public readonly record struct Size(Int32 W, Int32 H)
{
    public Int32 Area => W * H;
}
```

```csharp
Cell c = new Cell(1, 2);
c.Row = 7;
Console.WriteLine(c);
Console.WriteLine(new Size(3, 4).Area);
Console.WriteLine(c == new Cell(7, 2));
```
```output
Cell { Row = 7, Col = 2 }
12
True
```

A record derives from another record: the arguments after the colon go to the base constructor.

```members
public record class Animal(String Name);

public record class Dog(String Name, String Breed) : Animal(Name);
```

```csharp
Dog d = new Dog("Rex", "Lab");
Animal an = d;
Console.WriteLine(d);
Console.WriteLine(an.Name);
Console.WriteLine(d == new Dog("Rex", "Lab"));
```
```output
Dog { Name = Rex, Breed = Lab }
Rex
True
```

A record can implement interfaces, and can write its own `ToString`.

```members
public interface IShape { Int32 Sides { get; } }

public record class Square(Int32 Edge) : IShape
{
    public Int32 Sides => 4;

    public String ToString() { return "Square of " + Edge; }
}
```

```csharp
IShape s = new Square(2);
Console.WriteLine(s.Sides);
Console.WriteLine(new Square(2));
```
```output
4
Square of 2
```

A `class` with parameters has a primary constructor: the parameters are the values of the constructor, and the body reads them.

```members
public class Counter(Int32 start)
{
    Int32 __n = start;

    public Int32 Next() { return __n++; }
}
```

```csharp
Counter counter = new Counter(10);
counter.Next();
Console.WriteLine(counter.Next());
```
```output
11
```

An empty record has no parameters.

```members
public record class Empty;
```

```csharp
Console.WriteLine(new Empty());
```
```output
Empty { }
```

## Errors {#errors}

A type that does not exist in a parameter (the error is told once for each place that uses the type: the property, the constructor, `Deconstruct`).

```text
error AP3201: type "Foo" is not defined
    public record class P(Foo X);
                          ~~~
```

A wrong number of arguments of the constructor, for `public record class P(Int32 X);`.

```text
error AP3210: no constructor of type "b.Program.P" matches (System.Int32, System.Int32)
```

A property of a record is `init`: it can be set in the constructor and in an object initializer, not later (a `record struct` that is not readonly has `set`).

```text
error AP0902: the method "System.Void Main()" cannot be compiled: the property 'System.Int32 X' has an init accessor: it is set only in an object initializer, in a constructor of its type, or by its own accessor
```

A name that is not a parameter in `with`.

```text
error AP3206: member "Y" is not defined in type "b.Program.P"
```

## Limits {#limits}

- Only the positional parameters are in `ToString`, `Equals`, `GetHashCode` and `with`; the properties and fields of the body are not.
- No record in the body of a method (a local record).
- A record that derives from another one needs the arguments of the base to tell it; the list of interfaces after the colon is copied as it is.
- A mistake in the type of a parameter is told once for each place where the type is used (the property, the constructor and `Deconstruct`).
- Positional patterns (`p is Point(1, var y)`) are not made by this language.

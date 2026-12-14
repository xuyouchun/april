<!-- test: import System; using System; using System.Collections; using language csharp; using language patterns; -->
# The language patterns {#summary}

`patterns` is the language of pattern matching: it adds to C# the patterns that follow `is`, the `switch` expression and the labels of `case`. With it `x is not null and > 5`, `o is String { Length: > 3 }`, `p is Point(0, var y)`, `list is [1, .., var last]` and `v switch { 1 or 2 => "low", _ => "high" }` are code that the compiler lowers to the comparisons, the casts and the calls that C# had already. C# alone (the language `csharp`) has only `x is T` and `x is T name`.

Names: `patterns` (the name), `pat` (the alias), `System.Compiler.Languages.Patterns` (the full name). Read this document with `april lang document patterns`, one part of it with `april lang document patterns --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Put `using language patterns;` after `using language csharp;` and write the patterns after `is`. `not`, `and` and `or` combine them.

```csharp
Object[] items = new Object[] { null, "hello", 7, 70, 'x' };

foreach (Object o in items)
{
    if (o is null)
        Console.WriteLine("null");
    else if (o is Int32 n and > 10)
        Console.WriteLine("big " + n);
    else if (o is not String and not Int32)
        Console.WriteLine("other");
    else
        Console.WriteLine("plain");
}
```
```output
null
plain
plain
big 70
other
```

## Syntax {#syntax}

The forms of a pattern (`p` and `q` are patterns):

| Form | Meaning |
|---|---|
| `null`, `5`, `-5`, `"a"`, `'a'`, `true` | the value is equal to the constant |
| `> 5`, `>= 5`, `< 5`, `<= 5` | a comparison |
| `T`, `T name` | the type test; `T name` also declares the variable |
| `not p` | the negation (`not 5` is `x != 5`) |
| `p and q`, `p or q` | `&&` and `||`; `not` binds before `and`, `and` before `or` |
| `(p)` | a group |
| `_` | the discard: always true |
| `var name` | declares `name` with the type of the value: always true |
| `{ A: p, B.C: q }`, `T { A: p } name` | the property pattern: the value is not null (and is a `T`), and each member matches its pattern |
| `(p, q)`, `T(p, q) name` | the positional pattern: the items of a tuple, or what `Deconstruct` gives, match `p`, `q` |
| `[p, q]`, `[p, .., q]`, `[p, ..r]` | the list pattern: the count of items, each item, and a slice (`..`) for any count of items |

Where a pattern can be written:

- after `is`: `x is p`;
- as the arm of a `switch` expression: `value switch { p => result, p when condition => result, _ => result }`; the value is a simple operand, so `a + b switch { ... }` is `a + (b switch { ... })`;
- as the label of a `case` of a `switch` statement: `case > 5:`, `case 1 or 2:`, `case String s when s.Length > 1:`.

`and`, `or` and `not` are keywords only inside a pattern. Elsewhere they are names, so a variable can still be called `or`. After `and` the pattern is about the value as the left one left it: `o is Int32 and > 5` compares the `Int32`.

## The host {#host}

`patterns` has no program of its own to run: it fills the public rules of `modules/compile/common.src` and the compiler of C# takes its nodes.

| Rule of common.src | What `patterns` adds |
|---|---|
| `$is_pattern` | `$pat_top`: every form above after `is` (the forms that `csharp` has alone, `T` and `T name`, stay in `csharp`) |
| `$type_pattern` | used by `patterns` for the type of a property or positional pattern (`T { ... }`, `T(...)`) |
| `$case_label` | `$pat_case`: the patterns as the label of a `case` |
| `$operand` | `$pat_switch`: the `switch` expression |
| `$constant` | used for the constants of a pattern |

The order is `using language csharp; using language patterns;`: `csharp` gives the base forms, `patterns` adds its own. A pattern is lowered when the code is read to the expressions of the system (`==`, `<`, `is`, `&&`, `!`, ...) and it is never compiled as a pattern; the value that is tested is evaluated once. A `switch` expression is a chain of conditional expressions; when no arm matches it throws `InvalidOperationException`. A pattern that needs the type of the value (positional and list ones) is resolved when the type is known.

## Ranges and comparisons {#ranges}

`and` and `or` join comparisons and constants.

```csharp
Int32[] values = new Int32[] { -3, 0, 5, 42 };

foreach (Int32 v in values)
{
    String name;
    if (v is < 0)
        name = "neg";
    else if (v is 0)
        name = "zero";
    else if (v is >= 1 and <= 9)
        name = "small";
    else
        name = "huge";
    Console.WriteLine(v + " " + name);
}

Char c = 'e';
Console.WriteLine(c is 'a' or 'e' or 'i');
Console.WriteLine(Int32.MaxValue is not (1 or 2));
```
```output
-3 neg
0 zero
5 small
42 huge
True
True
```

## Examples {#examples}

A `switch` expression, with `when` and the discard:

```csharp
Object[] items = new Object[] { null, "abcd", "ab", 3, 99 };

foreach (Object o in items)
{
    String r = o switch
    {
        null => "none",
        String s when s.Length > 3 => "long " + s,
        String w => "short " + w,
        Int32 n and > 50 => "big",
        _ => "other"
    };
    Console.WriteLine(r);
}
```
```output
none
long abcd
short ab
other
big
```

Property patterns, with a path of members:

```csharp
String text = "hello";
Console.WriteLine(text is { Length: > 3 });
Console.WriteLine(text is { Length: 1 or 2 });
Console.WriteLine(text is String { Length: 5 } t && t.Length == 5);
Item item = new Item("box", 3);
Console.WriteLine(item is { Size: 3, Name.Length: 3 });
Console.WriteLine(item is { Name: not null, Size: > 5 });
```
```output
True
False
True
True
False
```

Positional patterns, of a tuple and of a type that has `Deconstruct`:

```csharp
var t = (1, "a");
Console.WriteLine(t is (1, "a"));

Point p = new Point(0, 8);
if (p is Point(0, var y))
    Console.WriteLine("on the y axis at " + y);
Console.WriteLine(p is (> 0, _));

for (Int32 a = 1; a <= 7; a += 3)
{
    String r = (a, a * 2) switch
    {
        (1, 2) => "first",
        (> 5, _) => "late",
        _ => "other"
    };
    Console.WriteLine(r);
}
```
```output
True
on the y axis at 8
False
first
other
late
```

List patterns on an array and on a `List<T>`:

```csharp
Int32[] numbers = new Int32[] { 1, 2, 3, 4, 5 };
Console.WriteLine(numbers is [1, .., 5]);
Console.WriteLine(numbers is [_, _]);

if (numbers is [var first, .., var last])
    Console.WriteLine(first + ".." + last);

List<Int32> list = new List<Int32>();
list.Add(10);
list.Add(20);
Console.WriteLine(list is [10, 20]);
Console.WriteLine(list is []);
```
```output
True
False
1..5
True
False
```

Patterns as the labels of `case`:

```csharp
Int32[] values = new Int32[] { 0, 4, 20 };

foreach (Int32 v in values)
{
    switch (v)
    {
        case 0:
            Console.WriteLine("zero");
            break;
        case > 0 and < 10:
            Console.WriteLine("small");
            break;
        default:
            Console.WriteLine("big");
            break;
    }
}

Object o = new Item("pen", 3);
switch (o)
{
    case Item { Size: 3 } i:
        Console.WriteLine("three " + i.Name);
        break;
    case String s when s.Length > 1:
        Console.WriteLine("string");
        break;
}
```
```output
zero
small
big
three pen
```

The pattern `not` and a group:

```csharp
Object o = "text";
Console.WriteLine(o is not (Int32 or Int64));
Console.WriteLine(o is not null);
Int32 x = 7;
Console.WriteLine(x is not (1 or 2));
```
```output
True
True
True
```

The members that the examples use:

```members
class Item
{
    public String Name;
    public Int32 Size;
    public Item(String name, Int32 size) { Name = name; Size = size; }
}

class Point
{
    public Int32 X;
    public Int32 Y;
    public Point(Int32 x, Int32 y) { X = x; Y = y; }
    public void Deconstruct(out Int32 x, out Int32 y) { x = X; y = Y; }
}
```

## Errors {#errors}

The errors of the code are those of C# (`AP....`), at the place of the pattern. The ones that are typical of `patterns`:

```text
x is (1, 2)         // x is an Int32
AP3207: method "Deconstruct" is not defined in type "System.Int32"

t is (1, 2, 3)      // t is a tuple of two items
AP5341: a positional pattern has 3 items, and the tuple has 2

o is [1]            // o is an Object
AP5340: the type "Object" cannot be matched by this pattern: a positional pattern needs a tuple or a type that has Deconstruct, a list pattern a type that has Length or Count

s is { Foo: 1 }     // String has no member Foo
AP3206: member "Foo" is not defined in type "System.String"

x is "a"            // x is an Int32
AP5304: operator "==" is not defined for System.Int32, System.String

x is >              // the pattern is not complete
AP0003: expected "false"
```

A pattern that is not matched by any arm of a `switch` expression is not a compile error: the exception `InvalidOperationException` is thrown when the program runs (`5 switch { 1 => "a", 2 => "b" }`). Two arms of one `switch` expression cannot declare the same variable name (AP3101); use another name in the second arm.

## Limits {#limits}

- A typed positional pattern with no name, as the label of a `case`, is read by `csharp` as the call of a method: `case Point(0, 0):` is the error `AP3207: method "Point" is not defined` (and the warning AP0008 that tells which language took the code). Write the name, `case Point(0, 0) p:`. The forms after `is`, the arms of `switch` and `case (1, 2):` are not ambiguous.
- A list pattern has no designation (`[1, 2] name` is a syntax error), and a positional pattern that has no type has none either.
- A list is an array, a `String`, or a type that has `Length` or `Count` and an indexer of `Int32`; a `Span` and a type that is only an `IEnumerable<T>` have no list pattern. The slice `..r` is a copy of the items between.
- The names of the items of a named tuple type are not seen in a positional pattern: the items are read as `Item1`, `Item2`...
- `switch (v) { case var x: }` does not compile (the variable would have the type of the value); use `case Int32 x:`.
- `is` in a `where` clause of a generic is not supported.
- The forms of a pattern are lowered to comparisons: there is no check that the arms of a `switch` expression are complete, and no check that an arm is hidden by an arm before it.

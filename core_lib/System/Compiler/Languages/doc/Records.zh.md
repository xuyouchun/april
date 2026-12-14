<!-- test: import System; using System; using language records; using language csharp; -->
# 语言 records {#summary}

`records`（别名 `rec`）是“由参数生成”的声明的语言：`record Point(Int32 X, Int32 Y);` 是一个类，它有属性 `X` 和 `Y`、构造函数、`Deconstruct`、`Equals`、`GetHashCode`、`ToString`、`==` 和 `!=`，还可以用 `with` 复制。`record struct` 对结构体做同样的事。这个语言也读取名字后面带参数的 `class` 或 `struct`（主构造函数）。类的节点由它自己生成；你写的部分（修饰符、类型、默认值、成员）由文件的语言（C#）读取。

名字：`records`（名字）、`rec`（别名）、`System.Compiler.Languages.Records`（全名）。用 `april lang document records` 阅读本文，用 `april lang document records --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

record 是类型声明，所以它是程序的成员，不是语句。本文的声明写在 `members` 块里，示例是使用它们的方法体。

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

## 语法 {#syntax}

```text
[attributes] [modifiers] record [class | struct] Name [<T, ...>] [(parameters)] [: Base(arguments), Interface, ...] [where ...] ;
[attributes] [modifiers] record [class | struct] Name [<T, ...>] [(parameters)] [: ...] [where ...] { members }
[attributes] [modifiers] class  Name [<T, ...>] (parameters) [: ...] { members }
[attributes] [modifiers] struct Name [<T, ...>] (parameters) [: ...] { members }
```

`record` 是上下文关键字，在其他地方它就是一个普通名字。`record Name(...)` 是类；`record class` 与它相同；`record struct` 是结构体，`readonly record struct` 的属性只有 `get` 和 `init`。参数写作 `Type Name` 或 `Type Name = value`。

| record 有 | 条件 |
|---|---|
| 每个参数一个属性 `public T P { get; init; }`（不是 readonly 的 `record struct` 里是 `get; set;`） | 主体里声明了同名成员时不生成 |
| 构造函数 `Name(T P, ...)`，参数的默认值保留 | 有参数时 |
| `Deconstruct(out T P, ...)` | 有参数时 |
| `Equals(Name)`、`Equals(Object?)`、`GetHashCode()`、`ToString()`、`==`、`!=` | 主体里已声明的不再生成 |
| `with` 复制 | `record with { P = 1 }` |

`ToString` 的格式是 `Name { P = 1, Q = 2 }`；没有参数的 record 是 `Name { }`。类型相同且值都相同的两个 record 相等。

带参数的 `class` 或 `struct` 是有主构造函数的类型：参数在整个类型体内可见，但它们不是属性。

## 与 C# 及其他语言一起使用 {#host}

这个语言在三个位置开始一个声明：命名空间的项、文件的项和类型的成员（公共规则 `$namespace_item`、`$declaration` 和 `$member`，它用 `$rec_decl` 扩展了它们）。类型、参数的默认值、基类的实参和主体里的成员，是 `modules/compile/common.src` 里的公共规则 `$type_name`、`$parameter`、`$argument_list` 和 `$member`，由 C# 提供。所以文件里还需要一个提供它们的语言。

```text
using language records;
using language csharp;
```

把 `records` 写在 `csharp` 前面。`using language modern;` 是包含较新 C# 写法的语言包，其中有 `records`。record 可以在文件顶层、命名空间里和类里。在类里要写 `record class Name(...)` 或 `record struct Name(...)`（泛型的或不泛型的）：那里的 `record Name(...)` 会被 C# 读成方法。没有修饰符的嵌套 record 和所有嵌套类型一样是私有的；示例里写了 `public`，这样在外部也能用。

## 示例 {#examples}

相等按值比较，`with` 复制一个并改变部分属性的新对象。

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

解构。

```csharp
var (name, age) = new Person("Bob", 40);
Console.WriteLine(name + " " + age);
```
```output
Bob 40
```

参数可以有默认值，主体里可以有成员。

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

record 可以包含另一个 record，相等比较会深入其中。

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

`record struct` 是结构体：它的属性有 `set`，而 `readonly record struct` 的属性是 `init`。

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

record 可以派生自另一个 record：冒号后面的实参传给基类的构造函数。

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

record 可以实现接口，也可以自己写 `ToString`。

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

带参数的 `class` 有主构造函数：参数是构造函数的值，主体里可以读取它们。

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

空的 record 没有参数。

```members
public record class Empty;
```

```csharp
Console.WriteLine(new Empty());
```
```output
Empty { }
```

## 错误 {#errors}

参数里的类型不存在（这个错误在每个用到该类型的地方各报一次：属性、构造函数、`Deconstruct`）。

```text
error AP3201: type "Foo" is not defined
    public record class P(Foo X);
                          ~~~
```

对 `public record class P(Int32 X);`，构造函数的实参个数不对。

```text
error AP3210: no constructor of type "b.Program.P" matches (System.Int32, System.Int32)
```

record 的属性是 `init`：只能在构造函数和对象初始化器里赋值，之后不能改（不是 readonly 的 `record struct` 是 `set`）。

```text
error AP0902: the method "System.Void Main()" cannot be compiled: the property 'System.Int32 X' has an init accessor: it is set only in an object initializer, in a constructor of its type, or by its own accessor
```

`with` 里写了不是参数的名字。

```text
error AP3206: member "Y" is not defined in type "b.Program.P"
```

## 限制 {#limits}

- `ToString`、`Equals`、`GetHashCode` 和 `with` 只用位置参数；主体里的属性和字段不参与。
- 方法体里不能写 record（没有局部 record）。
- 派生自另一个 record 时，要靠基类的实参来表明；冒号后面的接口列表原样复制。
- 参数类型里的错误，在每个用到该类型的地方各报一次（属性、构造函数和 `Deconstruct`）。
- 位置模式（`p is Point(1, var y)`）不由这个语言生成。

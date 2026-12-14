<!-- test: import System; using System; using language extensions; using language csharp; using System.Collections; -->

# 语言 extensions {#summary}

`extensions`（别名 `ext`）给 C# 加上 C# 14 的扩展块：静态类里的块 `extension(String s) { ... }` 放一组方法和属性，它们属于接收者 `s` 的类型，调用时就像该类型自己有这些成员：`"abc".Twice()`、`"abc".Len`。编译器把方法变成这个类的静态方法，接收者是第一个参数（`this String s`）；属性变成方法 `get_Len`，编译器在遇到 `x.Len` 时调用它。

名字：`extensions`（名字）、`ext`（别名）、`System.Compiler.Languages.Extensions`（全名）；包名是 `modern`。用 `april lang document extensions` 阅读本文，用 `april lang document extensions --section limits` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

把块放进静态类里。接收者的写法和参数一样，它的名字就是成员里代表该值的变量。块必须在文件顶层的静态类中（见限制一节）；本文的示例用到下面这些类，它们是运行示例的程序里的顶层类型：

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

## 语法 {#syntax}

```text
extension [ < T, ... > ] ( Type name ) [ where T : constraint ... ]
{
    member*
}
```

`extension` 是上下文关键字：在类成员可以开始的位置它开始一个块，其他地方它只是普通名字。块是静态类的成员；接收者、泛型参数、约束和成员的写法都和 C# 相同。

块里的方法变成扩展方法：`public T M(args)` 变成 `public static T M(this Receiver name, args)`。只有 getter 的属性，`public T P => ...;` 或 `public T P { get { ... } }`，变成方法 `get_P`；当 `x` 的类型没有成员 `P` 时，`x.P` 调用它（类型自己的成员优先于扩展，和方法一样）。

块的泛型参数和约束属于块里的每个成员，所以方法还可以有自己的泛型参数（写类型实参时，块的参数在前）：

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

接收者可以是值类型、数组或泛型类型：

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

## 与宿主语言的关系 {#host}

C# 会把 `extension(...) { }` 读成构造函数，所以文件里这个语言必须写在 `csharp` 之前：

```text
using language extensions;
using language csharp;
```

这个语言填充公共规则 `$member`（类型的成员：`$ext_decl`），块的各个部分用 C# 的 `$parameter`、`$generic_parameters`、`$generic_constraint_list` 和 `$member`。块的成员被放进包含它的静态类。扩展按普通扩展方法的方式查找：在已 `using` 的命名空间里的顶层静态类中找，所以带有扩展的库用 `using Namespace;` 引入。类自己也可以用它们（下面的 `Inside` 调用了 `s.Words`）。

## 示例 {#examples}

扩展可以链式调用，也可以在自己的类里互相使用：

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

在泛型接收者上、参数为委托的方法：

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

类型自己的成员优先于扩展：`"abc".Length` 是 `String` 自己的属性，不管块里写了什么。

```csharp
String s = "abc";
Console.WriteLine(s.Length + " " + s.Len + " " + s.Twice().Len);
```
```output
3 3 6
```

## 错误 {#errors}

没有任何静态类提供的属性，得到的是普通的成员不存在错误：

```text
Console.WriteLine("abc".Missing);
error AP3206: member "Missing" is not defined in type "System.String"
```

块不支持的内容报错 AP3233：

```text
public Int32 Len { get => s.Length; set { } }
error AP3233: a setter is not supported in an extension block: the property of an extension block has a getter only

public static String Make() => "x";
error AP3233: a static member is not supported in an extension block: the members of the block are those of the receiver
```

块不在顶层静态类里（例如在普通类中）时，得到扩展方法的错误：

```text
error AP2313: an extension method must be a static method of a static class that is not generic
```

## 限制 {#limits}

- 不支持（AP3233）：块里的静态成员、setter、索引器、带初始值或没有函数体的属性、字段、事件、嵌套类型、常量泛型参数、约束里对值的条件。
- `x?.P` 不会被当作属性调用（可空接收者的成员）：报 AP3206。
- 扩展只在顶层静态类里查找。嵌套在别的类里的静态类不会被搜索：连传统写法的 `this` 扩展方法在那里也找不到（AP3207），所以本文的类都声明在文件顶部。
- 块必须在非泛型的静态类里。

<!-- test: import System; using System; -->
# 语言 c {#summary}

`c` 是指针语言：C# 代码里的块 `<%c ... %>` 放一条按 C 的写法写的语句，例如 `int* p = &x; *p += 1;`，编译器把它变成 `System.Ptr<T>` 的类型和调用（见 `docs/pointers.md`）。它没有关键字 `unsafe`：指针就是类型 `System.Ptr<T>` 和 `System.Ptr`，`c` 的语法只是它们的另一种写法。C# 方法里的变量就是块里的变量。

名字：`c`（名字，也是它的文件扩展名，没有别名）、`System.Compiler.Languages.C`（全名）。用 `april lang document c` 阅读本文，用 `april lang document c --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

块是一条语句；`{ ... }` 里可以有任意多条。代码里声明的东西在它自己的块里，方法的变量可以读也可以写。

```csharp
Int32 total = 0;

<%c
{
    int* values = stackalloc int[10];
    for (int i = 0; i < 10; i++)
        values[i] = i * i;

    for (int* p = values; p < values + 10; p++)
        total += *p;
}
%>

Console.WriteLine(total);
```
```output
285
```

## 语法 {#syntax}

`<%c ... %>` 是一条语句。第二种写法 ``` ``c 语句 ``` 是跟在它后面的那一条语句，到语句结束为止。代码是所在方法的一条语句：`return`、`break`、`continue` 是方法和它的循环的。`c` 里没有类、没有方法、没有命名空间。

其余的代码是宿主语言（C#）的代码：语句（`if`、`for`、`while`、`switch`、定义、调用、`try`）、表达式和类型。`c` 增加的是指针：

| `c` 里的写法 | 含义 |
|---|---|
| `int* p`、`Point* q`、`void* r`、`int** pp` | `Ptr<Int32>`、`Ptr<Point>`、`Ptr`、`Ptr<Ptr<Int32>>`（变量和类型转换的类型） |
| `*p`、`*p = v`、`*p += v`、`*p++` | `p.Value`（`*p++` 是 `(p++).Value`，和 C 一样） |
| `p[i]` | `Ptr<T>` 的 `p[i]` |
| `p->f` | `p.Value.f` |
| `&x`、`&a[i]`、`&o.f`、`&*p`、`&p[i]` | `System.Ptr.AddressOf(ref x)`；`*p` 和 `p[i]` 的地址是 `p`、`p + i` |
| `(int*)q`、`*(int*)raw` | 指针的类型转换，以及它的值 |
| `p + n`、`p - n`、`p - q`、`p++`、`p--`、`p += n`、`p < q` | `Ptr<T>` 的运算符（`void*`：按字节） |
| `nint`, `nuint` | `System.NInt`、`System.NUInt`：和指针等宽的整数（是类型名：`nint x`、`(nuint)y`、`nint*`） |
| `sizeof(T)` | `NativeMemory.SizeOf<T>()`；关键字写的数值类型（`int`、`long`、`double` 等）得到常量 Int32（`const int n = sizeof(int); int buf[n];`），其它类型在程序运行时才读出 |
| `stackalloc T[n]` | `NativeMemory.StackAlloc<T>(n)` |

`T*` 作为类型，只出现在变量的定义（`int* p = ...;`、`for (int* p = ...; ...)`）和类型转换里。其他地方（泛型参数、形参）写 `Ptr<T>`。

## 值与类型 {#values}

`c` 的类型就是 C# 的类型：`int` 是 `Int32`，`long` 是 `Int64`……指针是 `Ptr<T>`；指向数、`Char`、`Boolean` 和结构的指针都支持，`*p` 读或写 `p` 指向的值。

```csharp
Int32 x = 5;
<%c
{
    int* p = &x;
    *p = *p + 10;
    *p += 1;
}
%>

Console.WriteLine(x);
```
```output
16
```

## 运算符 {#operators}

指针的运算符和 C 一样：`p + n` 移动 `n` 项（`void*`：移动 `n` 字节），`p - q` 是两个指针之间的项数，比较运算比较地址。`*p++` 是 `*(p++)`。

```csharp
Int32 sum = 0;
<%c
{
    int* a = stackalloc int[4];
    for (int i = 0; i < 4; i++)
        a[i] = i + 1;

    int* p = a;
    int* end = a + 4;
    while (p < end)
        sum += *p++;

    sum = sum * 10 + (int)(end - a);
}
%>

Console.WriteLine(sum);
```
```output
104
```

## 下标 {#indexing}

`p[i]` 是指针的第 `i` 项。数组的一项或一个变量的指针是 `&a[0]`、`&x`：方法运行期间编译器让数组保持存活，不允许把这样的指针存进字段或者返回（见 `docs/pointers.md`）。

```csharp
Int32[] data = new Int32[] { 10, 20, 30 };
Int32 last = 0;

<%c
{
    int* p = &data[0];
    p[1] = 25;
    last = p[2];
}
%>

Console.WriteLine(data[1] + " " + last);
```
```output
25 30
```

## 语句 {#statements}

语句就是 C# 的语句，加上了指针；第二种写法 ``` ``c ``` 适合写一条语句（它就是那一条语句：后面的是 C# 的代码）：

```csharp
Int32 v = 3;

``c *(&v) += 4;
Console.WriteLine(v);
```
```output
7
```

## 与宿主的关系 {#host}

`c` 的代码没有自己的编译器：C# 的编译器直接取它的节点，所以类型、转换和错误都是 C# 的。`c` 的代码里可以有 `<%lq ... %>`，它读到的是指针写进去的值。

## 示例 {#examples}

类型的大小：

```csharp
Int32 sizes = 0;
<%c
{
    sizes = sizeof(int) * 100 + sizeof(long);
}
%>

Console.WriteLine(sizes);
```
```output
408
```

## 错误 {#errors}

代码的错误就是 C# 的错误（`AP....`），位置是代码在文件中的位置。

## 限制 {#limits}

- 没有 `unsafe`，没有 `fixed`：指向数组或变量的指针不能存进字段，也不能返回。
- `*p` 不做检查：按原样读取 `p` 指向的值（`*null` 会崩溃，和 C 一样）。
- `Point* p;` 是指针的定义，不是乘法：以名字、星号、名字开头的语句就是定义。
- 没有类、方法和命名空间：`c` 是方法里的一条语句。

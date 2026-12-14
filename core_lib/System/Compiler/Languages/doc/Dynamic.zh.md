<!-- test: import System; using System; using System.Runtime.Dynamic; using language dynamic; using language csharp -->
# 语言 dynamic {#summary}

`dynamic`（别名 `dyn`）把 C# 的类型 `dynamic` 加到 April 里：一个值的成员、调用、运算符和索引器是在程序运行时查找的，而不是在编译时。这个类型就是结构 `System.Dynamic`；编译器把 `d.Name`、`d.Add(1, 2)`、`d + 1` 和 `d[2]` 变成对它的调用，动态值可以通过赋值、初始值、返回或强制转换变成任何类型。

名字：`dynamic`（名字）、`dyn`（别名）、`System.Compiler.Languages.Dynamic`（全名）。用 `april lang document dynamic` 阅读本文，用 `april lang document dynamic --section host` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

把 `using language dynamic;` 写在 `using language csharp;` 之前，然后在需要类型的地方写 `dynamic`。`ExpandoObject`（在 `System.Runtime.Dynamic`）在成员被写入时才创建它们。

```csharp
dynamic e = new ExpandoObject();
e.Name = "abc";
e.Count = 1;
e.Count += 2;
e.Count++;
Console.WriteLine(e.Name + " " + e.Count);
Int32 n = e.Count;
Console.WriteLine(n * 10);
```
```output
abc 4
40
```

## 语法 {#syntax}

这个语言只增加一样东西：词 `dynamic`，在读取类型的地方被识别（变量、字段、参数、返回类型、强制转换）。它是上下文词：在其他地方它就是一个普通名字。

```text
dynamic d = ...;
d.Member            d.Member = v        d.Member += v       d.Member++
d.Method(a, b)      d(a, b)             d[i]                d[i, j]
d + e   d < e   -d  !d                  Int32 n = d;        (T)d
foreach (var x in d)                    d is T   d as T     d == null
```

`System.Dynamic` 自己的成员（`Value`、`Members`、`Invoke`、`To<T>()`）不是动态的：`d.Value` 就是保存对象的字段。`null` 也是一个动态值。

### 成员和调用 {#members}

成员是对象类型（包括基类型）的字段或属性，或者是 `IDynamicMembers` 对象（如 `ExpandoObject`）的成员。方法是参数与值最匹配的那一个；数字会被加宽。

```members
public class Foo
{
    public Int32 X = 5;
    public Int32 Add(Int32 a, Int32 b) { return a + b + X; }
    public String Name { get { return "p" + X; } }
    public Int32 this[Int32 i] { get { return i * 10; } }
}

public class Calc
{
    public static Int32 Sq(Int32 v) { return v * v; }
}

static Int32 Ret(dynamic d) { return d; }
```

```csharp
dynamic f = new Foo();
Console.WriteLine(f.X);
Console.WriteLine(f.Add(1, 7));
Console.WriteLine(f.Name);
Console.WriteLine(f[3]);
Foo g = f;
Console.WriteLine(g.X + 1);
Console.WriteLine(Ret(f.X + 5));
```
```output
5
13
p5
30
6
10
```

### 运算符 {#operators}

动态值的运算符按 C# 的数字规则作用在它所持有的值上：`Int32 + Int32` 是 `Int32`，`Int32 + Double` 是 `Double`，`String + 任何值` 是字符串连接。两个字符串的比较与 `String.CompareTo` 相同。

```csharp
dynamic a = 5;
dynamic b = 2.5;
dynamic s = "x";
Console.WriteLine(a + 3);
Console.WriteLine(a * b);
Console.WriteLine(a > b);
Console.WriteLine(s + a);
Console.WriteLine(-a);
```
```output
8
12.5
True
x5
-5
```

### 类型测试、foreach 和 switch {#tests}

`d is T`、`d as T` 和 `switch (d)` 检查的是动态值所持有的对象，而不是那个结构。对动态值做 `foreach`，可以遍历数组、字符串或有 `GetEnumerator()` 的对象。

```csharp
dynamic[] items = new dynamic[] { 7, "hi", 2.5 };
foreach (dynamic it in items)
{
    switch (it)
    {
        case Int32 n: Console.WriteLine("int " + n); break;
        case String s: Console.WriteLine("string " + s); break;
        default: Console.WriteLine("other"); break;
    }
}

dynamic arr = new Int32[] { 1, 2, 3 };
Int32 sum = 0;
foreach (Int32 x in arr)
    sum += x;
Console.WriteLine(sum);
Console.WriteLine(arr is Int32[]);
```
```output
int 7
string hi
other
6
True
```

### 函数和运行时绑定的调用 {#functions}

转换成动态值的委托（最多三个参数）是动态值的函数：用 `d(1, 2)` 调用，或者把它放在 `ExpandoObject` 的成员里。如果因为某个实参是动态的而没有任何重载能接受这次调用，它会在程序运行时按实参的值绑定，结果是动态的。lambda 没有类型，要先放进委托类型的变量。

```csharp
Func<Int32, Int32, Int32> addf = (a, b) => a + b;
dynamic add = addf;
Console.WriteLine(add(2, 3));

dynamic e = new ExpandoObject();
Func<Int32, Int32> twicef = (v) => v * 2;
e.twice = twicef;
Console.WriteLine(e.twice(4));

dynamic v = 7;
Console.WriteLine(Calc.Sq(v));
Console.WriteLine(Math.Max(v, 30));
```
```output
5
8
49
30
```

## 宿主 {#host}

这个语言只创建类型的名字，其余由 C# 的编译器完成（见 `__walk_dynamic_member`，以及 `find_user_conversion` 的转换回退）。规则：

- 顺序：`using language dynamic;` 必须写在 `using language csharp;` 之前，因为 cs 在读取类型的地方也把 `dynamic` 当作名字。语言填充 `modules/compile/common.src` 的公共规则 `$type_name` 和 `$plain_type_name`（`$+type_name: $dyn_type;`），所以任何语言读取类型的地方都可以读到 `dynamic`。
- `dynamic` 是上下文词：在不期望类型的地方，变量可以叫 `dynamic`。
- 在重载决议中，动态实参只匹配 `Dynamic` 和 `Object` 参数，所以 `Console.WriteLine(d)` 选 `WriteLine(Object)`，不会产生有歧义的重载。要传给其他类型的参数，先转换：`Foo.Add((Int32)d)`。
- 与其他语言配合：`patterns` 让动态值保持动态（`d is > 3 and < 9`、`d is { X: 5 }`），`--interpret`、`--jit`、`--native` 的输出相同。

## 示例 {#examples}

运行时构建的对象，以及使用复合运算符的计数器：

```csharp
dynamic cfg = new ExpandoObject();
cfg.Host = "localhost";
cfg.Port = 80;
cfg.Port += 8000;
cfg.Tries = 0;
for (Int32 i = 0; i < 3; i++)
    cfg.Tries++;
Console.WriteLine(cfg.Host + ":" + cfg.Port + " tries=" + cfg.Tries);
```
```output
localhost:8080 tries=3
```

`null` 和强制转换：

```csharp
dynamic nothing = null;
Console.WriteLine(nothing == null);
dynamic x = 41;
Int32 y = (Int32)x + 1;
Console.WriteLine(y);
```
```output
True
42
```

## 错误 {#errors}

找不到成员、方法或运算符，在程序运行时是 `RuntimeBinderException`；转换失败是 `InvalidCastException`；它们都是异常，所以 `try` 可以捕获。

```csharp
dynamic f = new Foo();
try { Console.WriteLine(f.Missing); }
catch (Exception ex) { Console.WriteLine("missing member"); }
try { f.NoMethod(1); }
catch (Exception ex) { Console.WriteLine("missing method"); }
dynamic s = "text";
try { Int32 n = s; }
catch (Exception ex) { Console.WriteLine("bad convert"); }
```
```output
missing member
missing method
bad convert
```

编译器的错误：

```text
d.Get<Int32>();    AP3234: ... is not supported on a dynamic value
d?.Name            error of cs: ... which cannot be null
```

## 限制 {#limits}

- 不能写 `d?.Name`：动态值是结构，不能为 null（用 `d == null`，或者测试 `d.Value`）。
- 带泛型实参的调用（`d.Get<Int32>()`）是错误 AP3234，因为运行时的反射不能调用泛型方法。
- 类型实参会是 `dynamic` 的泛型方法，只有 `Math` 的方法（`Max`、`Min`、`Clamp`、`Abs`、`Sign`）能在运行时绑定；其他泛型方法在运行时失败。
- 超过三个参数的委托不能成为动态值的函数；lambda 必须先放进委托变量。
- `new Foo(d) { X = 1 }`（动态构造参数加对象初始化器）不被支持。
- 绑定器使用反射，并在程序的生命期内缓存找到的内容；它比直接调用慢。

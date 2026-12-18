# 语言 visualbasic {#summary}

`visualbasic`（别名 `vb`）是 april 的一种主语言：扩展名为 `.vb` 的文件按 Visual Basic 读取。它和 C# 是同一个程序：类型相同（`Integer` 就是 `Int32`，还有 `String`、`Boolean`、`Double` 等），库相同，读入之后的编译器相同，所以 `.vb` 文件的运行、检查和构建与 `.cs` 文件一样，一种语言的库也能被另一种语言使用。属于 Visual Basic 的只有外形：行尾结束一条语句，块以 `End ...` 结束，单词不区分大小写，`'` 开始注释。

名称：`visualbasic`（名字）、`vb`（别名，也是文件的扩展名）、`System.Compiler.Languages.VisualBasic`（全名；它是编译器里的标识，并没有这个名字的 class）。用 `april lang document visualbasic` 阅读本文档，用 `april lang document vb --section syntax` 阅读其中一节；`--lang zh` 是中文，`--open` 在浏览器里以网页显示。

## 快速开始 {#quickstart}

把程序写在 `.vb` 文件里，像别的文件一样运行：`april run hello.vb`，或者 `april hello.vb`。模块里的 `Sub Main` 是程序的入口（带 `<EntryPoint>` 属性的方法也是）。

```vb
Imports System

Module Program
    Function Fib(n As Integer) As Integer
        If n < 2 Then Return n
        Return Fib(n - 1) + Fib(n - 2)
    End Function

    Sub Main()
        For i As Integer = 1 To 10
            Console.Write(Fib(i) & " ")
        Next
        Console.WriteLine()
    End Sub
End Module
```

它输出 `1 1 2 3 5 8 13 21 34 55`。命令行与所有文件相同：`april check hello.vb` 报告错误，`april build hello.vb -o out` 写出程序集，`april run hello.vb -- args` 把参数交给程序。

## 语法 {#syntax}

语法是一份文本，`modules/lang_vb/text.src`，格式是 april 的模式（`docs/patterns.md`）；它把自己的形式加到每种语言都有的公共规则上（`april lang rules`）。

- **行。** 行尾是一个记号：一行是一条语句。行尾的 `_` 续行，`'` 和 `Rem` 开始注释，字符串是 `"text"`，引号写成 `""`，数字可以是 `&H1F` 和 `&O17`。
- **声明。** `Imports`、`Namespace`、`Module`（成员都是静态的类）、`Class`、`Structure`、`Interface`、`Enum`、`Sub`、`Function`、`Sub New`、带 `Get` 和 `Set` 的 `Property`（以及自动属性 `Property Age As Integer = 3`）、字段、`Const`、`Inherits`、`Implements`、泛型 `(Of T)` 及约束 `(Of T As {Class, New})`，还有修饰词（`Public`、`Private`、`Shared` 即静态、`Overrides` 等）。没有写访问词的成员是公开的。
- **语句。** `Dim`（带初值、带 `As New T(args)`、带上界：`Dim a(9) As Integer` 是十个元素的数组）、赋值（`=`、`+=` 等）、`If` / `ElseIf` / `Else`（以及单行的 `If x Then a = 1 Else a = 2`）、`While`、带 `While` 或 `Until` 的 `Do` / `Loop`、带 `Step` 的 `For`、`For Each`、`Select Case`（值、范围 `1 To 5`、`Is > 5`）、`Try` / `Catch` / `Finally`、`Using`、`SyncLock`、`With`、`Throw`、`Return`、`Exit`、`Continue`。
- **表达式。** Visual Basic 的运算符（`+ - * / \ Mod ^ &`、`= <>`、`And Or Xor Not AndAlso OrElse`、`Is IsNot`）、`If(a, b, c)`、`CType`、`DirectCast`、`TryCast`、`TypeOf x Is T`、`GetType`、`AddressOf`、lambda（`Function(x) x + 1`，也可以多行）、`Me`、`MyBase`、`Nothing`、`New T() From {..}`、`New T() With {.A = 1}`、`a?.b`，以及用圆括号的索引和调用（`a(i)`、`d("key")`）。
- **大小写。** 名字查找不区分大小写：`console.writeline`、`DIM X` 和 `x` 的含义与 Visual Basic 中相同。编译器先取精确匹配的名字，再取忽略大小写后唯一的一个；有两个就是错误。

## 宿主 {#host}

`.vb` 程序可以用 `Imports Language` 使用 april 的小语言，也可以像任何文件一样使用项目的库：

```vb
Imports System
Imports System.Linq
Imports Language lq

Module Program
    Sub Main()
        Dim data As Integer() = New Integer() {1, 5, 9}
        Dim big = From x In data Where x > 3 Select x * 2
        For Each n In big
            Console.WriteLine(n)
        Next
    End Sub
End Module
```

`lq`、`lm`、`async`、`patterns`、`records`、`collections`、`ranges`、`literals`、`extensions`、`dynamic` 和 `c` 这些语言都能在 `.vb` 文件里读取；每种语言按 Visual Basic 的方式读它的单词（环境是 `case: insensitive`、`block: end`），各自的文档介绍它们的形式。项目文件可以为所有文件指定语言（`<languages><language>lq</language></languages>`），与 C# 相同。

`Imports Package X` 引用程序集 X（包 `System` 总是被引用）；`Imports System` 是命名空间的 `using`。

## 示例 {#examples}

一个接口，一个用别的名字的方法实现它的类，带上界的数组，单行 `If`：

```vb
Imports System

Interface IShape
    Function Area() As Double
End Interface

Class Circle
    Implements IShape

    Public Radius As Double

    Sub New(r As Double)
        Radius = r
    End Sub

    Function GetArea() As Double Implements IShape.Area
        Return 3 * Radius * Radius
    End Function
End Class

Module Program
    Sub Main()
        Dim shapes(1) As IShape
        shapes(0) = New Circle(1)
        shapes(1) = New Circle(2)

        Dim total As Double = 0
        For Each s As IShape In shapes
            total += s.Area()
        Next

        Dim text As String = If(total > 10, "big", "small")
        Console.WriteLine(text & " " & total)
    End Sub
End Module
```

它输出 `big 15`。子句 `Implements IShape.Area` 把方法绑定到接口的那个成员上，不管方法自己叫什么。

## 错误 {#errors}

错误的编号和形式与 C# 相同（`AP5302: cannot implicitly convert type "String" to "Int32"`），指出 `.vb` 文件中的行和列，下面附上那一行代码。语法没有预料到的单词会连同位置一起报告（`unexpected token "End"`），语法还需要更多内容时，行尾会被报告为 `line_end`。`april check --diagnostics=json` 把它们输出成对象，一行一个。

## 限制 {#limits}

- `&` 是两个字符串的连接，操作数不是字符串时它就是加法：`1 & 2` 是 `3`，不是 `"12"`。
- 尚未实现：事件（`Event`、`RaiseEvent`、`Handles`）、`Option Strict` / `Option Explicit`、`On Error`、`ReDim`、XML 字面量、`Iterator`、`Operator`、`Custom Event`、带多个资源的 `Using`；查询语法是语言 `lq` 的，否则 `From` 是保留字。
- 表达式里的 `New T` 需要括号：`New T()`。
- `april lang tokens` 不显示 `visualbasic` 的记号：它们是由编译器（C++）读取的，不是由 april 的词法表读取的。

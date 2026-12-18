# The language visualbasic {#summary}

`visualbasic` (the alias is `vb`) is a main language of april: a file whose extension is `.vb` is read as Visual Basic. It is the same program as the one in C#: the same types (`Integer` is `Int32`, `String`, `Boolean`, `Double`...), the same library, the same compiler after the reading, so a `.vb` file runs, is checked and builds like a `.cs` file, and the libraries of one language are used by the other. What is Visual Basic is the shape: the end of a line ends a statement, blocks end with `End ...`, the words are not sensitive to the case, and `'` starts a comment.

Names: `visualbasic` (the name), `vb` (the alias and the extension of the files), `System.Compiler.Languages.VisualBasic` (the full name; it is an identifier of the compiler, there is no class of that name). Read this document with `april lang document visualbasic`, one part of it with `april lang document vb --section syntax`; `--lang zh` is the Chinese one, `--open` shows it as a page in the browser.

## Quick start {#quickstart}

Write the program in a file `.vb` and run it as any other: `april run hello.vb`, or `april hello.vb`. A `Sub Main` of a module is the start of the program (a method with the attribute `<EntryPoint>` is too).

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

It writes `1 1 2 3 5 8 13 21 34 55`. The command line is the one of every file: `april check hello.vb` tells the errors, `april build hello.vb -o out` writes the assembly, `april run hello.vb -- args` gives the program its arguments.

## Syntax {#syntax}

The grammar is one text, `modules/lang_vb/text.src`, in the format of the patterns of april (`docs/patterns.md`); it adds its forms to the public rules that every language has (`april lang rules`).

- **Lines.** The end of a line is a token: a statement is a line. `_` at the end of a line continues it, `'` and `Rem` start a comment, a string is `"text"` with `""` for a quote, numbers can be `&H1F` and `&O17`.
- **Declarations.** `Imports`, `Namespace`, `Module` (a class whose members are static), `Class`, `Structure`, `Interface`, `Enum`, `Sub`, `Function`, `Sub New`, `Property` with `Get` and `Set` (and the auto property `Property Age As Integer = 3`), fields, `Const`, `Inherits`, `Implements`, generics `(Of T)` with the constraints `(Of T As {Class, New})`, and the modifiers (`Public`, `Private`, `Shared` is static, `Overrides`...). A member that has no access word is public.
- **Statements.** `Dim` (with a value, with `As New T(args)`, and with bounds: `Dim a(9) As Integer` is an array of ten), assignment (`=`, `+=`...), `If` / `ElseIf` / `Else` (and the one line `If x Then a = 1 Else a = 2`), `While`, `Do` / `Loop` with `While` or `Until`, `For` with `Step`, `For Each`, `Select Case` (values, ranges `1 To 5`, `Is > 5`), `Try` / `Catch` / `Finally`, `Using`, `SyncLock`, `With`, `Throw`, `Return`, `Exit`, `Continue`.
- **Expressions.** The operators of Visual Basic (`+ - * / \ Mod ^ &`, `= <>`, `And Or Xor Not AndAlso OrElse`, `Is IsNot`), `If(a, b, c)`, `CType`, `DirectCast`, `TryCast`, `TypeOf x Is T`, `GetType`, `AddressOf`, lambdas (`Function(x) x + 1`, with many lines too), `Me`, `MyBase`, `Nothing`, `New T() From {..}`, `New T() With {.A = 1}`, `a?.b`, indexes and calls with parentheses (`a(i)`, `d("key")`).
- **The case.** Names are looked up without the case: `console.writeline`, `DIM X` and `x` are what they are in Visual Basic. The compiler takes the exact name first, then the only one that is the same without the case; two of them are an error.

## The host {#host}

A program in `.vb` can use the small languages of april with `Imports Language`, and the libraries of the project as any file does:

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

The languages `lq`, `lm`, `async`, `patterns`, `records`, `collections`, `ranges`, `literals`, `extensions`, `dynamic` and `c` are read in a file `.vb`; each of them reads its words as Visual Basic does (the environment is `case: insensitive`, `block: end`), and the document of each tells its forms. The project file can name the languages of all its files (`<languages><language>lq</language></languages>`), as it does for C#.

`Imports Package X` references the assembly X (the package `System` is always referenced); `Imports System` is the `using` of a namespace.

## Examples {#examples}

An interface, a class that implements it with a method of another name, an array with a bound, a one line `If`:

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

It writes `big 15`. The clause `Implements IShape.Area` binds the method to that member of the interface whatever its own name is.

## Errors {#errors}

The errors have the same codes and the same form as the ones of C# (`AP5302: cannot implicitly convert type "String" to "Int32"`), with the line and the column in the `.vb` file and the line of the code under them. A word that the grammar did not expect is told with its place (`unexpected token "End"`), and the end of a line is told as `line_end` when the grammar wanted more. `april check --diagnostics=json` gives them as objects, one for each line.

## Limits {#limits}

- `&` is the join of two strings, and it is the addition when its operands are not strings: `1 & 2` is `3`, not `"12"`.
- Not done: events (`Event`, `RaiseEvent`, `Handles`), `Option Strict` / `Option Explicit`, `On Error`, `ReDim`, XML literals, `Iterator`, `Operator`, `Custom Event`, `Using` with many resources; the query syntax is the one of the language `lq`, `From` is a reserved word otherwise.
- In an expression `New T` needs the parentheses: `New T()`.
- `april lang tokens` does not show the tokens of `visualbasic`: they are read in the compiler (C++), not by a lexicon of april.

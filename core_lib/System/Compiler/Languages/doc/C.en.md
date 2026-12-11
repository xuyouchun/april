<!-- test: import System; using System; -->
# The language c {#summary}

`c` is the language of pointers: a block `<%c ... %>` in C# code holds a statement written the way C writes it, `int* p = &x; *p += 1;`, and the compiler turns it into the types and the calls of `System.Ptr<T>` (see `docs/pointers.md`). It has no keyword `unsafe`: the pointers are the types `System.Ptr<T>` and `System.Ptr`, and the syntax of `c` is only a way to write them. The variables of the C# method are the variables of the block.

Names: `c` (the name, and the extension of its files; it has no alias), `System.Compiler.Languages.C` (the full name). Read this document with `april lang document c`, one part of it with `april lang document c --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

The block is one statement; a block `{ ... }` has as many as it needs. What the code declares is in its block, and the variables of the method are read and written.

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

## Syntax {#syntax}

`<%c ... %>` is one statement. The second form, ``` ``c statement ```, is the statement that follows it, up to its end. The code is a statement of the method that has it: `return`, `break` and `continue` are those of the method and of its loops. There is no class, no method and no namespace in `c`.

The rest of the code is the code of the language that has it (C#): the statements (`if`, `for`, `while`, `switch`, the definitions, the calls, `try`), the expressions and the types. What `c` adds is the pointers:

| In `c` | It is |
|---|---|
| `int* p`, `Point* q`, `void* r`, `int** pp` | `Ptr<Int32>`, `Ptr<Point>`, `Ptr`, `Ptr<Ptr<Int32>>` (the types of a variable and of a cast) |
| `*p`, `*p = v`, `*p += v`, `*p++` | `p.Value` (`*p++` is `(p++).Value`, as in C) |
| `p[i]` | `p[i]` of `Ptr<T>` |
| `p->f` | `p.Value.f` |
| `&x`, `&a[i]`, `&o.f`, `&*p`, `&p[i]` | `System.Ptr.AddressOf(ref x)`; of `*p` and `p[i]`: `p`, `p + i` |
| `(int*)q`, `*(int*)raw` | the cast of a pointer, the value of it |
| `p + n`, `p - n`, `p - q`, `p++`, `p--`, `p += n`, `p < q` | the operators of `Ptr<T>` (`void*`: bytes) |
| `nint`, `nuint` | `System.NInt`, `System.NUInt`: the integers of the width of the pointer (a type name: `nint x`, `(nuint)y`, `nint*`) |
| `sizeof(T)` | `NativeMemory.SizeOf<T>()`; for a number type that a keyword names (`int`, `long`, `double` ...) it is a constant Int32 (`const int n = sizeof(int); int buf[n];`), for the others it is read when the program runs |
| `stackalloc T[n]` | `NativeMemory.StackAlloc<T>(n)` |

`T*` as a type is in the definition of a variable (`int* p = ...;`, `for (int* p = ...; ...)`) and in a cast. Elsewhere (a generic argument, a parameter) write `Ptr<T>`.

## Values and types {#values}

The types of `c` are those of C#: `int` is `Int32`, `long` is `Int64`... A pointer is `Ptr<T>`; the pointers to numbers, `Char`, `Boolean` and structs are supported, and `*p` is a read or a write of the value that `p` points to.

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

## Operators {#operators}

The operators of the pointers are those of C: `p + n` moves by `n` items (`void*`: by bytes), `p - q` is the number of items between two pointers, the comparisons compare the addresses. `*p++` is `*(p++)`.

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

## Indexing {#indexing}

`p[i]` is the item `i` of the pointer. The pointer of an item of an array or of a variable is `&a[0]`, `&x`: the compiler keeps the array alive while the method runs, and it does not let such a pointer be stored in a field or returned (see `docs/pointers.md`).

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

## Statements {#statements}

The statements are those of C#, with the pointers added; the second form, ``` ``c ```, is handy for one statement (it is that one statement: what follows it is the code of C#):

```csharp
Int32 v = 3;

``c *(&v) += 4;
Console.WriteLine(v);
```
```output
7
```

## The host {#host}

The code of `c` is not compiled by anything of its own: the compiler of C# takes its nodes, so the types, the conversions and the errors are those of C#. A `<%lq ... %>` can be in the code of `c`, and it reads what the pointers wrote.

## Examples {#examples}

The size of the types, and a loop over bytes:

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

## Errors {#errors}

The errors of the code are those of C# (`AP....`), at the place of the code in the file.

## Limits {#limits}

- There is no `unsafe`, no `fixed`: a pointer to an array or to a variable cannot be stored in a field or returned.
- `*p` is not checked: the value that `p` points to is read as it is (`*null` is a crash, as in C).
- `Point* p;` is a definition of a pointer, not a product: a statement that starts with a name, a star and a name is one.
- No class, no method, no namespace: `c` is a statement of the method.

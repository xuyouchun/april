<!-- test: import System; using System; using System.Collections; using System.Threading; using System.Threading.Tasks; using language async; using language csharp; -->
# The language async {#summary}

`async` (the alias is `asy`) is the language of `await`: it makes the word `await` a keyword of the file, so `await task` is an expression that waits for a task, and the words of `await foreach`, `await using` and of the `async` lambda are read too. There is no `async` modifier on a method: the return type of the method (`Task`, `Task<T>`, `IAsyncEnumerable<T>`) tells what `await` means, a state machine or a wait in the thread.

Names: `async` (the name), `asy` (the alias), `System.Compiler.Languages.Async` (the full name). Read this document with `april lang document async`, one part of it with `april lang document async --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Write `using language async;` before `using language csharp;`. A method that returns `Task<T>` and has `await` runs until an `await` of a task that has not ended, then it goes on when the task ends; `return` gives the value of the task.

```members
static Task<Int32> Square(Int32 x)
{
    Delegate<Int32> work = () => x * x;
    return Task.Run(work);
}

static Task<Int32> SumOfSquares()
{
    Int32 a = await Square(3);
    Int32 b = await Square(4);
    return a + b;
}
```
```csharp
Task<Int32> task = SumOfSquares();
Console.WriteLine("result " + task.Result);
```
```output
result 25
```

## Syntax {#syntax}

The language has one form, the await expression, an operand of an expression:

```text
await simple-expression
```

The operand is a simple expression: `await a.F()` waits for what `a.F()` returns, and `await a + b` is `(await a) + b`; to await a bigger expression use parentheses, `await (x ? t1 : t2)`. The value of `await e` is the result of the task (`Task<T>`: the `T`; `Task`: nothing). An awaitable is any type that has `GetAwaiter()` whose result has `IsCompleted`, `OnCompleted(...)` and `GetResult()`.

The words of three forms that are written in C# are of this language too, so they are read only when it is used:

| Form | Meaning |
|---|---|
| `await foreach (T x in seq) ...` | goes through an `IAsyncEnumerable<T>` |
| `await using (r) ...`, `await using var r = ...;` | `DisposeAsync()` is waited for at the end of the block |
| `async x => body`, `async (a, b) => { ... }` | a lambda that makes a task |

What `await` means depends on the method that has it:

| The method returns | and its body has `await` | what `await e` is |
|---|---|---|
| `Task`, `Task<T>` | yes | the method is a state machine |
| `Task`, `Task<T>` | no | nothing changes: an ordinary method |
| anything else (`void`, `Int32` ...) | yes | `e.GetAwaiter().GetResult()`: it waits in the thread |
| `IAsyncEnumerable<T>` with `yield` | yes or no | an async iterator |

A state machine runs in the thread of the caller until the first `await` of a task that has not ended; then it returns its task, and the rest runs in the thread pool when the awaited task ends. `await` of a task that has ended goes on at once. An exception that the method throws is the one of its task: the call does not throw, `await` throws it as it is.

### Exceptions {#exceptions}

`try`, `catch` and `finally` work around the awaits; an exception of an awaited task is thrown by `await` with its own type.

```members
static Task<Int32> Fails()
{
    await Square(1);
    throw new InvalidOperationException("boom");
}

static Task<String> Catches()
{
    try
    {
        Int32 v = await Fails();
        return "no " + v;
    }
    catch (InvalidOperationException e)
    {
        return "caught " + e.Message;
    }
}
```
```csharp
Task<Int32> t = Fails();
Console.WriteLine("the call did not throw");
try { t.Wait(); }
catch (AggregateException e) { Console.WriteLine("Wait: " + e.InnerExceptions[0].Message); }
Console.WriteLine(Catches().Result);
```
```output
the call did not throw
Wait: boom
caught boom
```

### Async sequences {#sequences}

A method that returns `IAsyncEnumerable<T>` and has `yield return` is an async iterator; `await foreach` reads it. `yield break` ends it (`return` is not allowed).

```members
static IAsyncEnumerable<Int32> Squares(Int32 count)
{
    for (Int32 i = 1; i <= count; i++)
        yield return await Square(i);
}

static Task<Int32> SumAll()
{
    Int32 total = 0;
    await foreach (Int32 n in Squares(4))
        total += n;
    return total;
}
```
```csharp
Console.WriteLine("sum " + SumAll().Result);
```
```output
sum 30
```

### await using {#using}

`await using` disposes the object with `DisposeAsync()` and waits for it at the end of the block.

```members
class Resource : IAsyncDisposable
{
    String __name;
    public Resource(String name) { __name = name; Console.WriteLine("open " + name); }
    public Task DisposeAsync() { Console.WriteLine("close " + __name); return Task.CompletedTask; }
}

static Task Use()
{
    await using (var r = new Resource("a"))
    {
        await Square(2);
        Console.WriteLine("body");
    }
    Console.WriteLine("done");
}
```
```csharp
Use().Wait();
```
```output
open a
body
close a
done
```

## The host {#host}

`using language async;` is written before `using language csharp;` (a project lists `async` before `csharp` in its `<languages>`). Without it `await` is a name, as in C# outside of an async method. The word is contextual: where an expression can start after it, it is the keyword; the rest of the code is C#, and the nodes that the language makes (`await_exp`, `await foreach`, `await using`, the async lambda) are those of the compiler, so what they mean does not depend on the language. The language fills the public rules `$operand` (the await expression), `$await_modifier` and `$async_modifier` of `modules/compile/common.src`; the statements and the lambda stay those of C#.

In a method that is not a state machine (`Main`, a constructor, a lambda, a method that returns `void`) `await` waits in the thread, and the method runs as an ordinary method:

```csharp
Task<Int32> task = Square(7);
Int32 v = await task;
Console.WriteLine("waited " + v);
```
```output
waited 49
```

## Examples {#examples}

Waiting for tasks that run at the same time, and passing a value from one to the next:

```members
static Task<Int32> Twice(Int32 x)
{
    Int32 y = await Square(x);
    return y * 2;
}

static Task<Int32> Total()
{
    Task<Int32> a = Twice(1);
    Task<Int32> b = Twice(2);
    Task<Int32> c = Twice(3);
    return await a + await b + await c;
}
```
```csharp
Console.WriteLine("total " + Total().Result);
Console.WriteLine("nested " + Twice(await Square(2)).Result);
```
```output
total 28
nested 32
```

An async lambda is a lambda that makes a task; its `await`s wait in the thread of the task:

```csharp
Delegate<Task<Int32>, Int32> f = async x => await Square(x) + 1;
Console.WriteLine("lambda " + f(5).Result);
```
```output
lambda 26
```

## Errors {#errors}

The errors are told with the line and the column, as for the other languages. A construct that a state machine cannot have is AP5208:

```text
error AP5208: the await of "A" is not supported: it is in a catch or finally block
error AP5208: the await of "L" is not supported: it is in a lock statement (use a SemaphoreSlim: using (await semaphore.LockAsync()))
error AP5208: the await of "B" is not supported: it is in an expression that does not always run (&&, ||, ??, ?:)
error AP5208: the await of "D" is not supported: a ref or out param
```

A method that has `await` and returns a task must return the value, not a task; `return Task.FromResult(1);` there is AP5103 (it is told with the AP5208 errors, or alone):

```text
error AP5103: method "System.Threading.Tasks.Task<System.Int32> C()": incompatible return type
```

## Limits {#limits}

- No `async` modifier on a method, and no `async void`: return `Task`.
- A state machine cannot be generic, and cannot have `ref` or `out` params.
- `await` is not allowed in `catch`, `finally`, `lock`, and in the part of an expression that does not always run (`&&`, `||`, `??`, `?:`).
- A lambda is not a state machine: its `await` waits in a thread of the pool (for a lambda that waits for a task that needs a free thread, when the pool is full, the wait never ends).
- The continuation of a state machine is queued to the thread pool; there is no synchronization context. `ValueTask` is not done.

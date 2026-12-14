<!-- test: import System; using System; using System.Collections; using System.Threading; using System.Threading.Tasks; using language async; using language csharp; -->

# 语言 async {#summary}

`async`（别名 `asy`）是 `await` 的语言：它让 `await` 成为文件里的关键字，于是 `await task` 是一个等待任务的表达式，`await foreach`、`await using` 和 `async` lambda 里的词也随之被识别。方法上没有 `async` 修饰符：由方法的返回类型（`Task`、`Task<T>`、`IAsyncEnumerable<T>`）决定 `await` 的含义，是状态机，还是在线程里等待。

名字：`async`（名字）、`asy`（别名）、`System.Compiler.Languages.Async`（全名）。用 `april lang document async` 阅读本文，用 `april lang document async --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

在 `using language csharp;` 之前写 `using language async;`。返回 `Task<T>` 并含有 `await` 的方法会一直运行到某个尚未结束的任务的 `await`，等该任务结束后继续；`return` 给出任务的值。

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


## 语法 {#syntax}

语言只有一种形式，即 await 表达式，它是表达式的操作数：

```text
await simple-expression
```


操作数是简单表达式：`await a.F()` 等待 `a.F()` 返回的任务，`await a + b` 是 `(await a) + b`；要等待更大的表达式请加括号，`await (x ? t1 : t2)`。`await e` 的值是任务的结果（`Task<T>`：即 `T`；`Task`：没有值）。可等待的类型是任何有 `GetAwaiter()` 的类型，其结果有 `IsCompleted`、`OnCompleted(...)` 和 `GetResult()`。

另外三种写在 C# 里的形式，它们的词也属于本语言，所以只有使用本语言时才会被识别：

| 形式 | 含义 |
|---|---|
| `await foreach (T x in seq) ...` | 遍历 `IAsyncEnumerable<T>` |
| `await using (r) ...`、`await using var r = ...;` | 块结束时等待 `DisposeAsync()` |
| `async x => body`、`async (a, b) => { ... }` | 产生任务的 lambda |

`await` 的含义取决于含有它的方法：

| 方法返回 | 方法体有 `await` | `await e` 是 |
|---|---|---|
| `Task`、`Task<T>` | 有 | 方法是状态机 |
| `Task`、`Task<T>` | 没有 | 不变：普通方法 |
| 其他（`void`、`Int32` 等） | 有 | `e.GetAwaiter().GetResult()`：在线程里等待 |
| `IAsyncEnumerable<T>` 且有 `yield` | 有或没有 | 异步迭代器 |

状态机在调用者的线程里运行，直到第一个尚未结束的任务的 `await`；然后返回它的任务，其余部分在被等待的任务结束后由线程池运行。对已经结束的任务做 `await` 会立即继续。方法抛出的异常属于它的任务：调用本身不抛出，`await` 会原样抛出该异常。

### 异常 {#exceptions}

`try`、`catch`、`finally` 可以包住 `await`；被等待的任务的异常由 `await` 以它本来的类型抛出。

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


### 异步序列 {#sequences}

返回 `IAsyncEnumerable<T>` 并含有 `yield return` 的方法是异步迭代器；用 `await foreach` 读取。`yield break` 结束它（不允许 `return`）。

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

`await using` 在块结束时调用对象的 `DisposeAsync()` 并等待它完成。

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


## 与宿主的关系 {#host}

`using language async;` 写在 `using language csharp;` 之前（项目在 `<languages>` 里把 `async` 列在 `csharp` 之前）。没有它时，`await` 只是一个名字，和 C# 在 async 方法之外一样。这个词是上下文关键字：在它后面可以开始一个表达式的地方，它就是关键字；其余代码仍是 C#，本语言产生的节点（`await_exp`、`await foreach`、`await using`、async lambda）是编译器自己的节点，所以它们的含义与语言无关。本语言填充 `modules/compile/common.src` 的公共规则 `$operand`（await 表达式）、`$await_modifier` 和 `$async_modifier`；语句和 lambda 仍然是 C# 的。

在不是状态机的方法里（`Main`、构造函数、lambda、返回 `void` 的方法），`await` 在线程里等待，方法按普通方法运行：

```csharp
Task<Int32> task = Square(7);
Int32 v = await task;
Console.WriteLine("waited " + v);
```
```output
waited 49
```


## 示例 {#examples}

等待同时运行的任务，并把一个任务的值传给下一个：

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


async lambda 是产生任务的 lambda；它里面的 `await` 在任务所在的线程里等待：


```csharp
Delegate<Task<Int32>, Int32> f = async x => await Square(x) + 1;
Console.WriteLine("lambda " + f(5).Result);
```
```output
lambda 26
```


## 错误 {#errors}

错误带有行号和列号，和其他语言一样。状态机不能有的结构报 AP5208：


```text
error AP5208: the await of "A" is not supported: it is in a catch or finally block
error AP5208: the await of "L" is not supported: it is in a lock statement (use a SemaphoreSlim: using (await semaphore.LockAsync()))
error AP5208: the await of "B" is not supported: it is in an expression that does not always run (&&, ||, ??, ?:)
error AP5208: the await of "D" is not supported: a ref or out param
```


含有 `await` 并返回任务的方法必须返回值，而不是任务；那里的 `return Task.FromResult(1);` 报 AP5103（它可能与 AP5208 一起出现，也可能单独出现）：


```text
error AP5103: method "System.Threading.Tasks.Task<System.Int32> C()": incompatible return type
```


## 限制 {#limits}

- 方法上没有 `async` 修饰符，也没有 `async void`：请返回 `Task`。
- 状态机不能是泛型方法，也不能有 `ref` 或 `out` 参数。
- `await` 不允许出现在 `catch`、`finally`、`lock` 中，也不允许出现在表达式中不一定会执行的部分（`&&`、`||`、`??`、`?:`）。
- lambda 不是状态机：它的 `await` 在线程池的一个线程里等待（如果 lambda 等待的任务需要一个空闲线程，而线程池已满，这个等待永远不会结束）。
- 状态机的后续部分排入线程池队列；没有同步上下文。`ValueTask` 尚未实现。

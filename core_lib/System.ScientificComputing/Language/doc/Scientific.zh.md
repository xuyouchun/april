<!-- test: import System; import System.ScientificComputing; using System; using System.Numerics; using System.ScientificComputing; using System.ScientificComputing.Sparse; -->
# 语言 sci {#summary}

`sci` 是数、向量和矩阵的语言：C# 代码里的 `<%sci ... %>` 块写的是一个表达式（或几条语句），写法就是纸上的数学写法：`A \ b`、`A'`、`v[v > 2]`、`0 .. n`，编译器把它翻译成对 System.ScientificComputing 的调用。C# 方法里的变量就是块里的变量，块的值是 `Double`、`Complex`、`NDArray<Double>`、`NDArray<Complex>` 或稀疏矩阵。

名字：`science`（名字）、`sci`（别名）、`System.ScientificComputing.Scientific`（全名）。使用库只需一行：`import System.ScientificComputing;`。用 `april lang document sci` 阅读本文档，用 `april lang document sci --section indexing` 只看其中一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

表达式就是块的值，方法里的变量就是块里的变量。

```csharp
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;       // 矩阵：行之间用 ; 分隔
NDArray<Double> b = <%sci [1, 2] %>;              // 向量
NDArray<Double> x = <%sci A \ b %>;               // A x = b 的解 x
Console.WriteLine(x);
Console.WriteLine(<%sci norm(A * x - b) < 1e-12 %>);
```
```output
[0.09090909090909091, 0.6363636363636364]
True
```

也可以写语句。最后一个表达式是块的值；以语句结尾的块没有值，它本身是一条 C# 语句。

```csharp
Double total = <%sci
    let s = 0;
    for k in 1 .. 5 { s += k * k; }
    s
%>;
Console.WriteLine(total);

Double count = 0;
<%sci for k in 0 .. 10 { if mod(k, 2) == 0 { count += 1; } } %>;
Console.WriteLine(count);
```
```output
30
5
```

## 语法 {#syntax}

块的代码是若干语句，末尾可以有一个表达式作为块的值（也可以只有一个表达式）。空白和换行没有意义；`#` 开始一段到行尾的注释（`//` 不是注释：这里的代码不是 C#；结束符 `%>` 不能写在注释里）。

```text
block      = { statement } [ expression ]

statement  = "let" name "=" expression ";"                       块的变量
           | "let" "[" name { "," name } "]" "=" call ";"          函数的多个结果
           | "[" name { "," name } "]" "=" call ";"                同上，用于已有的变量
           | name ( "=" | "+=" | "-=" | "*=" | "/=" | ".*=" | "./=" | "^=" | ".^=" ) expression ";"
           | name "[" index [ "," index ] "]" ( "=" | "+=" | "-=" | "*=" | "/=" | ".*=" | "./=" | "^=" | ".^=" ) expression ";"
           | "for" name "in" expression "{" { statement } "}"
           | "while" expression "{" { statement } "}"
           | "if" expression "{" { statement } "}" { "else" "if" expression "{" ... "}" } [ "else" "{" ... "}" ]
           | "fn" name "(" [ param { "," param } ] ")" [ ":" type ] "{" { statement } "}"
           | "return" [ expression ] ";"   |   "break" ";"   |   "continue" ";"
           | expression ";"

param      = name [ ":" ( "num" | "array" | "complex" | "carray" ) ]
type       = "num" | "array" | "complex" | "carray" | "void"

expression = 下表的运算符，作用在：
operand    = number | imaginary | name | name "(" [ expression { "," expression } ] ")"
           | "(" expression ")" | "[" row { ";" row } "]"
           | lambda | operand "[" index [ "," index ] "]"            任何操作数都可以取下标
row        = expression { "," expression }
index      = ":" | expression                                       （"end" 是该维的大小）
lambda     = name "=>" body | "(" name { "," name } ")" "=>" body
body       = expression | "{" { statement } [ expression ] "}"
number     = 12  2.5  1e-3        imaginary = 2i  1.5i  1e3i
```

## 值与类型 {#values}

| 值 | C# 类型 | 写法 |
|---|---|---|
| 数 | `Double` | `3`、`2.5`、`1e-3`、`pi` |
| 复数 | `Complex`（System.Numerics） | `2i`、`3 + 2i` |
| 向量或矩阵 | `NDArray<Double>` | `[1, 2, 3]`、`[1, 2; 3, 4]` |
| 复向量或复矩阵 | `NDArray<Complex>` | `[1, 2i]` |
| 稀疏矩阵 | `SparseMatrix<Double>`、`ComplexSparseMatrix` | `sparse(A)` |
| 逻辑数组 | 带 `IsLogical` 的 `NDArray<Double>` | `v > 2` |

语言本身不认识这些类型：每个运算符、每个函数都是对类 `Sci` 的一个方法的调用，由 C# 根据值的类型选择重载。类型对不上是块处的 C# 错误（`no overload for Sci.Divide(Double, NDArray)`）；值本身的错误（尺寸不对、下标越界）是程序运行时的 `ArgumentException`。

数和数组可以一起运算：数作用在每一项上（`v + 1`、`2 * A`）。同一个运算符的两个数组形状相同，或者形状可以广播（长度为 1 的维会被重复：一行和一列得到一个矩阵），矩阵乘积除外。

## 字面量 {#literals}

```csharp
Console.WriteLine(<%sci 1e3 + 0.5 %>);               // 数都是 Double
Console.WriteLine(<%sci [1, 2, 3] %>);               // 向量
Console.WriteLine(<%sci [1, 2; 3, 4] %>);            // 矩阵：, 分隔一行的项，; 分隔行
Console.WriteLine(<%sci 0 .. 5 %>);                  // 数 0 ... 4（不含终点）
Console.WriteLine(<%sci linspace(0, 1, 5) %>);       // 从 0 到 1 的 5 个数（含终点）
Console.WriteLine(<%sci range(0, 10, 3) %>);         // 从 0 到 10（不含），步长 3
Console.WriteLine(<%sci 3 + 2i %>);                  // 复数：2i 是虚数
Console.WriteLine(<%sci 2 * pi # 到行尾的注释
%>);
```
```output
1000.5
[1, 2, 3]
[[1, 2],
[3, 4]]
[0, 1, 2, 3, 4]
[0, 0.25, 0.5, 0.75, 1]
[0, 3, 6, 9]
(3, 2)
6.283185307179586
```

方括号可以拼接数组：`[A, B]` 左右并排（行数相同），`[A; B]` 上下叠放（列数相同）。在 `[A, v]` 里，项数等于 `A` 的行数的向量是一列；在 `[A; v]` 里是一行。

```csharp
NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
NDArray<Double> v = <%sci [5, 6] %>;
Console.WriteLine(<%sci [A, v'] %>);
Console.WriteLine(<%sci [A; v] %>);
Console.WriteLine(<%sci [A, A; A, A] %>);
```
```output
[[1, 2, 5],
[3, 4, 6]]
[[1, 2],
[3, 4],
[5, 6]]
[[1, 2, 1, 2],
[3, 4, 3, 4],
[1, 2, 1, 2],
[3, 4, 3, 4]]
```

复数的单位没有名字（`i` 是变量，比如 `for i in 0 .. n`）：写 `1i`。只有操作数是复数时结果才是复数：`1 + 2` 是 `Double`，`1 + 2i` 是 `Complex`。

## 运算符 {#operators}

从优先级最低到最高：

| 运算符 | 含义 |
|---|---|
| `\|\|` | 数的"或"（遇到答案就停止） |
| `&&` | 数的"与"（遇到答案就停止） |
| `\|` | 数组的"或"：不是 0 的项为真 |
| `&` | 数组的"与" |
| `!` | 非 |
| `< <= > >= == !=` | 比较：数得到 `Boolean`，数组得到由 1 和 0 组成的数组 |
| `..` | 区间 `a .. b`（数 a, a + 1, ... b - 1） |
| `+ -` | 和、差（数可以和数组一起） |
| `* / .* ./ \` | `*` 矩阵乘积（向量是一列），或按数缩放；`/` 数组除以数；`.*` `./` 逐项乘除；`A \ b` 解 `A x = b` |
| `-x` `+x` | 符号 |
| `^ .^` | `^` 数的幂，或方阵的整数次幂；`.^` 逐项的幂（作用在左边） |
| `'` `.'` | 转置；复数的 `A'` 是共轭转置，`A.'` 是普通转置 |

所以 `-2 ^ 2` 是 -4，`1 .. 3 + 2` 是 `1 .. 5`。

```csharp
NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
NDArray<Double> B = <%sci [0, 1; 1, 0] %>;
Console.WriteLine(<%sci A * B %>);        // 矩阵乘积
Console.WriteLine(<%sci A .* B %>);       // 逐项乘积
Console.WriteLine(<%sci A .^ 2 %>);       // 每一项的平方
Console.WriteLine(<%sci A ^ 2 %>);        // A * A
Console.WriteLine(<%sci A' %>);           // 转置
Console.WriteLine(<%sci 2 * A + 1 %>);    // 数作用在每一项上
Console.WriteLine(<%sci -2 ^ 2 %>);
```
```output
[[2, 1],
[4, 3]]
[[0, 2],
[3, 0]]
[[1, 4],
[9, 16]]
[[7, 10],
[15, 22]]
[[1, 3],
[2, 4]]
[[3, 5],
[7, 9]]
-4
```

### 比较与逻辑 {#logic}

数组的比较得到由 1 和 0 组成的数组（*逻辑*数组，`IsLogical`；形状像运算符一样广播：`A > [2, 4, 9]` 把 `A` 的每一行和这一行比较）。`&`、`|`、`!` 组合它们，`any`、`all`、`find`、`isequal` 查看它们。

```csharp
NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
Console.WriteLine(<%sci v > 0 %>);
Console.WriteLine(<%sci (v > 0) & (v < 4) %>);
Console.WriteLine(<%sci any(v > 4) %> + " " + <%sci all(v > 4) %>);
Console.WriteLine(<%sci find(v < 0) %>);                  // 为真的项的位置
Console.WriteLine(<%sci isequal(v, v + 0) %>);
Console.WriteLine(<%sci 1 < 2 && 3 < 2 || !(1 > 2) %>);
```
```output
[1, 0, 1, 0, 0]
[0, 0, 1, 0, 0]
True False
[1, 3]
True
True
```

## 下标 {#indexing}

第一项是 0。`:` 表示这一维的全部，`a .. b` 是一部分（不含终点），`end` 是该维的大小。

```csharp
NDArray<Double> A = <%sci [1, 2, 3; 4, 5, 6; 7, 8, 9] %>;
Console.WriteLine(<%sci A[1, 2] %>);               // 一项
Console.WriteLine(<%sci A[1, :] %>);               // 一行
Console.WriteLine(<%sci A[:, 0] %>);               // 一列
Console.WriteLine(<%sci A[0 .. 2, 1 .. 3] %>);     // 一部分
Console.WriteLine(<%sci A[end - 1, end - 1] %>);   // 最后一项
Console.WriteLine(<%sci A[[2, 0], :] %>);          // 第 2 行和第 0 行
Console.WriteLine(<%sci (A * A)[1, 2] %>);         // 任何值都可以取下标
```
```output
6
[4, 5, 6]
[1, 4, 7]
[[2, 3],
[5, 6]]
9
[[7, 8, 9],
[1, 2, 3]]
96
```

`end` 是被索引的值这一维的大小，值可以是任何东西：名字、调用、括号、另一个下标（`(A + 1)[end - 1]`、`A[end - 1, :][end - 1]`）。不是名字的值只计算一次。

### 逻辑下标 {#logical-index}

逻辑数组作下标时，它说明取哪些项，而不是位置：`v[v > 2]`。数的列表才是位置的列表（`v[[1, 0, 1]]`）。矩阵可以用同形状的掩码（结果是向量，项按行取），或者在两个下标的形式里用行掩码或列掩码。

```csharp
NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
Console.WriteLine(<%sci v[v > 2] %>);
Console.WriteLine(<%sci v[(v < 0) | (v == 5)] %>);
Console.WriteLine(<%sci v[[1, 0, 1]] %>);

NDArray<Double> A = <%sci [1, -2; -3, 4] %>;
Console.WriteLine(<%sci A[A > 0] %>);
Console.WriteLine(<%sci A[A[:, 0] > 0, :] %>);     // 第一项为正的行
```
```output
[5, 3]
[5, -1, -4]
[-1, 5, -1]
[1, 4]
[[1, -2]]
```

### 赋值 {#assign}

`=` 左边的下标会改变数组（数组是引用：`B = A` 是同一个数组，`copy(A)` 是新的数组）。

```csharp
NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
<%sci
    A[0, 1] = 20;           # 一项
    A[1, :] = [7, 8];       # 一行（向量，或数）
    A[:, 0] += 1;           # 一列
%>;
Console.WriteLine(A);

NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
<%sci v[v < 0] = 0; %>;                    // 给每个为真的项一个数
Console.WriteLine(v);
<%sci v[v > 2] = [10, 20]; %>;             // 向量：每个为真的项一个值
Console.WriteLine(v);
```
```output
[[2, 20],
[8, 8]]
[5, 0, 3, 0, 0]
[10, 0, 20, 0, 0]
```

矩阵的两个下标可以是列表、区间或掩码，这时赋值修改的是一个块：数放进块里的每一项，项数相同的向量或矩阵按行依次放入。

```csharp
NDArray<Double> B = <%sci [1, -2, 3; -4, 5, -6; 7, 8, -9] %>;
<%sci B[B[:, 0] < 0, :] = 0; %>;                    // 第一项为负的那些行
Console.WriteLine(B);
<%sci B[[0, 2], [0, 2]] = [10, 20; 30, 40]; %>;     // 四个角上的四项
Console.WriteLine(B);
```
```output
[[1, -2, 3],
[0, 0, 0],
[7, 8, -9]]
[[10, -2, 20],
[0, 0, 0],
[30, 8, 40]]
```

## 语句 {#statements}

| 语句 | 含义 |
|---|---|
| `let x = e;` | 块的变量；类型是 `e` 的类型（`let s = 0;` 是 `Double`，`let s = 0i;` 是 `Complex`） |
| `x = e;` `x += e;` `-=` `*=` `/=` `.*=` `./=` `^=` `.^=` | 给块的变量或宿主的变量赋值（`let` 没有创建过的名字） |
| `A[i] = e;` `A[i, j] = e;` | 给一项、一行、一列或掩码选中的项赋值 |
| `for x in v { ... }` | `x` 依次取向量或区间的项（矩阵按行）；`for x in a .. b step s { ... }` 有步长（`10 .. 0 step -2` 递减；`step` 只在这个位置是特殊的词，不是关键字） |
| `while c { ... }` | |
| `if c { ... } else if c { ... } else { ... }` | |
| `break;` `continue;` | 作用于最近的 `for` 或 `while`（循环之外是错误） |
| `e;` | 表达式：对宿主的调用，`print(x);` |
| `return e;` | 在函数里是它的值，在块里是块的值 |
| `fn f(x, A: array): array { ... }` | 函数 |

循环里的 `let` 是循环的变量；块的变量在它的花括号之后看不到。`let for in while if else break continue return fn` 是关键字。宿主的变量如果叫这些名字（或 `end`），像 C# 一样写成 `@`开头：`@if`、`@for`、`@end`（见"宿主的名字"）。

```csharp
Double a = 0;
<%sci
    let n = 0;
    while n < 10 {
        n += 1;
        if mod(n, 3) == 0 { continue; }
        if n > 8 { break; }
        a += n;
    }
%>;
Console.WriteLine(a);
```
```output
27
```

### 宿主的名字 {#host-names}

以 `@` 开头的名字一定是宿主的名字：它不是 sci 的关键字、不是库的函数、也不是 `pi`。宿主里它没有 `@`（`@if` 就是 C# 的变量 `if`）。名字能出现的地方都可以用它：变量、`let`、赋值、`fn` 和 lambda 的参数、调用（`@sin(x)` 是宿主的方法 `sin`，不是库的函数）、下标。单独的 `end` 仍然是这一维的大小，`@end` 是宿主的变量 `end`。

```csharp
Double @if = 3;
Double @end = 7;
Double r = <%sci let @while = 2; @if = @while + 1; @if * @end %>;
Console.WriteLine(r);
```
```output
21
```

### 函数 {#fn}

`fn` 声明块的函数。参数类型是 `num`（`Double`，默认）、`array`（`NDArray<Double>`）、`complex` 和 `carray`；结果是其中之一，或 `: void`。函数能看到块和宿主的变量，能调用自己和在它之前声明的函数。没有重载，也没有默认值。

```csharp
Double r = <%sci
    fn fact(n: num): num { if n <= 1 { return 1; } return n * fact(n - 1); }
    fn scaled(A: array, k: num): array { return A * k; }
    print(scaled([1, 2], 3));
    fact(5)
%>;
Console.WriteLine(r);
```
```output
[3, 6]
120
```

### Lambda {#lambda}

lambda 是接受它的函数（`quad`、`fzero`、`ode` ...）的参数：`x => x ^ 2`、`(a, b) => a * b`。函数体是一个表达式，或花括号里的语句；值是最后一个表达式或 `return`。lambda 可以放进变量：`let f = x => x * 3;` 或 `let g = (a, b) => a - b;`：它的参数和结果是数（`Func<Double, Double>`、`Func<Double, Double, Double>`）；有其他类型的函数用 `fn`。

```csharp
Console.WriteLine(<%sci quad(x => x ^ 2, 0, 3) %>);
Console.WriteLine(<%sci round(fzero(x => cos(x) - x, 0, 1) * 1e6) / 1e6 %>);
Console.WriteLine(<%sci round(quad(x => { let y = x * x; y + 1 }, 0, 1) * 1e6) / 1e6 %>);
Console.WriteLine(<%sci let f = x => x * 3; quad(f, 0, 1) + f(2) %>);          // a lambda in a variable
Console.WriteLine(<%sci let s = 0; for i in 10 .. 0 step -3 { s = s * 10 + i; } s %>);   // 10, 7, 4, 1
```
```output
9
0.739085
1.333333
7.5
10741
```

### 多个结果 {#multi}

`[a, b] = f(x);` 取有多个结果的函数的结果（`let [a, b] = ...` 创建变量）。名字的个数决定是哪个函数。

```csharp
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
NDArray<Double> v = <%sci [3, 1, 2] %>;
<%sci
    let [Q, R] = qr(A);
    let [s, k] = sort(v);
    print(round(norm(Q * R - A)));
    print(s);
    print(k);
%>;
```
```output
0
[1, 2, 3]
[1, 2, 0]
```

## 函数 {#functions}

不是关键字、又在下表里的名字是库的函数；其他名字都是对宿主方法的调用（`f(x)`）。

| 类别 | 函数 |
|---|---|
| 逐项（数或数组） | `sin cos tan asin acos atan sinh cosh tanh exp log log2 log10 sqrt abs floor ceil round sign`，`atan2 mod` |
| 形状 | `zeros(n)` `zeros(r, c)` `ones eye linspace range reshape(A, r, c) diag kron outer cross transpose rows cols len copy` |
| 归约 | `sum mean min max prod cumsum cumprod diff sort argmax argmin var std median cov corr`；数组按它的项的列表处理；`var` 和 `std` 除以 n - 1；`[m, k] = max(v)` 还给出位置 |
| 线性代数 | `norm dot det inv trace solve eig eigsym svd rank cond pinv lstsq chol expm sqrtm qr lu` |
| 多项式、表 | 系数从最低次开始（`[1, 2, 3]` 是 1 + 2x + 3x^2）：`polyfit(x, y, degree) polyval(c, x) roots(c) interp(x, y, xi) trapz(y, x)` |
| 随机数 | `rand(n) randn(n)` 向量，`rand(r, c)` 矩阵，`seed(k);` 让它们重新相同 |
| 函数的数值方法 | `quad simpson romberg fzero bisect newton secant fmin deriv deriv2` |
| 向量函数的数值方法 | `grad jacobian fminsearch fminunc lsqnonlin` |
| 方程 | `ode(f, t0, t1, y0)`、`ode(f, times, y0)`、`odestiff` |
| 特殊函数 | `gamma gammaln digamma erf erfc erfinv expm1 factorial nchoosek beta gammainc betainc besselj bessely besseli besselk` |
| 信号 | `fft ifft fft2 ifft2 conv fftfreq dct idct hann hamming blackman` |
| 判断 | `any all find isequal` |

```csharp
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
Console.WriteLine(<%sci det(A) %>);
Console.WriteLine(<%sci inv(A) %>);
Console.WriteLine(<%sci eigsym(A) %>);                  // 对称矩阵的特征值，升序
Console.WriteLine(<%sci sum([1, 2, 3, 4]) + mean([1, 2, 3, 4]) %>);
Console.WriteLine(<%sci cumsum(1 .. 5) %>);
Console.WriteLine(<%sci round(polyfit([0, 1, 2], [1, 3, 7], 2) * 1e6) / 1e6 %>);   // 1 + 1 x + 1 x^2
Console.WriteLine(<%sci polyval([1, 1, 1], 3) %>);
```
```output
11
[[0.2727272727272727, -0.09090909090909091],
[-0.09090909090909091, 0.36363636363636365]]
[2.381966011250105, 4.618033988749895]
12.5
[1, 3, 6, 10]
[1, 1, 1]
13
```

```csharp
// 统计：数组按它的项的列表处理。var 和 std 除以 n - 1。
NDArray<Double> d = <%sci [2, 4, 4, 4, 5, 5, 7, 9] %>;
Console.WriteLine(<%sci mean(d) %> + " " + <%sci median(d) %> + " " + <%sci max(d) %> + " " + <%sci argmax(d) %>);
Console.WriteLine(<%sci round(std(d) * 1000) / 1000 %>);
Console.WriteLine(<%sci diff(d) %>);
Console.WriteLine(<%sci sort([3, 1, 2]) %>);

// 形状。
Console.WriteLine(<%sci reshape(1 .. 7, 2, 3) %>);
Console.WriteLine(<%sci diag([1, 2, 3]) %>);
Console.WriteLine(<%sci eye(2) + zeros(2, 2) + ones(2, 2) %>);
Console.WriteLine(<%sci cross([1, 0, 0], [0, 1, 0]) %>);
Console.WriteLine(<%sci len([4, 5, 6]) %> + " " + <%sci rows(eye(3)) %> + " " + <%sci cols(zeros(2, 5)) %>);
```
```output
5 4.5 9 7
2.138
[2, 0, 0, 1, 0, 2, 2]
[1, 2, 3]
[[1, 2, 3],
[4, 5, 6]]
[[1, 0, 0],
[0, 2, 0],
[0, 0, 3]]
[[2, 1],
[1, 2]]
[0, 0, 1]
3 3 5
```

```csharp
// 分解：[Q, R] = qr(A)、[L, U, P] = lu(A)（P A = L U）、[U, S, V] = svd(A)、[V, D] = eigsym(S)。
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
<%sci
    let [L, U, P] = lu(A);
    print(round(norm(P * A - L * U)));
%>;
Console.WriteLine(<%sci round(svd(A) * 1000) / 1000 %>);
Console.WriteLine(<%sci round(chol(A) * 1000) / 1000 %>);
Console.WriteLine(<%sci rank(A) %> + " " + <%sci round(cond(A) * 1000) / 1000 %>);
Console.WriteLine(<%sci round(expm(zeros(2, 2))) %>);
```
```output
0
[4.618, 2.382]
[[2, 0],
[0.5, 1.658]]
2 1.939
[[1, 0],
[0, 1]]
```

```csharp
// 随机数：seed(k) 让它们重新相同。
<%sci seed(7); %>;
NDArray<Double> a = <%sci rand(3) %>;
<%sci seed(7); %>;
NDArray<Double> b = <%sci rand(3) %>;
Console.WriteLine(<%sci isequal(a, b) %> + " " + <%sci all(a >= 0) && all(a < 1) %>);

// 特殊函数和信号。
Console.WriteLine(<%sci round(gamma(5)) %> + " " + <%sci nchoosek(5, 2) %> + " " + <%sci round(erf(10) * 1000) / 1000 %>);
Console.WriteLine(<%sci round(abs(fft([1, 0, 0, 0])) * 1000) / 1000 %>);
Console.WriteLine(<%sci conv([1, 1], [1, 1]) %>);
```
```output
True True
24 10 1
[1, 1, 1, 1]
[1, 2, 1]
```

### 方程与优化 {#numerics}

```csharp
// y'' = -y，y(0) = 0，y'(0) = 1 的解是 sin(t)。
NDArray<Double> y = <%sci ode((t, y) => [y[1], -y[0]], 0, 3.141592653589793, [0, 1]) %>;
Console.WriteLine(<%sci abs(y[end - 1, 0]) < 1e-5 %>);

// (x - 2)^2 + 1 的最小值，和 x^3 - 2 的根。
Console.WriteLine(<%sci round(fmin(x => (x - 2) ^ 2 + 1, 0, 5) * 1e6) / 1e6 %>);
Console.WriteLine(<%sci round(newton(x => x ^ 3 - 2, 1) * 1e6) / 1e6 %>);

// 向量的函数。
NDArray<Double> m = <%sci fminsearch(p => (p[0] - 1) ^ 2 + (p[1] + 2) ^ 2, [0, 0]) %>;
Console.WriteLine(<%sci norm(m - [1, -2]) < 1e-3 %>);
```
```output
True
2
1.259921
True
```

## 复数 {#complex}

宿主里 `Complex` 和 `NDArray<Complex>` 类型的变量是语言的值，`Double` 和 `NDArray<Double>` 可以和它们一起运算（`R * Z`、`z * 2`、`[Z, [0; 1]]`）。

| | |
|---|---|
| `+ - * / .* ./ .^ ^ \ '` | 和实数一样；`Z \ b`、`det`、`inv`、`trace`、`solve` 是复矩阵的版本 |
| `== !=` | 相等或不等 |
| `< <= > >=` | 比较实部（和 MATLAB 一样） |
| `min max` | 模最小或最大的数（模相同时看辐角） |
| `floor ceil round` | 分别作用于实部和虚部 |
| `real imag abs arg conj`、`complex(re, im)` | 数或每一项的各部分；`abs` 是模，`arg` 是辐角 |
| `sin cos tan exp log sqrt ...` | 复数函数：`sqrt(-4 + 0i)` 是 `2i` |
| `sum mean norm dot` | `dot(a, b)` 对第一个向量取共轭 |
| `fft(v) ifft(v)` | 任意长度向量的傅里叶变换 |
| `eig svd rank cond pinv` | 也用于复矩阵 |

```csharp
Console.WriteLine(<%sci (1 + 2i) * (3 - 1i) %>);
Console.WriteLine(<%sci abs(3 + 4i) %>);
Console.WriteLine(<%sci sqrt(-4 + 0i) %>);
Console.WriteLine(<%sci abs(roots([1, 0, 1])) %>);      // x^2 + 1 的根是复数：-i 和 i
Console.WriteLine(<%sci let s = 0i; for z in [1i, 2, 3i] { s += z; } s %>);
```
```output
(5, 5)
5
(0, 2)
[1, 1]
(2, 4)
```

块的变量取它的第一个值的类型：`let s = 0;` 是 `Double`，之后 `s += 1i` 就是 C# 的错误。

## 稀疏矩阵 {#sparse}

```csharp
// 二阶差分矩阵，三对角，6 行。
SparseMatrix<Double> S = <%sci
    let n = 6;
    let i = [0, 1, 2, 3, 4, 5, 0, 1, 2, 3, 4, 1, 2, 3, 4, 5];
    let j = [0, 1, 2, 3, 4, 5, 1, 2, 3, 4, 5, 0, 1, 2, 3, 4];
    let v = [2, 2, 2, 2, 2, 2, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1];
    sparse(i, j, v, n, n)
%>;
Console.WriteLine(<%sci nnz(S) %>);
Console.WriteLine(<%sci S[1, 1] %> + " " + <%sci S[1, 2] %> + " " + <%sci S[1, 4] %>);
Console.WriteLine(<%sci S[1, :] %>);                    // 一行，作为向量
Console.WriteLine(<%sci norm(S * ones(6) - [1, 0, 0, 0, 0, 1]) < 1e-12 %>);
NDArray<Double> x = <%sci S \ [1, 0, 0, 0, 0, 1] %>;
Console.WriteLine(<%sci norm(x - ones(6)) < 1e-10 %>);
```
```output
16
2 -1 0
[-1, 2, -1, 0, 0, 0]
True
True
```

稀疏矩阵的运算符：`S * x`、`S * 2`、`S * T`（稀疏矩阵）、`S + T`、`S - T`、`-S`、`S'`、`S[i, j]`、`S[i, :]`、`S[:, j]`、`S[rows, columns]`（列表、区间和掩码得到稀疏的一部分）、`S \ b`（分解），以及函数 `sparse speye full nnz diag rows cols cg bicgstab`。稀疏矩阵可以是复的（`sparse(Z)`），也可以和实的混合运算；复矩阵的 `cg` 需要 Hermitian 正定矩阵。`S[i, j] = x;`（以及 `+=` 等）修改一项：值被存入、替换，为 0 时被删除；它会重新生成数组，代价是矩阵的值的个数（要生成大矩阵请用 `sparse(i, j, v, rows, columns)`）。

## 宿主 {#host}

C# 方法的变量就是块的变量（类型见"值与类型"表）；不是语言函数的名字是对宿主方法的调用（类的静态方法或局部函数）。

```csharp
Double Square(Double x) => x * x;
NDArray<Double> v = <%sci [1, 2, 3] %>;
Console.WriteLine(<%sci Square(3) + sum(v) %>);

Double scale = 10;
<%sci v[0] = scale; scale = 1; %>;                 // 宿主的变量被改变
Console.WriteLine(v + " " + scale);
```
```output
15
[10, 2, 3] 1
```

- 只有一个表达式的块就是这个表达式；语句被翻译成立即调用的函数：`(() => { ... return last; })()`。
- 标记形式 ``` ``sci 4 / 2 ``` 是一个表达式（它后面的 `;` 是 C# 的）；``` ``sci { x += 1; y = x * 2; } ``` 是花括号里的一块语句，和 `<%sci ... %>` 一样（最后一个表达式是它的值；`}` 后面的 `;` 是 C# 的）。
- `print(x)` 把数或数组写到控制台。
- 嵌入的块用名字 `<%sci ... %>`，或全名 `<%System.ScientificComputing.Scientific ... %>`。

## 例子 {#examples}

最小二乘拟合直线，以及拟合的误差：

```csharp
NDArray<Double> x = <%sci linspace(0, 4, 5) %>;
NDArray<Double> y = <%sci 2 * x + 1 + [0.1, -0.1, 0.1, -0.1, 0.1] %>;
NDArray<Double> A = <%sci [x; ones(5)]' %>;            // 两行，转置后是两列：x 和 1
NDArray<Double> c = <%sci lstsq(A, y) %>;              // y = c[0] x + c[1]
Console.WriteLine(<%sci round(c * 100) / 100 %>);
Console.WriteLine(<%sci norm(A * c - y) < 0.3 %>);
```
```output
[2, 1.02]
True
```

幂迭代，求矩阵的最大特征值：

```csharp
NDArray<Double> A = <%sci [2, 1; 1, 3] %>;
Double lambda = <%sci
    let v = [1, 1];
    for k in 0 .. 50 {
        v = A * v;
        v = v / norm(v);
    }
    dot(v, A * v)
%>;
Console.WriteLine(<%sci abs(lambda - max(eigsym(A))) < 1e-9 %>);
```
```output
True
```

稀疏矩阵上的共轭梯度法：

```csharp
SparseMatrix<Double> S = <%sci
    let i = [0, 1, 2, 0, 1, 1, 2];
    let j = [0, 1, 2, 1, 0, 2, 1];
    sparse(i, j, [4, 4, 4, -1, -1, -1, -1], 3, 3)
%>;
NDArray<Double> x = <%sci let [x, n] = cg(S, [1, 2, 3]); x %>;
Console.WriteLine(<%sci norm(S * x - [1, 2, 3]) < 1e-8 %>);
```
```output
True
```

## 错误 {#errors}

代码的错误在文件里它们的位置报告：不认识的字符、语法错误、超过两个下标、不在循环里的 `break`。类型对不上是块处的 C# 错误。值的错误是 `ArgumentException`。

```csharp
try
{
    NDArray<Double> v = <%sci [1, 2, 3] %>;
    NDArray<Double> m = <%sci [1, 2] > 1 %>;
    Console.WriteLine(<%sci v[m] %>);
}
catch (ArgumentException e)
{
    Console.WriteLine(e.Message);
}
```
```output
the mask has 2 items, and 3 are needed
```

## 限制 {#limits}

- 数是 `Double` 和 `Complex`；没有整数、没有单位、没有字符串（文本是宿主的变量）。复数有自己的顺序：`< <= > >=` 比较实部，`min max` 比较模。
- `end` 只用于下标（`A[end - 1]`），不能用在别处；宿主的变量如果叫 `end`，写成 `@end`。
- 稀疏矩阵的 `S[i, j] = x;` 的代价是它的值的个数（会重新生成数组）。
- `fn` 没有重载和默认值；放进变量的 lambda，参数和结果都是数。
- `let for in while if else break continue return fn` 是语言的关键字：宿主的变量如果叫这些名字，写成 `@` 开头（`@if`）。

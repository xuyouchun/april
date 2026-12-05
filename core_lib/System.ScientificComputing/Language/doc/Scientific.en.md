<!-- test: import System; import System.ScientificComputing; using System; using System.Numerics; using System.ScientificComputing; using System.ScientificComputing.Sparse; -->
# The language sci {#summary}

`sci` is the language of numbers, vectors and matrices: a block `<%sci ... %>` in C# code holds an expression (or a few statements) written the way mathematics is written on paper, `A \ b`, `A'`, `v[v > 2]`, `0 .. n`, and the compiler turns it into calls of System.ScientificComputing. The variables of the C# method are the variables of the block, and the value of the block is a `Double`, a `Complex`, an `NDArray<Double>`, an `NDArray<Complex>` or a sparse matrix.

Names: `science` (the name), `sci` (the alias), `System.ScientificComputing.Scientific` (the full name). The library needs one line, `import System.ScientificComputing;`. Read this document with `april lang document sci`, one part of it with `april lang document sci --section indexing`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

An expression is the value of the block. The variables of the method are its variables.

```csharp
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;       // a matrix: the rows are separated by ;
NDArray<Double> b = <%sci [1, 2] %>;              // a vector
NDArray<Double> x = <%sci A \ b %>;               // the x of A x = b
Console.WriteLine(x);
Console.WriteLine(<%sci norm(A * x - b) < 1e-12 %>);
```
```output
[0.09090909090909091, 0.6363636363636364]
True
```

Statements are allowed too. The last expression is the value of the block; a block that ends with a statement has no value and is a statement of C#.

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

## Syntax {#syntax}

The code of a block is statements, and at the end an expression that is the value of the block (or only an expression). Spaces and lines do not matter; `#` starts a comment that ends with the line (a `//` is not a comment: the code is not C#, and the end `%>` must not be in a comment).

```text
block      = { statement } [ expression ]

statement  = "let" name "=" expression ";"                       a variable of the block
           | "let" "[" name { "," name } "]" "=" call ";"          the several results of a function
           | "[" name { "," name } "]" "=" call ";"                the same, for variables that exist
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

expression = the operators of the table below, over:
operand    = number | imaginary | name | name "(" [ expression { "," expression } ] ")"
           | "(" expression ")" | "[" row { ";" row } "]"
           | lambda | operand "[" index [ "," index ] "]"            any operand can be indexed
row        = expression { "," expression }
index      = ":" | expression                                       ("end" is the size of the dimension)
lambda     = name "=>" body | "(" name { "," name } ")" "=>" body
body       = expression | "{" { statement } [ expression ] "}"
number     = 12  2.5  1e-3        imaginary = 2i  1.5i  1e3i
```

## Values and types {#values}

| value | type of C# | written as |
|---|---|---|
| a number | `Double` | `3`, `2.5`, `1e-3`, `pi` |
| a complex number | `Complex` (System.Numerics) | `2i`, `3 + 2i` |
| a vector or a matrix | `NDArray<Double>` | `[1, 2, 3]`, `[1, 2; 3, 4]` |
| a complex vector or matrix | `NDArray<Complex>` | `[1, 2i]` |
| a sparse matrix | `SparseMatrix<Double>`, `ComplexSparseMatrix` | `sparse(A)` |
| a logical array | `NDArray<Double>` with `IsLogical` | `v > 2` |

The language does not know these types: each operator and each function is a call of a method of the class `Sci`, and C# chooses the overload from the types of the values. A type that does not fit is an error of C# at the block (`no overload for Sci.Divide(Double, NDArray)`). A mistake of the values (a size that is not right, an index out of the array) is an `ArgumentException` when the program runs.

A number and an array go together: the number is applied to every item (`v + 1`, `2 * A`). Two arrays of one operator have the same shape, or shapes that can be broadcast (a dimension of 1 is repeated: a row and a column give a matrix), except in the product of matrices.

## Literals {#literals}

```csharp
Console.WriteLine(<%sci 1e3 + 0.5 %>);               // numbers are Doubles
Console.WriteLine(<%sci [1, 2, 3] %>);               // a vector
Console.WriteLine(<%sci [1, 2; 3, 4] %>);            // a matrix: , separates the items of a row, ; the rows
Console.WriteLine(<%sci 0 .. 5 %>);                  // the numbers 0 ... 4 (the end is not in it)
Console.WriteLine(<%sci linspace(0, 1, 5) %>);       // 5 numbers from 0 to 1 (the end is in it)
Console.WriteLine(<%sci range(0, 10, 3) %>);         // from 0 up to 10 (not in it) with the step 3
Console.WriteLine(<%sci 3 + 2i %>);                  // a complex number: 2i is the imaginary one
Console.WriteLine(<%sci 2 * pi # a comment to the end of the line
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

Brackets join arrays: `[A, B]` puts them side by side (the same number of rows), `[A; B]` one under the other (the same number of columns). A vector is a column in `[A, v]` when it has as many items as `A` has rows, and a row in `[A; v]`.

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

The unit of the complex numbers has no name (`i` is a variable, as in `for i in 0 .. n`): write `1i`. A result is complex only when an operand is: `1 + 2` is a `Double`, `1 + 2i` a `Complex`.

## Operators {#operators}

From the lowest priority to the highest:

| operators | meaning |
|---|---|
| `\|\|` | or, of numbers (stops at the first answer) |
| `&&` | and, of numbers (stops at the first answer) |
| `\|` | or, of arrays: the items that are not 0 are true |
| `&` | and, of arrays |
| `!` | not |
| `< <= > >= == !=` | comparisons: of numbers a `Boolean`, of arrays an array of 1 and 0 |
| `..` | the range `a .. b` (the numbers a, a + 1, ... b - 1) |
| `+ -` | the sum, the difference (a number goes with an array) |
| `* / .* ./ \` | `*` the product of matrices (a vector is a column), or the scale by a number; `/` an array divided by a number; `.*` `./` the products of the items; `A \ b` solves `A x = b` |
| `-x` `+x` | the sign |
| `^ .^` | `^` the power of a number, or of a square matrix by a whole number; `.^` the power of the items (to the left) |
| `'` `.'` | the transpose; `A'` of complex numbers is the conjugate transpose, `A.'` the plain one |

So `-2 ^ 2` is -4, and `1 .. 3 + 2` is `1 .. 5`.

```csharp
NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
NDArray<Double> B = <%sci [0, 1; 1, 0] %>;
Console.WriteLine(<%sci A * B %>);        // the product of matrices
Console.WriteLine(<%sci A .* B %>);       // the product of the items
Console.WriteLine(<%sci A .^ 2 %>);       // the square of each item
Console.WriteLine(<%sci A ^ 2 %>);        // A * A
Console.WriteLine(<%sci A' %>);           // the transpose
Console.WriteLine(<%sci 2 * A + 1 %>);    // a number goes with every item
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

### Comparisons and logic {#logic}

A comparison of arrays gives an array of 1 and 0 (the shapes are broadcast as for the operators: `A > [2, 4, 9]` compares each row of `A` with the row) (a *logical* array, `IsLogical`). `&`, `|` and `!` combine them, and `any`, `all`, `find` and `isequal` look at them.

```csharp
NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
Console.WriteLine(<%sci v > 0 %>);
Console.WriteLine(<%sci (v > 0) & (v < 4) %>);
Console.WriteLine(<%sci any(v > 4) %> + " " + <%sci all(v > 4) %>);
Console.WriteLine(<%sci find(v < 0) %>);                  // the places of the true items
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

## Indexing {#indexing}

The first item is 0. `:` is all of a dimension, `a .. b` a part (without its end), and `end` is the size of the dimension.

```csharp
NDArray<Double> A = <%sci [1, 2, 3; 4, 5, 6; 7, 8, 9] %>;
Console.WriteLine(<%sci A[1, 2] %>);               // an item
Console.WriteLine(<%sci A[1, :] %>);               // a row
Console.WriteLine(<%sci A[:, 0] %>);               // a column
Console.WriteLine(<%sci A[0 .. 2, 1 .. 3] %>);     // a part
Console.WriteLine(<%sci A[end - 1, end - 1] %>);   // the last item
Console.WriteLine(<%sci A[[2, 0], :] %>);          // the rows 2 and 0
Console.WriteLine(<%sci (A * A)[1, 2] %>);         // any value can be indexed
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

`end` is the size of the dimension of the value that is indexed, whatever the value is: a name, a call, a bracket, another index (`(A + 1)[end - 1]`, `A[end - 1, :][end - 1]`). The value that is not a name is computed once.

### Logical indexes {#logical-index}

A logical array as an index tells the items that are taken, not their places: `v[v > 2]`. A list of numbers is a list of places (`v[[1, 0, 1]]`). A matrix has a mask of its shape (the result is a vector, the items are taken by rows), or a mask of its rows or of its columns in the form with two indexes.

```csharp
NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
Console.WriteLine(<%sci v[v > 2] %>);
Console.WriteLine(<%sci v[(v < 0) | (v == 5)] %>);
Console.WriteLine(<%sci v[[1, 0, 1]] %>);

NDArray<Double> A = <%sci [1, -2; -3, 4] %>;
Console.WriteLine(<%sci A[A > 0] %>);
Console.WriteLine(<%sci A[A[:, 0] > 0, :] %>);     // the rows whose first item is positive
```
```output
[5, 3]
[5, -1, -4]
[-1, 5, -1]
[1, 4]
[[1, -2]]
```

### Assignments {#assign}

An index on the left side of `=` changes the array (an array is a reference: `B = A` is the same array, `copy(A)` a new one).

```csharp
NDArray<Double> A = <%sci [1, 2; 3, 4] %>;
<%sci
    A[0, 1] = 20;           # an item
    A[1, :] = [7, 8];       # a row (a vector, or a number)
    A[:, 0] += 1;           # a column
%>;
Console.WriteLine(A);

NDArray<Double> v = <%sci [5, -1, 3, -4, 0] %>;
<%sci v[v < 0] = 0; %>;                    // a number for every item that is true
Console.WriteLine(v);
<%sci v[v > 2] = [10, 20]; %>;             // a vector: one value for each of them
Console.WriteLine(v);
```
```output
[[2, 20],
[8, 8]]
[5, 0, 3, 0, 0]
[10, 0, 20, 0, 0]
```

The two indexes of a matrix can be lists, ranges or masks, and then the assignment changes a block: a number goes to every item of it, and a vector or a matrix of as many items goes row by row.

```csharp
NDArray<Double> B = <%sci [1, -2, 3; -4, 5, -6; 7, 8, -9] %>;
<%sci B[B[:, 0] < 0, :] = 0; %>;                    // the rows whose first item is negative
Console.WriteLine(B);
<%sci B[[0, 2], [0, 2]] = [10, 20; 30, 40]; %>;     // the four items of the corners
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

## Statements {#statements}

| statement | meaning |
|---|---|
| `let x = e;` | a variable of the block; its type is the one of `e` (`let s = 0;` is a `Double`, `let s = 0i;` a `Complex`) |
| `x = e;` `x += e;` `-=` `*=` `/=` `.*=` `./=` `^=` `.^=` | assignment of a variable of the block, or of the host (a name that `let` did not make) |
| `A[i] = e;` `A[i, j] = e;` | assignment to an item, a row, a column, or the items of a mask |
| `for x in v { ... }` | `x` takes the items of a vector or a range (a matrix goes by rows); `for x in a .. b step s { ... }` has a step (`10 .. 0 step -2` goes down; `step` is a word of this place only, not a keyword) |
| `while c { ... }` | |
| `if c { ... } else if c { ... } else { ... }` | |
| `break;` `continue;` | for the nearest `for` or `while` (outside of a loop: an error) |
| `e;` | an expression: a call of the host, `print(x);` |
| `return e;` | in a function its value, in the block the value of the block |
| `fn f(x, A: array): array { ... }` | a function |

A `let` in a loop is a variable of the loop; a variable of the block cannot be seen after its braces. The words `let for in while if else break continue return fn` are keywords. A variable of the host that has one of these names (or `end`) is written with a `@`, as in C#: `@if`, `@for`, `@end` (see *Names of the host*).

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

### Names of the host {#host-names}

A name that starts with `@` is always a name of the host: it is never a keyword of sci, a function of the library or `pi`. The host has it without the `@` (`@if` is the variable `if` of C#). It can be used where a name can: a variable, `let`, an assignment, the params of `fn` and of lambdas, a call (`@sin(x)` is the method `sin` of the host, not the function of the library), an index. A bare `end` is still the size of the dimension, and `@end` is the variable `end` of the host.

```csharp
Double @if = 3;
Double @end = 7;
Double r = <%sci let @while = 2; @if = @while + 1; @if * @end %>;
Console.WriteLine(r);
```
```output
21
```

### Functions {#fn}

`fn` declares a function of the block. The types of the params are `num` (a `Double`, the default), `array` (`NDArray<Double>`), `complex` and `carray`; the result is one of them, or `: void`. A function sees the variables of the block and of the host, calls itself and the functions that were declared before it. There are no overloads and no default values.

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

### Lambdas {#lambda}

A lambda is an argument of a function that takes one (`quad`, `fzero`, `ode` ...): `x => x ^ 2`, `(a, b) => a * b`. Its body is an expression, or statements between braces; the value is the last expression or a `return`. A lambda can be kept in a variable, `let f = x => x * 3;` or `let g = (a, b) => a - b;`: its params and its result are numbers (`Func<Double, Double>`, `Func<Double, Double, Double>`); a function that has other types is a `fn`.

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

### Several results {#multi}

`[a, b] = f(x);` takes the results of a function that has several (`let [a, b] = ...` makes the variables). The count of the names tells the function.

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

## Functions {#functions}

Every name that is not a keyword and is in this list is a function of the library; any other name is a call of a method of the host (`f(x)`).

| group | functions |
|---|---|
| elementwise (a number or an array) | `sin cos tan asin acos atan sinh cosh tanh exp log log2 log10 sqrt abs floor ceil round sign`, `atan2 mod` |
| shapes | `zeros(n)` `zeros(r, c)` `ones eye linspace range reshape(A, r, c) diag kron outer cross transpose rows cols len copy` |
| reductions | `sum mean min max prod cumsum cumprod diff sort argmax argmin var std median cov corr`; an array is a list of its items; `var` and `std` divide by n - 1; `[m, k] = max(v)` gives the place too |
| linear algebra | `norm dot det inv trace solve eig eigsym svd rank cond pinv lstsq chol expm sqrtm qr lu` |
| polynomials, tables | the coefficients are from the lowest degree (`[1, 2, 3]` is 1 + 2x + 3x^2): `polyfit(x, y, degree) polyval(c, x) roots(c) interp(x, y, xi) trapz(y, x)` |
| random | `rand(n) randn(n)` a vector, `rand(r, c)` a matrix, `seed(k);` makes them the same again |
| of a function | `quad simpson romberg fzero bisect newton secant fmin deriv deriv2` |
| of a function of a vector | `grad jacobian fminsearch fminunc lsqnonlin` |
| equations | `ode(f, t0, t1, y0)`, `ode(f, times, y0)`, `odestiff` |
| special | `gamma gammaln digamma erf erfc erfinv expm1 factorial nchoosek beta gammainc betainc besselj bessely besseli besselk` |
| signals | `fft ifft fft2 ifft2 conv fftfreq dct idct hann hamming blackman` |
| sets of values | `any all find isequal` |

```csharp
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
Console.WriteLine(<%sci det(A) %>);
Console.WriteLine(<%sci inv(A) %>);
Console.WriteLine(<%sci eigsym(A) %>);                  // the eigenvalues of a symmetric matrix, ascending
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
// Statistics: an array is read as a list of its items. var and std divide by n - 1.
NDArray<Double> d = <%sci [2, 4, 4, 4, 5, 5, 7, 9] %>;
Console.WriteLine(<%sci mean(d) %> + " " + <%sci median(d) %> + " " + <%sci max(d) %> + " " + <%sci argmax(d) %>);
Console.WriteLine(<%sci round(std(d) * 1000) / 1000 %>);
Console.WriteLine(<%sci diff(d) %>);
Console.WriteLine(<%sci sort([3, 1, 2]) %>);

// Shapes.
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
// The decompositions: [Q, R] = qr(A), [L, U, P] = lu(A) (P A = L U), [U, S, V] = svd(A), [V, D] = eigsym(S).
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
// Random numbers: seed(k) makes them the same again.
<%sci seed(7); %>;
NDArray<Double> a = <%sci rand(3) %>;
<%sci seed(7); %>;
NDArray<Double> b = <%sci rand(3) %>;
Console.WriteLine(<%sci isequal(a, b) %> + " " + <%sci all(a >= 0) && all(a < 1) %>);

// Special functions and signals.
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

### Equations and optimization {#numerics}

```csharp
// The solution of y'' = -y with y(0) = 0, y'(0) = 1 is sin(t).
NDArray<Double> y = <%sci ode((t, y) => [y[1], -y[0]], 0, 3.141592653589793, [0, 1]) %>;
Console.WriteLine(<%sci abs(y[end - 1, 0]) < 1e-5 %>);

// The least of (x - 2)^2 + 1 and a root of x^3 - 2.
Console.WriteLine(<%sci round(fmin(x => (x - 2) ^ 2 + 1, 0, 5) * 1e6) / 1e6 %>);
Console.WriteLine(<%sci round(newton(x => x ^ 3 - 2, 1) * 1e6) / 1e6 %>);

// A function of a vector.
NDArray<Double> m = <%sci fminsearch(p => (p[0] - 1) ^ 2 + (p[1] + 2) ^ 2, [0, 0]) %>;
Console.WriteLine(<%sci norm(m - [1, -2]) < 1e-3 %>);
```
```output
True
2
1.259921
True
```

## Complex numbers {#complex}

`Complex` and `NDArray<Complex>` variables of the host are values of the language, and `Double` and `NDArray<Double>` go with them (`R * Z`, `z * 2`, `[Z, [0; 1]]`).

| | |
|---|---|
| `+ - * / .* ./ .^ ^ \ '` | as for the real numbers; `Z \ b`, `det`, `inv`, `trace`, `solve` are the ones of the complex matrices |
| `== !=` | equal or not |
| `< <= > >=` | compare the real parts (as MATLAB does) |
| `min max` | the number that has the least or the greatest magnitude (the argument decides when they are the same) |
| `floor ceil round` | of the real part and of the imaginary part |
| `real imag abs arg conj`, `complex(re, im)` | the parts of a number or of every item; `abs` is the magnitude, `arg` the phase |
| `sin cos tan exp log sqrt ...` | the complex functions: `sqrt(-4 + 0i)` is `2i` |
| `sum mean norm dot` | `dot(a, b)` conjugates the first vector |
| `fft(v) ifft(v)` | the Fourier transform of a vector of any length |
| `eig svd rank cond pinv` | also for complex matrices |

```csharp
Console.WriteLine(<%sci (1 + 2i) * (3 - 1i) %>);
Console.WriteLine(<%sci abs(3 + 4i) %>);
Console.WriteLine(<%sci sqrt(-4 + 0i) %>);
Console.WriteLine(<%sci abs(roots([1, 0, 1])) %>);      // the roots of x^2 + 1 are complex: -i and i
Console.WriteLine(<%sci let s = 0i; for z in [1i, 2, 3i] { s += z; } s %>);
```
```output
(5, 5)
5
(0, 2)
[1, 1]
(2, 4)
```

A variable of the block takes the type of its first value: `let s = 0;` is a `Double`, and `s += 1i` is then an error of C#.

## Sparse matrices {#sparse}

```csharp
// The matrix of the second difference, tridiagonal, of 6 rows.
SparseMatrix<Double> S = <%sci
    let n = 6;
    let i = [0, 1, 2, 3, 4, 5, 0, 1, 2, 3, 4, 1, 2, 3, 4, 5];
    let j = [0, 1, 2, 3, 4, 5, 1, 2, 3, 4, 5, 0, 1, 2, 3, 4];
    let v = [2, 2, 2, 2, 2, 2, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1];
    sparse(i, j, v, n, n)
%>;
Console.WriteLine(<%sci nnz(S) %>);
Console.WriteLine(<%sci S[1, 1] %> + " " + <%sci S[1, 2] %> + " " + <%sci S[1, 4] %>);
Console.WriteLine(<%sci S[1, :] %>);                    // a row, as a vector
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

The operators of the sparse matrices: `S * x`, `S * 2`, `S * T` (a sparse matrix), `S + T`, `S - T`, `-S`, `S'`, `S[i, j]`, `S[i, :]`, `S[:, j]`, `S[rows, columns]` (lists, ranges and masks give a sparse part), `S \ b` (a decomposition), and the functions `sparse speye full nnz diag rows cols cg bicgstab`. A sparse matrix can be complex (`sparse(Z)`); it mixes with the real ones, and `cg` of a complex one needs a Hermitian positive definite matrix. `S[i, j] = x;` (and `+=` ...) changes an item: a value is stored, replaced, or removed when it is 0; it makes the arrays again, so it costs the number of the values of the matrix (to make a big matrix use `sparse(i, j, v, rows, columns)`).

## The host {#host}

The variables of the C# method are the variables of the block (their types are the ones of the table of values), and a name that is not a function of the language is a call of a method of the host (a static method of the class, or a local function).

```csharp
Double Square(Double x) => x * x;
NDArray<Double> v = <%sci [1, 2, 3] %>;
Console.WriteLine(<%sci Square(3) + sum(v) %>);

Double scale = 10;
<%sci v[0] = scale; scale = 1; %>;                 // the variables of the host are changed
Console.WriteLine(v + " " + scale);
```
```output
15
[10, 2, 3] 1
```

- A block that is only an expression is that expression; statements are translated to a function that is called at once, `(() => { ... return last; })()`.
- The flag form ``` ``sci 4 / 2 ``` is an expression (a `;` after it is the one of C#); ``` ``sci { x += 1; y = x * 2; } ``` is a block of statements between braces, as `<%sci ... %>` is (the last expression is its value; the `;` after the `}` is the one of C#).
- `print(x)` writes a number or an array to the console.
- A block of an other kind of language is told by its name, `<%sci ... %>`, or by its full name, `<%System.ScientificComputing.Scientific ... %>`.

## Examples {#examples}

Fitting a line by the least squares, and the error of the fit:

```csharp
NDArray<Double> x = <%sci linspace(0, 4, 5) %>;
NDArray<Double> y = <%sci 2 * x + 1 + [0.1, -0.1, 0.1, -0.1, 0.1] %>;
NDArray<Double> A = <%sci [x; ones(5)]' %>;            // two rows, the transpose has two columns: x and 1
NDArray<Double> c = <%sci lstsq(A, y) %>;              // y = c[0] x + c[1]
Console.WriteLine(<%sci round(c * 100) / 100 %>);
Console.WriteLine(<%sci norm(A * c - y) < 0.3 %>);
```
```output
[2, 1.02]
True
```

The power iteration, the largest eigenvalue of a matrix:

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

The conjugate gradient on a sparse matrix:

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

## Errors {#errors}

The errors of the code are told at their places in the file: an unknown character, a syntax error, more than two indexes, a `break` that is not in a loop. A type that does not fit is an error of C# at the block. A mistake of the values is an `ArgumentException`.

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

## Limits {#limits}

- The numbers are `Double` and `Complex`; there are no integers, no units, no strings (a text is a variable of the host). Complex numbers have an order of their own: `< <= > >=` tell the real parts, `min max` the magnitudes.
- `end` is for the indexes (`A[end - 1]`), not for other places; a variable of the host that is called `end` is written `@end`.
- `S[i, j] = x;` of a sparse matrix costs the number of its values (it makes the arrays again).
- `fn` has no overloads and no default values; a lambda that is kept in a variable has numbers as params and as its result.
- The words `let for in while if else break continue return fn` are keywords of the language: a variable of the host that has such a name is written with `@` (`@if`).

# The language `sci`

> The documentation of the language for its users (the syntax, the values, the operators, the indexes, the statements, the functions, with examples that are run by the tests) is
> in the resources of the library, in English and Chinese: `april lang document sci` (`--lang zh`, `--section indexing`; docs/lang-command.md). The files are
> `core_lib/System.ScientificComputing/Language/doc/Scientific.en.md` and `Scientific.zh.md`. This file is the reference of what the language has and of how it is made.

`<%sci ... %>` (also ``sci x and ``science) is a language of System.ScientificComputing: an expression of numbers, vectors and matrices. It is written as a dialect
(`core_lib/System.ScientificComputing/Language/Scientific.dialect`, docs/dialect.md; its helpers are in `Scientific.cs`, a part of the same class) and it is in the library: `import System.ScientificComputing;` is all that a program
needs. Its full name is `System.ScientificComputing.Scientific` (`using lang s = System.ScientificComputing.Scientific;`).

The code of a block is **an expression**, or **statements** that may have an expression at their end. The variables of the host (the method that has the block) are
its variables, and a name that is not a function of the language is a call of a method of the host. The value of the block has the type of the expression: `Double`, or
`NDArray<Double>` (a block of statements without a last expression has no value: it is a statement of the host, `<%sci ... %>;`).

```
NDArray<Double> A = <%sci [4, 1; 1, 3] %>;
NDArray<Double> x = <%sci A \ [1, 2] %>;                   // the solution of A x = b
Double d = <%sci det(A) + norm(x) # a comment %>;

Double s = 0.0;
<%sci for k in 0 .. 5 { s += k; } %>;                       // s is a variable of the host
Double t = <%sci let a = 2; let b = a * 3; b + 1 %>;        // let: a variable of the block; the last expression is the value
```

## What there is

| | |
|---|---|
| numbers | `1`, `2.5`, `1e-3` (all are `Double`), `pi`; `2i`, `1.5i` are imaginary numbers (`Complex`, see below) |
| vector, matrix | `[1, 2, 3]`, `[1, 2; 3, 4]` (the items of a row are separated by `,`, the rows by `;`) |
| `[A, B]` `[A; B]` | the items can be vectors and matrices: `[A, B]` puts them side by side (the same number of rows; a vector that has as many items as the matrix has rows is a column), `[A; B]` one under the other (the same number of columns; a vector is a row). Numbers and vectors only: `[v, 3, w]` is a vector, `[v; w]` a matrix |
| range | `0 .. n` the numbers 0, 1, ... n - 1 (the end is not in it); `range(a, b, step)`, `linspace(a, b, n)` (the end is in it) |
| `+ - ` | the items; a number with an array is broadcast |
| `.* ./ .^` | the items |
| `*` | the product of matrices (a vector is a column), or the scale by a number |
| `/` | an array divided by a number |
| `\` | `A \ b` solves `A x = b` (LU) |
| `^` | the power of a number, or of a square matrix by a whole number |
| `'` `.'` | `A'` the transpose (of complex numbers: the conjugate transpose, and of a number its conjugate), `A.'` the transpose |
| `A[i, j]`, `v[i]` | an item (the first is 0); `A[i, :]` a row, `A[:, j]` a column, `A[0 .. 2, 1]` a part (a range has not its end) |
| `v[v > 2]`, `A[A > 0]`, `A[mask, :]`, `v[m]` | a logical index: a comparison (and `&`, `|`, `!` of them) gives a logical array (`NDArray.IsLogical`), and as an index it tells the items that are taken, not their places (`v[[1, 0, 1]]` are places). A matrix has a mask of its shape (the items are taken by rows, the result is a vector), or a mask of its rows or columns in a two-index form. A mask of a wrong size is an error. In a statement: `v[v < 0] = 0;` `v[v > 2] = [10, 20];` (one value for each true item), `A[A < 0] = 0;`. Any array that is made from a mask (`sum(m)`, `m + 0`, a copy) is a plain array |
| `(A * B)[1, 2]`, `f(x)[0]`, `[1, 2, 3][1]`, `A[1, :][0]` | any value can be indexed (the transpose is after the index: `(A')[0, 1]`) |
| `end` | in an index, the size of its dimension: `v[end - 1]` the last item, `v[1 .. end]` all but the first, `A[end - 1, :]` the last row. The array is written twice, so it has to be a name |
| functions | `sin cos tan asin acos atan sinh cosh tanh exp log log2 log10 sqrt abs floor ceil round` (for a number and for an array), `atan2 sum mean min max norm dot det inv trace solve transpose rows cols len zeros ones eye linspace range` |
| more functions | statistics: `prod cumsum cumprod diff sort argmax argmin var std median cov corr` (an array is read as a list of its items; `var` and `std` divide by n - 1; `argmax` is an index of the list); numbers: `sign mod` (`mod(-1, 3)` is 2); shapes: `reshape(A, r, c) diag kron outer cross` |
| matrices | `eig(A)` (complex numbers: `real(eig(A))`), `eigsym(A)` (symmetric: real, ascending), `svd(A)` (the singular values), `rank cond pinv`, `lstsq(A, b)` (the least squares), `chol(A)` (the lower L), `expm sqrtm`; `eig svd rank cond pinv` also take complex matrices |
| polynomials, tables | the coefficients are from the lowest degree (`[1, 2, 3]` is 1 + 2 x + 3 x^2): `polyfit(x, y, degree)`, `polyval(c, x)` (a number or an array), `roots(c)` (complex); `interp(x, y, xi)` (the line through the points), `trapz(y, x)` or `trapz(y)` (the integral, the trapezoid rule) |
| random | `rand(n)` and `randn(n)` (uniform [0, 1) and normal): a vector of n numbers, `rand(r, c)` a matrix; `seed(k);` makes the numbers the same again |
| numbers of a function | the argument is a lambda (`x => x ^ 2`, `(a, b) => a * b`) or a `fn` of the block: `quad(f, a, b)` (the integral; `[v, err] = quad(...)`), `simpson(f, a, b, n)`, `romberg`, `fzero(f, a, b)`, `bisect`, `newton(f, x0)` or `newton(f, df, x0)`, `secant(f, x0, x1)`, `fmin(f, a, b)` (the least in an interval), `deriv(f, x)`, `deriv2` |
| functions of a vector | `f` has a vector `x`: `grad(f, x)`, `jacobian(f, x)` (`f` gives a vector), `fminsearch(f, x0)` (Nelder and Mead), `fminunc(f, x0)` or `fminunc(f, g, x0)` (BFGS), `lsqnonlin(r, x0)` (`r` gives the residuals); they give `x`, and `[x, value] = fminsearch(...)` the value too |
| equations | `ode(f, t0, t1, y0)` with `f = (t, y) => [y[1], -y[0]]` (the vector y' of the number t and the vector y): the rows of the result are the steps; `[t, y] = ode(...)` the times too; `ode(f, times, y0)` for the times that are told; `odestiff` for a stiff equation |
| several results | `[Q, R] = qr(A);` `[L, U, P] = lu(A);` (P A = L U) `[V, D] = eig(A);` `[V, D] = eigsym(S);` `[U, S, V] = svd(A);` `[s, k] = sort(v);` `[m, k] = max(v);` (min) `[X, Y] = meshgrid(x, y);` `[x, n] = cg(S, b);` and the ones of the table above; `let [a, b] = f(x);` makes variables of the block. The count of the names tells the function: an error if the function has not so many results |
| special functions | `gamma gammaln digamma erf erfc erfinv expm1` (for a number and an array), `factorial nchoosek beta gammainc betainc`, `besselj(n, x) bessely besseli besselk` (n is an integer) |
| signals | `fft2 ifft2` (a matrix, complex), `conv(a, b)`, `fftfreq(n, d)`, `dct idct`, the windows `hann(n) hamming(n) blackman(n)` |
| sparse matrices | `sparse(A)`, `sparse(i, j, v, rows, columns)` (triplets), `speye(n)`, `full(S)`, `nnz(S)`; `S * x`, `S * 2`, `S + T`, `S - T`, `-S`, `S'`, `S[i, j]`, `S[i, :]` and `S[:, j]` (a row or a column, as a vector), `S[rows, :]`, `S[:, columns]`, `S[rows, columns]` (lists, ranges, masks: a sparse part), `S \ b` (the decomposition LU), `diag(S)`, `rows(S)`, `cols(S)`, `cg(S, b)`, `bicgstab(S, b)` (iterative). The matrix can be complex (`sparse(Z)`, `sparse(i, j, v, r, c)` with complex `v`): the same operators and indexes (`S'` is the conjugate transpose, `S.'` the transpose), and it mixes with the real ones (`R + S`, `R * c`, `R \ c`); `cg` is for the real ones |
| `# text` | a comment to the end of the line |
| `< <= > >= == !=` | the comparisons: of numbers a `Boolean`; of an array and a number, or of two arrays of the same shape, an array of 1 and 0 (`v > 2`, `3 > v`, `A == B`) |
| `&& \|\| !` | the booleans of numbers (`&&` and `\|\|` stop at the first answer) |
| `& \| !` | of arrays (the items that are not 0 are true) an array of 1 and 0, of `Boolean`s the booleans. The order, from the lowest: `\|\|`, `&&`, `\|`, `&`, `!`, the comparisons |
| `any(M) all(M) find(M) isequal(A, B)` | whether an item of the mask is true, whether all are, the places (as a vector) of the true items, whether two arrays are the same: `v[find(v > 2)]`, `if any(A < 0) { }` |

## Complex numbers

`2i` is the imaginary number (`Complex` of System.Numerics), `3 + 2i` a complex number, and `[1, 2i; 3, 4]` an `NDArray<Complex>`. There is no name for the unit (`i` is a
variable as it is in `for i in 0 .. n`): write `1i`. A result is complex only when an operand is: `1 + 2` is a `Double`, `1 + 2i` a `Complex`. Variables of the host
of the types `Complex` and `NDArray<Complex>` are values of the language, and `Double` and `NDArray<Double>` go with them (`R * Z`, `z * 2`, `[Z, [0; 1]]`).

| | |
|---|---|
| `+ - * / .* ./ .^ ^ \ '` | as for the real numbers (`z ^ 2` of a whole number is exact; `Z \ b`, `det`, `inv`, `trace`, `solve` are the ones of the complex matrices) |
| `== !=` | equal or not (an array of 1 and 0 for arrays); there is no order: `1i < 2` is an error of C# (`no overload of method "Lt"`) |
| `real(z) imag(z) abs(z) arg(z) conj(z)` | the parts of a number or of every item of an array (`abs` is the magnitude, `arg` the phase); `complex(re, im)` makes a number or an array |
| `sin cos tan asin acos atan sinh cosh tanh exp log log2 log10 sqrt` | the functions of the complex numbers (`sqrt(-4 + 0i)` is `2i`; the one of a `Double` is the real one) |
| `sum mean norm dot` | `dot(a, b)` conjugates the first vector; `norm` is the length |
| `fft(v) ifft(v)` | the discrete Fourier transform of a vector (of any length), and its inverse |
| `fn f(z: complex, Z: carray): carray` | the types of a function `complex` and `carray` (an array of complex numbers) besides `num` and `array` |

A variable of the block takes the type of its first value: `let s = 0i; for x in Z { s += x; }` is a complex sum (`let s = 0;` is a `Double`, and `s += 1i` is an error
of C#). `V[0] = 1i` needs `V` to be complex (`let V = [0i, 0i];`).

## The statements

| | |
|---|---|
| `let x = e;` | a variable of the block (its type is the one of `e`) |
| `x = e;` `x += e;` `-=` `*=` `/=` | the assignment of a variable of the block, or of the host (a name that `let` did not make) |
| `A[i] = e;` `A[i, j] = e;` | an item; `A[i, :] = v;` a row, `A[:, j] = v;` a column (`v` is a vector or a number) |
| `for x in v { ... }` | `x` takes the items of `v` (a range `0 .. n`, a vector; a matrix goes by rows) |
| `while c { ... }` | |
| `if c { ... } else if c { ... } else { ... }` | |
| `break;` `continue;` | leave the loop, or go to its next item; for the nearest `for` or `while` (outside of a loop it is an error of the block) |
| `e;` | an expression (a call of the host, `print(x);`) |
| `return e;` `return;` | in a function: its value; in the block: the value of the block (the rest is not run; the block has to end with an expression too) |
| `fn f(x, A: array, k: num): array { ... }` | a function: the params are numbers (`Double`) or `array` (`NDArray<Double>`); the result is a number, or `: array`, or `: void` |

A function is a local function of C#: it sees the variables of the block and of the host (and changes them), it calls itself and the functions that were declared
before it, it can be declared in a loop. Its name is not one of the functions of the library. `f(2)` gives the number 2 as a Double; there are no overloads, no default
values and no closures that leave the block.

The statements are translated to a function that is called at once, `(() => { ... return last; })()`, so the variables of the host are changed from it as they are in
a lambda. A block that is only an expression is the expression, not a function. `print(x)` writes a number or an array to the console, `copy(A)` makes a copy (`B = A`
is the same array).

The priorities, from the lowest: `||`, `&&`, `|`, `&`, `!`, the comparisons, `..`, `+ -`, `* / .* ./ \`, the sign (prefix `- +`), `^ .^` (left to right), `'` `.'`. So `-2 ^ 2` is -4 and `1 .. 3 + 2` is 1 .. 5.

## How it works

Each operator is a call of `Sci` (`Language/Sci.cs`, and `Language/SciComplex.cs` for the complex numbers: that file is made by `tools/gen_sci_complex.py`): `A * B` is `System.ScientificComputing.Sci.Times(A, B)`, and C# chooses the overload for the types of the
values (`Double`, `NDArray<Double>`, the index `:` is a `SciAll`). The language does not know the types: a type that does not fit is an error of C# at the block (`no overload
for Sci.Divide(Double, NDArray)`), a mistake of the values (a size, an index that is out of the array, `A / B` of two arrays) is an `ArgumentException` when the program runs.
The functions follow the same rule: `zeros(3)` is `Sci.Zeros(3.0)`, `sin(x)` is `Sci.Sin(x)` (the methods of `Sci` are in Pascal case, as in all of C#). `Scientific.cs` has the set of the names
of the functions (`__functions`, a `HashSet<String>`) and `MethodOf(name)`, which makes the method of a name: the first letter in upper case, with some exceptions that are words written apart (`linspace` is `LinSpace`, `isequal` is `IsEqual`, `cumsum` is `CumSum`, `argmax` is `ArgMax`, `polyfit` is `PolyFit`, ...), `trapz` is `Trapezoid`, `lstsq` is `LeastSquares`,
`complex` is `MakeComplex` (`Complex` is the type). A new function is a method of `Sci` and a name in the set. Mind that the names of the functions are not usable as the names of the functions of the host: `sort(x)` in a block is `Sci.Sort`, not the `sort` of the host.
A lambda is a C# lambda (`(t, y) => [y[1], -y[0]]` is `(t, y) => Sci.HCat(...)`): the function that takes it (`ode`) tells the types of its params, so the code of the lambda is typed as the rest. `[a, b] = f(x);` is a call of the method `F2` of `SciNumerics` (a tuple) that
the declaration `var (a, b) = ...` or the assignment `(a, b) = ...` takes apart; the names of the functions that have several results are in `__multi` of `Scientific.cs`. The functions of numerical analysis are methods of `SciNumerics` (`SciNumerics.cs`, `SciSparse.cs`), not of `Sci`:
`Sci` has too many methods for one class to read well (the metadata can hold more than 510 members of a type now: see the table `range`), so they are in two classes; `MethodOf(name)` tells the class (`__numerics`).
The errors of the code of the block are told at their places: an unknown character, a syntax error, more than two indexes.

## Limits (v1)

- The words `let for in while if else break continue return fn` are keywords: a variable of the host cannot have these names. There are no strings
  (a text is a variable of the host), and `num`, `array`, `complex`, `carray`, `void` are types only in `fn` (they are names elsewhere). `let` in a loop is a variable of the loop; a variable of the block cannot be seen after its braces.
- The comparisons of arrays need the same shape (a number goes with any array); an array of booleans is an array of 1 and 0 (a logical one: it is a mask as an index, `find(m)` gives the places); the loop of `for` takes the items of a vector, it has no step (`range(a, b, step)` gives one).
- The flag form ``` ``sci code ``` is an expression, and only an expression (`flag` of the dialect): it ends where the expression ends, and a `;` after it is the one of the host (`Double d = ``sci 4 / 2;`). Statements are for `<%sci ... %>`.
- `end` is not for the values that are not names (`(A + 1)[end - 1]` is an error: use a `let`), and a host variable cannot be called `end`.
- A lambda has an expression for its body, or statements between braces (`x => { let y = x * x; y + 1 }`: its value is the last expression or a `return`; the `break` and the `continue` are for loops inside it); it is an argument of a function that takes one (it has the types of the params of that function); a function that has a name is a `fn` (`fn f(x) { return x; }`, then `quad(f, 0, 1)`).
- `[a, b] = f(x);` has a call of a function as its right side (a function of the language that has so many results, or a function of the host that gives a tuple), and the names are variables (`let [a, b] = ...` makes them).
- A sparse matrix is immutable (no `S[i, j] = x;`); `cg` and the products of two sparse matrices are for the real matrix (`S * T` is not defined).
- The numbers are `Double` and `Complex`; there are no integers, no units. `floor ceil round min max` and the comparisons of order are real only.

## Tests

`test/unittest/core_lib/System.ScientificComputing/sci_language.cs`, `sci_statements.cs`, `sci_functions.cs`, `sci_indexes.cs`, `sci_logical_index.cs`, `sci_lambda_body.cs`, `sci_compare.cs`, `sci_concat.cs`, `sci_complex.cs`, `sci_library.cs`, `sci_numerics.cs`, `sci_sparse.cs` (interpreter and native, run by `test_scientific.py`) and `errors/sci_*.cs`; the examples of the documents: `test/unittest/test_lang_docs.py`.

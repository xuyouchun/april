# Generic params that are constants: `Int32 N`

A generic param can be a **constant** instead of a type: its type is written before its name, and its argument is a constant.

```csharp
struct Buf<T, Int32 N>
{
    public T First;
    public Int32 Cap { get { return N; } }       // N is a value of the type Int32
}

class Mod<UInt32 M, UInt8 Bits> { public UInt32 Modulus() { return M; } }

Buf<Int32, 4> b;                                 // the argument is a constant
Mod<998244353, 32> m = new Mod<998244353, 32>();
Box<-3> n;                                       // a minus is written before the constant
Buf<Int32, Config.Limit> c;                      // a constant that has a name: a const of the type, of the method, of another type, an item of an enum
Buf<Int32, (2 + 5)> d;                           // an expression in parentheses that has a constant value
Paint<Color.Green> p;                            // the type of the param is an enum: its argument is an item of that enum
```

* The type of the value is a number (`Int8` .. `Int64`, `UInt8` .. `UInt64`), `Bool`, `Char` or an enum. Another type is AP5335 (where the type is used).
* The argument is a literal, a name of a constant (`Limit`, `Config.Limit`, `Color.Red`: the name of a type wins, and a qualified name is the name of a
  type and a field of it), or an expression in parentheses (`(2 + 5)`) that the compiler can calculate. An argument that is not a constant (`(n + 1)` of a
  variable) is AP5332.
* An enum param takes the items of that enum (`Paint<Color.Green>`), and no other number: the item of another enum is AP5334. The type is written
  `Paint<Color(2)>` in the messages.
* The argument is converted to the type of the param, and has to fit it: `Tag<300>` of `Tag<UInt8 K>` is AP5334. A `Bool` param takes `true` or
  `false`, the others take numbers (`Box<true>` of `Box<Int32 N>` is AP5334).
* A constant for a param that is a type (`List<5>`) is AP5333; a type for a param that is a constant (`Box<Int32>`) is AP5332.
* The type is the same wherever it is written, as any generic type is: `Tag<5>` and `Tag<5L>` of `Tag<Int64 K>` are one type. It is made when a
  program runs, as `List<Int32>` is, and there is no limit of the values.
* The params of a type that are constants can be the arguments of the types that it uses: `InlineArray<T, N>` in the code of a type that has `N`.
* The value is read in the code of the type (and of its methods) with the name of the param: `N`. It is not a constant of the compiler (it cannot
  be used where a constant is needed, a length of an inline array of the same type is the exception that the compiler knows), but each instance has
  its value: the interpreter makes a constant of it, the JIT and the native back end an immediate, so `N * 2` is as cheap as `4 * 2`.
* `System.InlineArray<T, Int32 N>` is made with it: `Int32[4]` is `InlineArray<Int32, 4>` (see inline-arrays.md).

## How it works

The argument is a type of its own, `const_value_type_t` (the number and its vtype): there is one for each value, so the identity of a generic type
that has constants is that of its template and its arguments, as it is for the others. It is in the metadata (the table `const_value_type`) and in the
runtime (`rt_const_value_type_t`). The mapping of the generic params of an instance (`generic_param_manager_t`) gives it for the name of the param,
and the instruction `push type_value` makes the value of it (the three back ends).

## Limits

* The type of a param that is not supported (`Double`, `String`) is told where the type is used, not where it is declared.
* An expression is written in parentheses (`Foo<(2 + 2)>`): the `>` of the arguments would be an operator in it. A qualified name has one dot
  (`Config.Limit`), not a namespace in front of it.

## The length of an inline array is a param

`Int32 data[N]`, `Int32[N]` take a param that is a constant as their length, and a call infers it (the arguments of a method that has the params that
are constants are inferred like those of the types, from the types of its arguments):

```cs
struct Ring<T, Int32 N> { public T Items[N]; public Int32 Capacity { get { return N; } } }

static Int32 Len<Int32 N>(Int32[N] a) { return N; }
Int32 x[5];
Len(x);                          // 5: N is inferred from the type of x
Len<4>(default(Int32[4]));       // or written
```

## Conditions on the values: `where N >= 0 and N <= 100`

A declaration that has params that are constants can tell which values they can have, in a `where` clause (a clause that is about a type, `where T : class`,
has a `:` after the name; the others are conditions):

```cs
struct Buf<T, Int32 N>          where N >= 0 and N <= 100 { ... }
struct Even<Int32 N>            where N % 2 == 0 && N > 0 { ... }
struct Pair<Int32 N, Int32 M>   where N <= M { ... }
struct Div<Int32 N, Int32 M>    where M != 0 and N % M == 0 and not (N < 0) { ... }
static Int32 Half<Int32 N>() where N % 2 == 0 { ... }                 // a method as well
```

* A condition is an expression of the params that are constants and of constants (a literal, a name of a constant, an item of an enum): the operators
  `+ - * / %`, `<< >> & | ^ ~`, `== != < <= > >=` and the logic `&& and`, `|| or`, `! not`. `and`, `or` and `not` are the same operators as `&&`, `||`
  and `!` (they are operators, not words that cannot be names: `not (...)` before a bracket is the operator).
* Many clauses are joined by `and`; the condition is in the metadata of the assembly (the table `generic_constraint_node`), so the types of a library
  are checked in the programs that use it.
* A calculation that cannot be made (a division by 0, an overflow, a shift of 64 bits) is a condition that is not satisfied: `N % M == 0` needs the
  `M != 0` of the example, or it is not satisfied for M = 0.
* The condition of a name that is not a param or a constant, and a type param in it, is AP5338.

### A name for a condition: `where Rules.Small<N>`

A condition that many declarations need is a generic method (or a generic type) that has the params and the where clause, and no body. `where Name<args>`
is its condition, with its params replaced by the arguments (in the order; the arguments are expressions of the params and constants, as in any condition):

```cs
static class Rules
{
    public static Void Small<Int32 N>() where N >= 0 && N <= 100 { }
    public static Void Ordered<Int32 A, Int32 B>() where A <= B { }
}

struct Buf<T, Int32 N>          where Rules.Small<N> { ... }
struct Pair<Int32 A, Int32 B>   where Rules.Ordered<A, B> && Rules.Small<B> { ... }
```

* The condition is the same as if it was written: it is kept as the nodes of the condition (the metadata does not change), the proof and the messages are
  the same, and a declaration that uses `Buf<Int32, K>` proves `Rules.Small<K>` from its own `where Rules.Small<K>` (or from the condition that it has written).
* The name is written as the definition is declared: `Rules.Small<N>`, or `Small<N>` after `using static Rules;`. Any generic method or type can be a
  definition (no attribute); a method is looked up before a type. The library keeps its own in `System.Constraints`: `Constraints.InlineArrayLength<N>`
  (`N >= 0 && N <= 1048576`) for the lengths of the inline arrays.
* A name of conditions on values only can be used inside `&&`, `||` and `!`: `where Rules.Ordered<A, B> && Rules.Small<B>`.
* A name that is not found is AP5342; a definition that has type constraints cannot be used yet (AP5343 inside an expression); a definition that has no
  condition is the warning AP4014.
* The names are not walked as calls, they are read where the condition is built.

### A name for constraints of types, and the params of the host

A definition can have constraints of types, and the name is then the same constraints with the params replaced by the arguments:

```cs
static class Rules
{
    public static Void Derives<T, B>() where T : B { }
}

class Holder<T> where Rules.Derives<T, Base> { }     // is where T : Base
```

* It is made when the constraints are walked, so the metadata, the check (AP6101) and the members of `T` are those of `where T : Base`; the first argument of
  a param that has the constraint must be a generic param of the declaration, a type that is made of the params of the definition (`IComparable<X>`) is not
  supported (AP5342). A definition can have both kinds; the conditions on values are built as above.
* A name of constraints of types is a clause of its own: in `&&`, `||` or `!` it is AP5343.
* The params of the host of a definition (`class Outer<T> { static Void Rule<K>() where K : T }`) are in front of its own: inside `Outer` the name is
  `Rule<K>` (`T` is the same one), from outside the arguments of the host are written: `where Outer<A>.Rule<B>`. (A host's param in a condition on
  values is not supported yet.)

### Where it is checked

* **A constant is the argument** (`Buf<Int32, 200>`, `Half<7>()`, a value that is inferred): the condition is calculated with it; AP5336 when it is not
  satisfied, with the condition.
* **A param of the enclosing declaration is the argument** (`Buf<Int32, N>` in `Outer<Int32 N>`): the compiler does not know the value, it proves
  the condition with the conditions of the enclosing declarations (of its type, of its method and of the types that have it) and the range of the type of
  the param. AP5337 tells the part of the condition that it cannot prove: write it in the where clause of the enclosing declaration.
* There is no check when the program runs: all the instances are made from constants, or from params that are proved.

### What the proof knows

It says yes only when the condition holds (it is sound), and it does not know everything (it is not complete). It knows:

1. a condition that is the same as one of the enclosing declaration (it is written `N > 0` or `0 < N`);
2. the differences of a param and a param, or a constant (`A <= B`, `A < B + 2`, `A == 3`) and their transitivity: `A <= B and B <= C` tells `A <= C`;
3. the congruences: `N % 4 == 0` tells `N % 2 == 0`;
4. the values that a few params can have, from the conditions and the types (`N >= 0 and N <= 100`, `N == 3 or N == 5`): all are tried (at most 65536);
5. the linear conditions of any number of params (`A + B <= 100`, `2 * A + 1 <= B`, `A + B + C <= 10`), by the elimination of Fourier and Motzkin with
   the tightening of the integers (`2 * A <= 5` is `A <= 2`);
6. what is not linear (a product of two params, `N % 8`, `N & 7`, `N / 4`, shifts) is a value of its own that has the range which the ranges of its parts give
   (`A * B <= 100` is told by `A <= 10 and B <= 10`, both not negative; `N & 7 <= 7` always); the same part in two conditions is the same value.

What it does not know (a condition that is true is told by AP5337, write the stronger one in the enclosing declaration): the relations between the
parts that are not linear (`A * B <= 100` from `A <= B and B <= 10` is not told when the signs are not known), `N % M == 0` that is not written in the same form.

### Conditions that no values satisfy

A declaration whose condition has no values that fit it (`where N > 5 and N < 3`, `where N % 2 == 0 and N % 2 == 1`) gets the warning AP4012: nothing can
be made from it. It is told only when it is proved by the same tools (the differences, the sums, the values of the small ranges), so a warning is always
right and a condition that is empty in a way that is not known has none.

### Arguments that are expressions of params: `Pair<N, (N + 1)>`

An argument of a param that is a constant can be an expression of the params of the declaration that has the instance. It is written in parentheses
(`Pair<N, (N + 1)>`, without them `>` and `<` would be operators), and it can have `+ - *` (a product of params too), `/ % << >> & | ^ ~`, constants and
params (that are numbers or Chars, not enums or Bool).

```cs
struct Pair<Int32 A, Int32 B> where A < B { }
struct Next<Int32 N> where N >= 0 and N <= 1000 { Pair<N, (N + 1)> P; }
```

* **The expression is in a canonical form, so that the same value is the same type**: it is a sum of terms (an integer times a product of params,
  sorted), the like terms are one. `(N + 1)`, `(1 + N)` and `(N + 2 - 1)` are one type, `(N + 1 - 1)` is `N`, `(2 * N)` and `(N + N)` are one. A
  division, a remainder, a shift or a bit operation is a term of its own whose operands are in the canonical form too: `(N + 1) / 2` and `(1 + N) / 2` are
  one. What is equal in a way that these rules do not know (`N / 2 * 2` and `N - N % 2`) is another type: the rules never join two that are not equal.
* **When the declaration is instantiated** (`Next<3>`) the expression is calculated: `Pair<N, (N + 1)>` is `Pair<3, 4>`, the same type as one that is written by
  hand, in every back end. The numbers are the integers of mathematics (no overflow of 32 bits in the middle of a calculation, so `N + 1 - 1` is `N` even
  for the largest `N`); the result must fit the type of the param, and a division by 0 is an error (AP5332 for a constant, AP5334 when it does not fit).
* **It is checked as the other arguments are**: the condition of `Pair` (`A < B`) is proved for `N` and `N + 1` with the conditions of `Next`, with
  everything that the proof knows (see above), and the value fits the type of the param: `Pair<N, (N + 1)>` in a declaration that tells nothing about `N` is
  AP5337 (`N + 1` can be larger than the largest Int32): write `where N <= 1000`.
* A library can have them: the expression is kept in its metadata (the table of the types of constants has its nodes and its params).

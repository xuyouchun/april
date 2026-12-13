# The language `dynamic` (`dyn`)

`using language dynamic;` (or `dyn`, `System.Compiler.Languages.Dynamic`, or the package `modern`) adds the type `dynamic` of C# to cs: a value whose members, calls,
operators and indexers are found when the program runs. It is a C++ language (`modules/lang_dynamic`, the package `april_lang_dynamic`), in the order of the file
before `csharp` (cs reads `dynamic` as the name of a type):

```
using language dynamic;
using language csharp;
```

## The syntax

```cs
dynamic e = new ExpandoObject();
e.Name = "abc";            // a member that is made by writing it
e.Count = 1;
e.Count += 2;
e.Count++;

dynamic f = new Foo();
Int32 n = f.X + 5;         // the value is converted to Int32 at run time
Foo g = f;                 // and to a class
f.Add(1, 2);               // a call
f[2];                      // an indexer
```

`dynamic` is a contextual word (a name everywhere else), read where a type is read (`$type_name`, `$plain_type_name`).

## What it is

`dynamic` is the struct `System.Dynamic` (`core_lib/System/Dynamic.cs`), that holds an `Object?`. The language only makes the name of the type; the rest is in
the library and in three places of the compiler:

| code | what happens |
|------|--------------|
| `d.Name` (read) | `d.GetMember("Name")`, when `Dynamic` has no member of that name |
| `d.Name = v`, `d.Name += v`, `d.Name++` | `d.Members["Name"] = v` ... (the indexer of `DynMembers`, that gets and sets) |
| `d.M(a, b)` | `d.Invoke("M", a, b)` |
| `d + e`, `d < e`, `-d`, `!d` | the operators of `Dynamic`, with the rules of the numbers of C# (`DynamicBinder.Binary`, `Unary`) |
| `d[i]`, `d[i, j]` | the indexers of `Dynamic` (an array, or `get_Item` / `set_Item`) |
| `Int32 n = d;` `Foo f = d;` `return d;` `(T)d` | `Dynamic.Convert<T>(d)` (the fallback of `find_user_conversion` in `core/core.cpp`) |

The members of `Dynamic` itself (`Value`, `Members`, `Invoke`, `To<T>()`, ...) are not dynamic: `d.Value` is the field.

The binder (`core_lib/System/Runtime/Dynamic/DynamicBinder*.cs`, namespace `System.Runtime.Dynamic`) works with reflection: a member is a field or a property of the type of the object (the base types too), a
method is the one that has the best score for the arguments. An object that implements `IDynamicMembers` (`ExpandoObject` does) takes the members, and the calls, by
itself. A member, a method or an operator that is not found is a `RuntimeBinderException`; a conversion that fails is an `InvalidCastException`.

## Conversions and overloads

A `Dynamic` is converted to any type in an assignment, an initial value, a return and a cast. In the resolution of the overloads a `Dynamic` matches only `Dynamic` and `Object`
parameters (`Console.WriteLine(d)` takes the `Object` overload and writes the value), so a dynamic argument never makes an overload ambiguous; to pass it to a
parameter of another type, convert it (`Foo.Add((Int32)d)`).

## Phase 2: foreach, calls, tests of the type

| code | what happens |
|------|--------------|
| `foreach (var x in d)`, `foreach (Int32 x in d)` | `d.GetEnumerator()` (`DynEnumerator`): an array, a string, or an object that has `GetEnumerator()`; `var` is a `dynamic` item, a typed variable converts it |
| `d(1, 2)` | `Dynamic.Call(d, 1, 2)`: the value must be an `IDynamicInvoke` (`DynamicFunction` wraps a `Func<Object?, Array<Object?>>`) |
| `d.f(1)` on an `ExpandoObject` that holds an `IDynamicInvoke` as `f` | the function is called |
| `d is T`, `d is T x`, `d as T` | the type is tested on `d.Value` (the object that the Dynamic holds), not on the struct |
| `switch (d) { case Int32 n: ... case String s: ... }` | the switch is on `d.Value` |
| `d == null`, `d != null` | `d.Value == null` |

A delegate (`Func<..>`) cannot be a callable value yet: the reflection of the runtime has no calls of structs, so a delegate is wrapped by a `DynamicFunction`.

## Phase 3: calls that are chosen when the program runs

A call that has a dynamic argument and that no overload takes (a `Dynamic` matches only `Dynamic` and `Object`) is bound when the program runs, by the values of the arguments
(the same scoring as `d.Name(args)`: the type itself, a base type, a number that is widened, `Object`). The result is a dynamic value.

| code | what happens |
|------|--------------|
| `obj.Twice(d)` | `Dynamic.CallMethod(obj, "Twice", d)` |
| `Calc.Sq(d)` | `Dynamic.CallStatic(typeof(Calc), "Sq", d)` |
| `Two(d)`, in a class that has the static or instance method `Two` | `Dynamic.CallStatic(typeof(Current), "Two", d)`, or `Dynamic.CallMethod(this, "Two", d)` |
| `list.Add(d)` | `Dynamic.CallMethod(list, "Add", d)`: the value is converted to the type of the parameter by the binder (numbers are widened) |

A call that an overload takes keeps that overload (`Console.WriteLine(d)` writes the value through `WriteLine(Object)`), so the existing programs do not change. An
error of the binder (no method fits) is a `RuntimeBinderException` when the program runs, as in C#. The binder keeps in caches what the reflection finds for a type and a
name (the methods of a name, the property or the field of a member), so the second call of a site does not search the type again; the arguments are scored at each
call, they are values.

## Phase 4: patterns, null, generic methods, constructors

- A dynamic value stays dynamic in the patterns of the language `patterns` (`d is var v` and the hidden variable of a pattern are `dynamic`): `d is > 3 and < 9` is
  the operators of `Dynamic`, `d is { X: 5 }` reads the member `X` when the program runs, `d is P { X: 5 }` and `case Int32 n:` test the type of the value that it holds.
  The labels of a `switch (d)` are tests about the dynamic value in the same way. An ordering (`>`, `<`, `>=`, `<=`) that has a `null`, or a number against what is not a
  number, is `false` (it is not an error, so `case > 1:` does not match a string or null); put the labels of the other types before it when the value can be an object
  that has no operator.
- `null` is a dynamic value (`F(null)` of `F(dynamic d)`, `dynamic d = null;`).
- A generic method whose type argument would be `dynamic` (`Math.Max(d, 30)`) is bound when the program runs. The reflection of the runtime does not call generic
  methods, so the binder makes the generic methods of `Math` itself: `Max`, `Min`, `Clamp`, `Abs`, `Sign` of numbers, the result has the type that the numbers are
  promoted to (`Math.Max(21, 30.5)` is a `Double`). The methods of `Math` that have a `Double` parameter (`Sqrt`, `Pow`, ...) take the number as the other calls do. Other
  generic methods are errors when the program runs (`'T' does not contain a method`).
- `new Foo(d)`, when no constructor takes the dynamic argument, is `Dynamic.CreateInstance<Foo>(d)`: the constructor that fits the values is found when the program runs and
  the object is converted to `Foo` (it has no object initializer: `new Foo(d) { X = 1 }` is the error of the constructor). `Dynamic.CreateInstance(typeof(Foo), d)` gives the
  dynamic value.
- The code of the tests runs with `--interpret`, `--jit` and `--native` with the same output.

## Delegates and strings

- A delegate (`Func<R, A, B>`, `Action<A>`, `Action`, up to three parameters) that is converted to a dynamic value is a function of it: `dynamic add = add_function;`
  `add(2, 3)`, or `de.twice = twice_function; de.twice(4)` on an `ExpandoObject` (`Dynamic.FromFunc2<R, A>`, `Dynamic.FromAction1<A>`, ... in `core/core.cpp`
  `__find_delegate_to_dynamic`; the arguments are converted to the types of the parameters). A lambda has no type: put it in a variable of a delegate type first.
- The order of two strings (`<`, `>`, `<=`, `>=`) is that of `String.CompareTo`.

## Limits

- `d?.Name` is the error of cs (a struct cannot be null); a call with generic arguments (`d.Get<Int32>()`) is AP3234 (the reflection of the runtime does not call
  generic methods).
- An overload that takes the arguments as they are is chosen when the program is compiled (a dynamic argument matches `Dynamic` and `Object` only); when none does, the
  call is bound when the program runs (phase 3).
- Generic methods other than the ones of `Math` named above are not bound when the program runs: the reflection of the runtime does not instantiate a generic
  method, and the native code has only the instances that were made when it was compiled.
- The caches keep the methods and the members of a type for the life of the program.

## Diagnostics

| code | meaning |
|------|---------|
| AP3234 | `dynamic_not_supported`: a form that a dynamic value does not take (a call with generic arguments) |

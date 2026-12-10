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

`dynamic` is the struct `System.Dynamic.Dyn` (`core_lib/System/Dynamic/Dyn.cs`), that holds an `Object?`. The language only makes the name of the type; the rest is in
the library and in three places of the compiler:

| code | what happens |
|------|--------------|
| `d.Name` (read) | `d.GetMember("Name")`, when `Dyn` has no member of that name |
| `d.Name = v`, `d.Name += v`, `d.Name++` | `d.Members["Name"] = v` ... (the indexer of `DynMembers`, that gets and sets) |
| `d.M(a, b)` | `d.Invoke("M", a, b)` |
| `d + e`, `d < e`, `-d`, `!d` | the operators of `Dyn`, with the rules of the numbers of C# (`DynamicBinder.Binary`, `Unary`) |
| `d[i]`, `d[i, j]` | the indexers of `Dyn` (an array, or `get_Item` / `set_Item`) |
| `Int32 n = d;` `Foo f = d;` `return d;` `(T)d` | `Dyn.Convert<T>(d)` (the fallback of `find_user_conversion` in `core/core.cpp`) |

The members of `Dyn` itself (`Value`, `Members`, `Invoke`, `To<T>()`, ...) are not dynamic: `d.Value` is the field.

The binder (`core_lib/System/Dynamic/DynamicBinder.cs`) works with reflection: a member is a field or a property of the type of the object (the base types too), a
method is the one that has the best score for the arguments. An object that implements `IDynamicMembers` (`ExpandoObject` does) takes the members, and the calls, by
itself. A member, a method or an operator that is not found is a `RuntimeBinderException`; a conversion that fails is an `InvalidCastException`.

## Conversions and overloads

A `Dyn` is converted to any type in an assignment, an initial value, a return and a cast. In the resolution of the overloads a `Dyn` matches only `Dyn` and `Object`
parameters (`Console.WriteLine(d)` takes the `Object` overload and writes the value), so a dynamic argument never makes an overload ambiguous; to pass it to a
parameter of another type, convert it (`Foo.Add((Int32)d)`).

## Limits (phase 1)

- The mode is `--interpret`; the native code and the AOT are not tried.
- `d?.Name`, a call with generic arguments (`d.Get<Int32>()`) are errors (`d?.Name` is the error of cs: a struct cannot be null; the call is AP3234).
- `foreach` over a dynamic value, `d(args)` (a delegate that is called), `is` / `as` / patterns on a dynamic value are not made.
- The overload of a call of a method of a static type is chosen when the program is compiled, a dynamic argument is not converted by it (see above); the
  overload of a call of a dynamic value is chosen when the program runs, by the values of the arguments.
- No cache of the call sites: each member is searched again at each access.

## Diagnostics

| code | meaning |
|------|---------|
| AP3234 | `dynamic_not_supported`: a form that a dynamic value does not take (a call with generic arguments) |

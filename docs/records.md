# The language records (`rec`)

The records of C#, as a language of a file: `using language records;` (or `using language modern;`, the package that has the languages for the forms that the newer C# has).

```
record Point(Int32 X, Int32 Y);                              // a class: properties, constructor, Deconstruct, Equals, GetHashCode, ToString, ==, !=
public sealed record Box<T>(T Value);                        // generic, sealed
record Item(String Name, Int32 Price = 5)                    // a body: its members are those of the class
{
    public Int32 Double => Price * 2;
}
record struct Cell(Int32 Row, Int32 Col);                    // a struct (the properties have get and set; `readonly record struct`: get and init)
record Student(String Name, Int32 Age, String School) : Person(Name, Age);   // derives from the record Person
record Empty;
```

## How it works

The language does not make ast nodes of cs: it is a language that is written in C++ (as `dialect`, `modules/lang_dialect`) and **translates its code to C# text**, that
the compiler reads again with cs (`docs/merged-languages-phase5.md`: the entry kinds `namespace_item`, `declaration`, `member`). The code of cs that the declaration has
(the types, the values of the parameters, the arguments of the base, the members of the body) is copied with a mark `/*@line:column*/` before each piece, so an error
in it is told at the code of the user.

- Files: `modules/lang_records/text.src` (the pattern), `records.cpp` (reads the tree, writes the class), `include/modules/lang_records.h`. The language is added by the compiler
  (`modules/april/compiler.cpp`, next to `dialect`), and it is a member of the package `modern`.
- The word `record` is a contextual word of the lexicon (`base csharp` + `words record ;`): it is a name everywhere else.
- A nested record: `record Name(...)` (without `class` or `struct`) is read as a method by cs, the first language of the file wins; `record class Name(...)` and
  `record struct Name(...)` are records.

## What the class has

| the member | for |
|---|---|
| `public T P { get; init; }` for each parameter (`set` in a `record struct` that is not readonly) | not made when the body declares a member of that name, or when the parameter is passed as it is to the base: `: Person(Name, Age)` |
| the constructor `Name(T P, ...)` (the values `= x` of the parameters are kept), `: base(args)` when there are arguments of the base | not made when there are no parameters |
| `Deconstruct(out T P, ...)` | `var (a, b) = record;` |
| `Equals(Name)`, `Equals(Object?)`, `GetHashCode()`, `ToString()` (`Name { P = 1, Q = 2 }`), `operator ==`, `operator !=` | the members that the body declares (`ToString`, `Equals`, `GetHashCode`) are not made |
| `protected Name(Name original)` and `__Clone()` (a class) | `record with { P = 1 }` (the compiler calls `__Clone()` of a class that has it) |

A record that has the arguments of a base is derived from a record: `Equals`, `GetHashCode`, `ToString` and `__Clone` are `override`, and its `Equals` calls the one of the base.
A class record that is not sealed has them `virtual`; two records are equal when they have the same type and the same values (`RecordSupport.SameType`).
The helpers of the generated code are in `System.Runtime.CompilerServices.RecordSupport` (`core_lib/System/Runtime/CompilerServices/RecordSupport.cs`).

## The compiler

Two features of the compiler are for records, and they are of any type:

- **`with` of a class** (`ast_utils.cpp`, `__walk_with`): the copy of a struct, or `source.__Clone()` of a class that has the method.
- **Deconstruct of the user** (`ast.cpp`, `defination_st_ast_node_t::__make_tuple_item`): `var (a, b) = value;` where the type of the value is not a tuple is
  `value.Deconstruct(out var t0, out var t1); a = t0; b = t1;` (the call is made by the first item).

## Limits

- Only the positional parameters are in `ToString`, `Equals` and `GetHashCode` (C# has also the public fields and properties that the body declares).
- No generic constraints (`where T : ...`), no attributes before `record`, no `record` nested without `class`/`struct`.
- A record that derives from another one needs the base to be a record (the arguments of the base tell it); the interface list after the colon is copied.
- The properties of the body are not copied by `with` (only the parameters are).
- A mistake in a type of a parameter is told once for each place where the type is used (the property, the constructor, `Deconstruct`).
- Positional patterns (`p is Point(1, var y)`) are the language patterns, not done yet.

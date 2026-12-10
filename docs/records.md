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

The language is a package written in C++ (`april_lang_records`, loaded from `bin/languages/`, like `patterns`). It **makes the ast nodes of the class by hand**
(`type_ast_node_t`, `property_ast_node_t`, `method_ast_node_t`, ...): there is no C# text and no second reading. The parts that the user wrote (the attributes, the modifiers,
the generic parameters and their constraints, the types, the values of the parameters, the arguments of the base, the members of the body) are the nodes that the public
rules give, so an error in them is told at the code of the user. A type node is shared by the property, the constructor and `Deconstruct`.

- Files: `modules/lang_records/text.src` (the pattern), `rec_tree.*` (the tree), `rec_service.*` (the language service), `rec_ast.cpp` (the builder that makes the class),
  `lang_records.cpp` (the package), `include/modules/lang_records.h`. The package is a member of `modern`; it is a default package of the compiler (`lang_packages.cpp`).
- The word `record` is a contextual word of the lexicon: it is a name everywhere else.
- **The order of the languages**: `using language records; using language csharp;` (records first). The language needs a provider of the public rule `$type_name`
  (and of the expressions of the arguments): cs is the one.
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
- No record in the body of a method (local records).
- A record that derives from another one needs the base to be a record (the arguments of the base tell it); the interface list after the colon is copied.
- The properties of the body are not copied by `with` (only the parameters are).
- A mistake in a type of a parameter is told once for each place where the type is used (the property, the constructor, `Deconstruct`).
- Positional patterns (`p is Point(1, var y)`) are the language patterns, not done yet.

## 主构造函数（primary constructors）

`class`/`struct` 可以在类型名后直接写参数：`class Point(Int32 x, Int32 y) { Int32 Sum() => x + y; }`。

- 参数在整个类型体内可见（字段初始化器、方法里都能用），被用到的参数会生成私有字段。
- 参数的赋值先于字段初始化器执行（`method_t::primary_assign_count` + `method_body_t::push_after`）。
- 记录（record）自带的主构造函数语法不变。

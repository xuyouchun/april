# Attributes

What the compiler does with attributes, beyond writing them in the assembly and reading them with the reflection.

## Generic attributes

An attribute class can be generic: `[Range<Int32>(1, 5)]`. The arguments of the constructor and the named ones take the types of the
generic arguments. The assembly writer writes the generic type, the reader and the reflection give it back.

## AttributeUsage

```cs
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
class MarkAttribute : Attribute { }
```

- `ValidOn`: where the attribute can be put. An attribute on another target is the error AP3240, and it tells where it is valid.
  A target can be told in the brackets: `[field: Mark]`, `[assembly: Mark]`.
- `AllowMultiple`: the same attribute twice on one target is the error AP3241 when it is false (the default).
- `Inherited` (the default is true): the reflection (`GetAttributes(inherit: true)`) gives the attributes of the base types only for
  the attributes that are inherited.

An attribute class that has no `AttributeUsage` can be put everywhere, once, and it is inherited. The attributes of the core library
have their usage (they were audited), the usage of a base class is that of the classes that derive from it.

## Obsolete

```cs
[Obsolete("use Other")]            // a warning, AP4013, at each use
[Obsolete("gone", true)]           // an error, AP3242
class Old { }
```

The use of a type name, of a member, of a constructor (`new Old()`) is checked. The message is `"X" is obsolete: <text>`.

## Caller attributes (System.Runtime.CompilerServices)

A param that has a default value and one of these attributes takes, when the call does not give the argument, a value that the
compiler knows:

| Attribute              | Value                                                                  |
|------------------------|------------------------------------------------------------------------|
| `CallerMemberName`     | the name of the member that makes the call (`.ctor` for a constructor) |
| `CallerFilePath`       | the path of the source file of the call                                |
| `CallerLineNumber`     | the line of the call (the first is 1)                                  |

```cs
static void Log(String text, [CallerMemberName] String member = "", [CallerLineNumber] Int32 line = 0) { ... }

Log("start");                  // member and line are those of the call
Log("start", "me", 5);         // the arguments that are given are kept
Log("start", line: 9);         // a named argument too; the member is that of the call
```

The arguments are made when the call is walked (`convert_arguments` in `modules/compile/ast_utils.cpp`, `__fill_caller_arguments`), so they are
constants of the call, not values that are read when the program runs.

## Conditional

```cs
[Conditional("DEBUG")]
public static void Trace(String s) { ... }
```

A call of a method (that returns void) that has `[Conditional("X")]` is left out when `X` is not defined for the file that has the call:
the arguments are checked, but not run. With more than one `[Conditional]`, the call is kept when any symbol is defined.

There is no preprocessor, so the symbols come from outside the source:

- the option `-D DEBUG` (more than one: `-D DEBUG,TRACE` or `-D "DEBUG;TRACE"`);
- the project: `<defines><define>DEBUG</define></defines>`.

The symbols are a part of the key of the build cache.

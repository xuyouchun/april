# The language `extensions` (`ext`)

`using language extensions;` (or `ext`, `System.Compiler.Languages.Extensions`, or the package `modern`) adds the extension blocks of C# 14 to cs. It is a C++
language (`modules/lang_extensions`, the package `april_lang_extensions`), in the order of the file before `csharp` (cs reads `extension(...) { }` as a
constructor):

```
using language extensions;
using language csharp;
```

## The syntax

```cs
public static class Ext
{
    extension(String s)                       // the receiver: a parameter (a name, a type)
    {
        public Boolean IsBlank() => s.Length == 0;
        public Int32 Len => s.Length;        // a property that has a getter only
    }

    extension<T>(List<T> list) where T : struct   // the generic parameters and the constraints of the block
    {
        public T First() => list[0];
        public R Pick<R>(Func<R, T> f) => f(list[0]);   // a method can have generic parameters of its own
    }
}
```

`extension` is a contextual word (a name everywhere else). The block is a member of a static class. The receiver, the generic parameters, the constraints and the
members are what the public rules give (`$parameter`, `$generic_parameters`, `$generic_constraint_list`, `$member`).

## What it is

The builder (`ext_ast.cpp`) makes the members of the class, as the nodes of cs:

| in the block | in the class |
|--------------|--------------|
| `public T M(args) => ...` | `public static T M<T>(this List<T> list, args) => ...`: an extension method (`__walk_extension_method`) |
| `public T P => ...;` (or `{ get { ... } }`) | `public static T get_P<T>(this List<T> list)`: the compiler calls it for `x.P` |

The members are put in the class by the builder of its type (`cs_members_node_t`, the branch `_members`: each of its members is one of the type).
The generic parameters and the constraints of the block are made again for each member (a generic parameter is owned by one method); the types that the user
wrote (the type of the receiver, the types of the constraints) are the same nodes in each member.

### The property

`x.P` where the type of `x` has no member `P` (`__walk_extension_property`, `modules/compile/ast_utils.cpp`): the member is changed to the call `x.get_P()`
and walked as the call of an extension method (the same lookup: the static classes of the namespaces that are used). When no static class has `get_P`, the
member is not changed and the error is the usual one (`member_not_found`). A member of the type wins over the extension, as for the methods.

## What is not made (AP3233)

A static member of the block (`extension(String)` with static members: the members of the type itself), a setter, an indexer, a property that has an initial
value or no body, a field, an event, a nested type, a generic parameter that is a constant, a condition on values in the constraints. `x?.P` is not the call of
a property (the member of a nullable receiver).

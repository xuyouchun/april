# The language c: how it is made

> The language itself (where its code is, the syntax, the differences from C, the examples) is told by its document: `april lang document c` (`core_lib/System/Compiler/Languages/doc/C.en.md` and `.zh.md`). This file is only the notes of the implementation.


The patterns of the grammar are those of `cs` (`modules/lang_cs/text.src`), changed where they are and added to by
`modules/lang_c/text.src` (the rules `$c_deref`, `$c_address`, `$c_pointer_type_name`, `$c_arch_type_name`, `$c_sizeof`, `$c_stackalloc`, and the root
`$: $c_stmt code_end?`, `code_end` is the token that the analyzer adds after the code of an embedded language). The nodes that the builders make (`modules/lang_c/c_ast.cpp`) are those of `cs`: `*p` is a simple
expression that has `p`, `.`, `Value`; `&x` a call of `System.Ptr.AddressOf` with a `ref` argument; `T*` the type name
`System.Ptr<T>`. The code of `c` is not compiled by anything of its own: the compiler of `cs` takes its nodes.

`nint` and `nuint` are contextual words (the tokens `k_nint`, `k_nuint` of the C family have the token `name` as another reading: they are names
everywhere but where a type is read): the rule `$c_arch_type_name` is an alternative of `$type_name`, and its builder (`__arch_type_builder_t`) makes
the global name `System.NInt`, `System.NUInt`. `sizeof(T)` where T is a keyword of a number type is made as a literal Int32 by the builder
(`__keyword_size`): the lengths of the inline arrays are evaluated before the calls of the method are resolved, so a call could not give a constant
there. See `arch-integers.md`.

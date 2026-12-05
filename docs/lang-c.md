# The language c: how it is made

> The language itself (where its code is, the syntax, the differences from C, the examples) is told by its document: `april lang document c` (`core_lib/System/Compiler/Languages/doc/C.en.md` and `.zh.md`). This file is only the notes of the implementation.


The patterns of the grammar are those of `cs` (`modules/lang_cs/text.src`), changed where they are and added to by
`modules/lang_c/text.src` (the rules `$c_deref`, `$c_address`, `$c_pointer_type_name`, `$c_sizeof`, `$c_stackalloc`, and the root
`$: $c_stmt code_end?`, `code_end` is the token that the analyzer adds after the code of an embedded language). The nodes that the builders make (`modules/lang_c/c_ast.cpp`) are those of `cs`: `*p` is a simple
expression that has `p`, `.`, `Value`; `&x` a call of `System.Ptr.AddressOf` with a `ref` argument; `T*` the type name
`System.Ptr<T>`. The code of `c` is not compiled by anything of its own: the compiler of `cs` takes its nodes.

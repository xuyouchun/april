# The tree of a language written in April

The compiler gives the tree of a block (`<%name ... %>`) to a language that is written in April as **one block of memory**, not as text.
The language reads it through the views of `System.Compiler.Languages.ParseTree`.

## The block

No pointers: everything is an index, or an offset in bytes from the start of the block, so the block can be moved, compared and hashed.
All fields are `Int32` (4 bytes, 4 aligned), so the layout is the same in C++ and in April (`[StructLayout(Sequential)]`, see `struct-layout.md`).

| part      | content |
|-----------|---------|
| header    | magic `APLT` (0x544C5041), version (1), root, the counts of the arrays, the offsets of the arrays, total size (14 fields, 56 bytes) |
| nodes     | rule (index of a name), first child, child count, line, column, offset, length (28 bytes) |
| tokens    | kind (index of a name), text offset, text length, line, column, offset (24 bytes) |
| children  | kind (0 node, 1 token), index (8 bytes); the children of a node are next to each other |
| names     | the names of the rules and of the kinds of tokens: text offset, text length (8 bytes) |
| text      | UTF-16, the names and the texts of the tokens |

Lines and columns start at 1; offsets and lengths are in UTF-16 units. A node with no code (an optional part that did not match) has line 0 and length 0.

## Where the code is

- `tools/gen_lang_tree.py` is the one description. It writes `include/modules/lang_tree_layout.h` (C++ structs with `static_assert` on every size and offset),
  `core_lib/System/Compiler/Languages/ParseTreeData.cs` (the same structs for April) and `test/unittest/struct_layout/lang_tree_layout.cs`
  (April reads the sizes and the offsets that the script computed). Run it again after a change; do not edit the generated files.
- `include/modules/lang_tree.h`, `modules/compile/lang_tree.cpp`: `lang_tree_builder_t`. The analyzer reduces the code from the leaves to the root, so the
  nodes are added when the rules reduce (`add_token`, `add_node`); `build(root)` walks from the root (the nodes of a reduction that was not used are left out,
  the nodes are numbered in the order of the walk) and writes the block.
- `core_lib/System/Compiler/Languages/ParseTree.cs`: `ParseTree` (checks the header once), `ParseNode`, `ParseToken`, `ParseElement`: structs that hold
  the tree and an index. Errors: `InvalidOperationException` (a token read as a node and the reverse), `OutOfRangeException` (an index), `ArgumentException` (a block
  that is not a tree).

## Tests

`april dump lang-tree-sample -o <file> <any code file>` writes the sample block (hidden kind, not in the help): the code `x = [1, 2 + y];` with an unused node,
an empty node and a token out of the BMP. `test/unittest/test_lang_tree.py` writes it and runs `test/unittest/lang_tree/read_tree.cs`, which prints the tree
(non-ASCII characters escaped) and compares with `read_tree.expect`.

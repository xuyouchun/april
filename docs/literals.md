# The language literals (lit)

`System.Compiler.Languages.Literals` (names: `literals`, `lit`) gives the forms of literals that the plain C# reader does not read.
It is not in any default set of a file: a file has it when it says `using language literals;`, or when its project says
`<language>literals</language>` (the project System and System.ScientificComputing do).

## What a file has without it

The reader of the C family (`modules/lang_cfamily`) reads the plain forms: `"abc"` with its escapes, `'x'`, `@name`, the forms of the numbers.
These forms are given by the language `literals`:

| Form                       | Example                                   |
|----------------------------|-------------------------------------------|
| verbatim string            | `@"C:\dir"`                               |
| interpolated string        | `$"x = {x:N2}"`, `$@"..."`, `@$"..."`     |
| raw string                 | `"""text"""`, `$"""..{x}.."""`, `$$"""..{{x}}.."""` |

A file that has one of them and not the language gets an error at the string, that tells to write `using language literals;`
(the token is read, so the syntax of the rest of the file is not lost).

## How

- `code_file_t::has_literal_forms()` (core.h): true by default (code that is not a file of cs, the blocks of the other languages, the tools);
  `file_t::literal_forms` is set when the file is loaded (`file_t::load`): it is true when the languages of the file (the project, `using language`)
  have `literals`.
- The reader that reads them stays in `lang_cfamily` (the strings that have holes read the tokens of their holes with the reader itself):
  `cfamily_token_enumerator_t::__literal_form` gives the error to the token when the file has not the language. The language `literals`
  (`modules/lang_literals`, package `april_lang_literals`) has no syntax of its own: it is the switch, and the home of what the new forms need
  (here documents, the suffixes, the `json`/`xml` forms) as they are added.

## Here documents

```cs
String a = <<END
    line one
      indented \n {x}
    last
    END;
```

`<<NAME` at the end of a line, then the lines of the text, then a line that starts (after spaces) with `NAME`. The text is the lines between, without the
line end before the last one; the indentation of the line of `NAME` is taken off of every line (a line that has less is an error, the empty ones
are not). There are no escapes and no holes. The token ends after `NAME`, so `END;` and `END)` are fine. `a <<b` is a shift: a here document is
read only where an operand is expected (the token before is not a name, a number or a closing bracket) and the name is alone in its line.
Not read when the file has not the language literals.

## Constants

A string with holes whose holes are constants is a constant (`const String S = $"x{A}y{N}z";`, `[Obsolete($"{N} {A}")]`): the parts that have no
format are put together by the compiler as `"x" + A + "y" + N` is. A hole that has a format (`{N:N2}`) is a call of String.Format, not a constant.

An argument of an attribute that is a name, a call or an operation and is not a constant is the error AP3243 (the assembly writer used to stop with
"unexpected const value").

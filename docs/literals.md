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

## Suffixes of strings

A suffix that is written right after a plain (`"..."`), verbatim (`@"..."`) or raw (`"""..."""`) string makes another value of it (not after `$"..."`).
The compiler writes the call of a method of `System.StringLiteral` (core_lib/System/Literals.cs), so every evaluation makes a new value.

| suffix | type | call | checked when |
|---|---|---|---|
| `"abc"u8` | `ReadOnlySpan<UInt8>` | `OfUtf8` | (cannot fail) |
| `"2024-01-02"d` | `DateOnly` | `OfDate` | the program runs |
| `"10:30"t` | `TimeOnly` | `OfTime` | the program runs |
| `"1.02:03:04"ts` | `TimeSpan` (`TimeSpan.Parse`: `[-][d.]hh:mm[:ss[.fffffff]]`) | `OfTimeSpan` | the program runs |
| `"2024-01-02T10:30:00"dt` | `DateTime` | `OfDateTime` | the program runs |
| `"6f9619ff-8b86-d011-b42d-00c04fc964ff"guid` | `Guid` | `OfGuid` | the compiler |
| `"1.2.3"v` | `Version` (two to four numbers) | `OfVersion` | the compiler |
| `"http://example.com"uri` | `Net.Uri` | `OfUri` | the program runs |
| `"0aff"hex` | `UInt8[]` | `OfHex` | the compiler (an even count of digits) |
| `"AQID"b64` | `UInt8[]` | `OfBase64` | the compiler |
| `@"^\d+$"re` | `Text.RegularExpressions.Regex` | `OfRegex` | the program runs |

The lexer gives the token a string that has the character 2, the suffix, the character 2 and the text of the string (the decimal `1.5m` uses the
character 1 in the same way); `expression_ast_node_t::append_cvalue` makes the call. A word after a string that is not a suffix is left alone.
Without the language the suffix is the error `unexpected token "u8"`; a text that the compiler checks and is wrong is AP0011
(`the text is not a guid`, `... an even count of hexadecimal digits`, `... in base 64`, `... a version`).

## Forms of numbers

| literal | value | call |
|---|---|---|
| `1.5f16`, `2f16` | `Half` | `NumberLiteral.OfHalf(1.5)` |
| `2i`, `1.5i`, `1e3i` | `Complex(0, x)` (imaginary) | `OfImaginary(x)` |
| `123i128`, `-5i128` | `Int128` | `OfInt128(upper, lower)` (the halves of 64 bits are computed by the compiler) |
| `123u128` | `UInt128` | `OfUInt128(upper, lower)` |
| `123n` | `BigInteger` | `OfBigInteger("123")` |

`i128`, `u128` and `n` are for integers (no point or exponent). A number that does not fit is AP0014 (`i128` goes from -2^127 to 2^127 - 1), a
negative `u128` is AP0013. The old suffixes are as they were (`h` is the hexadecimal one: `10h` is 16; `f` is Single; `m` is Decimal).
Without the language these forms are AP0013.

## Escapes

`\xHH` (exactly two hexadecimal digits: `"\x41"` is `A`) and `\e` (the character 27) are escapes of strings and characters in a file that has the
language. Without it they are `unknown escape sequence`.

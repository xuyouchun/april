# The language literals (lit)

`System.Compiler.Languages.Literals` (names: `literals`, `lit`) gives the forms of literals that the plain C# reader does not read.
It is not in any default set of a file: a file has it when it says `using language literals;`, or when its project says
`<language>literals</language>` (the project System and System.ScientificComputing do).

## What a file has without it

The reader of the C family (`modules/compile/common_token_*.cpp`) reads the plain forms: `"abc"` with its escapes, `'x'`, `@name`, the forms of the numbers.
These forms are given by the language `literals`:

| Form                       | Example                                   |
|----------------------------|-------------------------------------------|
| verbatim string            | `@"C:\dir"`                               |
| interpolated string        | `$"x = {x:N2}"`, `$@"..."`, `@$"..."`     |
| raw string                 | `"""text"""`, `$"""..{x}.."""`, `$$"""..{{x}}.."""` |

A file that has one of them and not the language gets an error at the string, that tells to write `using language literals;`
(the token is read, so the syntax of the rest of the file is not lost).

## How

- **The reader.** `literals` is a member reader of the file (`has_own_lexer()`, `create_member_token_reader` in `modules/lang_literals`): the
  reader of the C family (`modules/compile/common_token_*.cpp`) with `common_reader_options_t::forms = only`. At the places where a form can start (the first
  character is `"` `@` `$` `<` `+` `-` or a digit) it reads, and it gives a candidate only when what it read is a form (`form_read()`): the strings
  with a suffix, `@"` `$"` `"""`, here documents, the numbers `2i` `123n` ... The other languages of the file read the rest.
- **The reader of cs leaves them.** When the merged reader of a file has the reader of the forms (`token_reader_t::reads_literal_forms()`), it tells
  the probes of the others (`token_probe_t::literal_forms_elsewhere()`): the reader of the family is then in the mode `none` (it reads `"""x"""` as
  `""` and so on: what it reads is shorter than the form, and loses). A reader that is alone (a block of another language, a hole of a string, a file
  that the merged reader cannot read) is `by_file`: it reads the forms when the file has the language, and tells that it has not when it has not.
- **What the merger decides** (`__merged_enumerator_t::__read`): a candidate with `extends` (the reader of the forms: `"abc"u8` is more than `"abc"`)
  drops the readings of the same start that end before it; a reading that has a lexical error loses to a reading of the same characters that has
  none (`2i` of cs is AP0013); the probes are given `previous`, the last token of the path whichever language read it (a `-` or `+` before a digit is
  the sign of the number, and `<<END` is a here document, only when the token before does not end an operand).
- **The sign** belongs to the number: `-5n` is one token when the token before is not an operand (`x -5n` is a subtraction).
- **The switch.** `code_file_t::has_literal_forms()` (core.h): true by default (code that is not a file of cs, the blocks of the other languages, the tools);
  `file_t::literal_forms` is set when the file is loaded (`file_t::load`): it is true when the languages of the file (the project, `using language`)
  have `literals`. The escapes `\xHH` and `\e` are not tokens: they are read by every reader of strings of a file that has the language.
- **Without the language** the reader of cs gives the error at the string of the forms that it would read (AP0011, `__literal_form`).
- The tokens of the forms are tokens of cs (`cvalue`, the chain of an interpolated string): the nodes that they make are those of the other languages
  (`append_cvalue` writes the calls of the suffixes, see below). For another language (vb) the reader of the forms needs three things from the host: the
  value of the token of a constant, whether an operand is expected after a token, and how a string is read.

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
| `"2024-01-02"d` | `DateOnly` | `OfDate` | the compiler (`yyyy-M-d`, a day that the month has) |
| `"10:30"t` | `TimeOnly` | `OfTime` | the compiler (`H:mm[:ss[.fffffff]]`) |
| `"1.02:03:04"ts` | `TimeSpan` (`TimeSpan.Parse`: `[-][d.]hh:mm[:ss[.fffffff]]`) | `OfTimeSpan` | the compiler |
| `"2024-01-02T10:30:00"dt` | `DateTime` | `OfDateTime` | the compiler (`yyyy-M-d`, `yyyy-M-d H:mm[:ss[.f]]`, `yyyy-M-dTH:mm:ss[.f][Z]`) |
| `"6f9619ff-8b86-d011-b42d-00c04fc964ff"guid` | `Guid` | `OfGuid` | the compiler |
| `"1.2.3"v` | `Version` (two to four numbers) | `OfVersion` | the compiler |
| `"http://example.com"uri` | `Net.Uri` | `OfUri` | the compiler (absolute `http`, `https`, `ws`, `wss`) |
| `"0aff"hex` | `UInt8[]` | `OfHex` | the compiler (an even count of digits) |
| `"AQID"b64` | `UInt8[]` | `OfBase64` | the compiler |
| `@"^\d+$"re` | `Text.RegularExpressions.Regex` | `OfRegex` | the program runs |

The lexer gives the token a string that has the character 2, the suffix, the character 2 and the text of the string (the decimal `1.5m` uses the
character 1 in the same way); `expression_ast_node_t::append_cvalue` makes the call. A word after a string that is not a suffix is left alone.
Without the language the suffix is the error `unexpected token "u8"`; a text that the compiler checks and is wrong is AP0011
(`the text is not a date`, `... a time`, `... a time span`, `... an absolute http, https, ws or wss address`, `the text is not a guid`, `... an even count of hexadecimal digits`, `... in base 64`, `... a version`).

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

## json and xml

A raw string that has a tag is a document of a language that the compiler checks and builds:

```csharp
JsonNode? a = json"""{ "name": "Ann", "tags": ["a", "b"] }""";
JsonNode? b = json$$"""{ "name": "{{name}}", "id": {{id}}, "tags": {{tags}} }""";   // holes
XElement  e = xml$"""<item id="{n}"><name>{t}</name>{child}</item>""";
```

The tag is the word `json` or `xml`, then the `$` of the holes (as in a raw string: the number of `$` is the number of braces of a hole), then the three
quotes, with nothing between. The text is the one of a raw string (the lines between the quotes, without the indentation of the closing quotes).

- **Check.** The text is checked when the code is compiled (`modules/lang_literals/literal_check.cpp`); an error is AP0011 with the line and the column of
  the text. JSON is the strict one (no comments, no trailing commas, the depth is up to 512). XML is well formed: one root element, the end tags match,
  no declaration `<?xml ?>` and no `<!DOCTYPE>`, the entities are `&lt; &gt; &amp; &quot; &apos;` and the numeric ones, an attribute is once in an
  element.
- **Holes.** A hole is an expression with neither alignment nor format. In JSON it is where a value is (`{{x}}`), or in a string (`"a{{x}}b"`, the value is
  escaped); it cannot be the name of a property but it can be in the string of the name. In XML it is in the content of an element (a node is put as it is,
  any other value is text, escaped) or in the value of an attribute (text); it cannot be in a name, a comment, a CDATA section or an instruction.
  The characters U+E000 and U+E001 are not allowed in the text (they mark the holes).
- **Result.** `System.Text.Json.JsonLiteral.Of(template, holes...)` gives a `JsonNode?` (a value of a hole is written as `JsonNode.ToJsonString()` for nodes,
  `JsonSerializer.Serialize` for the others, `null` for null), `System.Text.Xml.Linq.XmlLiteral.Of(template, holes...)` gives an `XElement`. The template is
  the text with U+E000 where a hole is a value (or a content) and U+E001 where it is in a string (or in the value of an attribute): the compiler makes it.
- **The reader.** The tags are a table of the reader of the family (`common_tag_t`: the name, the type, the checker): `literals` gives it with its
  reader. Another language that wants a tag gives its own table; no tag means that the word is a name and the string is a raw string.

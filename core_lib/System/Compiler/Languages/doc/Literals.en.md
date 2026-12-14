<!-- test: import System; using System; using language literals; using language csharp; using System.Text.Json; using System.Text.Json.Nodes; using System.Text.Xml.Linq; using System.Numerics; -->
# The language literals {#summary}

`literals` gives the forms of literals that the plain C# reader does not read: verbatim, interpolated and raw strings, here documents, strings with a suffix (`"2024-01-02"d`, `"0aff"hex`, `"abc"u8`), numbers such as `123n`, `2i`, `123i128` and `1.5f16`, the escapes `\xHH` and `\e`, and the tagged raw strings `json"""..."""` and `xml"""..."""` that the compiler checks and builds. It is not in the default set of a file: a file has it when it says `using language literals;` (or its project says `<language>literals</language>`).

Names: `literals` (the name), `lit` (the alias), `System.Compiler.Languages.Literals` (the full name). Read this document with `april lang document literals`, one part of it with `april lang document literals --section syntax`; `--lang zh` is the Chinese one.

## Quick start {#quickstart}

Write `using language literals;` after the `import` of the file, and the forms are read. The language is no block: it changes how the tokens of the whole file are read.

```csharp
Int32 x = 5;
String path = @"C:\dir";
Console.WriteLine($"x = {x:N2}");
Console.WriteLine(path);
Console.WriteLine("""say "hi" """.Trim());
```
```output
x = 5.00
C:\dir
say "hi"
```

## Syntax {#syntax}

Without the language, a file that uses one of these forms gets an error at the string (AP0011) that tells to write `using language literals;`.

| Form | Example |
|---|---|
| verbatim string | `@"C:\dir"` |
| interpolated string | `$"x = {x:N2}"`, `$@"..."`, `@$"..."` |
| raw string | `"""text"""`, `$"""..{x}.."""`, `$$"""..{{x}}.."""` |
| here document | `<<END` ... `END` |
| suffix of a string | `"abc"u8`, `"2024-01-02"d`, `@"^\d+$"re` |
| numbers | `1.5f16`, `2i`, `123i128`, `123u128`, `123n` |
| escapes | `\xHH` (two hexadecimal digits), `\e` (character 27) |
| tagged raw string | `json"""..."""`, `json$$"""..{{x}}.."""`, `xml$"""..{x}.."""` |

A string with holes whose holes are constants is a constant (`const String S = $"x{A}y";`); a hole that has a format is a call of `String.Format`, not a constant.

## Strings {#strings}

Verbatim, interpolated and raw strings. A raw string takes the lines between the quotes, without the indentation of the closing quotes. In `$$"""` a hole is written `{{x}}`.

```csharp
Int32 a = 3;
Int32 b = 4;
String raw = """
    {"sum": 7}
    """;
Console.WriteLine(raw);
Console.WriteLine($$"""{"sum": {{a + b}}, "a": {{a}}}""");
Console.WriteLine($@"dir\{a}");
Console.WriteLine("\x41\x42" + "|" + (Int32)"\e"[0]);
```
```output
{"sum": 7}
{"sum": 7, "a": 3}
dir\3
AB|27
```

A here document is `<<NAME` at the end of a line, then the lines of the text, then a line that starts with `NAME`. The indentation of the line of `NAME` is taken off every line; there are no escapes and no holes.

```csharp
String t = <<END
    line one
      indented \n {x}
    last
    END;
Console.WriteLine(t);
```
```output
line one
  indented \n {x}
last
```

## Suffixes of strings {#suffixes}

A suffix right after a plain, verbatim or raw string makes another value of it (not after `$"..."`). The compiler writes a call of a method of `System.StringLiteral`.

| suffix | type | checked when |
|---|---|---|
| `"abc"u8` | `ReadOnlySpan<UInt8>` | (cannot fail) |
| `"2024-01-02"d` | `DateOnly` | the compiler |
| `"10:30"t` | `TimeOnly` | the compiler |
| `"1.02:03:04"ts` | `TimeSpan` | the compiler |
| `"2024-01-02T10:30:00"dt` | `DateTime` | the compiler |
| `"6f9619ff-8b86-d011-b42d-00c04fc964ff"guid` | `Guid` | the compiler |
| `"1.2.3"v` | `Version` | the compiler |
| `"http://example.com"uri` | `Net.Uri` | the compiler |
| `"0aff"hex` | `UInt8[]` | the compiler |
| `"AQID"b64` | `UInt8[]` | the compiler |
| `@"^\d+$"re` | `Regex` | the program runs |

```csharp
DateOnly d = "2024-01-02"d;
TimeOnly t = "10:30"t;
TimeSpan ts = "1.02:03:04"ts;
Guid g = "6f9619ff-8b86-d011-b42d-00c04fc964ff"guid;
Version v = "1.2.3"v;
UInt8[] h = "0aff"hex;
UInt8[] b = "AQID"b64;
Console.WriteLine(d.Year + " " + d.Month + " " + d.Day);
Console.WriteLine(t.Hour + ":" + t.Minute);
Console.WriteLine(ts.TotalSeconds);
Console.WriteLine(g);
Console.WriteLine(v.Major + "." + v.Minor + "." + v.Build);
Console.WriteLine(h.Length + " " + h[1] + " " + b.Length + " " + b[2]);
```
```output
2024 1 2
10:30
93784
6f9619ff-8b86-d011-b42d-00c04fc964ff
1.2.3
2 255 3 3
```

```csharp
var re = @"^\d+$"re;
Console.WriteLine(re.IsMatch("12345"));
Console.WriteLine(re.IsMatch("12a"));
ReadOnlySpan<UInt8> bytes = "abc"u8;
Console.WriteLine(bytes.Length + " " + bytes[0]);
```
```output
True
False
3 97
```

## Numbers {#numbers}

| literal | value |
|---|---|
| `1.5f16`, `2f16` | `Half` |
| `2i`, `1.5i`, `1e3i` | `Complex(0, x)` (imaginary) |
| `123i128`, `-5i128` | `Int128` |
| `123u128` | `UInt128` |
| `123n` | `BigInteger` |

`i128`, `u128` and `n` are for integers. The sign belongs to the number: `-5n` is one token when the token before is not an operand (`x -5n` is a subtraction). The old suffixes stay (`h` is hexadecimal: `10h` is 16; `f` is Single; `m` is Decimal).

```csharp
BigInteger big = 123456789012345678901234567890n * 10n;
Int128 i = 170141183460469231731687303715884105727i128;
UInt128 u = 123u128;
Half hf = 1.5f16;
Complex c = 3 + 2i;
Console.WriteLine(big);
Console.WriteLine(i);
Console.WriteLine(u + 1u128);
Console.WriteLine(hf);
Console.WriteLine(c.Imaginary + " " + c.Real);
Console.WriteLine(10h);
```
```output
1234567890123456789012345678900
170141183460469231731687303715884105727
124
1.5
2 3
16
```

## json and xml {#json}

A raw string with a tag is a document that the compiler checks and builds. The tag is the word `json` or `xml`, then the `$` of the holes (as in a raw string: the number of `$` is the number of braces of a hole), then the three quotes, with nothing between.

- In JSON a hole is where a value is (`{{x}}`) or inside a string (`"a{{x}}b"`, the value is escaped); it cannot be a name of a property. A node is written as it is, other values with `JsonSerializer.Serialize`, `null` as `null`.
- In XML a hole is in the content of an element (a node is put as it is, any other value is text and escaped) or in the value of an attribute. It cannot be in a name, a comment, a CDATA section or an instruction.
- The result: `json` is a `JsonNode?`, `xml` is an `XElement`.

```csharp
JsonNode? a = json"""{ "a": 1, "b": [true, null, "x"] }""";
Console.WriteLine(a.ToJsonString());

String name = "Ann";
Int32 id = 7;
String[] tags = new String[] { "a", "b" };
JsonNode? b = json$$"""{ "name": "{{name}}", "id": {{id}}, "tags": {{tags}} }""";
Console.WriteLine(b.ToJsonString());

String quote = "say \"hi\" \\ ok";
JsonNode? c = json$$"""{ "text": "{{quote}}" }""";
Console.WriteLine(c["text"].ToString());
```
```output
{"a":1,"b":[true,null,"x"]}
{"name":"Ann","id":7,"tags":["a","b"]}
say "hi" \ ok
```

```csharp
Int32 n = 5;
String t = "A & B";
XElement e = xml$"""<item id="{n}"><name>{t}</name></item>""";
Console.WriteLine(e.ToString(SaveOptions.DisableFormatting));

XElement child = xml"""<x>1</x>""";
XElement f = xml$"""<r>{child}<y/></r>""";
Console.WriteLine(f.ToString(SaveOptions.DisableFormatting));
```
```output
<item id="5"><name>A &amp; B</name></item>
<r><x>1</x><y /></r>
```

## The host {#host}

`literals` is a reader, not a block: it has no `<%lit ... %>`. It is a language of the file (`using language literals;`, or the `<language>` of the project) and it works together with `csharp`: the tokens it reads are tokens of C# (`cvalue`, the chain of an interpolated string), so the nodes that they make are those of the other languages. The other languages of the file (`linq`, `c`, `loom` ...) read the same forms in their blocks. The reader of the plain forms of C# leaves these forms to it when the file has the language. The project System and System.ScientificComputing have it.

## Examples {#examples}

A small program that mixes the forms: a suffix, a number and a document.

```csharp
UInt8[] key = "0aff10"hex;
BigInteger total = 0n;
foreach (UInt8 x in key)
    total += x;
JsonNode? doc = json$$"""{ "len": {{key.Length}}, "total": "{{total}}" }""";
Console.WriteLine(doc.ToJsonString());
const String Name = "lit";
const String Title = $"language {Name}";
Console.WriteLine(Title);
```
```output
{"len":3,"total":"281"}
language lit
```

## Errors {#errors}

The text of a tagged string and the text of a suffix that the compiler checks are errors AP0011, at the string (a tagged string also tells the line and the column in its text):

```text
error AP0011: json literal: the name of a property is expected (line 1, column 11)     json"""{ "a": 1, }"""
error AP0011: json literal: a hole cannot be the name of a property: put it in the string of the name (line 1, column 3)
error AP0011: xml literal: the end tag "a" does not match the start tag "b" (line 1, column 10)     xml"""<a><b></a>"""
error AP0011: xml literal: the declaration of the document is not allowed in the literal (line 1, column 1)
error AP0011: xml literal: a hole cannot be a name (line 1, column 4)
error AP0011: the text is not a guid                                      "xyz"guid
error AP0011: the text is not an even count of hexadecimal digits         "abc"hex
error AP0011: the text is not a version (two to four numbers that are separated by points)     "1"v
```

Numbers: `AP0014` when the number does not fit (`the numeric literal is too large`: `170141183460469231731687303715884105728i128`), `AP0013` (`invalid numeric literal`) for a negative `u128` (`-5u128`) and for `2i`, `123n` ... in a file that has not the language.

A file without the language that uses a string form gets this error at the string:

```text
error AP0011: this form of string is given by the language literals: write `using language literals;`
error AP0011: unknown escape sequence "\x"          (for "\x41" without the language)
error AP0002: unexpected token "u8"                  (a suffix without the language)
```

The suffix `re` (a regular expression) is checked when the program runs: `@"("re` is compiled, and the program stops with an exception. The suffixes `d`, `t`, `dt`, `ts` and `uri` are checked by the compiler, and only in the forms that do not depend on the culture: `d` is `yyyy-M-d` (a day that the month has), `t` is `H:mm[:ss[.fffffff]]`, `dt` is `yyyy-M-d`, `yyyy-M-d H:mm[:ss[.fffffff]]` or `yyyy-M-dTH:mm:ss[.fffffff][Z]`, `ts` is `[-][d.]hh:mm[:ss[.fffffff]]` (or the days alone) and `uri` is an absolute `http`, `https`, `ws` or `wss` address; any other text is AP0011. A date in the form of the culture (`"1/2/2024"d`) is read by `DateOnly.Parse` at run time, not by a literal.

## Limits {#limits}

- There is no block `<%lit ... %>`: the language is a reader of the whole file.
- A suffix is not read after an interpolated string: `$"a{x}"u8` is `AP0002`.
- The text of a `json` or `xml` literal is strict: JSON has no comments and no trailing commas (the depth is up to 512); XML has one root element, no declaration `<?xml ?>` and no `<!DOCTYPE>`, and the entities are `&lt; &gt; &amp; &quot; &apos;` and the numeric ones.
- A hole of a tagged string is an expression with neither alignment nor format; it cannot be the name of a property (JSON), nor a name, a comment, a CDATA section or an instruction (XML).
- `i128`, `u128` and `n` are for integers (no point, no exponent); a negative `u128` is an error.
- The tags are only `json` and `xml`; another word before a raw string is a name.

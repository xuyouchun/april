<!-- test: import System; using System; using language literals; using language csharp; using System.Text.Json; using System.Text.Json.Nodes; using System.Text.Xml.Linq; using System.Numerics; -->

# 语言 literals {#summary}

`literals` 提供普通 C# 读取器不认识的字面量形式：逐字字符串、插值字符串、原始字符串、here document、带后缀的字符串（`"2024-01-02"d`、`"0aff"hex`、`"abc"u8`）、`123n`、`2i`、`123i128`、`1.5f16` 这样的数字、转义 `\xHH` 和 `\e`，以及由编译器检查并构造的带标签原始字符串 `json"""..."""` 和 `xml"""..."""`。它不在文件的默认语言集合里：文件写了 `using language literals;`（或者项目写了 `<language>literals</language>`）才有它。

名字：`literals`（名字）、`lit`（别名）、`System.Compiler.Languages.Literals`（全名）。用 `april lang document literals` 阅读本文，用 `april lang document literals --section syntax` 只看一节；`--lang en` 是英文版。

## 快速开始 {#quickstart}

在文件的 `import` 之后写 `using language literals;`，这些形式就能读了。这个语言不是块：它改变整个文件的记号读取方式。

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

## 语法 {#syntax}

没有这个语言时，文件里用到这些形式会在字符串处得到错误（AP0011），提示写 `using language literals;`。

| 形式 | 例子 |
|---|---|
| 逐字字符串 | `@"C:\dir"` |
| 插值字符串 | `$"x = {x:N2}"`、`$@"..."`、`@$"..."` |
| 原始字符串 | `"""text"""`、`$"""..{x}.."""`、`$$"""..{{x}}.."""` |
| here document | `<<END` ... `END` |
| 字符串后缀 | `"abc"u8`、`"2024-01-02"d`、`@"^\d+$"re` |
| 数字 | `1.5f16`、`2i`、`123i128`、`123u128`、`123n` |
| 转义 | `\xHH`（两位十六进制）、`\e`（字符 27） |
| 带标签的原始字符串 | `json"""..."""`、`json$$"""..{{x}}.."""`、`xml$"""..{x}.."""` |

插值的各个洞都是常量的字符串是常量（`const String S = $"x{A}y";`）；带格式的洞是对 `String.Format` 的调用，不是常量。

## 字符串 {#strings}

逐字、插值和原始字符串。原始字符串取引号之间的各行，去掉结束引号的缩进。`$$"""` 里洞写成 `{{x}}`。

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

here document 是行尾的 `<<NAME`，后面是文本的各行，再后面是以 `NAME` 开头的一行。`NAME` 那一行的缩进会从每一行去掉；没有转义，也没有洞。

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

## 字符串后缀 {#suffixes}

紧跟在普通、逐字或原始字符串之后的后缀会生成它的另一种值（`$"..."` 之后不行）。编译器写出对 `System.StringLiteral` 某个方法的调用。

| 后缀 | 类型 | 何时检查 |
|---|---|---|
| `"abc"u8` | `ReadOnlySpan<UInt8>` | （不会失败） |
| `"2024-01-02"d` | `DateOnly` | 编译器 |
| `"10:30"t` | `TimeOnly` | 编译器 |
| `"1.02:03:04"ts` | `TimeSpan` | 编译器 |
| `"2024-01-02T10:30:00"dt` | `DateTime` | 编译器 |
| `"6f9619ff-8b86-d011-b42d-00c04fc964ff"guid` | `Guid` | 编译器 |
| `"1.2.3"v` | `Version` | 编译器 |
| `"http://example.com"uri` | `Net.Uri` | 编译器 |
| `"0aff"hex` | `UInt8[]` | 编译器 |
| `"AQID"b64` | `UInt8[]` | 编译器 |
| `@"^\d+$"re` | `Regex` | 程序运行时 |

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

## 数字 {#numbers}

| 字面量 | 值 |
|---|---|
| `1.5f16`、`2f16` | `Half` |
| `2i`、`1.5i`、`1e3i` | `Complex(0, x)`（虚数） |
| `123i128`、`-5i128` | `Int128` |
| `123u128` | `UInt128` |
| `123n` | `BigInteger` |

`i128`、`u128` 和 `n` 只用于整数。符号属于数字：前一个记号不是操作数时，`-5n` 是一个记号（`x -5n` 是减法）。旧的后缀不变（`h` 是十六进制：`10h` 是 16；`f` 是 Single；`m` 是 Decimal）。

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

## json 和 xml {#json}

带标签的原始字符串是由编译器检查并构造的文档。标签是单词 `json` 或 `xml`，然后是洞的 `$`（和原始字符串一样：`$` 的个数就是洞的花括号个数），然后是三个引号，中间不能有别的东西。

- JSON 里，洞可以在值的位置（`{{x}}`）或字符串里面（`"a{{x}}b"`，值会被转义）；不能是属性名。节点原样写入，其他值用 `JsonSerializer.Serialize`，`null` 写成 `null`。
- XML 里，洞可以在元素的内容里（节点原样放入，其他值是文本并被转义）或属性的值里。不能在名字、注释、CDATA 段或处理指令里。
- 结果：`json` 是 `JsonNode?`，`xml` 是 `XElement`。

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

## 宿主 {#host}

`literals` 是读取器，不是块：没有 `<%lit ... %>`。它是文件的语言（`using language literals;`，或项目的 `<language>`），与 `csharp` 一起工作：它读出的记号是 C# 的记号（`cvalue`、插值字符串的链），所以它们生成的节点就是其他语言的节点。文件里的其他语言（`linq`、`c`、`loom` ……）在自己的块里读同样的形式。文件有这个语言时，C# 的普通形式读取器把这些形式让给它。项目 System 和 System.ScientificComputing 带有它。

## 示例 {#examples}

一个混合各种形式的小程序：后缀、数字和文档。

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

## 错误 {#errors}

编译器检查的带标签字符串的文本和后缀的文本出错时是 AP0011，位置在字符串处（带标签的字符串还会给出文本内的行和列）：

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

数字：数字放不下时是 `AP0014`（`the numeric literal is too large`：`170141183460469231731687303715884105728i128`）；负的 `u128`（`-5u128`），以及文件没有这个语言时的 `2i`、`123n` 等是 `AP0013`（`invalid numeric literal`）。

文件没有这个语言却用了字符串形式，会在字符串处得到这个错误：

```text
error AP0011: this form of string is given by the language literals: write `using language literals;`
error AP0011: unknown escape sequence "\x"          (for "\x41" without the language)
error AP0002: unexpected token "u8"                  (a suffix without the language)
```

后缀 `re`（正则表达式）在程序运行时检查：`@"("re` 能通过编译，程序运行时以异常停止。后缀 `d`、`t`、`dt`、`ts` 和 `uri` 由编译器检查，而且只接受与文化无关的写法：`d` 是 `yyyy-M-d`（日期必须是该月有的一天），`t` 是 `H:mm[:ss[.fffffff]]`，`dt` 是 `yyyy-M-d`、`yyyy-M-d H:mm[:ss[.fffffff]]` 或 `yyyy-M-dTH:mm:ss[.fffffff][Z]`，`ts` 是 `[-][d.]hh:mm[:ss[.fffffff]]`（或只写天数），`uri` 是绝对的 `http`、`https`、`ws` 或 `wss` 地址；其他文本都是 AP0011。按文化书写的日期（`"1/2/2024"d`）不是字面量的写法，要用运行时的 `DateOnly.Parse`。

## 限制 {#limits}

- 没有块 `<%lit ... %>`：这个语言是整个文件的读取器。
- 插值字符串之后不读后缀：`$"a{x}"u8` 是 `AP0002`。
- `json` 和 `xml` 字面量的文本是严格的：JSON 没有注释、没有尾逗号（深度最多 512）；XML 只有一个根元素，没有声明 `<?xml ?>` 和 `<!DOCTYPE>`，实体只有 `&lt; &gt; &amp; &quot; &apos;` 和数字实体。
- 带标签字符串的洞是没有对齐和格式的表达式；它不能是属性名（JSON），也不能是名字、注释、CDATA 段或处理指令（XML）。
- `i128`、`u128` 和 `n` 只用于整数（没有小数点和指数）；负的 `u128` 是错误。
- 标签只有 `json` 和 `xml`；原始字符串前的其他单词是名字。

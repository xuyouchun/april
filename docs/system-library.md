# What the system library has besides the basics

This page lists what was added to `core_lib/System` after the first collections (see also algorithms.md, generic-math.md, span.md,
ref-returns.md). Each item has a test in `test/unittest/core_lib/System/` (or `collection/`, `basic/`, `math/`).

## Numbers

| Type | |
|---|---|
| `Math`, `MathF` | generic `Max/Min/Clamp/Abs/Sign/DivRem`, `ref` `Max/Min`; the functions of `Double`; `MathF` is the same for `Single` |
| `Single`, `Double` | `IFloatingPointIeee754<T>`: rounding, functions, constants, `CreateChecked/Saturating/Truncating`; `%` |
| `Half` | 16 bit floating point (`(Half)1.5f`, `(Single)h`), the operators and the comparison, `FromBits`/`ToBits` |
| `Complex` | two Doubles: the operators, `Exp Log Pow Sqrt Sin Cos Tan Sinh ... Asin Acos Atan`, `FromPolarCoordinates` |
| `BigInteger` | any size: `+ - * / % << >> & \| ^ ~`, `DivRem`, `Pow`, `ModPow`, `GreatestCommonDivisor`, `Parse`, `ToString("D" / "X")`, bytes; Karatsuba and Knuth D |
| `NInt`, `NUInt` | integers of the width of the machine that runs the program (32 or 64 bits), `nint` / `nuint` in `c`, the operators and the generic math like the other integers, `Size`, `Parse`, `ToString`: see [arch-integers.md](arch-integers.md) |
| `Int128`, `UInt128` | 128 bit integers (they wrap), the same operators, `Parse`, `ToString("X")`, bits |
| `Int256`, `UInt256` | 256 bit integers made of two `UInt128` (they wrap), the same operators and functions as the 128 bit ones |
| `Int<Size>`, `UInt<Size>` (`System.Numerics`) | integers of any width from 1 to 65536 bits (`Int<24>`, `UInt<100>`), made of 64 bit limbs (they wrap), the operators of the other integers, `Resize<M>()`, `AddWithOverflow`, `Parse`, `ToString("D" / "X" / "B")`, bits: see [bit-integers.md](bit-integers.md) |
| `Decimal` | as .NET has it: a 96 bit mantissa, a sign and a scale 0 to 28 (`1.50m` keeps its zero); `+ - *` keep the digits and round to the even when they do not fit, `/` gives all the digits that the mantissa has room for (`1m / 3m` is `0.3333333333333333333333333333m`), `Round` with `MidpointRounding`, `GetBits`, `(Decimal)double` with 15 digits |
| `BitOperations` | `PopCount LeadingZeroCount TrailingZeroCount Log2 IsPow2 RoundUpToPowerOf2 RotateLeft RotateRight` |
| `BitConverter` | the bytes and the bits of the numbers (`DoubleToInt64Bits`: natives `Math_DoubleToBits`) |
| `Convert` | numbers in a base (2 to 36), hexadecimal, base 64, `ToInt32(Double)` (rounds to even) |
| `Random` | xoshiro256**: `Next`, `NextInt64`, `NextDouble`, `NextBytes`, `NextGaussian` |

## Text, dates, culture

* `String`: `StringComparison` (ordinal, ignoring case), `Split` with options and several separators, `IndexOfAny`, `Trim(Char)`, `Join` of a
  collection. `Char`: `IsPunctuation IsSymbol IsControl IsSeparator IsAscii*`, `ConvertToUtf32`.
* `DateTime.ToString` takes the letters (`G g d D f F t T s u O R M Y`) and the patterns (`yyyy MM dd HH hh mm ss fff tt ddd MMMM 'text'`);
  `Parse`, `TryParse`, `ParseExact`, `TryParseExact`. `DateOnly`, `TimeOnly`, `DateTimeOffset`, `TimeZoneInfo` (the IANA zones, the local zone), all of them
  `IFormattable`; see globalization.md.
* `CultureInfo` (the invariant culture and 83 cultures of CLDR: 35 languages, 48 regions), `NumberFormatInfo` and `DateTimeFormatInfo` (separators, groups, the places
  of the signs, names, patterns), settable `CurrentCulture`: see globalization.md. The comparison of text is ordinal.
* `Guid` (`NewGuid`, `Parse`, `ToString("N" "D" "B" "P")`), `Version`, `HashCode`.

## Collections and LINQ (added later)

* `Enumerable`: `Append`, `Prepend`, `TakeLast`, `SkipLast`, `Chunk`, `DistinctBy`, `UnionBy`, `IntersectBy`, `ExceptBy`, `MinBy`, `MaxBy`, `CountBy`
  (the keys in the order they are found, as `KeyValuePair<TKey, Int32>`), `Order`, `OrderDescending`, `ToHashSet`; each has the form that takes a comparer.
  `OfType<T>` and `Cast<T>` take a sequence of `Object` (there is no `IEnumerable` that is not generic; `IEnumerable<out T>` makes the sequence of a class type one).
* `IReadOnlySet<T>` (`HashSet`, `SortedSet`: `Contains`, `IsSubsetOf`, `IsSupersetOf`, `Overlaps`, `SetEquals`); `SortedSet` has the set operations of
  `HashSet` now (`SymmetricExceptWith` and the tests above).
* `ReadOnlyCollection<T>` (`list.AsReadOnly()`: a view that follows the list), `ReadOnlyDictionary<TKey, TValue>` (a view of a dictionary),
  `ImmutableArray<T>` (`Create`, `CreateRange`, `Empty`; `Add`, `AddRange`, `Insert`, `RemoveAt`, `Remove`, `SetItem` give another array).
  There is no `ImmutableList`, `ImmutableDictionary` and `ObservableCollection`.
* `BufferedStream` (a read buffer or a write buffer over any stream, `Seek`/`Position` count the bytes that were read ahead).
* `WebUtility` (`UrlEncode`/`UrlDecode`: a space is `+`; `HtmlEncode`/`HtmlDecode`: `&amp; &lt; &gt; &quot; &#39;` and the numeric entities),
  `Uri.EscapeDataString`/`UnescapeDataString` (a space is `%20`), `Char.ConvertFromUtf32`.

## IO and the system

* `TextWriter` / `TextReader` are the base of `StreamWriter`, `StreamReader`, `StringWriter`, `StringReader`. `Console.Out`, `Console.Error`,
  `Console.In`, `Console.SetOut/SetError/SetIn` (what `Console.Write` makes goes to the writer that was set).
* `BinaryWriter` / `BinaryReader` (little endian, strings with the count of the bytes in 7 bit form), `FileInfo`, `DirectoryInfo`,
  `File.GetLastWriteTimeUtc`, `Path.GetFullPath`.
* `Memory<T>`, `ReadOnlyMemory<T>`, `ArrayPool<T>.Shared`, `Buffer.BlockCopy/ByteLength`.
* `Environment`: `ProcessId`, `MachineName`, `UserName`, `GetEnvironmentVariable`, `SetEnvironmentVariable`, `ExpandEnvironmentVariables`, `Exit`.
* `Process.Start(file, arguments)` starts a command (by the shell) that goes on along the program: the pipes, `WaitForExitAsync`, `Kill`, the events (io.md).
  `Marshal` and `GCHandle` (io.md). `Debug` (`Assert`, `Fail`, `WriteLine`: they write to `Console.Error` and raise `AssertionFailedException`),
  `Debugger.IsAttached` (false), `IProgress<T>`, `Progress<T>`.
* A `FileStream` or a `Socket` that was not closed is closed when it is collected (destructors).

## Inline arrays

`Int32 buf[16]` in a field or a local variable: see inline-arrays.md (the spans over them, `foreach`, the initial values).

## The functions of any object: `System.Utilities`

`Object` has no members. The functions of any object are in `System.Utilities.ObjectUtility` (`using System.Utilities;`), the namespace
of the classes of functions (`StringHelper`, that the compiler calls for the interpolated strings, is there too): `ObjectUtility.ReferenceEquals(a, b)`,
and the extension methods `obj.GetType()`, `obj.Equals(other)` (IEquality of the object, or the same object; two nulls are equal), `obj.HashOf()`,
`obj.Format(format)` (what `{obj:format}` is) and `obj.ToString()` (the text of any object: IStringable of it, or the text of its type; empty for
null). `System.Enum` and all the classes of `System.Reflection` implement `IStringable` (an enum can declare a ToString of its own with `new`: it is the
one that the type of the variable calls). A method that the type of the variable has (`IEquality.Equals`, `IStringable.ToString`) is the one that is
called when it has one.

## Reflection handles are objects

A `Type`, a `Method`, a `Field`, a `Property`, an `Event`, a `Parameter`, a `GenericParameter` and an `Assembly` are tables of the
runtime, not objects of the heap; the word before each of them is the one that an object has (its class: `Reflection.Type` ...), so they
can be an `Object`, be tested (`o is Type`, `o as Method`, `(Type)o`), have a text (`Console.WriteLine(o)` is the name of the type), and
be the keys of a `Dictionary<Type, X>` or a `HashSet<Type>`. (The three back ends: `rt_register_type_header` of the interpreter and the
JIT, the descriptors of the native programs.)

## Cryptography, TLS, compression

`System.Security.Cryptography` (hashes, HMAC, PBKDF2, HKDF, AES, AES-GCM, ChaCha20-Poly1305, RSA, ECDSA, ECDH, X25519, X.509), `SslStream` (TLS 1.2/1.3), `System.IO.Compression`
(`DeflateStream`, `GZipStream`, `ZLibStream`), `System.IO.Hashing` (`CRC32`, `Adler32`): see crypto.md. `https://` in `HttpClient`, `wss://` in `ClientWebSocket`.

## Channels, vectors

`System.Threading.Channels` (threading.md); `Vector2/3/4`, `Quaternion`, `Matrix4x4` (vectors.md).

## JSON

`System.Text.Json`: `Utf8JsonReader`, `Utf8JsonWriter`, `JsonDocument`, `JsonNode` (`JsonObject`, `JsonArray`, `JsonValue`), `JsonSerializer` with options,
attributes, converters, derived types (`JsonDerivedType`), `ReferenceHandler` and the streams that wait (`DeserializeAsyncEnumerable`): see json.md.

## XML

`System.Text.Xml`: `XmlReader`, `XmlWriter`, `XmlDocument` (the DOM, with its nodes), XPath 1.0, `XmlConvert`, LINQ to XML (`XDocument`, `XElement` ...): see xml.md.
`WebSockets` (`ClientWebSocket`, `HttpListenerContext.AcceptWebSocketAsync`): net.md.

## Not here

XSLT and XML Schema, `ZipArchive` (the streams `DeflateStream`/`GZipStream`/`ZLibStream` are there), client certificates and session resumption of TLS,
SIMD (`Vector<T>`), `ImmutableList` and `ImmutableDictionary`, the calendars other than the Gregorian one, the comparison of text by culture (`CompareInfo`),
`XPathSelectElement` of LINQ to XML.

## Language things that this work fixed

* `while (true)` / `for (;;)` / `do .. while (true)` that end by a `break`: the code after the loop is reached (the exit type of the loop had no
  "pass", so a void method that ended after such a loop had no `ret` and ran into the next code).
* `base.Property` (and `base.Property = v`) in an override calls the property of the base class (it called the override: a stack overflow);
  `this` of a class is an object for `==`/`!=` (`child.Parent != this`); a string `switch` compiles inside System.dll; the native back end takes a
  `switch` of a `Char` and `(Char)aByte` as an argument.
* Constants in arguments: `F(1)` of `F(UInt64 x)`, `new P(1, 2)` of `P(UInt8 a, Int16 b)` (the constant converts to the type that holds it).
* A lambda is an argument of a constructor: `new Progress<Int32>(v => ...)`.
* `a == b` of two classes that have no operator is the comparison of the references.
* `x % y` of floating point numbers.
* A struct `this` passed as an argument, converted ((Int64)this), or returned is copied like the value of a variable.
* An indexer of a struct that a property gives (`h.Items[1]`), and a property that gives a `Span<T>` with a ref indexer.
* The cast of a user conversion to another number ((Double)(Single)half); a conditional that is used as a number of another type
  (`Double d = flag ? a : b` of Int32).
* A destructor and a constructor without params of one class; `s == null` of a struct (a delegate) is an error (it crashed).
* `Console.WriteLine(UInt64)` had no end of line.
* Members of the current type with the name of the member of another type (`Double.IsNaN(x)` in a type that has `IsNaN`).

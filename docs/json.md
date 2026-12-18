# System.Text.Json

JSON for the programs: a reader that pulls the tokens, a writer that checks what it writes, a read-only document (`JsonDocument`), a mutable
tree (`JsonNode`) and a serializer that turns objects into JSON and back by reflection. The names and the members are those of .NET
(`System.Text.Json`), in the namespace `System.Text.Json` (the tree in `System.Text.Json.Nodes`).

```
using System.Text.Json;

String text = JsonSerializer.Serialize(person);
Person back = JsonSerializer.Deserialize<Person>(text);
```

## The reader: `Utf8JsonReader`

`new Utf8JsonReader(String | UInt8[] [, JsonReaderOptions])`. `Read()` goes to the next token; `TokenType` (`StartObject`, `EndObject`,
`StartArray`, `EndArray`, `PropertyName`, `String`, `Number`, `True`, `False`, `Null`, `Comment`), `GetString`, `GetInt32/64`, `GetUInt32/64`,
`GetDouble`, `GetSingle`, `GetDecimal`, `GetBoolean`, `GetDateTime`, `GetGuid`, `TryGet..`, `GetBytesFromBase64`, `Skip`, `TrySkip`,
`CurrentDepth`, `TokenStartIndex`. `JsonReaderOptions`: `AllowTrailingCommas`, `CommentHandling` (`Disallow`, `Skip`, `Allow`), `MaxDepth` (64).

The text is checked by a state machine (the commas, the colons, the numbers as the RFC says, the escapes, the surrogate pairs, the depth): the
error is a `JsonException` with `LineNumber` and `BytePositionInLine`.

## The writer: `Utf8JsonWriter`

`new Utf8JsonWriter(TextWriter | Stream [, JsonWriterOptions])`. `WriteStartObject/Array`, `WriteEndObject/Array`,
`WritePropertyName`, `WriteString/Number/Boolean/Null/Base64String (+ Value)`, `WriteRawValue`, `Flush`, `Dispose`. It refuses what is not JSON
(a value where a name is wanted, `NaN`, an unclosed object when it is flushed). `JsonWriterOptions`: `Indented`, `IndentCharacter`, `IndentSize`,
`NewLine`, `Encoder`, `MaxDepth`, `SkipValidation`. `JavaScriptEncoder.Default` writes `<`, `>`, `&`, `'`, `"` and the characters that are
not ASCII as `\uXXXX`; `UnsafeRelaxedJsonEscaping` writes the text as it is (only `"`, `\` and the controls are escaped).

## The document: `JsonDocument`

`JsonDocument.Parse(String | UInt8[] | Stream [, JsonDocumentOptions])`, `ParseValue(reader)`, `RootElement`, `Dispose`. `JsonElement`
(a struct): `ValueKind`, `GetProperty`, `TryGetProperty`, `EnumerateObject`, `EnumerateArray`, `GetArrayLength`, `this[i]`, `GetString`,
`GetInt32 ...`, `TryGet..`, `GetRawText`, `ToString`, `WriteTo(writer)`, `Clone`. `JsonProperty`: `Name`, `Value`.

## The tree: `JsonNode`

`JsonObject`, `JsonArray` and `JsonValue` (`System.Text.Json.Nodes`). `JsonNode.Parse(text)`, `this[name]` / `this[index]` (get and set),
`Add`, `Remove`, `Count`, `GetValue<T>()`, `AsObject/AsArray/AsValue`, `Parent`, `Root`, `GetPath`, `DeepClone`, `DeepEquals`, `ToJsonString([options])`,
`WriteTo(writer)`. The numbers, the strings, the booleans, `DateTime` and `Guid` convert implicitly to a node, and a node converts explicitly to them.
A node has one parent (`Parent`); `DeepClone` makes a copy that has none.

## The serializer: `JsonSerializer`

`Serialize<T>(value [, options])`, `Serialize(value, type [, options])`, `Serialize(writer | stream, value [, options])`, `SerializeToUtf8Bytes`,
`SerializeToElement`, `SerializeToNode`; `Deserialize<T>(String | UInt8[] | Stream | JsonElement | Utf8JsonReader [, options])`,
`Deserialize(text, type [, options])`.

* The types: the numbers, `Boolean`, `String`, `Char`, `Decimal`, `DateTime` (ISO 8601), `Guid`, the enums (their numbers), `Nullable<T>`, the
  arrays (a `UInt8[]` is a base64 string), the collections that have `Add` and `GetEnumerator` (`List`, `HashSet` ...) and
  `Queue`/`Stack`, the dictionaries (the keys are strings, numbers or enums), `Object` (what the JSON is: a number, a string, a list,
  a dictionary), `JsonElement`, `JsonNode`, the classes and the structs.
* The classes and the structs: the public properties that have a getter and a setter, and with `IncludeFields` the public fields; the class has
  a public constructor without params. The members of the base classes come first. The order is the properties, then the fields (not the order
  of the text: use `JsonPropertyOrder`).
* A value is written by its declared type, not by the type of the object (`Serialize<Shape>(circle)` writes the members of `Shape`), unless the
  type is `Object`.
* `JsonSerializerOptions`: `WriteIndented`, `IndentCharacter/Size`, `PropertyNamingPolicy` (`JsonNamingPolicy.CamelCase`, `SnakeCaseLower`,
  `SnakeCaseUpper`, `KebabCaseLower`, `KebabCaseUpper`), `DictionaryKeyPolicy`, `PropertyNameCaseInsensitive`, `IncludeFields`,
  `DefaultIgnoreCondition`, `IgnoreNullValues`, `IgnoreReadOnlyProperties`, `AllowTrailingCommas`, `ReadCommentHandling`, `MaxDepth`,
  `NumberHandling` (`AllowReadingFromString`, `WriteAsString`, `AllowNamedFloatingPointLiterals`), `Encoder`, `Converters`.
* The attributes: `[JsonPropertyName("x")]`, `[JsonIgnore]` (with `Condition`), `[JsonInclude]` (a field or a property that is not public),
  `[JsonPropertyOrder(n)]`, `[JsonConverter(typeof(C))]` (on a type or on a member).
* The converters: derive from `JsonConverter<T>`, override `CanConvert` if the type is not `T`, `Read(reader, type, options)` (the reader is on the
  first token of the value, and it is left on the last one) and `Write(writer, value, options)`. They are in `options.Converters` (the first that
  can convert the type is used), or in an attribute. `JsonStringEnumConverter` writes the enums by their names.
* The errors are `JsonException`s that have the path (`$.Home.Zip`, `$[1]`) in the message; a type that cannot be made is a
  `NotSupportedException`; a number that does not fit its type, a `null` for a struct, a wrong token, a depth that is over `MaxDepth` raise.

### Differences from .NET

* `Type` is in `System.Reflection`: the programs that use `typeof` in the converters have `using System.Reflection;`.
* A `Nullable<T>` is read and written through its private fields (`__hasValue`, `__value`) by the reflection.
* No source generators, no `JsonTypeInfo`. The order of the members is the properties, then the fields (the reflection has no order for both).
* `JsonSerializer.Deserialize` reads the whole text to a tree (`JsonElement`) first; only `DeserializeAsyncEnumerable` reads a stream in pieces.
* `UnknownDerivedTypeHandling.FallBackToBaseType` writes the members of the runtime type, not only the ones of the base (it only avoids the exception).

## How it is made

`core_lib/System/Text/Json/`: `JsonTokenizer.cs` (the state machine that the reader and the document share), `Utf8JsonReader.cs`,
`Utf8JsonWriter.cs`, `JsonDocument.cs`, `JsonNode.cs`, `JsonDates.cs` (ISO 8601), `JavaScriptEncoder.cs`, `JsonSerializerOptions.cs` (the options,
the attributes, the converters), `JsonSerializer.cs` (the API, the kinds of the types, the numbers), `JsonEngine.cs` (the reading and
writing of the objects by `Type`, `Property`, `Field`, `Method`: the members of a type are read once and kept). Strings that have a lone
surrogate are kept as they are in the assemblies (WTF-8), so `"\uD800"` is a valid literal.

The serializer uses what the reflection of the runtime has: arrays (`Array.CreateInstance(type, n)`, `GetValue`, `SetValue`,
`Type.IsArray`, `GetElementType`), the attributes (`typeof(C)` as an argument), `Activator.NewInstance`. On the native back end the classes that
an attribute names with `typeof` are generated with their constructors, so that `NewInstance` can make the converter.

### Derived types

```
[JsonDerivedType(typeof(Dog), "dog")]
[JsonDerivedType(typeof(Cat), "cat")]
class Animal { public String Name { get; set; } }
class Dog : Animal { public Int32 Tricks { get; set; } }

JsonSerializer.Serialize<Animal>(dog);                 // {"$type":"dog","Name":"Rex","Tricks":3}
Animal a = JsonSerializer.Deserialize<Animal>(text);   // a Dog
```

`[JsonDerivedType(type)]` (no discriminator: it is written without it, and cannot be read), `[JsonDerivedType(type, "name")]`, `[JsonDerivedType(type, 7)]`;
`[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", IgnoreUnrecognizedTypeDiscriminators = true, UnknownDerivedTypeHandling = ...)]`. The discriminator is the
first property (it may be anywhere when it is read); it works for the properties, the items of lists, arrays and the values of dictionaries (the declared
type is found from the parameter of `Add`), and for a base class that is above the declared type. An object whose type is not listed is a
`NotSupportedException` (unless the type falls back); an unknown discriminator is a `JsonException` (unless it is ignored); a base that is abstract and has no
discriminator is a `NotSupportedException`.

### References

`options.ReferenceHandler = ReferenceHandler.Preserve`: the first time an object (a class, an array, a collection, a dictionary) is written it has
`"$id":"1"` (a list is `{"$id":"1","$values":[...]}`), the next times it is `{"$ref":"1"}`; the reading makes the same graph, cycles included.
`ReferenceHandler.IgnoreCycles`: an object that holds itself is written as `null`. Without a handler a cycle is a `JsonException` (depth over `MaxDepth`).
The objects that were met are kept in a copy of the options made for the call, so the options can be shared by many threads.

### Streams

`SerializeAsync(stream, value)`, `DeserializeAsync<T>(stream)`, and
`await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(stream))`: the array is read in chunks and an item is made as soon as its text
is whole (the test gives a few bytes at a time), so the whole array is never in memory. The text of the stream must be an array (`JsonException` otherwise,
and when the stream ends inside it).

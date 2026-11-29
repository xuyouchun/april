// JsonSerializer: the objects, the collections, the arrays, the dictionaries, the enums, the dates, the nullables, the options, the attributes, the
// converters of the user, the errors.

/* EXPECT

-- object
{"Name":"Ann","Age":31,"Score":91.5,"Active":true,"Favorite":2,"Home":{"City":"Paris","Zip":75001},"Lucky":[7,13],"Codes":[1,2,3],"Extra":{"a":1.5,"b":2},"Born":"1990-05-17T08:30:00Z","Id":"c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10","Nick":null,"Places":[{"City":"Rome","Zip":0}],"Maybe":4}
Ann 31 91.5 True Blue Paris 75001 2 13
3 3 2 1990 c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10 True Rome 4
True
-- primitives
42 "a\u0022b" true 2.5 7 "x" 1.5 1 null "2020-01-02T00:00:00Z"
42 hi True 2.5 9000000000 c Blue True 3 200 1.25
-- collections
3 3 [1,2,3]
3 a True c ["a",null,"c"]
3 2 0 3 [[1,2],[],[3]]
2 3 {"x":[1],"y":[2,3]}
twenty {"1":"one","20":"twenty"}
2 ["a","b"]
2 2 3 [{"X":1,"Y":2},{"X":3,"Y":0}]
[] [] {} "AQIDBA=="
4
-- any
True
2
{"City":"","Zip":0} 5 "s"
2 [1,{"b":true}]
2 {"k":[1,2]}
{"z":1} 0 0
-- structs and nullables
{"X":3,"Y":4} 3 4
null 6 False 8
-- options
{
  "city": "Oslo",
  "zip": 150
}
Rome
Rome 0
{"SOME_KEY":1} {"first":1,"full_name":"n","plain":2,"read_only":5,"maybe":null,"zero":0,"hidden":3}
{"First":1,"full_name":"n","Plain":2,"ReadOnly":5,"Zero":0,"hidden":3}
{"First":1,"full_name":"n","Plain":2,"ReadOnly":5,"hidden":3}
{"First":1,"full_name":"n","Plain":2,"Zero":0,"hidden":3}
{"First":1,"full_name":"n","Plain":2,"ReadOnly":5,"Maybe":null,"Zero":0,"hidden":3,"Field":4}
-- attributes
{"First":1,"full_name":"n","Plain":2,"ReadOnly":5,"Maybe":null,"Zero":0,"hidden":3}
X s 9 5 1
{"A":1,"Kind":"derived","B":2} {"A":1,"Kind":"derived","B":2}
-- converters
{"City":"OSLO","Zip":150} rome
{"Range":"3-8"} 6
4 9
"Green" Blue Green True
-- numbers
"5" "2.5" 12 1.5
"NaN" "-Infinity" True
-- streams
{"City":"Oslo","Zip":150} 25
Oslo 5
{"City":"Oslo","Zip":150}
Point {"City":"Oslo","Zip":150}
8 N
-- errors
bad syntax: JsonException Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 1.
wrong type: JsonException The JSON value could not be converted to Int32. Path: $.
number overflow: JsonException The JSON value could not be converted to UInt8. Path: $.
fraction as int: JsonException The JSON value could not be converted to Int32. Path: $.
null as int: JsonException The JSON value could not be converted to Int32. Path: $ | null is not a value of the type.
null as struct: JsonException The JSON value could not be converted to Point. Path: $ | null is not a value of the type.
array as object: JsonException The JSON value could not be converted to Address. Path: $.
object as array: JsonException The JSON value could not be converted to Collections.List<Int32>. Path: $.
string as bool: JsonException The JSON value could not be converted to Boolean. Path: $.
bad enum: JsonException The JSON value could not be converted to Color. Path: $.
bad date: JsonException The JSON value could not be converted to DateTime. Path: $.
bad guid: JsonException The JSON value could not be converted to Guid. Path: $.
bad item: JsonException The JSON value could not be converted to Int32. Path: $[1].
bad property: JsonException The JSON value could not be converted to Int32. Path: $.Zip.
bad key: JsonException The JSON value could not be converted to Int32. Path: $ | the key 'a' is not a number.
bad char: JsonException The JSON value could not be converted to Char. Path: $.
nan: ArgumentException Writing NaN is not valid JSON: a number is finite.
no constructor: NotSupportedException The type Version has no public constructor without parameters ($).
depth: JsonException The maximum configured depth of 3 has been exceeded. Cannot read next JSON array. LineNumber: 0 | BytePositionInLine: 3.

*/

import System;

using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using System.Utilities;
using System.Text.Json;
using System.Text.Json.Nodes;

enum Color { Red, Green, Blue }

class Address
{
    public String City { get; set; } = "";
    public Int32 Zip { get; set; }
}

class Person
{
    public String Name { get; set; } = "";
    public Int32 Age { get; set; }
    public Double Score { get; set; }
    public Boolean Active { get; set; }
    public Color Favorite { get; set; }
    public Address? Home { get; set; }
    public List<Int32> Lucky { get; set; } = new List<Int32>();
    public Int32[] Codes { get; set; } = new Int32[0];
    public Dictionary<String, Double> Extra { get; set; } = new Dictionary<String, Double>();
    public DateTime Born { get; set; }
    public Guid Id { get; set; }
    public String? Nick { get; set; }
    public List<Address> Places { get; set; } = new List<Address>();
    public Int32? Maybe { get; set; }
}

struct Point
{
    public Int32 X { get; set; }
    public Int32 Y { get; set; }
}

class Attrs
{
    [JsonPropertyName("full_name")]
    public String Name { get; set; } = "n";

    [JsonIgnore]
    public String Secret { get; set; } = "s";

    [JsonPropertyOrder(-1)]
    public Int32 First { get; set; } = 1;

    public Int32 Plain { get; set; } = 2;

    [JsonInclude]
    private Int32 hidden = 3;

    public Int32 Field = 4;

    public Int32 ReadOnly => 5;

    public Int32 WriteOnly { set { } }

    public String? Maybe { get; set; }

    public Int32 Zero { get; set; }
}

class Base
{
    public Int32 A { get; set; } = 1;

    public virtual String Kind => "base";
}

class Derived : Base
{
    public Int32 B { get; set; } = 2;

    public override String Kind => "derived";
}

class Upper : JsonConverter<String>
{
    public override String Read(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.GetString().ToLower();
    }

    public override Void Write(Utf8JsonWriter writer, String value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToUpper());
    }
}

class Pair
{
    public Int32 Left { get; set; }
    public Int32 Right { get; set; }
}

class PairConverter : JsonConverter<Pair>
{
    public override Pair Read(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        String[] parts = reader.GetString().Split('-');
        Pair p = new Pair();
        p.Left = Int32.Parse(parts[0]);
        p.Right = Int32.Parse(parts[1]);
        return p;
    }

    public override Void Write(Utf8JsonWriter writer, Pair value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.Left + "-" + value.Right);
    }
}

class WithPair
{
    public Pair Range { get; set; } = new Pair();
}

[JsonConverter(typeof(PairConverter2))]
class Pair2
{
    public Int32 Left { get; set; }
    public Int32 Right { get; set; }
}

class PairConverter2 : JsonConverter<Pair2>
{
    public override Pair2 Read(Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        Pair2 p = new Pair2();
        p.Left = 9;
        return p;
    }

    public override Void Write(Utf8JsonWriter writer, Pair2 value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value.Left);
    }
}

class Program
{
    static Void Fails(String name, Action body)
    {
        try
        {
            body();
            Console.WriteLine(name + ": no error");
        }
        catch (JsonException e)
        {
            Console.WriteLine(name + ": JsonException " + e.Message);
        }
        catch (NotSupportedException e)
        {
            Console.WriteLine(name + ": NotSupportedException " + e.Message);
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(name + ": InvalidOperationException " + e.Message);
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(name + ": ArgumentException " + e.Message);
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("-- object");
        Person p = new Person();
        p.Name = "Ann";
        p.Age = 31;
        p.Score = 91.5;
        p.Active = true;
        p.Favorite = Color.Blue;
        p.Home = new Address();
        p.Home.City = "Paris";
        p.Home.Zip = 75001;
        p.Lucky.Add(7);
        p.Lucky.Add(13);
        p.Codes = new Int32[] { 1, 2, 3 };
        p.Extra.Add("a", 1.5);
        p.Extra.Add("b", 2);
        p.Born = new DateTime(1990, 5, 17, 8, 30, 0);
        p.Id = Guid.Parse("c1f5f7d2-9c5e-4f0e-8a31-2f0f6f7d6a10");
        Address a1 = new Address();
        a1.City = "Rome";
        p.Places.Add(a1);
        p.Maybe = 4;

        String json = JsonSerializer.Serialize(p);
        Console.WriteLine(json);

        Person q = JsonSerializer.Deserialize<Person>(json);
        Console.WriteLine(q.Name + " " + q.Age + " " + q.Score + " " + q.Active + " " + q.Favorite + " " + q.Home.City + " " + q.Home.Zip + " " + q.Lucky.Count + " " + q.Lucky[1]);
        Console.WriteLine(q.Codes.Length + " " + q.Codes[2] + " " + q.Extra["b"] + " " + q.Born.Year + " " + q.Id + " " + (q.Nick == null) + " " + q.Places[0].City + " " + q.Maybe);
        Console.WriteLine(JsonSerializer.Serialize(q) == json);

        Console.WriteLine("-- primitives");
        Console.WriteLine(JsonSerializer.Serialize(42) + " " + JsonSerializer.Serialize("a\"b") + " " + JsonSerializer.Serialize(true) + " " + JsonSerializer.Serialize(2.5) + " " + JsonSerializer.Serialize(7L) + " " + JsonSerializer.Serialize('x')
            + " " + JsonSerializer.Serialize(1.5m) + " " + JsonSerializer.Serialize(Color.Green) + " " + JsonSerializer.Serialize<String>(null) + " " + JsonSerializer.Serialize(new DateTime(2020, 1, 2)));
        Console.WriteLine(JsonSerializer.Deserialize<Int32>("42") + " " + JsonSerializer.Deserialize<String>("\"hi\"") + " " + JsonSerializer.Deserialize<Boolean>("true") + " " + JsonSerializer.Deserialize<Double>("2.5") + " "
            + JsonSerializer.Deserialize<Int64>("9000000000") + " " + JsonSerializer.Deserialize<Char>("\"c\"") + " " + JsonSerializer.Deserialize<Color>("2") + " " + (JsonSerializer.Deserialize<String>("null") == null)
            + " " + JsonSerializer.Deserialize<DateTime>("\"2020-01-02T03:04:05Z\"").Hour + " " + JsonSerializer.Deserialize<UInt8>("200") + " " + JsonSerializer.Deserialize<Decimal>("1.25"));

        Console.WriteLine("-- collections");
        List<Int32> list = JsonSerializer.Deserialize<List<Int32>>("[1, 2, 3]");
        Console.WriteLine(list.Count + " " + list[2] + " " + JsonSerializer.Serialize(list));
        String[] strings = JsonSerializer.Deserialize<String[]>("[\"a\", null, \"c\"]");
        Console.WriteLine(strings.Length + " " + strings[0] + " " + (strings[1] == null) + " " + strings[2] + " " + JsonSerializer.Serialize(strings));
        Int32[][] jagged = JsonSerializer.Deserialize<Int32[][]>("[[1, 2], [], [3]]");
        Console.WriteLine(jagged.Length + " " + jagged[0][1] + " " + jagged[1].Length + " " + jagged[2][0] + " " + JsonSerializer.Serialize(jagged));
        Dictionary<String, List<Int32>> dict = JsonSerializer.Deserialize<Dictionary<String, List<Int32>>>("{\"x\": [1], \"y\": [2, 3]}");
        Console.WriteLine(dict.Count + " " + dict["y"][1] + " " + JsonSerializer.Serialize(dict));
        Dictionary<Int32, String> numbered = JsonSerializer.Deserialize<Dictionary<Int32, String>>("{\"1\": \"one\", \"20\": \"twenty\"}");
        Console.WriteLine(numbered[20] + " " + JsonSerializer.Serialize(numbered));
        HashSet<String> set = JsonSerializer.Deserialize<HashSet<String>>("[\"a\", \"b\", \"a\"]");
        Console.WriteLine(set.Count + " " + JsonSerializer.Serialize(set));
        List<Point> points = JsonSerializer.Deserialize<List<Point>>("[{\"X\": 1, \"Y\": 2}, {\"X\": 3}]");
        Console.WriteLine(points.Count + " " + points[0].Y + " " + points[1].X + " " + JsonSerializer.Serialize(points));
        Console.WriteLine(JsonSerializer.Serialize(new Int32[0]) + " " + JsonSerializer.Serialize(new List<String>()) + " " + JsonSerializer.Serialize(new Dictionary<String, Int32>()) + " " + JsonSerializer.Serialize(new UInt8[] { 1, 2, 3, 4 }));
        Console.WriteLine(JsonSerializer.Deserialize<UInt8[]>("\"AQIDBA==\"").Length);

        Console.WriteLine("-- any");
        Object? any = JsonSerializer.Deserialize<Object>("{\"a\": [1, 2]}");
        Console.WriteLine(any is JsonElement);
        Console.WriteLine(((JsonElement)any).GetProperty("a")[1].GetInt32());
        Console.WriteLine(JsonSerializer.Serialize<Object>(new Address()) + " " + JsonSerializer.Serialize<Object>(5) + " " + JsonSerializer.Serialize<Object>("s"));
        JsonElement el = JsonSerializer.Deserialize<JsonElement>("[1, {\"b\": true}]");
        Console.WriteLine(el.GetArrayLength() + " " + JsonSerializer.Serialize(el));
        JsonNode? node = JsonSerializer.Deserialize<JsonNode>("{\"k\": [1, 2]}");
        Console.WriteLine(node["k"][1].GetValue<Int32>() + " " + JsonSerializer.Serialize(node));
        JsonObject obj = new JsonObject();
        obj["z"] = 1;
        Console.WriteLine(JsonSerializer.Serialize(obj) + " " + JsonSerializer.SerializeToNode(new Address())["City"].GetValue<String>().Length + " " + JsonSerializer.SerializeToElement(new Address()).GetProperty("Zip").GetInt32());

        Console.WriteLine("-- structs and nullables");
        Point pt = new Point();
        pt.X = 3;
        pt.Y = 4;
        String ptJson = JsonSerializer.Serialize(pt);
        Point back = JsonSerializer.Deserialize<Point>(ptJson);
        Console.WriteLine(ptJson + " " + back.X + " " + back.Y);
        Int32? none = null;
        Int32? some = 6;
        Console.WriteLine(JsonSerializer.Serialize(none) + " " + JsonSerializer.Serialize(some) + " " + JsonSerializer.Deserialize<Int32?>("null").HasValue + " " + JsonSerializer.Deserialize<Int32?>("8"));

        Console.WriteLine("-- options");
        JsonSerializerOptions camel = new JsonSerializerOptions();
        camel.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        camel.WriteIndented = true;
        Address home = new Address();
        home.City = "Oslo";
        home.Zip = 150;
        Console.WriteLine(JsonSerializer.Serialize(home, camel));
        Console.WriteLine(JsonSerializer.Deserialize<Address>("{\"city\": \"Rome\", \"zip\": 1}", camel).City);
        JsonSerializerOptions insensitive = new JsonSerializerOptions();
        insensitive.PropertyNameCaseInsensitive = true;
        Console.WriteLine(JsonSerializer.Deserialize<Address>("{\"CITY\": \"Rome\", \"zip\": 1}", insensitive).City + " " + JsonSerializer.Deserialize<Address>("{\"CITY\": \"Rome\"}").City.Length);
        JsonSerializerOptions snake = new JsonSerializerOptions();
        snake.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
        snake.DictionaryKeyPolicy = JsonNamingPolicy.SnakeCaseUpper;
        Dictionary<String, Int32> keys = new Dictionary<String, Int32>();
        keys.Add("someKey", 1);
        Console.WriteLine(JsonSerializer.Serialize(keys, snake) + " " + JsonSerializer.Serialize(new Attrs(), snake));

        JsonSerializerOptions nulls = new JsonSerializerOptions();
        nulls.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        Console.WriteLine(JsonSerializer.Serialize(new Attrs(), nulls));
        nulls.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault;
        Console.WriteLine(JsonSerializer.Serialize(new Attrs(), nulls));
        JsonSerializerOptions legacy = new JsonSerializerOptions();
        legacy.IgnoreNullValues = true;
        legacy.IgnoreReadOnlyProperties = true;
        Console.WriteLine(JsonSerializer.Serialize(new Attrs(), legacy));

        JsonSerializerOptions fields = new JsonSerializerOptions();
        fields.IncludeFields = true;
        Console.WriteLine(JsonSerializer.Serialize(new Attrs(), fields));

        Console.WriteLine("-- attributes");
        Console.WriteLine(JsonSerializer.Serialize(new Attrs()));
        Attrs read = JsonSerializer.Deserialize<Attrs>("{\"full_name\": \"X\", \"Secret\": \"no\", \"Plain\": 9, \"ReadOnly\": 7, \"Unknown\": [1, {\"a\": 2}], \"Zero\": 1}");
        Console.WriteLine(read.Name + " " + read.Secret + " " + read.Plain + " " + read.ReadOnly + " " + read.Zero);
        Console.WriteLine(JsonSerializer.Serialize(new Derived()) + " " + JsonSerializer.Serialize<Base>(new Derived()));

        Console.WriteLine("-- converters");
        JsonSerializerOptions withUpper = new JsonSerializerOptions();
        withUpper.Converters.Add(new Upper());
        Console.WriteLine(JsonSerializer.Serialize(home, withUpper) + " " + JsonSerializer.Deserialize<Address>("{\"City\": \"ROME\"}", withUpper).City);
        JsonSerializerOptions withPair = new JsonSerializerOptions();
        withPair.Converters.Add(new PairConverter());
        WithPair wp = new WithPair();
        wp.Range.Left = 3;
        wp.Range.Right = 8;
        String wpJson = JsonSerializer.Serialize(wp, withPair);
        Console.WriteLine(wpJson + " " + JsonSerializer.Deserialize<WithPair>("{\"Range\": \"5-6\"}", withPair).Range.Right);
        Pair2 p2 = new Pair2();
        p2.Left = 4;
        Console.WriteLine(JsonSerializer.Serialize(p2) + " " + JsonSerializer.Deserialize<Pair2>("1").Left);
        JsonSerializerOptions enums = new JsonSerializerOptions();
        enums.Converters.Add(new JsonStringEnumConverter());
        Console.WriteLine(JsonSerializer.Serialize(Color.Green, enums) + " " + JsonSerializer.Deserialize<Color>("\"Blue\"", enums) + " " + JsonSerializer.Deserialize<Color>("1", enums) + " " + JsonSerializer.Serialize(p, enums).Contains("\"Favorite\":\"Blue\""));

        Console.WriteLine("-- numbers");
        JsonSerializerOptions strings2 = new JsonSerializerOptions();
        strings2.NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString;
        Console.WriteLine(JsonSerializer.Serialize(5, strings2) + " " + JsonSerializer.Serialize(2.5, strings2) + " " + JsonSerializer.Deserialize<Int32>("\"12\"", strings2) + " " + JsonSerializer.Deserialize<Double>("\"1.5\"", strings2));
        JsonSerializerOptions named = new JsonSerializerOptions();
        named.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
        Console.WriteLine(JsonSerializer.Serialize(Double.NaN, named) + " " + JsonSerializer.Serialize(Double.NegativeInfinity, named) + " " + Double.IsNaN(JsonSerializer.Deserialize<Double>("\"NaN\"", named)));

        Console.WriteLine("-- streams");
        MemoryStream ms = new MemoryStream();
        JsonSerializer.Serialize(ms, home);
        Console.WriteLine(Encoding.UTF8.GetString(ms.ToArray()) + " " + JsonSerializer.SerializeToUtf8Bytes(home).Length);
        ms.Position = 0;
        Console.WriteLine(JsonSerializer.Deserialize<Address>(ms).City + " " + JsonSerializer.Deserialize<Address>(Encoding.UTF8.GetBytes("{\"Zip\": 5}")).Zip);
        StringWriter sw = new StringWriter();
        Utf8JsonWriter writer = new Utf8JsonWriter(sw);
        JsonSerializer.Serialize(writer, home);
        writer.Flush();
        Console.WriteLine(sw.ToString());
        Console.WriteLine(JsonSerializer.Deserialize(ptJson, typeof(Point)).GetType().Name + " " + JsonSerializer.Serialize((Object)home, typeof(Address)));
        Console.WriteLine(JsonSerializer.Deserialize<Address>(JsonDocument.Parse("{\"Zip\": 8}").RootElement).Zip + " " + JsonSerializer.DeserializeFromNode<Address>(JsonNode.Parse("{\"City\": \"N\"}")).City);

        Console.WriteLine("-- errors");
        Fails("bad syntax", () => JsonSerializer.Deserialize<Person>("{"));
        Fails("wrong type", () => JsonSerializer.Deserialize<Int32>("\"x\""));
        Fails("number overflow", () => JsonSerializer.Deserialize<UInt8>("300"));
        Fails("fraction as int", () => JsonSerializer.Deserialize<Int32>("1.5"));
        Fails("null as int", () => JsonSerializer.Deserialize<Int32>("null"));
        Fails("null as struct", () => JsonSerializer.Deserialize<Point>("null"));
        Fails("array as object", () => JsonSerializer.Deserialize<Address>("[1]"));
        Fails("object as array", () => JsonSerializer.Deserialize<List<Int32>>("{}"));
        Fails("string as bool", () => JsonSerializer.Deserialize<Boolean>("\"true\""));
        Fails("bad enum", () => JsonSerializer.Deserialize<Color>("\"Purple\""));
        Fails("bad date", () => JsonSerializer.Deserialize<DateTime>("\"yesterday\""));
        Fails("bad guid", () => JsonSerializer.Deserialize<Guid>("\"zz\""));
        Fails("bad item", () => JsonSerializer.Deserialize<List<Int32>>("[1, \"x\"]"));
        Fails("bad property", () => JsonSerializer.Deserialize<Address>("{\"Zip\": \"x\"}"));
        Fails("bad key", () => JsonSerializer.Deserialize<Dictionary<Int32, String>>("{\"a\": \"b\"}"));
        Fails("bad char", () => JsonSerializer.Deserialize<Char>("\"ab\""));
        Fails("nan", () => JsonSerializer.Serialize(Double.NaN));
        Fails("no constructor", () => JsonSerializer.Deserialize<Version>("{}"));

        Address loop = new Address();
        JsonSerializerOptions shallow = new JsonSerializerOptions();
        shallow.MaxDepth = 3;
        Fails("depth", () => JsonSerializer.Deserialize<List<List<List<List<Int32>>>>>("[[[[1]]]]", shallow));
    }
}

// JsonNode, JsonObject, JsonArray, JsonValue: making a tree, changing it, the parents and the paths, the values, copies, equality, text.

/* EXPECT

-- build
{"name":"Ann","age":31,"score":1.5,"ok":true,"big":9000000000,"price":2.50,"none":null,"tags":["a",2,null,{"deep":7}],"when":"2024-02-29T13:05:09Z","added":"x"}
10 4 True False True True
-- values
31 Ann 31 Ann 1.5 True
31 31 9000000000 2.50 13
String Number True Array Object
True False
Ann 31 true []
-- parents and paths
$.tags[3].deep $.tags $ $.name $.tags[1]
True True True True
-- changing
True
["first",2,{"deep":7}] Bob False 1 False
now a string True
0 {}
-- parse
2 x 1.5 1.50  True 2
{"a":[2,{"b":null}],"c":"y","d":1.50,"e":{"f":false},"g":"\u00E9\n"}
a c d e g 
True
2 s 12 True
{"k":[true]}
-- copies and equality
True True True
False y z
True False True False False
-- text
{"a":1,"b":[1,"two",true]}
{
  "a": 1,
  "b": [
    1,
    "two",
    true
  ]
}
53 26
[1,{"a":null}]
-- case
N N True
-- errors
array as object: InvalidOperationException The node is a JsonObject, not a JsonArray.
object as value: InvalidOperationException The node is a JsonObject, not a JsonValue.
value as object: InvalidOperationException The node is a JsonValue, not a JsonObject.
index on object: InvalidOperationException The node is not a JsonArray.
name on array: InvalidOperationException The node is not a JsonObject.
duplicate: ArgumentException An item with the same key has already been added. Key: a
two parents: InvalidOperationException The node already has a parent: a node is in one array or object.
index range: OutOfRangeException
insert range: OutOfRangeException
wrong type: InvalidOperationException The value of the node (String) cannot be converted to Int32.
not a value: InvalidOperationException The node is not a JsonValue.
NaN: ArgumentException Writing NaN is not valid JSON: a number is finite.
bad json: JsonException Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed. LineNumber: 0 | BytePositionInLine: 1.
null name: ArgumentException propertyName

*/

import System;

using System;
using System.Collections;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

class Program
{
    static Void Fails(String name, Action body)
    {
        try
        {
            body();
            Console.WriteLine(name + ": no error");
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine(name + ": InvalidOperationException " + e.Message);
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(name + ": ArgumentException " + e.Message);
        }
        catch (OutOfRangeException)
        {
            Console.WriteLine(name + ": OutOfRangeException");
        }
        catch (JsonException e)
        {
            Console.WriteLine(name + ": JsonException " + e.Message);
        }
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("-- build");
        JsonObject o = new JsonObject();
        o["name"] = "Ann";
        o["age"] = 31;
        o["score"] = 1.5;
        o["ok"] = true;
        o["big"] = 9000000000L;
        o["price"] = 2.50m;
        o["none"] = null;
        o["tags"] = new JsonArray();
        o["when"] = new DateTime(2024, 2, 29, 13, 5, 9);
        JsonArray tags = o["tags"].AsArray();
        tags.Add("a");
        tags.Add(2);
        tags.Add(null);
        tags.Add(new JsonObject());
        tags[3]["deep"] = 7;
        o.Add("added", "x");
        Console.WriteLine(o.ToJsonString());
        Console.WriteLine(o.Count + " " + tags.Count + " " + o.ContainsKey("none") + " " + o.ContainsKey("zz") + " " + (o["none"] == null) + " " + (o["zz"] == null));

        Console.WriteLine("-- values");
        Console.WriteLine(o["age"].GetValue<Int32>() + " " + o["name"].GetValue<String>() + " " + (Int32)o["age"] + " " + (String)o["name"] + " " + o["score"].GetValue<Double>() + " " + o["ok"].GetValue<Boolean>());
        Console.WriteLine(o["age"].GetValue<Int64>() + " " + o["age"].GetValue<Double>() + " " + o["big"].GetValue<Int64>() + " " + o["price"].GetValue<Decimal>() + " " + o["when"].GetValue<DateTime>().Hour);
        Console.WriteLine(o["name"].GetValueKind() + " " + o["age"].GetValueKind() + " " + o["ok"].GetValueKind() + " " + o["tags"].GetValueKind() + " " + o.GetValueKind());
        String s1;
        String s2;
        Console.WriteLine(JsonValue.Create("s").TryGetValue(out s1) + " " + JsonValue.Create(5).TryGetValue(out s2));
        Console.WriteLine(o["name"].ToString() + " " + o["age"].ToString() + " " + o["ok"].ToString() + " [" + o["tags"][2] + "]");

        Console.WriteLine("-- parents and paths");
        Console.WriteLine(tags[3]["deep"].GetPath() + " " + tags.GetPath() + " " + o.GetPath() + " " + o["name"].GetPath() + " " + tags[1].GetPath());
        Console.WriteLine((tags.Parent == o) + " " + (o.Parent == null) + " " + (tags[3].Root == o) + " " + (tags[1].Parent == tags));

        Console.WriteLine("-- changing");
        o["name"] = "Bob";
        o.Remove("big");
        o.Remove("zz");
        tags.RemoveAt(2);
        tags.Insert(0, "first");
        JsonNode removed = tags[1];
        tags.Remove(removed);
        Console.WriteLine(removed.Parent == null);
        Console.WriteLine(o["tags"].ToJsonString() + " " + o["name"] + " " + o.ContainsKey("big") + " " + tags.IndexOf(tags[1]) + " " + tags.Contains(removed));
        o["tags"] = "now a string";
        Console.WriteLine(o["tags"] + " " + (tags.Parent == null));
        o.Clear();
        Console.WriteLine(o.Count + " " + o.ToJsonString());

        Console.WriteLine("-- parse");
        JsonNode? parsed = JsonNode.Parse("{\"a\":[1,2,{\"b\":null}],\"c\":\"x\",\"d\":1.50,\"e\":{\"f\":true},\"g\":\"\\u00e9\\n\"}");
        Console.WriteLine(parsed["a"][1].GetValue<Int32>() + " " + parsed["c"] + " " + parsed["d"].GetValue<Double>() + " " + parsed["d"].ToJsonString() + " " + parsed["a"][2]["b"] + " " + parsed["e"]["f"].GetValue<Boolean>() + " " + parsed["g"].GetValue<String>().Length);
        parsed["c"] = "y";
        parsed["a"].AsArray().RemoveAt(0);
        parsed["e"]["f"] = false;
        Console.WriteLine(parsed.ToJsonString());
        foreach (KeyValuePair<String, JsonNode?> pair in parsed.AsObject())
            Console.Write(pair.Key + " ");

        Console.WriteLine();
        Console.WriteLine(JsonNode.Parse("null") == null);
        Console.WriteLine(JsonNode.Parse("[1, 2]").AsArray().Count + " " + JsonNode.Parse("\"s\"").GetValue<String>() + " " + JsonNode.Parse("12").GetValue<Int32>() + " " + JsonNode.Parse("true").GetValue<Boolean>());
        Console.WriteLine(JsonNode.Parse(Encoding.UTF8.GetBytes("{\"k\": [true]}")).ToJsonString());

        Console.WriteLine("-- copies and equality");
        JsonNode copy = parsed.DeepClone();
        Console.WriteLine(JsonNode.DeepEquals(parsed, copy) + " " + (copy != parsed) + " " + (copy.Parent == null));
        copy["c"] = "z";
        Console.WriteLine(JsonNode.DeepEquals(parsed, copy) + " " + parsed["c"] + " " + copy["c"]);
        Console.WriteLine(JsonNode.DeepEquals(JsonNode.Parse("{\"a\":1,\"b\":[1,2]}"), JsonNode.Parse("{\"b\":[1,2],\"a\":1.0}")) + " " + JsonNode.DeepEquals(JsonNode.Parse("[1,2]"), JsonNode.Parse("[2,1]")) + " " + JsonNode.DeepEquals(null, null) + " " + JsonNode.DeepEquals(JsonNode.Parse("1"), null) + " " + JsonNode.DeepEquals(JsonNode.Parse("\"1\""), JsonNode.Parse("1")));

        Console.WriteLine("-- text");
        JsonObject small = new JsonObject();
        small["a"] = 1;
        small["b"] = new JsonArray(new JsonNode?[] { 1, "two", true });
        Console.WriteLine(small.ToJsonString());
        Console.WriteLine(small.ToString());
        JsonWriterOptions indented = new JsonWriterOptions();
        indented.Indented = true;
        Console.WriteLine(small.ToJsonString(indented).Length + " " + small.ToJsonString(null).Length);
        Console.WriteLine(JsonNode.FromElement(JsonDocument.Parse("[1, {\"a\": null}]").RootElement).ToJsonString());

        Console.WriteLine("-- case");
        JsonObject insensitive = new JsonObject(new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        insensitive["Name"] = "N";
        Console.WriteLine(insensitive["name"] + " " + insensitive["NAME"] + " " + insensitive.ContainsKey("nAmE"));

        Console.WriteLine("-- errors");
        Fails("array as object", () => o.AsArray());
        Fails("object as value", () => o.AsValue());
        Fails("value as object", () => JsonValue.Create(1).AsObject());
        Fails("index on object", () => { JsonNode n = o; n[0] = 1; });
        Fails("name on array", () => { JsonNode n = new JsonArray(); n["a"] = 1; });
        Fails("duplicate", () => { JsonObject d = new JsonObject(); d.Add("a", 1); d.Add("a", 2); });
        Fails("two parents", () => { JsonArray a = new JsonArray(); JsonArray b = new JsonArray(); JsonNode x = new JsonObject(); a.Add(x); b.Add(x); });
        Fails("index range", () => new JsonArray()[0].ToString());
        Fails("insert range", () => new JsonArray().Insert(3, "x"));
        Fails("wrong type", () => JsonValue.Create("s").GetValue<Int32>());
        Fails("not a value", () => new JsonArray().GetValue<Int32>());
        Fails("NaN", () => JsonValue.Create(Double.NaN));
        Fails("bad json", () => JsonNode.Parse("{"));
        Fails("null name", () => new JsonObject().Add(null, 1));
    }
}

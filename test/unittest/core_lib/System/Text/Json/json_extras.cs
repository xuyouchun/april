// JsonSerializer: the derived types (JsonDerivedType, JsonPolymorphic), ReferenceHandler.Preserve and IgnoreCycles, the streams that wait (SerializeAsync,
// DeserializeAsync, DeserializeAsyncEnumerable that makes the items as the text comes).

/* EXPECT

write {"$type":"dog","Name":"Rex","Tricks":3} {"$type":"cat","Name":"Tom","Indoor":true} {"Name":"Any"}
write dog {"$type":"dog","Name":"Rex","Tricks":3}
read True Rex 3 False True True
{"Star":{"$type":"cat","Name":"Tom","Indoor":true},"All":[{"$type":"dog","Name":"Rex","Tricks":3},{"$type":"cat","Name":"Tom","Indoor":true},{"Name":"Any"}],"ByName":{"d":{"$type":"dog","Name":"Rex","Tricks":3}}}
zoo True True True False False 3 True 3
unlisted not supported
unknown unrecognized
[{"kind":1,"Id":1,"Radius":5},{"kind":2,"Id":2,"Side":4}]
shapes 5 4 2
ignored abstract
{"$id":"1","Name":"a","Next":{"$id":"2","Name":"b","Next":{"$ref":"1"},"Children":null},"Children":{"$id":"3","$values":[{"$ref":"2"},{"$ref":"2"}]}}
preserve a b True True True 2
{"$id":"1","$values":[{"$id":"2","Id":8,"Text":null},{"$ref":"2"}]} True 8
reference missing
cycle {"Name":"a","Next":{"Name":"b","Next":null,"Children":null},"Children":[{"Name":"b","Next":null,"Children":null},{"Name":"b","Next":null,"Children":null}]} [{"Id":8,"Text":null},{"Id":8,"Text":null}]
serialize async {"Id":5,"Text":"t"}
deserialize async 5 t
items 4 1:3 2:8 3:2 4:null True
first 1 True
numbers 1,22,333,-4,
array 1 not an array cut
done

*/

import System;

using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using language async;
using language csharp;

[JsonDerivedType(typeof(Dog), "dog")]
[JsonDerivedType(typeof(Cat), "cat")]
[JsonDerivedType(typeof(Animal))]
class Animal
{
    public String Name { get; set; }
}

class Dog : Animal
{
    public Int32 Tricks { get; set; }
}

class Cat : Animal
{
    public Boolean Indoor { get; set; }
}

class Bird : Animal
{
    public Int32 Wings { get; set; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", IgnoreUnrecognizedTypeDiscriminators = true)]
[JsonDerivedType(typeof(Circle), 1)]
[JsonDerivedType(typeof(Square), 2)]
abstract class Shape
{
    public Int32 Id { get; set; }
}

class Circle : Shape
{
    public Int32 Radius { get; set; }
}

class Square : Shape
{
    public Int32 Side { get; set; }
}

class Zoo
{
    public Animal Star { get; set; }
    public List<Animal> All { get; set; }
    public Dictionary<String, Animal> ByName { get; set; }
}

class Node
{
    public String Name { get; set; }
    public Node Next { get; set; }
    public List<Node> Children { get; set; }
}

class Item
{
    public Int32 Id { get; set; }
    public String Text { get; set; }
}

// A stream that gives a few bytes at a time (the way a socket does).
class SlowStream : Stream
{
    private UInt8[] __data;
    private Int32 __at;
    private Int32 __step;
    public Int32 Reads;

    public SlowStream(String text, Int32 step)
    {
        __data = Encoding.UTF8.GetBytes(text);
        __step = step;
    }

    public override Boolean CanRead => true;
    public override Boolean CanWrite => false;
    public override Boolean CanSeek => false;
    public override Int64 Length { get { throw new NotSupportedException(); } }
    public override Int64 Position { get { return __at; } set { throw new NotSupportedException(); } }

    public override Int32 Read(UInt8[] buffer, Int32 offset, Int32 count)
    {
        Int32 n = __data.Length - __at;
        if (n > __step) n = __step;
        if (n > count) n = count;

        for (Int32 k = 0; k < n; k++)
            buffer[offset + k] = __data[__at + k];

        __at += n;
        Reads++;
        return n;
    }

    public override Void Write(UInt8[] buffer, Int32 offset, Int32 count) { throw new NotSupportedException(); }
    public override Void Flush() { }
    public override Int64 Seek(Int64 offset, SeekOrigin origin) { throw new NotSupportedException(); }
    public override Void SetLength(Int64 value) { throw new NotSupportedException(); }
}

class Program
{
    static Task<String> Streams()
    {
        // The stream that is written and read.
        MemoryStream output = new MemoryStream();
        Item written = new Item();
        written.Id = 5;
        written.Text = "t";
        await JsonSerializer.SerializeAsync<Item>(output, written);
        Console.WriteLine("serialize async " + Encoding.UTF8.GetString(output.ToArray(), 0, (Int32)output.Length));

        output.Position = 0;
        Item back = await JsonSerializer.DeserializeAsync<Item>(output);
        Console.WriteLine("deserialize async " + back.Id + " " + back.Text);

        // The items of an array come one by one: a stream of a few bytes at each read.
        String text = "  [ {\"Id\":1,\"Text\":\"one\"}, {\"Id\":2,\"Text\":\"tw\\\"o ] }\"},{\"Id\":3,\"Text\":\"é世\"} , {\"Id\":4,\"Text\":null}  ]  ";
        SlowStream slow = new SlowStream(text, 7);
        String seen = "";
        Int32 count = 0;
        await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(slow))
        {
            seen += item.Id + ":" + (item.Text == null? "null" : item.Text.Length.ToString()) + " ";
            count++;
        }

        Console.WriteLine("items " + count + " " + seen + (slow.Reads > 10));

        // An item is made before the end of the stream is read.
        SlowStream partial = new SlowStream("[{\"Id\":1},{\"Id\":2},{\"Id\":3}]", 12);
        IAsyncEnumerator<Item> enumerator = JsonSerializer.DeserializeAsyncEnumerable<Item>(partial).GetAsyncEnumerator();
        await enumerator.MoveNextAsync();
        Console.WriteLine("first " + enumerator.Current.Id + " " + (partial.Position < 25));

        // The numbers are items too; an empty array; text that is not an array.
        SlowStream numbers = new SlowStream("[1, 22,333 , -4]", 3);
        String numberText = "";
        await foreach (Int32 o in JsonSerializer.DeserializeAsyncEnumerable<Int32>(numbers))
            numberText += o + ",";

        Console.WriteLine("numbers " + numberText);

        Int32 empty = 0;
        await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(new SlowStream("[]", 1)))
            empty++;

        String error = "none";
        try
        {
            await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(new SlowStream("{}", 1)))
                empty++;
        }
        catch (JsonException e)
        {
            error = "not an array";
        }

        String cut = "none";
        try
        {
            await foreach (Item item in JsonSerializer.DeserializeAsyncEnumerable<Item>(new SlowStream("[{\"Id\":1},{\"Id\"", 5)))
                empty++;
        }
        catch (JsonException e)
        {
            cut = "cut";
        }

        Console.WriteLine("array " + empty + " " + error + " " + cut);
        return "done";
    }

    [EntryPoint]
    public static void Main()
    {
        // Derived types: the discriminator is the first property.
        Dog dog = new Dog();
        dog.Name = "Rex";
        dog.Tricks = 3;
        Cat cat = new Cat();
        cat.Name = "Tom";
        cat.Indoor = true;
        Animal plain = new Animal();
        plain.Name = "Any";

        Console.WriteLine("write " + JsonSerializer.Serialize<Animal>(dog) + " " + JsonSerializer.Serialize<Animal>(cat) + " " + JsonSerializer.Serialize<Animal>(plain));
        Console.WriteLine("write dog " + JsonSerializer.Serialize<Dog>(dog));

        Animal read = JsonSerializer.Deserialize<Animal>("{\"$type\":\"dog\",\"Name\":\"Rex\",\"Tricks\":3}");
        Console.WriteLine("read " + (read is Dog) + " " + read.Name + " " + ((Dog)read).Tricks + " " + (JsonSerializer.Deserialize<Animal>("{\"Name\":\"x\"}") is Dog)
                          + " " + (JsonSerializer.Deserialize<Animal>("{\"$type\":\"cat\",\"Indoor\":true,\"Name\":\"c\"}") is Cat)
                          + " " + (JsonSerializer.Deserialize<Animal>("{\"Name\":\"b\",\"$type\":\"cat\"}") is Cat));

        // Many animals: in a list, in a dictionary, in a property.
        Zoo zoo = new Zoo();
        zoo.Star = cat;
        zoo.All = new List<Animal>();
        zoo.All.Add(dog);
        zoo.All.Add(cat);
        zoo.All.Add(plain);
        zoo.ByName = new Dictionary<String, Animal>();
        zoo.ByName["d"] = dog;

        String zooText = JsonSerializer.Serialize<Zoo>(zoo);
        Console.WriteLine(zooText);

        Zoo zooBack = JsonSerializer.Deserialize<Zoo>(zooText);
        Console.WriteLine("zoo " + (zooBack.Star is Cat) + " " + (zooBack.All[0] is Dog) + " " + (zooBack.All[1] is Cat) + " " + (zooBack.All[2] is Dog) + " " + (zooBack.All[2] is Cat) + " " + zooBack.All.Count
                          + " " + (zooBack.ByName["d"] is Dog) + " " + ((Dog)zooBack.ByName["d"]).Tricks);

        // A type that is not listed.
        Bird bird = new Bird();
        bird.Name = "Tweety";
        String unlisted = "none";
        try
        {
            JsonSerializer.Serialize<Animal>(bird);
        }
        catch (NotSupportedException e)
        {
            unlisted = "not supported";
        }

        Console.WriteLine("unlisted " + unlisted);

        String unknown = "none";
        try
        {
            JsonSerializer.Deserialize<Animal>("{\"$type\":\"fish\",\"Name\":\"f\"}");
        }
        catch (JsonException e)
        {
            unknown = "unrecognized";
        }

        Console.WriteLine("unknown " + unknown);

        // The settings: the name of the property, the numbers, the unknown discriminators.
        Circle circle = new Circle();
        circle.Id = 1;
        circle.Radius = 5;
        Square square = new Square();
        square.Id = 2;
        square.Side = 4;
        String shapes = JsonSerializer.Serialize<Shape[]>(new Shape[] { circle, square });
        Console.WriteLine(shapes);

        Shape[] shapesBack = JsonSerializer.Deserialize<Shape[]>(shapes);
        Console.WriteLine("shapes " + ((Circle)shapesBack[0]).Radius + " " + ((Square)shapesBack[1]).Side + " " + shapesBack[1].Id);

        String abstractRead = "none";
        try
        {
            JsonSerializer.Deserialize<Shape>("{\"kind\":9,\"Id\":3}");
        }
        catch (NotSupportedException e)
        {
            abstractRead = "abstract";
        }

        Console.WriteLine("ignored " + abstractRead);

        // Preserve: an object that is met again is a reference; the cycles are written and read.
        JsonSerializerOptions preserve = new JsonSerializerOptions();
        preserve.ReferenceHandler = ReferenceHandler.Preserve;

        Node a = new Node();
        a.Name = "a";
        Node b = new Node();
        b.Name = "b";
        a.Next = b;
        b.Next = a;
        a.Children = new List<Node>();
        a.Children.Add(b);
        a.Children.Add(b);

        String cycle = JsonSerializer.Serialize<Node>(a, preserve);
        Console.WriteLine(cycle);

        Node cycleBack = JsonSerializer.Deserialize<Node>(cycle, preserve);
        Console.WriteLine("preserve " + cycleBack.Name + " " + cycleBack.Next.Name + " " + (cycleBack.Next.Next == cycleBack) + " " + (cycleBack.Children[0] == cycleBack.Next)
                          + " " + (cycleBack.Children[0] == cycleBack.Children[1]) + " " + cycleBack.Children.Count);

        // The same object twice in an array.
        Item shared = new Item();
        shared.Id = 8;
        Item[] twice = new Item[] { shared, shared };
        String twiceText = JsonSerializer.Serialize<Item[]>(twice, preserve);
        Item[] twiceBack = JsonSerializer.Deserialize<Item[]>(twiceText, preserve);
        Console.WriteLine(twiceText + " " + (twiceBack[0] == twiceBack[1]) + " " + twiceBack[1].Id);

        String missing = "none";
        try
        {
            JsonSerializer.Deserialize<Item>("{\"$ref\":\"7\"}", preserve);
        }
        catch (JsonException e)
        {
            missing = "missing";
        }

        Console.WriteLine("reference " + missing);

        // Without the handler a cycle is an error; IgnoreCycles writes null for the object that holds itself (the same object twice is written twice).
        String plainCycle = "none";
        try
        {
            JsonSerializer.Serialize<Node>(a);
        }
        catch (JsonException e)
        {
            plainCycle = "cycle";
        }

        JsonSerializerOptions ignore = new JsonSerializerOptions();
        ignore.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        Console.WriteLine(plainCycle + " " + JsonSerializer.Serialize<Node>(a, ignore) + " " + JsonSerializer.Serialize<Item[]>(twice, ignore));

        Console.WriteLine(Streams().Result);
    }
}

/*
 *  System.dll
 *
 *  The literal json"""...""" of the language literals (docs/literals.md): the compiler has checked the text (it is JSON; the holes are where a value is, or
 *  in a string) and writes the call JsonLiteral.Of(template, holes...). The template is the text with the character U+E000 where a value is a hole and the
 *  character U+E001 where a hole is in a string; the holes are the values of the expressions, in the order of the characters.
 *
 *      var n = json$$"""{ "name": "{{name}}", "tags": {{tags}}, "id": {{id}} }""";      // JsonNode
 */

namespace Text.Json;

using Reflection;
using Text;
using Text.Json.Nodes;

////////// ////////// ////////// ////////// //////////

public static class JsonLiteral
{
    // The characters of the template that mark a hole (the compiler writes them, see literal_check.cpp): a hole where a value is, and a hole in a string.
    private const Char __ValueHole = (Char)0xE000;
    private const Char __TextHole = (Char)0xE001;

    // The node that the text of the template makes, with the holes put in their places.
    public static JsonNode? Of(String template, params Object[] holes)
    {
        StringBuilder text = new StringBuilder();
        Int32 index = 0;

        for (Int32 k = 0; k < template.Length; k++)
        {
            Char c = template[k];

            if (c == __ValueHole)
                text.Append(__ValueText(holes[index++]));
            else if (c == __TextHole)
                text.Append(__StringText(holes[index++]));
            else
                text.Append(c);
        }

        return JsonNode.Parse(text.ToString());
    }

    // The JSON of a value: null, a node, or what the serializer writes for the type of the value.
    private static String __ValueText(Object? value)
    {
        if (value == null)
            return "null";

        if (value is JsonNode)
            return ((JsonNode)value).ToJsonString();

        return JsonSerializer.Serialize(value, Type.GetType(value));
    }

    // The text of a value in a string: escaped, without the quotes.
    private static String __StringText(Object? value)
    {
        String quoted = JsonSerializer.Serialize<String>(value == null ? "" : Utilities.ObjectUtility.ToString(value));
        return quoted.Substring(1, quoted.Length - 2);
    }
}

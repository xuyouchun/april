/*
 *  System.dll
 *
 *  The literal xml"""...""" of the language literals (docs/literals.md): the compiler has checked the text (it is XML that has one root element; the holes
 *  are in the content of an element, or in the value of an attribute) and writes the call XmlLiteral.Of(template, holes...). The template is the text with the
 *  character U+E000 where a hole is in a content and the character U+E001 where a hole is in a value of an attribute; the holes are the values of the
 *  expressions, in the order of the characters. A node in a content is put as it is; any other value is the text of it (escaped).
 *
 *      var e = xml$$"""<item id="{{id}}"><name>{{name}}</name>{{extra}}</item>""";      // XElement
 */

using Text;

namespace Text.Xml.Linq;

////////// ////////// ////////// ////////// //////////

public static class XmlLiteral
{
    // The characters of the template that mark a hole (the compiler writes them, see literal_check.cpp): a hole in a content, and a hole in the value of an attribute.
    private const Char __ValueHole = (Char)0xE000;
    private const Char __TextHole = (Char)0xE001;

    // The element that the text of the template makes, with the holes put in their places.
    public static XElement Of(String template, params Object[] holes)
    {
        StringBuilder text = new StringBuilder();
        Int32 index = 0;

        for (Int32 k = 0; k < template.Length; k++)
        {
            Char c = template[k];

            if (c == __ValueHole)
                text.Append(__Content(holes[index++]));
            else if (c == __TextHole)
                text.Append(__Escape(__TextOf(holes[index++])));
            else
                text.Append(c);
        }

        return XElement.Parse(text.ToString());
    }

    private static String __TextOf(Object? value) => value == null ? "" : Utilities.ObjectUtility.ToString(value);

    // A node is written as it is, the other values are text.
    private static String __Content(Object? value)
    {
        if (value is XNode)
            return ((XNode)value).ToString(SaveOptions.DisableFormatting);

        return __Escape(__TextOf(value));
    }

    private static String __Escape(String text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
    }
}

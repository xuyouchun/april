/*
 *  System.dll
 *
 *  CultureData: the data of the cultures (the names, the symbols of the numbers, the names and the patterns of the dates), read from the
 *  resource System.Globalization.cultures.bin (made by tools/gen_cultures.py from CLDR) when the first culture is asked for.
 *
 *  The resource is a stream of deflate of text: a culture is the line "@name" and lines "Key=Value"; the items of a list are split by "|".
 */

using Collections;
using IO.Compression;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

internal static class CultureData
{
    // The record of the culture (the name is as it is written: "de-DE", "de"; the case does not matter), or null.
    public static Dictionary<String, String>? Find(String name)
    {
        __Load();

        Dictionary<String, String> record;
        if (__records.TryGetValue(name.ToLower(), out record))
            return record;

        return null;
    }

    // The names of all the cultures: the neutral ones (de), then the specific ones (de-DE), as the file has them.
    public static List<String> Names
    {
        get
        {
            __Load();
            return __names;
        }
    }

    public static String Value(Dictionary<String, String> record, String key, String fallback)
    {
        String value;
        return record.TryGetValue(key, out value)? value : fallback;
    }

    public static Int32 ValueInt(Dictionary<String, String> record, String key, Int32 fallback)
    {
        String value;
        if (!record.TryGetValue(key, out value))
            return fallback;

        Int32 number;
        return Int32.TryParse(value, out number)? number : fallback;
    }

    // The numbers of "3|2".
    public static Int32[] Ints(String text)
    {
        String[] items = Items(text);
        Int32[] numbers = new Int32[items.Length];

        for (Int32 k = 0; k < items.Length; k++)
        {
            Int32 number;
            numbers[k] = Int32.TryParse(items[k], out number)? number : 3;
        }

        return numbers;
    }

    public static String[] Items(String text) => text.Split('|');

    private static Void __Load()
    {
        if (__records != null)
            return;

        UInt8[] packed = Runtime.Resource.GetBytes("System.Globalization.cultures.bin");
        UInt8[] data = Inflater.Inflate(packed);
        String text = Text.Encoding.UTF8.GetString(data, 0, data.Length);

        Dictionary<String, Dictionary<String, String>> records = new Dictionary<String, Dictionary<String, String>>();
        List<String> names = new List<String>();
        Dictionary<String, String>? current = null;

        String[] lines = text.Split('\n');
        for (Int32 k = 0; k < lines.Length; k++)
        {
            String line = lines[k];
            if (line.Length == 0)
                continue;

            if (line[0] == '@')
            {
                current = new Dictionary<String, String>();
                String name = line.Substring(1);
                records[name.ToLower()] = current;
                names.Add(name);
                continue;
            }

            Int32 equals = line.IndexOf('=');
            if (current != null && equals > 0)
                current[line.Substring(0, equals)] = line.Substring(equals + 1);
        }

        __names = names;
        __records = records;
    }

    private static Dictionary<String, Dictionary<String, String>>? __records;

    private static List<String> __names;
}

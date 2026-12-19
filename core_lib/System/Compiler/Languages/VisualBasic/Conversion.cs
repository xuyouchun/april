/*
 *  System.dll
 *
 *  The functions of vb that read and change numbers (Val, Int, Fix, Hex ...).
 */

namespace Compiler.Languages.VisualBasic;

public static class Conversion
{
    // Val("12abc") is 12: the number at the start of the text (0 when there is none).
    public static Double Val(String? text)
    {
        if (text == null)
            return 0;

        Int32 start = 0;
        while (start < text.Length && (text[start] == ' ' || text[start] == '\t'))
            start++;

        Int32 end = start;
        Boolean point = false;
        if (end < text.Length && (text[end] == '-' || text[end] == '+'))
            end++;

        while (end < text.Length)
        {
            Char c = text[end];
            if (c >= '0' && c <= '9')
                end++;
            else if (c == '.' && !point)
            {
                point = true;
                end++;
            }
            else
                break;
        }

        if (end == start)
            return 0;

        Double result;
        return Double.TryParse(text.Substring(start, end - start), out result)? result : 0;
    }

    // Int(-2.5) is -3 (the greatest integer that is not more than the number), Fix(-2.5) is -2 (the integer part).
    public static Double Int(Double value) => Math.Floor(value);

    public static Double Fix(Double value) => Math.Truncate(value);

    public static String Hex(Int32 value) => value.ToString("X");

    public static String Hex(Int64 value) => value.ToString("X");

    public static String Oct(Int32 value)
    {
        if (value == 0)
            return "0";

        UInt32 rest = (UInt32)value;
        String result = "";
        while (rest != 0)
        {
            result = ((Char)('0' + (Int32)(rest & 7))).ToString() + result;
            rest >>= 3;
        }

        return result;
    }
}

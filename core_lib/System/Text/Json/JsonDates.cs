/*
 *  System.dll
 *
 *  JsonDates: the dates of JSON, the profile of ISO 8601 that .NET reads and writes: 2024-02-29, 2024-02-29T13:05:09, 2024-02-29T13:05:09.1234567Z,
 *  2024-02-29T13:05:09+02:00. A DateTime of this library has no kind: a date that has no offset is the same as one with Z, and an offset is applied.
 */

namespace Text.Json;

////////// ////////// ////////// ////////// //////////

internal static class JsonDates
{
    // yyyy-MM-ddTHH:mm:ss, the fraction when there is one (as many digits as it needs), and Z.
    public static String Format(DateTime value)
    {
        StringBuilder sb = new StringBuilder();
        __Digits(sb, value.Year, 4);
        sb.Append('-');
        __Digits(sb, value.Month, 2);
        sb.Append('-');
        __Digits(sb, value.Day, 2);
        sb.Append('T');
        __Digits(sb, value.Hour, 2);
        sb.Append(':');
        __Digits(sb, value.Minute, 2);
        sb.Append(':');
        __Digits(sb, value.Second, 2);

        Int64 fraction = value.Ticks % 10000000;

        if (fraction != 0)
        {
            String digits = fraction.ToString().PadLeft(7, '0').TrimEnd('0');
            sb.Append('.').Append(digits);
        }

        sb.Append('Z');
        return sb.ToString();
    }

    private static Void __Digits(StringBuilder sb, Int32 value, Int32 width)
    {
        String text = value.ToString();

        for (Int32 k = text.Length; k < width; k++)
            sb.Append('0');

        sb.Append(text);
    }

    public static Boolean TryParse(String text, out DateTime value)
    {
        value = default(DateTime);

        // yyyy-MM-dd
        if (text.Length < 10 || text[4] != '-' || text[7] != '-')
            return false;

        Int32 year, month, day;

        if (!__Number(text, 0, 4, out year) || !__Number(text, 5, 2, out month) || !__Number(text, 8, 2, out day))
            return false;

        if (month < 1 || month > 12 || day < 1 || day > DateTime.DaysInMonth(year < 1 ? 1 : year, month) || year < 1)
            return false;

        Int32 hour = 0, minute = 0, second = 0;
        Int64 fraction = 0;
        Int64 offsetMinutes = 0;
        Int32 p = 10;

        if (p < text.Length)
        {
            if (text[p] != 'T' || p + 6 > text.Length || text[p + 3] != ':')
                return false;

            if (!__Number(text, p + 1, 2, out hour) || !__Number(text, p + 4, 2, out minute) || hour > 23 || minute > 59)
                return false;

            p += 6;

            // :ss
            if (p < text.Length && text[p] == ':')
            {
                if (p + 3 > text.Length || !__Number(text, p + 1, 2, out second) || second > 59)
                    return false;

                p += 3;

                // .fffffff : one to seven digits are the fraction (more digits are cut: JSON writers give nine).
                if (p < text.Length && text[p] == '.')
                {
                    Int32 start = p + 1;
                    Int32 q = start;

                    while (q < text.Length && text[q] >= '0' && text[q] <= '9')
                        q++;

                    if (q == start)
                        return false;

                    String digits = text.Substring(start, q - start);
                    digits = digits.Length > 7 ? digits.Substring(0, 7) : digits.PadRight(7, '0');
                    fraction = Int64.Parse(digits);
                    p = q;
                }
            }

            // Z, +hh:mm, -hh:mm
            if (p < text.Length)
            {
                if (text[p] == 'Z')
                {
                    p++;
                }
                else if (text[p] == '+' || text[p] == '-')
                {
                    Int32 oh, om;

                    if (p + 6 != text.Length || text[p + 3] != ':' || !__Number(text, p + 1, 2, out oh) || !__Number(text, p + 4, 2, out om) || oh > 23 || om > 59)
                        return false;

                    offsetMinutes = (oh * 60 + om) * (text[p] == '-' ? -1 : 1);
                    p = text.Length;
                }
            }

            if (p != text.Length)
                return false;
        }

        DateTime date = new DateTime(year, month, day, hour, minute, second);
        date = date.AddTicks(fraction);

        if (offsetMinutes != 0)
            date = date.AddMinutes(-offsetMinutes);

        value = date;
        return true;
    }

    private static Boolean __Number(String text, Int32 start, Int32 count, out Int32 value)
    {
        value = 0;

        if (start + count > text.Length)
            return false;

        for (Int32 k = 0; k < count; k++)
        {
            Char c = text[start + k];

            if (c < '0' || c > '9')
                return false;

            value = value * 10 + (c - '0');
        }

        return true;
    }
}

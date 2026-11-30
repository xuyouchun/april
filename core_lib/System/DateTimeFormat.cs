/*
 *  System.dll
 *
 *  The text of dates and times: the formats of DateTime, DateOnly and TimeOnly (the standard letters and the custom patterns:
 *  yyyy MM dd HH mm ss fff tt ddd MMM ... 'text'), and the reading of the text with a pattern. The names are the ones of the invariant
 *  culture (English) unless a DateTimeFormatInfo is given; the times are UTC.
 */

using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

// The parts of a date and of a time, that are read from a text.
internal class DateTimeParts
{
    public Int32 Year = 1;
    public Int32 Month = 1;
    public Int32 Day = 1;
    public Int32 Hour = 0;
    public Int32 Minute = 0;
    public Int32 Second = 0;
    public Int64 Fraction = 0;          // The ticks of the part that is less than a second.
    public Boolean HasAmPm = false;
    public Boolean Pm = false;
    public Boolean HasYear = false;
    public Boolean HasMonth = false;
    public Boolean HasDay = false;
    public Boolean HasOffset = false;
    public Int32 OffsetMinutes = 0;      // The offset that the text has (z, zz, zzz, K), east of UTC.
}

internal static class DateTimeFormat
{
    // The pattern of a format that is a letter: the patterns of the info (the date and the time are joined by a space).
    public static String Standard(String format, DateTimeFormatInfo info)
    {
        if (format.Length != 1)
            return format;

        switch (format[0])
        {
            case 'G': return info.ShortDatePattern + " " + info.LongTimePattern;
            case 'g': return info.ShortDatePattern + " " + info.ShortTimePattern;
            case 'd': return info.ShortDatePattern;
            case 'D': return info.LongDatePattern;
            case 'f': return info.LongDatePattern + " " + info.ShortTimePattern;
            case 'F': return info.LongDatePattern + " " + info.LongTimePattern;
            case 't': return info.ShortTimePattern;
            case 'T': return info.LongTimePattern;
            case 's': return "yyyy'-'MM'-'dd'T'HH':'mm':'ss";
            case 'u': return "yyyy'-'MM'-'dd HH':'mm':'ss'Z'";
            case 'O':
            case 'o': return "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'";
            case 'R':
            case 'r': return "ddd, dd MMM yyyy HH':'mm':'ss' GMT'";
            case 'M':
            case 'm': return info.MonthDayPattern;
            case 'Y':
            case 'y': return info.YearMonthPattern;
        }

        throw new FormatException();
    }

    private static String __Pad(Int64 value, Int32 width)
    {
        String s = value.ToString();
        while (s.Length < width)
            s = "0" + s;

        return s;
    }

    // The text of the parts by the format (a letter, or a pattern): the time is UTC (z is +00:00, K is Z).
    public static String Format(String format, Int32 year, Int32 month, Int32 day, Int32 dayOfWeek, Int32 hour, Int32 minute,
                                Int32 second, Int64 fraction)
    {
        return Format(format, year, month, day, dayOfWeek, hour, minute, second, fraction, false, 0, DateTimeFormatInfo.CurrentInfo);
    }

    // The same, with the names and the patterns of the info.
    public static String Format(String format, Int32 year, Int32 month, Int32 day, Int32 dayOfWeek, Int32 hour, Int32 minute,
                                Int32 second, Int64 fraction, DateTimeFormatInfo info)
    {
        return Format(format, year, month, day, dayOfWeek, hour, minute, second, fraction, false, 0, info);
    }

    // The same, with an offset (minutes east of UTC) that z, zz, zzz and K write when `hasOffset`.
    public static String Format(String format, Int32 year, Int32 month, Int32 day, Int32 dayOfWeek, Int32 hour, Int32 minute,
                                Int32 second, Int64 fraction, Boolean hasOffset, Int32 offsetMinutes)
    {
        return Format(format, year, month, day, dayOfWeek, hour, minute, second, fraction, hasOffset, offsetMinutes, DateTimeFormatInfo.CurrentInfo);
    }

    public static String Format(String format, Int32 year, Int32 month, Int32 day, Int32 dayOfWeek, Int32 hour, Int32 minute,
                                Int32 second, Int64 fraction, Boolean hasOffset, Int32 offsetMinutes, DateTimeFormatInfo info)
    {
        String pattern = Standard(format, info);
        Text.StringBuilder sb = new Text.StringBuilder();

        for (Int32 k = 0; k < pattern.Length; )
        {
            Char c = pattern[k];
            Int32 run = 1;
            while (k + run < pattern.Length && pattern[k + run] == c)
                run++;

            switch (c)
            {
                case 'y':
                    sb.Append(run == 1? (year % 100).ToString() : (run == 2? __Pad(year % 100, 2) : __Pad(year, run < 4? 4 : run)));
                    break;

                case 'M':
                    sb.Append(run == 1? month.ToString() : (run == 2? __Pad(month, 2) : (run == 3? info.GetAbbreviatedMonthName(month) : info.GetMonthName(month))));
                    break;

                case 'd':
                    sb.Append(run == 1? day.ToString() : (run == 2? __Pad(day, 2) : (run == 3? info.GetAbbreviatedDayName((DayOfWeek)dayOfWeek) : info.GetDayName((DayOfWeek)dayOfWeek))));
                    break;

                case 'H':
                    sb.Append(run == 1? hour.ToString() : __Pad(hour, 2));
                    break;

                case 'h': {
                    Int32 h = hour % 12 == 0? 12 : hour % 12;
                    sb.Append(run == 1? h.ToString() : __Pad(h, 2));
                }   break;

                case 'm':
                    sb.Append(run == 1? minute.ToString() : __Pad(minute, 2));
                    break;

                case 's':
                    sb.Append(run == 1? second.ToString() : __Pad(second, 2));
                    break;

                case 'f':
                case 'F': {
                    if (run > 7)
                        throw new FormatException();

                    String digits = __Pad(fraction, 7).Substring(0, run);
                    if (c == 'F')
                    {
                        digits = digits.TrimEnd('0');
                    }

                    sb.Append(digits);
                }   break;

                case 't': {
                    String designator = hour < 12? info.AMDesignator : info.PMDesignator;
                    sb.Append(run == 1? designator.Substring(0, 1) : designator);
                }   break;

                case 'z': {
                    Int32 total = hasOffset? offsetMinutes : 0;
                    Int32 magnitude = total < 0? -total : total;
                    String sign = total < 0? "-" : "+";

                    if (run == 1)
                        sb.Append(sign + (magnitude / 60).ToString());
                    else if (run == 2)
                        sb.Append(sign + __Pad(magnitude / 60, 2));
                    else
                        sb.Append(sign + __Pad(magnitude / 60, 2) + ":" + __Pad(magnitude % 60, 2));
                }   break;

                case 'K': {
                    if (!hasOffset)
                    {
                        sb.Append("Z");
                        break;
                    }

                    Int32 magnitude = offsetMinutes < 0? -offsetMinutes : offsetMinutes;
                    sb.Append((offsetMinutes < 0? "-" : "+") + __Pad(magnitude / 60, 2) + ":" + __Pad(magnitude % 60, 2));
                }   break;

                case '/':
                    sb.Append(info.DateSeparator);
                    break;

                case ':':
                    sb.Append(info.TimeSeparator);
                    break;

                case '\'':
                case '"': {
                    // The text between the quotes.
                    Int32 end = pattern.IndexOf(c, k + 1);
                    if (end < 0)
                        throw new FormatException();

                    sb.Append(pattern.Substring(k + 1, end - k - 1));
                    run = end - k + 1;
                }   break;

                case '\\':
                    if (k + 1 >= pattern.Length)
                        throw new FormatException();

                    sb.Append(pattern[k + 1].ToString());
                    run = 2;
                    break;

                case '%':
                    run = 1;
                    break;

                default:
                    for (Int32 j = 0; j < run; j++)
                        sb.Append(c.ToString());

                    break;
            }

            k += run;
        }

        return sb.ToString();
    }

    ////////// ////////// ////////// ////////// //////////
    // Reading

    // The number of 1 to maxDigits (minDigits to maxDigits) digits at the position; false if there is no one.
    private static Boolean __Number(String text, ref Int32 position, Int32 minDigits, Int32 maxDigits, out Int32 value)
    {
        value = 0;
        Int32 n = 0;

        while (n < maxDigits && position + n < text.Length && text[position + n] >= '0' && text[position + n] <= '9')
        {
            value = value * 10 + ((Int32)text[position + n] - (Int32)'0');
            n++;
        }

        if (n < minDigits)
            return false;

        position += n;
        return true;
    }

    // The space, the no-break space and the narrow no-break space are the same space for the reading (CLDR writes the last one before AM/PM).
    private static Boolean __IsSpace(Char c) => c == ' ' || c == ' ' || c == ' ';

    // The index (1 based) of the name that is at the position, 0 if there is none (the case does not matter).
    private static Int32 __Name(String text, ref Int32 position, String[] names)
    {
        Int32 found = 0, length = 0;

        // The longest name wins ("Mar" and "March").
        for (Int32 k = 0; k < names.Length; k++)
        {
            if (names[k].Length > length && position + names[k].Length <= text.Length
                    && String.Compare(text.Substring(position, names[k].Length), names[k], StringComparison.OrdinalIgnoreCase) == 0)
            {
                found = k + 1;
                length = names[k].Length;
            }
        }

        position += length;
        return found;
    }

    // Reads the text by the pattern (or the letter); false if it is not as the pattern. The parts are not checked together.
    public static Boolean TryParse(String text, String format, DateTimeParts parts)
        => TryParse(text, format, parts, DateTimeFormatInfo.CurrentInfo);

    public static Boolean TryParse(String text, String format, DateTimeParts parts, DateTimeFormatInfo info)
    {
        String pattern;

        try
        {
            pattern = Standard(format, info);
        }
        catch (FormatException)
        {
            return false;
        }

        Int32 position = 0;

        for (Int32 k = 0; k < pattern.Length; )
        {
            Char c = pattern[k];
            Int32 run = 1;
            while (k + run < pattern.Length && pattern[k + run] == c)
                run++;

            Int32 value;

            switch (c)
            {
                case 'y':
                    if (run == 1 || run == 2)
                    {
                        if (!__Number(text, ref position, run == 1? 1 : 2, 2, out value))
                            return false;

                        parts.Year = value <= 29? 2000 + value : 1900 + value;
                    }
                    else
                    {
                        if (!__Number(text, ref position, run < 4? 4 : run, run < 4? 4 : run, out value))
                            return false;

                        parts.Year = value;
                    }

                    parts.HasYear = true;
                    break;

                case 'M':
                    if (run >= 3)
                    {
                        Int32 m = __Name(text, ref position, run == 3? info.AbbreviatedMonthNames : info.MonthNames);
                        if (m == 0)
                            return false;

                        parts.Month = m;
                    }
                    else
                    {
                        if (!__Number(text, ref position, run, 2, out value))
                            return false;

                        parts.Month = value;
                    }

                    parts.HasMonth = true;
                    break;

                case 'd':
                    if (run >= 3)
                    {
                        if (__Name(text, ref position, run == 3? info.AbbreviatedDayNames : info.DayNames) == 0)
                            return false;
                    }
                    else
                    {
                        if (!__Number(text, ref position, run, 2, out value))
                            return false;

                        parts.Day = value;
                        parts.HasDay = true;
                    }

                    break;

                case 'H':
                case 'h':
                    if (!__Number(text, ref position, run, 2, out value))
                        return false;

                    parts.Hour = value;
                    break;

                case 'm':
                    if (!__Number(text, ref position, run, 2, out value))
                        return false;

                    parts.Minute = value;
                    break;

                case 's':
                    if (!__Number(text, ref position, run, 2, out value))
                        return false;

                    parts.Second = value;
                    break;

                case 'f':
                case 'F': {
                    if (run > 7)
                        return false;

                    Int32 digits = 0;
                    Int64 fraction = 0;
                    while (digits < run && position < text.Length && text[position] >= '0' && text[position] <= '9')
                    {
                        fraction = fraction * 10 + ((Int64)text[position] - (Int64)'0');
                        digits++;
                        position++;
                    }

                    // f needs all its digits, F takes the digits that there are.
                    if (c == 'f' && digits < run)
                        return false;

                    for (Int32 j = digits; j < 7; j++)
                        fraction = fraction * 10;

                    parts.Fraction = fraction;
                }   break;

                case 't': {
                    Int32 which = 0;
                    if (run == 1)
                    {
                        if (position < text.Length && (text[position] == 'A' || text[position] == 'a'))
                            which = 1;
                        else if (position < text.Length && (text[position] == 'P' || text[position] == 'p'))
                            which = 2;

                        if (which == 0)
                            return false;

                        position++;
                    }
                    else
                    {
                        which = __Name(text, ref position, new String[] { info.AMDesignator, info.PMDesignator });
                        if (which == 0)
                            return false;
                    }

                    parts.HasAmPm = true;
                    parts.Pm = which == 2;
                }   break;

                case 'K':
                case 'z':
                    if (position < text.Length && (text[position] == 'Z' || text[position] == 'z'))
                    {
                        position++;
                        parts.HasOffset = true;
                        parts.OffsetMinutes = 0;
                    }
                    else if (position < text.Length && (text[position] == '+' || text[position] == '-'))
                    {
                        // [+-]h, [+-]hh, [+-]hh:mm, [+-]hhmm.
                        Int32 sign = text[position] == '-'? -1 : 1;
                        position++;

                        Int32 hours = 0, digits = 0;
                        while (position < text.Length && digits < 2 && text[position] >= '0' && text[position] <= '9')
                        {
                            hours = hours * 10 + (text[position] - '0');
                            position++;
                            digits++;
                        }

                        if (digits == 0)
                            return false;

                        Int32 minutes = 0;
                        if (position < text.Length && text[position] == ':')
                            position++;

                        Int32 minuteDigits = 0;
                        while (position < text.Length && minuteDigits < 2 && text[position] >= '0' && text[position] <= '9')
                        {
                            minutes = minutes * 10 + (text[position] - '0');
                            position++;
                            minuteDigits++;
                        }

                        parts.HasOffset = true;
                        parts.OffsetMinutes = sign * (hours * 60 + minutes);
                    }
                    else
                    {
                        return false;
                    }

                    break;

                case '/':
                case ':': {
                    String separator = c == '/'? info.DateSeparator : info.TimeSeparator;
                    if (position + separator.Length > text.Length || text.Substring(position, separator.Length) != separator)
                        return false;

                    position += separator.Length;
                }   break;

                case '\'':
                case '"': {
                    Int32 end = pattern.IndexOf(c, k + 1);
                    if (end < 0)
                        return false;

                    String literal = pattern.Substring(k + 1, end - k - 1);
                    if (position + literal.Length > text.Length || text.Substring(position, literal.Length) != literal)
                        return false;

                    position += literal.Length;
                    run = end - k + 1;
                }   break;

                case '\\':
                    if (k + 1 >= pattern.Length || position >= text.Length || text[position] != pattern[k + 1])
                        return false;

                    position++;
                    run = 2;
                    break;

                case '%':
                    run = 1;
                    break;

                default:
                    for (Int32 j = 0; j < run; j++)
                    {
                        if (position >= text.Length || (text[position] != c && !(__IsSpace(c) && __IsSpace(text[position]))))
                            return false;

                        position++;
                    }

                    break;
            }

            k += run;
        }

        if (position != text.Length)
            return false;

        // The hour of the clock of 12 hours.
        if (parts.HasAmPm)
        {
            if (parts.Hour < 1 || parts.Hour > 12)
                return false;

            parts.Hour = parts.Hour % 12 + (parts.Pm? 12 : 0);
        }

        return true;
    }

    // Whether the parts are a date and a time that exist.
    public static Boolean Valid(DateTimeParts parts)
    {
        if (parts.Year < 1 || parts.Year > 9999 || parts.Month < 1 || parts.Month > 12 || parts.Day < 1)
            return false;

        if (parts.Day > DateTime.DaysInMonth(parts.Year, parts.Month))
            return false;

        return parts.Hour >= 0 && parts.Hour <= 23 && parts.Minute >= 0 && parts.Minute <= 59 && parts.Second >= 0 && parts.Second <= 59;
    }

    // The patterns that Parse tries: for the invariant info the ones below, for the other infos its own patterns (the digits of the day, of the month and
    // of the hour are as many as there are) and then the patterns of ISO 8601.
    public static String[] ParsePatterns(DateTimeFormatInfo info)
    {
        if (Utilities.ObjectUtility.ReferenceEquals(info, DateTimeFormatInfo.InvariantInfo))
            return InvariantPatterns;

        String shortDate = Lenient(info.ShortDatePattern), longDate = Lenient(info.LongDatePattern);
        String shortTime = Lenient(info.ShortTimePattern), longTime = Lenient(info.LongTimePattern);

        String[] iso = new String[] {
            "yyyy-M-d'T'H:mm:ss.FFFFFFF'Z'", "yyyy-M-d'T'H:mm:ss.FFFFFFF", "yyyy-M-d'T'H:mm:ss'Z'", "yyyy-M-d'T'H:mm:ss", "yyyy-M-d H:mm:ss.FFFFFFF",
            "yyyy-M-d H:mm:ss", "yyyy-M-d H:mm", "yyyy-M-d", "ddd, dd MMM yyyy HH':'mm':'ss' GMT'" };
        String longNoDay = Lenient(WithoutWeekday(info.LongDatePattern));
        String[] own = new String[] {
            shortDate + " " + longTime, shortDate + " " + shortTime, shortDate, longDate + " " + longTime, longDate + " " + shortTime, longDate,
            longNoDay + " " + longTime, longNoDay + " " + shortTime, longNoDay };

        String[] all = new String[own.Length + iso.Length];
        for (Int32 k = 0; k < own.Length; k++)
            all[k] = own[k];

        for (Int32 k = 0; k < iso.Length; k++)
            all[own.Length + k] = iso[k];

        return all;
    }

    // The long date without the name of the day of the week ("dddd, MMMM d, yyyy" -> "MMMM d, yyyy"), when it has it at the beginning or at the end.
    public static String WithoutWeekday(String pattern)
    {
        if (pattern.StartsWith("dddd"))
        {
            Int32 k = 4;
            while (k < pattern.Length && !Char.IsLetter(pattern[k]) && pattern[k] != '\'' && pattern[k] != '"')
                k++;

            return pattern.Substring(k);
        }

        if (pattern.EndsWith("dddd"))
        {
            Int32 end = pattern.Length - 4;
            while (end > 0 && !Char.IsLetter(pattern[end - 1]) && pattern[end - 1] != '\'' && pattern[end - 1] != '"')
                end--;

            return pattern.Substring(0, end);
        }

        return pattern;
    }

    // The pattern with the digits of the month, the day and the hour as many as there are (MM -> M, dd -> d, HH -> H, hh -> h): "1/2/2024" is read by
    // "MM/dd/yyyy" too.
    public static String Lenient(String pattern)
    {
        Text.StringBuilder text = new Text.StringBuilder();
        Char quote = '\0';

        for (Int32 k = 0; k < pattern.Length; )
        {
            Char c = pattern[k];

            if (quote != '\0')
            {
                if (c == quote)
                    quote = '\0';

                text.Append(c);
                k++;
                continue;
            }

            if (c == '\'' || c == '"')
            {
                quote = c;
                text.Append(c);
                k++;
                continue;
            }

            if (c == '\\' && k + 1 < pattern.Length)
            {
                text.Append(c);
                text.Append(pattern[k + 1]);
                k += 2;
                continue;
            }

            Int32 run = 1;
            while (k + run < pattern.Length && pattern[k + run] == c)
                run++;

            if (run == 2 && (c == 'M' || c == 'd' || c == 'H' || c == 'h'))
                text.Append(c);
            else
                text.Append(pattern.Substring(k, run));

            k += run;
        }

        return text.ToString();
    }

    private static String[] InvariantPatterns => new String[] {
        "M/d/yyyy H:mm:ss", "M/d/yyyy H:mm", "M/d/yyyy", "yyyy-M-d'T'H:mm:ss.FFFFFFF'Z'", "yyyy-M-d'T'H:mm:ss.FFFFFFF", "yyyy-M-d'T'H:mm:ss'Z'",
        "yyyy-M-d'T'H:mm:ss", "yyyy-M-d H:mm:ss.FFFFFFF", "yyyy-M-d H:mm:ss", "yyyy-M-d H:mm", "yyyy-M-d",
        "dddd, dd MMMM yyyy HH:mm:ss", "dddd, dd MMMM yyyy", "ddd, dd MMM yyyy HH':'mm':'ss' GMT'", "d MMMM yyyy", "MMMM d, yyyy" };
}

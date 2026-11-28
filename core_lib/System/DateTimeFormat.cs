/*
 *  System.dll
 *
 *  The text of dates and times: the formats of DateTime, DateOnly and TimeOnly (the standard letters and the custom patterns:
 *  yyyy MM dd HH mm ss fff tt ddd MMM ... 'text'), and the reading of the text with a pattern. The names are the ones of the invariant
 *  culture (English); the times are UTC.
 */

using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

// The names of the months and of the days, and the other words that a date has. There is one: the invariant one.
public class DateTimeFormatInfo : IFormatProvider
{
    public static DateTimeFormatInfo InvariantInfo
    {
        get
        {
            if (__invariant == null)
                __invariant = new DateTimeFormatInfo();

            return __invariant;
        }
    }

    public static DateTimeFormatInfo CurrentInfo => InvariantInfo;

    public Object? GetFormat(Type? formatType) => this;

    public String[] MonthNames => new String[] { "January", "February", "March", "April", "May", "June", "July", "August", "September",
                                                 "October", "November", "December" };

    public String[] AbbreviatedMonthNames => new String[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

    public String[] DayNames => new String[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };

    public String[] AbbreviatedDayNames => new String[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

    public String AMDesignator => "AM";

    public String PMDesignator => "PM";

    public String DateSeparator => "/";

    public String TimeSeparator => ":";

    // The name of the month (1 to 12), the name of the day of the week.
    public String GetMonthName(Int32 month) => MonthNames[month - 1];

    public String GetAbbreviatedMonthName(Int32 month) => AbbreviatedMonthNames[month - 1];

    public String GetDayName(DayOfWeek day) => DayNames[(Int32)day];

    public String GetAbbreviatedDayName(DayOfWeek day) => AbbreviatedDayNames[(Int32)day];

    private static DateTimeFormatInfo? __invariant;
}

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
}

internal static class DateTimeFormat
{
    // The pattern of a format that is a letter.
    public static String Standard(String format)
    {
        if (format.Length != 1)
            return format;

        switch (format[0])
        {
            case 'G': return "MM/dd/yyyy HH:mm:ss";
            case 'g': return "MM/dd/yyyy HH:mm";
            case 'd': return "MM/dd/yyyy";
            case 'D': return "dddd, dd MMMM yyyy";
            case 'f': return "dddd, dd MMMM yyyy HH:mm";
            case 'F': return "dddd, dd MMMM yyyy HH:mm:ss";
            case 't': return "HH:mm";
            case 'T': return "HH:mm:ss";
            case 's': return "yyyy'-'MM'-'dd'T'HH':'mm':'ss";
            case 'u': return "yyyy'-'MM'-'dd HH':'mm':'ss'Z'";
            case 'O':
            case 'o': return "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'";
            case 'R':
            case 'r': return "ddd, dd MMM yyyy HH':'mm':'ss' GMT'";
            case 'M':
            case 'm': return "MMMM dd";
            case 'Y':
            case 'y': return "yyyy MMMM";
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

    // The text of the parts by the format (a letter, or a pattern).
    public static String Format(String format, Int32 year, Int32 month, Int32 day, Int32 dayOfWeek, Int32 hour, Int32 minute,
                                Int32 second, Int64 fraction)
    {
        DateTimeFormatInfo info = DateTimeFormatInfo.InvariantInfo;
        String pattern = Standard(format);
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
                    sb.Append(run == 1? day.ToString() : (run == 2? __Pad(day, 2) : (run == 3? info.AbbreviatedDayNames[dayOfWeek] : info.DayNames[dayOfWeek])));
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

                case 'z':
                    sb.Append(run == 1? "+0" : (run == 2? "+00" : "+00:00"));
                    break;

                case 'K':
                    sb.Append("Z");
                    break;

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

    // The index (1 based) of the name that is at the position, 0 if there is none (the case does not matter).
    private static Int32 __Name(String text, ref Int32 position, String[] names)
    {
        for (Int32 k = 0; k < names.Length; k++)
        {
            if (position + names[k].Length <= text.Length
                    && String.Compare(text.Substring(position, names[k].Length), names[k], StringComparison.OrdinalIgnoreCase) == 0)
            {
                position += names[k].Length;
                return k + 1;
            }
        }

        return 0;
    }

    // Reads the text by the pattern (or the letter); false if it is not as the pattern. The parts are not checked together.
    public static Boolean TryParse(String text, String format, DateTimeParts parts)
    {
        DateTimeFormatInfo info = DateTimeFormatInfo.InvariantInfo;
        String pattern;

        try
        {
            pattern = Standard(format);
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
                    }
                    else if (position + 2 < text.Length && text[position] == '+' && text.Substring(position + 1, 2) == "00")
                    {
                        position += 3;
                        if (position + 2 < text.Length && text[position] == ':' && text.Substring(position + 1, 2) == "00")
                            position += 3;
                    }
                    else
                    {
                        return false;
                    }

                    break;

                case '/':
                case ':':
                    if (position >= text.Length || text[position] != c)
                        return false;

                    position++;
                    break;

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
                        if (position >= text.Length || text[position] != c)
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

    // The patterns that Parse tries.
    public static String[] ParsePatterns => new String[] {
        "M/d/yyyy H:mm:ss", "M/d/yyyy H:mm", "M/d/yyyy", "yyyy-M-d'T'H:mm:ss.FFFFFFF'Z'", "yyyy-M-d'T'H:mm:ss.FFFFFFF", "yyyy-M-d'T'H:mm:ss'Z'",
        "yyyy-M-d'T'H:mm:ss", "yyyy-M-d H:mm:ss.FFFFFFF", "yyyy-M-d H:mm:ss", "yyyy-M-d H:mm", "yyyy-M-d",
        "dddd, dd MMMM yyyy HH:mm:ss", "dddd, dd MMMM yyyy", "ddd, dd MMM yyyy HH':'mm':'ss' GMT'", "d MMMM yyyy", "MMMM d, yyyy" };
}

/*
 *  System.dll
 *
 *  DateTimeOffset: a point of time with the offset of the place that tells it: the time of the wall (DateTime), and the offset from UTC (TimeSpan, a
 *  whole number of minutes between -14 and +14 hours). Two values are equal when they are the same instant, whatever their offsets are.
 */

////////// ////////// ////////// ////////// //////////

public struct DateTimeOffset : IComparable<DateTimeOffset>, IEquatable<DateTimeOffset>, IStringable, IFormattable
{
    private Int64 __utcTicks;          // The instant, in ticks of the calendar (UTC).
    private Int32 __offsetMinutes;

    // The time of the wall, and its offset.
    public DateTimeOffset(DateTime dateTime, TimeSpan offset)
    {
        __CheckOffset(offset);

        Int64 utc = dateTime.Ticks - offset.Ticks;
        if (utc < 0 || utc > DateTime.MaxValue.Ticks)
            throw new OutOfRangeException("The instant is not in the range of the times.");

        __utcTicks = utc;
        __offsetMinutes = (Int32)(offset.Ticks / TimeSpan.TicksPerMinute);
    }

    public DateTimeOffset(Int64 ticks, TimeSpan offset) : this(new DateTime(ticks), offset)
    {
    }

    public DateTimeOffset(Int32 year, Int32 month, Int32 day, Int32 hour, Int32 minute, Int32 second, TimeSpan offset)
        : this(new DateTime(year, month, day, hour, minute, second), offset)
    {
    }

    public DateTimeOffset(Int32 year, Int32 month, Int32 day, Int32 hour, Int32 minute, Int32 second, Int32 millisecond, TimeSpan offset)
        : this(new DateTime(year, month, day, hour, minute, second, millisecond), offset)
    {
    }

    // An instant that is UTC, with the offset zero.
    public DateTimeOffset(DateTime utcInstant) : this(utcInstant, TimeSpan.Zero)
    {
    }

    private static Void __CheckOffset(TimeSpan offset)
    {
        if (offset.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new ArgumentException("The offset must be a whole number of minutes.");

        if (offset.Ticks < -14L * TimeSpan.TicksPerHour || offset.Ticks > 14L * TimeSpan.TicksPerHour)
            throw new OutOfRangeException("The offset must be between -14 and +14 hours.");
    }

    public static DateTimeOffset MinValue => new DateTimeOffset(DateTime.MinValue, TimeSpan.Zero);

    public static DateTimeOffset MaxValue => new DateTimeOffset(DateTime.MaxValue, TimeSpan.Zero);

    public static DateTimeOffset UnixEpoch => new DateTimeOffset(DateTime.UnixEpoch, TimeSpan.Zero);

    // The clock of the system, UTC, and in the time zone of the system.
    public static DateTimeOffset UtcNow => new DateTimeOffset(DateTime.UtcNow, TimeSpan.Zero);

    public static DateTimeOffset Now
    {
        get
        {
            DateTime utc = DateTime.UtcNow;
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeFromUtc(utc, TimeZoneInfo.Local), TimeZoneInfo.Local.GetUtcOffset(utc));
        }
    }

    public TimeSpan Offset => TimeSpan.FromMinutes(__offsetMinutes);

    // The time of the wall.
    public DateTime DateTime => new DateTime(__utcTicks + (Int64)__offsetMinutes * TimeSpan.TicksPerMinute);

    public DateTime UtcDateTime => new DateTime(__utcTicks);

    // The time of the wall of the zone of the system (the instant is the same).
    public DateTime LocalDateTime => TimeZoneInfo.ConvertTimeFromUtc(UtcDateTime, TimeZoneInfo.Local);

    public Int64 Ticks => DateTime.Ticks;

    public Int64 UtcTicks => __utcTicks;

    public Int32 Year => DateTime.Year;

    public Int32 Month => DateTime.Month;

    public Int32 Day => DateTime.Day;

    public Int32 Hour => DateTime.Hour;

    public Int32 Minute => DateTime.Minute;

    public Int32 Second => DateTime.Second;

    public Int32 Millisecond => DateTime.Millisecond;

    public DayOfWeek DayOfWeek => DateTime.DayOfWeek;

    public Int32 DayOfYear => DateTime.DayOfYear;

    public DateTime Date => DateTime.Date;

    public TimeSpan TimeOfDay => DateTime.TimeOfDay;

    // The same instant with another offset.
    public DateTimeOffset ToOffset(TimeSpan offset) => new DateTimeOffset(new DateTime(__utcTicks + offset.Ticks), offset);

    public DateTimeOffset ToUniversalTime() => ToOffset(TimeSpan.Zero);

    public DateTimeOffset ToLocalTime()
    {
        return ToOffset(TimeZoneInfo.Local.GetUtcOffset(UtcDateTime));
    }

    // ---- Seconds since 1970

    public Int64 ToUnixTimeSeconds() => FloorDivide(__utcTicks - DateTime.UnixEpoch.Ticks, TimeSpan.TicksPerSecond);

    public Int64 ToUnixTimeMilliseconds() => FloorDivide(__utcTicks - DateTime.UnixEpoch.Ticks, TimeSpan.TicksPerMillisecond);

    private static Int64 FloorDivide(Int64 value, Int64 divisor)
    {
        Int64 q = value / divisor;
        return (value % divisor != 0 && value < 0) ? q - 1 : q;
    }

    public static DateTimeOffset FromUnixTimeSeconds(Int64 seconds) => new DateTimeOffset(new DateTime(DateTime.UnixEpoch.Ticks + seconds * TimeSpan.TicksPerSecond), TimeSpan.Zero);

    public static DateTimeOffset FromUnixTimeMilliseconds(Int64 milliseconds) => new DateTimeOffset(new DateTime(DateTime.UnixEpoch.Ticks + milliseconds * TimeSpan.TicksPerMillisecond), TimeSpan.Zero);

    // ---- Arithmetic (the offset is kept)

    public DateTimeOffset Add(TimeSpan value) => new DateTimeOffset(DateTime.Add(value), Offset);

    public DateTimeOffset Subtract(TimeSpan value) => new DateTimeOffset(DateTime.Subtract(value), Offset);

    public TimeSpan Subtract(DateTimeOffset value) => new TimeSpan(__utcTicks - value.__utcTicks);

    public DateTimeOffset AddTicks(Int64 value) => new DateTimeOffset(DateTime.AddTicks(value), Offset);

    public DateTimeOffset AddDays(Double value) => new DateTimeOffset(DateTime.AddDays(value), Offset);

    public DateTimeOffset AddHours(Double value) => new DateTimeOffset(DateTime.AddHours(value), Offset);

    public DateTimeOffset AddMinutes(Double value) => new DateTimeOffset(DateTime.AddMinutes(value), Offset);

    public DateTimeOffset AddSeconds(Double value) => new DateTimeOffset(DateTime.AddSeconds(value), Offset);

    public DateTimeOffset AddMilliseconds(Double value) => new DateTimeOffset(DateTime.AddMilliseconds(value), Offset);

    public DateTimeOffset AddMonths(Int32 months) => new DateTimeOffset(DateTime.AddMonths(months), Offset);

    public DateTimeOffset AddYears(Int32 years) => new DateTimeOffset(DateTime.AddYears(years), Offset);

    public static DateTimeOffset operator +(DateTimeOffset left, TimeSpan right) => left.Add(right);

    public static DateTimeOffset operator -(DateTimeOffset left, TimeSpan right) => left.Subtract(right);

    public static TimeSpan operator -(DateTimeOffset left, DateTimeOffset right) => left.Subtract(right);

    // ---- The comparison: by the instant

    public Int32 CompareTo(DateTimeOffset other) => __utcTicks < other.__utcTicks ? -1 : (__utcTicks > other.__utcTicks ? 1 : 0);

    public Boolean Equals(DateTimeOffset other) => __utcTicks == other.__utcTicks;

    // The same instant and the same offset.
    public Boolean EqualsExact(DateTimeOffset other) => __utcTicks == other.__utcTicks && __offsetMinutes == other.__offsetMinutes;

    public Boolean Equals(Object? obj) => obj is DateTimeOffset && __utcTicks == ((DateTimeOffset)obj).__utcTicks;

    public Int32 GetHashCode() => __utcTicks.GetHashCode();

    public static Boolean operator ==(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks == right.__utcTicks;

    public static Boolean operator !=(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks != right.__utcTicks;

    public static Boolean operator <(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks < right.__utcTicks;

    public static Boolean operator >(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks > right.__utcTicks;

    public static Boolean operator <=(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks <= right.__utcTicks;

    public static Boolean operator >=(DateTimeOffset left, DateTimeOffset right) => left.__utcTicks >= right.__utcTicks;

    public static implicit operator DateTimeOffset(DateTime dateTime) => new DateTimeOffset(dateTime, TimeSpan.Zero);

    // ---- The text

    // MM/dd/yyyy HH:mm:ss +00:00
    public String ToString() => ToString("G");

    // The letters: G (MM/dd/yyyy HH:mm:ss +hh:mm), O (yyyy-MM-ddTHH:mm:ss.fffffff+hh:mm), s, u (the time UTC, with Z), R, and the others of DateTime; the patterns
    // (z, zz, zzz and K are the offset).
    public String ToString(String? format) => ToString(format, null);

    // G and g are the date and the time of the provider (or of the current culture) and the offset.
    public String ToString(String? format, IFormatProvider? provider)
    {
        String f = format == null || format.Length == 0 ? "G" : format;
        DateTime wall = DateTime;
        Globalization.DateTimeFormatInfo info = Globalization.DateTimeFormatInfo.GetInstance(provider);

        if (f == "O" || f == "o")
            f = "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffffzzz";
        else if (f == "G")
            f = info.ShortDatePattern + " " + info.LongTimePattern + " zzz";
        else if (f == "g")
            f = info.ShortDatePattern + " " + info.ShortTimePattern + " zzz";
        else if (f == "u" || f == "R" || f == "r")
            wall = UtcDateTime;
        else if (f == "s")
            f = "yyyy'-'MM'-'dd'T'HH':'mm':'ss";

        if (f == "u" || f == "R" || f == "r")
            return wall.ToString(f, provider);

        return Globalization.DateTimeFormat.Format(f, wall.Year, wall.Month, wall.Day, (Int32)wall.DayOfWeek, wall.Hour, wall.Minute, wall.Second,
                                                   wall.Ticks % TimeSpan.TicksPerSecond, true, __offsetMinutes, info);
    }

    public static DateTimeOffset Parse(String text)
    {
        DateTimeOffset result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static DateTimeOffset Parse(String text, IFormatProvider? provider)
    {
        DateTimeOffset result;
        if (!TryParse(text, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out DateTimeOffset result) => TryParse(text, null, out result);

    // A text that has an offset ("2024-05-01T12:00:00+02:00", "2024-05-01 12:00:00 -05:00", "...Z") keeps it; a text that has none has the offset zero.
    // The date and the time of the provider (or of the current culture) can come before the offset too ("01.05.2024 12:00:00 +02:00").
    public static Boolean TryParse(String? text, IFormatProvider? provider, out DateTimeOffset result)
    {
        result = MinValue;
        if (text == null)
            return false;

        String t = text.Trim();

        Globalization.DateTimeFormatInfo info = Globalization.DateTimeFormatInfo.GetInstance(provider);
        String longTime = Globalization.DateTimeFormat.Lenient(info.LongTimePattern), shortTime = Globalization.DateTimeFormat.Lenient(info.ShortTimePattern);
        String shortDate = Globalization.DateTimeFormat.Lenient(info.ShortDatePattern);

        String[] patterns = new String[]
        {
            "yyyy-M-d'T'H:mm:ss.FFFFFFFK", "yyyy-M-d'T'H:mm:ssK", "yyyy-M-d'T'H:mmK", "yyyy-M-d H:mm:ss.FFFFFFF K", "yyyy-M-d H:mm:ss K", "yyyy-M-d H:mm K",
            "M'/'d'/'yyyy H:mm:ss K", "M'/'d'/'yyyy H:mm K", "ddd, dd MMM yyyy HH':'mm':'ss' GMT'",
            shortDate + " " + longTime + " K", shortDate + " " + shortTime + " K"
        };

        for (Int32 k = 0; k < patterns.Length; k++)
        {
            Globalization.DateTimeParts parts = new Globalization.DateTimeParts();
            if (Globalization.DateTimeFormat.TryParse(t, patterns[k], parts, info) && Globalization.DateTimeFormat.Valid(parts))
            {
                TimeSpan offset = TimeSpan.FromMinutes(parts.OffsetMinutes);
                if (offset.Ticks < -14L * TimeSpan.TicksPerHour || offset.Ticks > 14L * TimeSpan.TicksPerHour)
                    return false;

                DateTime wall = new DateTime(parts.Year, parts.Month, parts.Day, parts.Hour, parts.Minute, parts.Second).AddTicks(parts.Fraction);
                result = new DateTimeOffset(wall, offset);
                return true;
            }
        }

        // Without an offset: the patterns of DateTime, the offset is zero.
        DateTime plain;
        if (DateTime.TryParse(t, provider, out plain))
        {
            result = new DateTimeOffset(plain, TimeSpan.Zero);
            return true;
        }

        return false;
    }

    public static DateTimeOffset ParseExact(String text, String format, IFormatProvider? provider)
    {
        DateTimeOffset result;
        if (!TryParseExact(text, format, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParseExact(String? text, String format, IFormatProvider? provider, out DateTimeOffset result)
    {
        result = MinValue;
        if (text == null || format == null)
            return false;

        Globalization.DateTimeParts parts = new Globalization.DateTimeParts();
        if (!Globalization.DateTimeFormat.TryParse(text, format, parts, Globalization.DateTimeFormatInfo.GetInstance(provider))
                || !Globalization.DateTimeFormat.Valid(parts))
            return false;

        DateTime wall = new DateTime(parts.Year, parts.Month, parts.Day, parts.Hour, parts.Minute, parts.Second).AddTicks(parts.Fraction);
        result = new DateTimeOffset(wall, TimeSpan.FromMinutes(parts.OffsetMinutes));
        return true;
    }
}

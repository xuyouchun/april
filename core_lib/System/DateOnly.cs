/*
 *  System.dll
 *
 *  DateOnly and TimeOnly: a date without a time, and a time of the day without a date (the calendar and the clock of DateTime).
 */

////////// ////////// ////////// ////////// //////////

// A date: the year, the month and the day (0001-01-01 to 9999-12-31), kept as the number of the days since 0001-01-01.
public struct DateOnly : IComparable<DateOnly>, IEquatable<DateOnly>, IEquality, IStringable, IFormattable, Numerics.IComparisonOperators<DateOnly, DateOnly, Boolean>
{
    public DateOnly(Int32 year, Int32 month, Int32 day)
    {
        __days = (Int32)(new DateTime(year, month, day).Ticks / TimeSpan.TicksPerDay);
    }

    private DateOnly(Int32 days, Boolean raw)
    {
        __days = days;
    }

    public static DateOnly MinValue => new DateOnly(0, true);

    public static DateOnly MaxValue => new DateOnly(3652058, true);

    // The date of the number of the days since 0001-01-01.
    public static DateOnly FromDayNumber(Int32 dayNumber)
    {
        if (dayNumber < 0 || dayNumber > 3652058)
            throw new OutOfRangeException();

        return new DateOnly(dayNumber, true);
    }

    public static DateOnly FromDateTime(DateTime value) => new DateOnly((Int32)(value.Ticks / TimeSpan.TicksPerDay), true);

    // The date of the clock of the system, UTC.
    public static DateOnly Today => FromDateTime(DateTime.UtcNow);

    public Int32 DayNumber => __days;

    public Int32 Year => ToDateTime(TimeOnly.MinValue).Year;

    public Int32 Month => ToDateTime(TimeOnly.MinValue).Month;

    public Int32 Day => ToDateTime(TimeOnly.MinValue).Day;

    public Int32 DayOfYear => ToDateTime(TimeOnly.MinValue).DayOfYear;

    public DayOfWeek DayOfWeek => (DayOfWeek)((__days + 1) % 7);

    public DateTime ToDateTime(TimeOnly time) => new DateTime((Int64)__days * TimeSpan.TicksPerDay + time.Ticks);

    public DateOnly AddDays(Int32 value) => FromDayNumber(checked((Int32)(__days + value)));

    public DateOnly AddMonths(Int32 value) => FromDateTime(ToDateTime(TimeOnly.MinValue).AddMonths(value));

    public DateOnly AddYears(Int32 value) => FromDateTime(ToDateTime(TimeOnly.MinValue).AddYears(value));

    public Int32 CompareTo(DateOnly other) => __days < other.__days? -1 : (__days > other.__days? 1 : 0);

    public Boolean Equals(DateOnly other) => __days == other.__days;

    public Boolean Equals(Object? obj) => obj is DateOnly && __days == ((DateOnly)obj).__days;

    public Int32 GetHashCode() => __days;

    public static Boolean operator ==(DateOnly left, DateOnly right) => left.__days == right.__days;

    public static Boolean operator !=(DateOnly left, DateOnly right) => left.__days != right.__days;

    public static Boolean operator <(DateOnly left, DateOnly right) => left.__days < right.__days;

    public static Boolean operator >(DateOnly left, DateOnly right) => left.__days > right.__days;

    public static Boolean operator <=(DateOnly left, DateOnly right) => left.__days <= right.__days;

    public static Boolean operator >=(DateOnly left, DateOnly right) => left.__days >= right.__days;

    // MM/dd/yyyy; or the format (d, D, M, Y, s, O, or a pattern of the date).
    public String ToString() => ToString("d");

    public String ToString(String? format) => ToString(format, null);

    // The names and the patterns are the ones of the provider (or of the current culture).
    public String ToString(String? format, IFormatProvider? provider)
    {
        DateTime t = ToDateTime(TimeOnly.MinValue);
        String f = format == null || format.Length == 0? "d" : format;

        if (f == "O" || f == "o" || f == "s")
            f = "yyyy'-'MM'-'dd";

        return Globalization.DateTimeFormat.Format(f, t.Year, t.Month, t.Day, (Int32)t.DayOfWeek, 0, 0, 0, 0, Globalization.DateTimeFormatInfo.GetInstance(provider));
    }

    public static DateOnly Parse(String text)
    {
        DateOnly result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static DateOnly Parse(String text, IFormatProvider? provider)
    {
        DateOnly result;
        if (!TryParse(text, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out DateOnly result) => TryParse(text, null, out result);

    // The short and the long date of the provider (or of the current culture), then M/d/yyyy, yyyy-M-d, d MMMM yyyy and MMMM d, yyyy.
    public static Boolean TryParse(String? text, IFormatProvider? provider, out DateOnly result)
    {
        result = MinValue;
        if (text == null)
            return false;

        Globalization.DateTimeFormatInfo info = Globalization.DateTimeFormatInfo.GetInstance(provider);
        String[] patterns = new String[] { Globalization.DateTimeFormat.Lenient(info.ShortDatePattern), Globalization.DateTimeFormat.Lenient(info.LongDatePattern),
                                           "M'/'d'/'yyyy", "yyyy-M-d", "dddd, dd MMMM yyyy", "d MMMM yyyy", "MMMM d, yyyy" };
        for (Int32 k = 0; k < patterns.Length; k++)
        {
            if (TryParseExact(text.Trim(), patterns[k], info, out result))
                return true;
        }

        return false;
    }

    public static DateOnly ParseExact(String text, String format)
    {
        DateOnly result;
        if (!TryParseExact(text, format, out result))
            throw new FormatException();

        return result;
    }

    public static DateOnly ParseExact(String text, String format, IFormatProvider? provider)
    {
        DateOnly result;
        if (!TryParseExact(text, format, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParseExact(String? text, String format, out DateOnly result) => TryParseExact(text, format, null, out result);

    public static Boolean TryParseExact(String? text, String format, IFormatProvider? provider, out DateOnly result)
    {
        result = MinValue;
        if (text == null)
            return false;

        Globalization.DateTimeParts parts = new Globalization.DateTimeParts();
        if (!Globalization.DateTimeFormat.TryParse(text, format, parts, Globalization.DateTimeFormatInfo.GetInstance(provider))
                || !Globalization.DateTimeFormat.Valid(parts))
            return false;

        result = new DateOnly(parts.Year, parts.Month, parts.Day);
        return true;
    }

    private Int32 __days;
}

////////// ////////// ////////// ////////// //////////

// A time of the day, from 00:00:00 to 23:59:59.9999999, in ticks of 100 nanoseconds. Adding wraps around the day.
public struct TimeOnly : IComparable<TimeOnly>, IEquatable<TimeOnly>, IEquality, IStringable, IFormattable, Numerics.IComparisonOperators<TimeOnly, TimeOnly, Boolean>
{
    public TimeOnly(Int32 hour, Int32 minute)
    {
        __ticks = __TicksOf(hour, minute, 0, 0);
    }

    public TimeOnly(Int32 hour, Int32 minute, Int32 second)
    {
        __ticks = __TicksOf(hour, minute, second, 0);
    }

    public TimeOnly(Int32 hour, Int32 minute, Int32 second, Int32 millisecond)
    {
        __ticks = __TicksOf(hour, minute, second, millisecond);
    }

    public TimeOnly(Int64 ticks)
    {
        if (ticks < 0 || ticks >= TimeSpan.TicksPerDay)
            throw new OutOfRangeException();

        __ticks = ticks;
    }

    public static TimeOnly MinValue => new TimeOnly(0);

    public static TimeOnly MaxValue => new TimeOnly(TimeSpan.TicksPerDay - 1);

    public static TimeOnly FromTimeSpan(TimeSpan value) => new TimeOnly(value.Ticks);

    public static TimeOnly FromDateTime(DateTime value) => new TimeOnly(value.Ticks % TimeSpan.TicksPerDay);

    private static Int64 __TicksOf(Int32 hour, Int32 minute, Int32 second, Int32 millisecond)
    {
        if (hour < 0 || hour > 23 || minute < 0 || minute > 59 || second < 0 || second > 59 || millisecond < 0 || millisecond > 999)
            throw new OutOfRangeException();

        return ((Int64)hour * 3600 + (Int64)minute * 60 + (Int64)second) * TimeSpan.TicksPerSecond + (Int64)millisecond * TimeSpan.TicksPerMillisecond;
    }

    public Int64 Ticks => __ticks;

    public Int32 Hour => (Int32)(__ticks / TimeSpan.TicksPerHour);

    public Int32 Minute => (Int32)((__ticks / TimeSpan.TicksPerMinute) % 60);

    public Int32 Second => (Int32)((__ticks / TimeSpan.TicksPerSecond) % 60);

    public Int32 Millisecond => (Int32)((__ticks / TimeSpan.TicksPerMillisecond) % 1000);

    public TimeSpan ToTimeSpan() => new TimeSpan(__ticks);

    // The time after the interval (it goes around the day).
    public TimeOnly Add(TimeSpan value)
    {
        Int64 t = (__ticks + value.Ticks) % TimeSpan.TicksPerDay;
        return new TimeOnly(t < 0? t + TimeSpan.TicksPerDay : t);
    }

    public TimeOnly AddHours(Double value) => Add(TimeSpan.FromHours(value));

    public TimeOnly AddMinutes(Double value) => Add(TimeSpan.FromMinutes(value));

    // Whether the time is from start (included) to end (not included); when end is before start the range goes through midnight.
    public Boolean IsBetween(TimeOnly start, TimeOnly end)
        => start.__ticks <= end.__ticks? (__ticks >= start.__ticks && __ticks < end.__ticks) : (__ticks >= start.__ticks || __ticks < end.__ticks);

    public Int32 CompareTo(TimeOnly other) => __ticks < other.__ticks? -1 : (__ticks > other.__ticks? 1 : 0);

    public Boolean Equals(TimeOnly other) => __ticks == other.__ticks;

    public Boolean Equals(Object? obj) => obj is TimeOnly && __ticks == ((TimeOnly)obj).__ticks;

    public Int32 GetHashCode() => __ticks.GetHashCode();

    public static Boolean operator ==(TimeOnly left, TimeOnly right) => left.__ticks == right.__ticks;

    public static Boolean operator !=(TimeOnly left, TimeOnly right) => left.__ticks != right.__ticks;

    public static Boolean operator <(TimeOnly left, TimeOnly right) => left.__ticks < right.__ticks;

    public static Boolean operator >(TimeOnly left, TimeOnly right) => left.__ticks > right.__ticks;

    public static Boolean operator <=(TimeOnly left, TimeOnly right) => left.__ticks <= right.__ticks;

    public static Boolean operator >=(TimeOnly left, TimeOnly right) => left.__ticks >= right.__ticks;

    // The difference of two times of the day (from the second to the first, forward through midnight when needed).
    public static TimeSpan operator -(TimeOnly left, TimeOnly right)
    {
        Int64 d = left.__ticks - right.__ticks;
        return new TimeSpan(d < 0? d + TimeSpan.TicksPerDay : d);
    }

    // HH:mm:ss; or the format (t HH:mm, T HH:mm:ss, O, s, or a pattern of the time).
    public String ToString() => ToString("T");

    public String ToString(String? format) => ToString(format, null);

    // The names and the patterns are the ones of the provider (or of the current culture).
    public String ToString(String? format, IFormatProvider? provider)
    {
        String f = format == null || format.Length == 0? "T" : format;

        if (f == "O" || f == "o")
            f = "HH':'mm':'ss'.'fffffff";

        return Globalization.DateTimeFormat.Format(f, 1, 1, 1, 1, Hour, Minute, Second, __ticks % TimeSpan.TicksPerSecond,
                                                   Globalization.DateTimeFormatInfo.GetInstance(provider));
    }

    public static TimeOnly Parse(String text)
    {
        TimeOnly result;
        if (!TryParse(text, out result))
            throw new FormatException();

        return result;
    }

    public static TimeOnly Parse(String text, IFormatProvider? provider)
    {
        TimeOnly result;
        if (!TryParse(text, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParse(String? text, out TimeOnly result) => TryParse(text, null, out result);

    // The long and the short time of the provider (or of the current culture), then H:mm:ss.FFFFFFF, H:mm:ss, H:mm, h:mm:ss tt and h:mm tt.
    public static Boolean TryParse(String? text, IFormatProvider? provider, out TimeOnly result)
    {
        result = MinValue;
        if (text == null)
            return false;

        Globalization.DateTimeFormatInfo info = Globalization.DateTimeFormatInfo.GetInstance(provider);
        String[] patterns = new String[] { Globalization.DateTimeFormat.Lenient(info.LongTimePattern), Globalization.DateTimeFormat.Lenient(info.ShortTimePattern),
                                           "H:mm:ss.FFFFFFF", "H:mm:ss", "H:mm", "h:mm:ss tt", "h:mm tt" };
        for (Int32 k = 0; k < patterns.Length; k++)
        {
            if (TryParseExact(text.Trim(), patterns[k], info, out result))
                return true;
        }

        return false;
    }

    public static TimeOnly ParseExact(String text, String format)
    {
        TimeOnly result;
        if (!TryParseExact(text, format, out result))
            throw new FormatException();

        return result;
    }

    public static TimeOnly ParseExact(String text, String format, IFormatProvider? provider)
    {
        TimeOnly result;
        if (!TryParseExact(text, format, provider, out result))
            throw new FormatException();

        return result;
    }

    public static Boolean TryParseExact(String? text, String format, out TimeOnly result) => TryParseExact(text, format, null, out result);

    public static Boolean TryParseExact(String? text, String format, IFormatProvider? provider, out TimeOnly result)
    {
        result = MinValue;
        if (text == null)
            return false;

        Globalization.DateTimeParts parts = new Globalization.DateTimeParts();
        if (!Globalization.DateTimeFormat.TryParse(text, format, parts, Globalization.DateTimeFormatInfo.GetInstance(provider))
                || !Globalization.DateTimeFormat.Valid(parts))
            return false;

        result = new TimeOnly(__TicksOf(parts.Hour, parts.Minute, parts.Second, 0) + parts.Fraction);
        return true;
    }

    private Int64 __ticks;
}

////////// ////////// ////////// ////////// //////////



/*
 *  System.dll
 *
 *  TimeZoneInfo: the time zones of the IANA database (the rules and the history of each zone: the changes of the offset and of the daylight saving
 *  time since the beginning, and the rule of the years after the last change), the names of the zones of Windows, and the zone of the system.
 *
 *  A DateTime has no kind here (it is a point of the calendar): the methods say what they take. GetUtcOffset, IsDaylightSavingTime and
 *  ConvertTimeFromUtc take a time that is UTC; ConvertTimeToUtc, IsInvalidTime, IsAmbiguousTime take a time of the zone.
 *
 *  The data is the resource System.Globalization.tzdata.bin (made by tools/gen_tzdata.py): the files TZif (RFC 8536) of the zones, in one stream of deflate,
 *  read when the first zone is asked for.
 */

using Collections;
using IO.Compression;
using Text;

////////// ////////// ////////// ////////// //////////

public class TimeZoneNotFoundException : Exception
{
    public TimeZoneNotFoundException() : base("The time zone is not found.")
    {
    }

    public TimeZoneNotFoundException(String message) : base(message)
    {
    }
}

public class InvalidTimeZoneException : Exception
{
    public InvalidTimeZoneException(String message) : base(message)
    {
    }
}

////////// ////////// ////////// ////////// //////////

// The rule of a year that a POSIX string of time zone has (RFC 8536, 3.3): "EST5EDT,M3.2.0,M11.1.0", "<+03>-3", "CET-1CEST,M3.5.0,M10.5.0/3".
internal class PosixRule
{
    public String StandardName = "";
    public Int32 StandardOffset;          // Seconds east of UTC.
    public String DaylightName = "";
    public Int32 DaylightOffset;
    public Boolean HasDaylight;

    // The dates: the kind (0: Mm.w.d, 1: Jn (1 to 365, no 29 February), 2: n (0 to 365)), the numbers, and the time of the day in seconds.
    public Int32 StartKind, StartMonth, StartWeek, StartDay, StartTime = 7200;
    public Int32 EndKind, EndMonth, EndWeek, EndDay, EndTime = 7200;

    public static PosixRule? Parse(String text)
    {
        PosixRule rule = new PosixRule();
        Int32 at = 0;

        String name = __Name(text, ref at);
        if (name.Length == 0)
            return null;

        rule.StandardName = name;

        Int32 seconds;
        if (!__Offset(text, ref at, out seconds))
            return null;

        rule.StandardOffset = -seconds;

        if (at >= text.Length)
            return rule;

        String dst = __Name(text, ref at);
        if (dst.Length == 0)
            return null;

        rule.DaylightName = dst;
        rule.HasDaylight = true;
        rule.DaylightOffset = rule.StandardOffset + 3600;

        if (at < text.Length && text[at] != ',')
        {
            if (!__Offset(text, ref at, out seconds))
                return null;

            rule.DaylightOffset = -seconds;
        }

        if (at >= text.Length)
        {
            // No rule: the one of the United States.
            rule.StartKind = 0;
            rule.StartMonth = 3;
            rule.StartWeek = 2;
            rule.StartDay = 0;
            rule.EndKind = 0;
            rule.EndMonth = 11;
            rule.EndWeek = 1;
            rule.EndDay = 0;
            return rule;
        }

        if (text[at] != ',')
            return null;

        at++;

        Int32 kind, month, week, day, time;

        if (!__Date(text, ref at, out kind, out month, out week, out day, out time))
            return null;

        rule.StartKind = kind;
        rule.StartMonth = month;
        rule.StartWeek = week;
        rule.StartDay = day;
        rule.StartTime = time;

        if (at >= text.Length || text[at] != ',')
            return null;

        at++;

        if (!__Date(text, ref at, out kind, out month, out week, out day, out time))
            return null;

        rule.EndKind = kind;
        rule.EndMonth = month;
        rule.EndWeek = week;
        rule.EndDay = day;
        rule.EndTime = time;

        return rule;
    }

    private static String __Name(String text, ref Int32 at)
    {
        if (at < text.Length && text[at] == '<')
        {
            Int32 end = text.IndexOf('>', at);
            if (end < 0)
                return "";

            String quoted = text.Substring(at + 1, end - at - 1);
            at = end + 1;
            return quoted;
        }

        Int32 start = at;
        while (at < text.Length && ((text[at] >= 'A' && text[at] <= 'Z') || (text[at] >= 'a' && text[at] <= 'z')))
            at++;

        return text.Substring(start, at - start);
    }

    // [+-]hh[:mm[:ss]] as seconds.
    private static Boolean __Offset(String text, ref Int32 at, out Int32 seconds)
    {
        seconds = 0;
        Int32 sign = 1;

        if (at < text.Length && (text[at] == '+' || text[at] == '-'))
        {
            sign = text[at] == '-' ? -1 : 1;
            at++;
        }

        Int32 hours;
        if (!__Number(text, ref at, out hours))
            return false;

        Int32 minutes = 0, secs = 0;

        if (at < text.Length && text[at] == ':')
        {
            at++;
            if (!__Number(text, ref at, out minutes))
                return false;

            if (at < text.Length && text[at] == ':')
            {
                at++;
                if (!__Number(text, ref at, out secs))
                    return false;
            }
        }

        seconds = sign * (hours * 3600 + minutes * 60 + secs);
        return true;
    }

    private static Boolean __Number(String text, ref Int32 at, out Int32 value)
    {
        value = 0;
        Int32 start = at;

        while (at < text.Length && text[at] >= '0' && text[at] <= '9')
        {
            value = value * 10 + (text[at] - '0');
            at++;
        }

        return at > start;
    }

    private static Boolean __Date(String text, ref Int32 at, out Int32 kind, out Int32 month, out Int32 week, out Int32 day, out Int32 time)
    {
        kind = 0;
        month = 0;
        week = 0;
        day = 0;
        time = 7200;

        if (at >= text.Length)
            return false;

        if (text[at] == 'M')
        {
            at++;
            kind = 0;

            if (!__Number(text, ref at, out month) || at >= text.Length || text[at] != '.')
                return false;

            at++;
            if (!__Number(text, ref at, out week) || at >= text.Length || text[at] != '.')
                return false;

            at++;
            if (!__Number(text, ref at, out day))
                return false;
        }
        else if (text[at] == 'J')
        {
            at++;
            kind = 1;

            if (!__Number(text, ref at, out day))
                return false;
        }
        else
        {
            kind = 2;

            if (!__Number(text, ref at, out day))
                return false;
        }

        if (at < text.Length && text[at] == '/')
        {
            at++;
            if (!__Offset(text, ref at, out time))
                return false;
        }

        return true;
    }

    // The seconds since 1970 (UTC) of the day of the rule in the year, at its time of the day, in the time of the zone that the rule says
    // (the offset is what is taken from the local time to make it UTC).
    private static Int64 __Moment(Int32 year, Int32 kind, Int32 month, Int32 week, Int32 day, Int32 time, Int32 offset)
    {
        Int64 days;

        if (kind == 0)
        {
            Int64 first = TimeZoneInfo.DaysFromCivil(year, month, 1);
            Int32 weekdayOfFirst = (Int32)((first + 4) % 7);
            if (weekdayOfFirst < 0)
                weekdayOfFirst += 7;

            Int32 offsetDays = (day - weekdayOfFirst + 7) % 7;
            Int32 dayOfMonth = 1 + offsetDays + (week - 1) * 7;

            // The week 5 is the last one: if it is not in the month, the week before.
            Int32 length = DateTime.DaysInMonth(year, month);
            while (dayOfMonth > length)
                dayOfMonth -= 7;

            days = first + dayOfMonth - 1;
        }
        else if (kind == 1)
        {
            // J1 to J365: the 29 February is not counted.
            Int64 start = TimeZoneInfo.DaysFromCivil(year, 1, 1);
            days = start + day - 1;
            if (DateTime.IsLeapYear(year) && day >= 60)
                days++;
        }
        else
        {
            days = TimeZoneInfo.DaysFromCivil(year, 1, 1) + day;
        }

        return days * 86400 + time - offset;
    }

    // The offset at the instant (seconds since 1970, UTC): the isDst tells if the daylight saving time is on.
    public Int32 OffsetAt(Int64 utc, out Boolean isDst)
    {
        isDst = false;

        if (!HasDaylight)
            return StandardOffset;

        Int32 year = TimeZoneInfo.YearOf(utc + StandardOffset);

        Int64 start = __Moment(year, StartKind, StartMonth, StartWeek, StartDay, StartTime, StandardOffset);
        Int64 end = __Moment(year, EndKind, EndMonth, EndWeek, EndDay, EndTime, DaylightOffset);

        Boolean dst;
        if (start < end)
            dst = utc >= start && utc < end;
        else
            dst = utc >= start || utc < end;

        isDst = dst;
        return dst ? DaylightOffset : StandardOffset;
    }
}

////////// ////////// ////////// ////////// //////////

// The transitions of one zone: read from a TZif file.
internal class ZoneData
{
    public Int64[] Times = new Int64[0];       // Seconds since 1970 (UTC) where the type changes.
    public Int32[] Types = new Int32[0];       // The type that starts at each time.
    public Int32[] Offsets = new Int32[0];     // The offset of each type (seconds east of UTC).
    public Boolean[] IsDst = new Boolean[0];
    public String[] Abbreviations = new String[0];
    public PosixRule? Rule;

    public static ZoneData Parse(UInt8[] data)
    {
        if (data.Length < 44 || data[0] != 84 || data[1] != 90 || data[2] != 105 || data[3] != 102)
            throw new InvalidTimeZoneException("The data of the time zone is not valid.");

        Int32 version = data[4] == 0 ? 1 : (Int32)data[4] - 48;
        Int32 at = 0;

        // The first block is the one of 32 bits: it is skipped when there is the second one.
        Int32 isUtc = __Int(data, 20), isStd = __Int(data, 24), leaps = __Int(data, 28), count = __Int(data, 32), types = __Int(data, 36), chars = __Int(data, 40);
        Int32 timeSize = 4;

        if (version >= 2)
        {
            at = 44 + count * 4 + count + types * 6 + chars + leaps * 8 + isStd + isUtc;
            isUtc = __Int(data, at + 20);
            isStd = __Int(data, at + 24);
            leaps = __Int(data, at + 28);
            count = __Int(data, at + 32);
            types = __Int(data, at + 36);
            chars = __Int(data, at + 40);
            timeSize = 8;
        }

        Int32 p = at + 44;

        ZoneData zone = new ZoneData();
        zone.Times = new Int64[count];
        zone.Types = new Int32[count];

        for (Int32 i = 0; i < count; i++)
        {
            zone.Times[i] = timeSize == 8 ? __Long(data, p) : (Int64)__Int(data, p);
            p += timeSize;
        }

        for (Int32 i = 0; i < count; i++)
        {
            zone.Types[i] = data[p];
            p++;
        }

        zone.Offsets = new Int32[types];
        zone.IsDst = new Boolean[types];
        Int32[] abbreviationIndex = new Int32[types];

        for (Int32 i = 0; i < types; i++)
        {
            zone.Offsets[i] = __Int(data, p);
            zone.IsDst[i] = data[p + 4] != 0;
            abbreviationIndex[i] = data[p + 5];
            p += 6;
        }

        zone.Abbreviations = new String[types];
        for (Int32 i = 0; i < types; i++)
        {
            Int32 start = p + abbreviationIndex[i];
            Int32 end = start;
            while (end < p + chars && data[end] != 0)
                end++;

            zone.Abbreviations[i] = Encoding.UTF8.GetString(data, start, end - start);
        }

        p += chars + leaps * (timeSize + 4) + isStd + isUtc;

        // The footer: the rule of the years after the last transition.
        if (version >= 2 && p < data.Length && data[p] == '\n')
        {
            Int32 end = p + 1;
            while (end < data.Length && data[end] != '\n')
                end++;

            String footer = Encoding.UTF8.GetString(data, p + 1, end - p - 1);
            if (footer.Length > 0)
                zone.Rule = PosixRule.Parse(footer);
        }

        return zone;
    }

    private static Int32 __Int(UInt8[] data, Int32 at)
    {
        return (Int32)(((UInt32)data[at] << 24) | ((UInt32)data[at + 1] << 16) | ((UInt32)data[at + 2] << 8) | (UInt32)data[at + 3]);
    }

    private static Int64 __Long(UInt8[] data, Int32 at)
    {
        Int64 value = 0;
        for (Int32 k = 0; k < 8; k++)
            value = (value << 8) | (Int64)data[at + k];

        return value;
    }

    // The type that holds at the instant (seconds since 1970, UTC): -1 when the rule of the footer holds.
    private Int32 __TypeAt(Int64 utc)
    {
        if (Times.Length == 0)
            return Rule != null ? -1 : 0;

        if (utc < Times[0])
        {
            // Before the first transition: the first type that is not a daylight saving time.
            for (Int32 i = 0; i < IsDst.Length; i++)
            {
                if (!IsDst[i])
                    return i;
            }

            return 0;
        }

        Int32 low = 0, high = Times.Length - 1;
        while (low < high)
        {
            Int32 middle = (low + high + 1) / 2;
            if (Times[middle] <= utc)
                low = middle;
            else
                high = middle - 1;
        }

        if (low == Times.Length - 1 && Rule != null)
            return -1;

        return Types[low];
    }

    public Int32 OffsetAt(Int64 utc, out Boolean isDst)
    {
        Int32 type = __TypeAt(utc);

        if (type < 0)
            return Rule.OffsetAt(utc, out isDst);

        isDst = IsDst[type];
        return Offsets[type];
    }

    public String NameAt(Int64 utc)
    {
        Int32 type = __TypeAt(utc);

        if (type < 0)
        {
            Boolean isDst;
            Rule.OffsetAt(utc, out isDst);
            return isDst ? Rule.DaylightName : Rule.StandardName;
        }

        return Abbreviations[type];
    }
}

////////// ////////// ////////// ////////// //////////

// A time zone.
public class TimeZoneInfo : IStringable
{
    private String __id;
    private String __displayName;
    private ZoneData? __data;
    private TimeSpan __fixedOffset;
    private Boolean __isFixed;

    private static Dictionary<String, TimeZoneInfo>? __zones;
    private static Dictionary<String, String>? __windows;
    private static Dictionary<String, UInt8[]>? __files;
    private static List<String>? __names;
    private static TimeZoneInfo? __utc;
    private static TimeZoneInfo? __local;

    private TimeZoneInfo(String id, String displayName)
    {
        __id = id;
        __displayName = displayName;
    }

    // ---- The days of the calendar

    // The days from 1970-01-01 to the date (the civil calendar of the proleptic Gregorian one).
    internal static Int64 DaysFromCivil(Int32 year, Int32 month, Int32 day)
    {
        Int64 y = month <= 2 ? year - 1 : year;
        Int64 era = (y >= 0 ? y : y - 399) / 400;
        Int64 yoe = y - era * 400;
        Int64 doy = (153 * (month + (month > 2 ? -3 : 9)) + 2) / 5 + day - 1;
        Int64 doe = yoe * 365 + yoe / 4 - yoe / 100 + doy;
        return era * 146097 + doe - 719468;
    }

    // The year of a time in seconds since 1970.
    internal static Int32 YearOf(Int64 seconds)
    {
        Int64 days = seconds >= 0 ? seconds / 86400 : (seconds - 86399) / 86400;
        Int64 z = days + 719468;
        Int64 era = (z >= 0 ? z : z - 146096) / 146097;
        Int64 doe = z - era * 146097;
        Int64 yoe = (doe - doe / 1460 + doe / 36524 - doe / 146096) / 365;
        Int64 y = yoe + era * 400;
        Int64 doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
        Int64 mp = (5 * doy + 2) / 153;
        Int64 m = mp < 10 ? mp + 3 : mp - 9;
        return (Int32)(m <= 2 ? y + 1 : y);
    }

    // The seconds since 1970 of a DateTime (the ticks are those of its place in the calendar).
    private static Int64 __Seconds(DateTime value)
    {
        Int64 ticks = value.Ticks - DateTime.UnixEpoch.Ticks;

        // The whole seconds before the time (the division of a negative number goes to zero).
        if (ticks >= 0)
            return ticks / TimeSpan.TicksPerSecond;

        return -((-ticks + TimeSpan.TicksPerSecond - 1) / TimeSpan.TicksPerSecond);
    }

    private static DateTime __FromSeconds(Int64 seconds, Int64 extraTicks)
    {
        return new DateTime(DateTime.UnixEpoch.Ticks + seconds * TimeSpan.TicksPerSecond + extraTicks);
    }

    // ---- The data

    private static Void __LoadFiles()
    {
        if (__files != null)
            return;

        UInt8[] packed = Runtime.Resource.GetBytes("System.Globalization.tzdata.bin");
        UInt8[] data = Inflater.Inflate(packed);

        if (data.Length < 12 || data[0] != 84 || data[1] != 90 || data[2] != 68 || data[3] != 49)
            throw new InvalidTimeZoneException("The data of the time zones is not valid.");

        Dictionary<String, UInt8[]> files = new Dictionary<String, UInt8[]>();
        List<String> names = new List<String>();
        Int32 at = 4;
        Int32 count = __Read32(data, ref at);

        for (Int32 i = 0; i < count; i++)
        {
            Int32 nameLength = __Read32(data, ref at);
            String name = Encoding.UTF8.GetString(data, at, nameLength);
            at += nameLength;

            Int32 length = __Read32(data, ref at);
            UInt8[] file = new UInt8[length];
            IO.Bytes.Copy(data, at, file, 0, length);
            at += length;

            files[name] = file;
            names.Add(name);
        }

        Dictionary<String, String> windows = new Dictionary<String, String>();
        Int32 windowsCount = __Read32(data, ref at);

        for (Int32 i = 0; i < windowsCount; i++)
        {
            Int32 nameLength = __Read32(data, ref at);
            String name = Encoding.UTF8.GetString(data, at, nameLength);
            at += nameLength;

            Int32 zoneLength = __Read32(data, ref at);
            String zone = Encoding.UTF8.GetString(data, at, zoneLength);
            at += zoneLength;

            windows[name] = zone;
        }

        __windows = windows;
        __names = names;
        __zones = new Dictionary<String, TimeZoneInfo>();
        __files = files;
    }

    private static Int32 __Read32(UInt8[] data, ref Int32 at)
    {
        Int32 value = data[at] | (data[at + 1] << 8) | (data[at + 2] << 16) | (data[at + 3] << 24);
        at += 4;
        return value;
    }

    // ---- The zones

    public static TimeZoneInfo Utc
    {
        get
        {
            if (__utc == null)
            {
                TimeZoneInfo utc = new TimeZoneInfo("UTC", "(UTC) Coordinated Universal Time");
                utc.__isFixed = true;
                utc.__fixedOffset = TimeSpan.Zero;
                __utc = utc;
            }

            return __utc;
        }
    }

    // The zone of the system (UTC when it is not known).
    public static TimeZoneInfo Local
    {
        get
        {
            if (__local == null)
            {
                TimeZoneInfo found = Utc;

                try
                {
                    String id = Internal.Environment_TimeZone();
                    if (id != null && id.Length > 0)
                        found = FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }

                __local = found;
            }

            return __local;
        }
    }

    // The zone of an id of the IANA database ("Europe/Paris"), or the name of a zone of Windows ("Romance Standard Time"), or "UTC".
    public static TimeZoneInfo FindSystemTimeZoneById(String id)
    {
        TimeZoneInfo zone;
        if (!TryFindSystemTimeZoneById(id, out zone))
            throw new TimeZoneNotFoundException("The time zone '" + id + "' is not found.");

        return zone;
    }

    public static Boolean TryFindSystemTimeZoneById(String id, out TimeZoneInfo zone)
    {
        zone = null;

        if (id == null || id.Length == 0)
            return false;

        if (id == "UTC" || id == "Etc/UTC" || id == "UTC+00" || id == "Coordinated Universal Time")
        {
            zone = Utc;
            return true;
        }

        __LoadFiles();

        String name = id;
        if (!__files.ContainsKey(name))
        {
            String mapped;
            if (__windows.TryGetValue(id, out mapped))
                name = mapped;
            else
                return false;
        }

        TimeZoneInfo cached;
        if (__zones.TryGetValue(id, out cached))
        {
            zone = cached;
            return true;
        }

        TimeZoneInfo made = new TimeZoneInfo(id, "");
        made.__data = ZoneData.Parse(__files[name]);
        made.__displayName = made.__MakeDisplayName();
        __zones[id] = made;

        zone = made;
        return true;
    }

    // All the zones of the database (the names of Windows are not listed), by their ids.
    public static List<TimeZoneInfo> GetSystemTimeZones()
    {
        __LoadFiles();

        List<String> ids = new List<String>();
        for (Int32 i = 0; i < __names.Count; i++)
            ids.Add(__names[i]);

        ids.Sort();

        List<TimeZoneInfo> result = new List<TimeZoneInfo>();
        for (Int32 i = 0; i < ids.Count; i++)
            result.Add(FindSystemTimeZoneById(ids[i]));

        return result;
    }

    // A zone that has a fixed offset.
    public static TimeZoneInfo CreateCustomTimeZone(String id, TimeSpan baseUtcOffset, String? displayName, String? standardDisplayName)
    {
        TimeZoneInfo zone = new TimeZoneInfo(id, displayName == null ? id : displayName);
        zone.__isFixed = true;
        zone.__fixedOffset = baseUtcOffset;
        return zone;
    }

    // "(UTC+01:00) Europe/Paris"
    private String __MakeDisplayName()
    {
        TimeSpan offset = BaseUtcOffset;
        String sign = offset.Ticks < 0 ? "-" : "+";
        Int64 minutes = Math.Abs(offset.Ticks) / TimeSpan.TicksPerMinute;

        return "(UTC" + sign + (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00") + ") " + __id.Replace("_", " ");
    }

    // ---- The members

    public String Id => __id;

    public String DisplayName => __displayName;

    // The name of the standard time (the abbreviation of the database: "CET", "PST").
    public String StandardName
    {
        get
        {
            if (__isFixed)
                return __id;

            Int64 now = __Seconds(DateTime.UtcNow);
            if (__data.Rule != null)
                return __data.Rule.StandardName;

            for (Int32 i = __data.Times.Length - 1; i >= 0; i--)
            {
                if (!__data.IsDst[__data.Types[i]])
                    return __data.Abbreviations[__data.Types[i]];
            }

            return __id;
        }
    }

    public String DaylightName
    {
        get
        {
            if (__isFixed)
                return __id;

            if (__data.Rule != null && __data.Rule.HasDaylight)
                return __data.Rule.DaylightName;

            for (Int32 i = __data.Times.Length - 1; i >= 0; i--)
            {
                if (__data.IsDst[__data.Types[i]])
                    return __data.Abbreviations[__data.Types[i]];
            }

            return StandardName;
        }
    }

    // The offset of the standard time that the zone has now.
    public TimeSpan BaseUtcOffset
    {
        get
        {
            if (__isFixed)
                return __fixedOffset;

            if (__data.Rule != null)
                return TimeSpan.FromSeconds(__data.Rule.StandardOffset);

            for (Int32 i = __data.Times.Length - 1; i >= 0; i--)
            {
                if (!__data.IsDst[__data.Types[i]])
                    return TimeSpan.FromSeconds(__data.Offsets[__data.Types[i]]);
            }

            return TimeSpan.FromSeconds(__data.Offsets.Length > 0 ? __data.Offsets[0] : 0);
        }
    }

    public Boolean SupportsDaylightSavingTime
    {
        get
        {
            if (__isFixed)
                return false;

            if (__data.Rule != null)
                return __data.Rule.HasDaylight;

            // A zone that has no rule had the daylight saving time in its history: of the recent years.
            Int64 recent = __Seconds(DateTime.UtcNow) - 20L * 365 * 86400;
            for (Int32 i = 0; i < __data.Times.Length; i++)
            {
                if (__data.Times[i] >= recent && __data.IsDst[__data.Types[i]])
                    return true;
            }

            return false;
        }
    }

    // ---- The offsets

    // The offset of the zone at an instant that is UTC.
    public TimeSpan GetUtcOffset(DateTime utc)
    {
        if (__isFixed)
            return __fixedOffset;

        Boolean isDst;
        Int32 seconds = __data.OffsetAt(__Seconds(utc), out isDst);
        return TimeSpan.FromSeconds(seconds);
    }

    // Whether the daylight saving time is on at an instant that is UTC.
    public Boolean IsDaylightSavingTime(DateTime utc)
    {
        if (__isFixed)
            return false;

        Boolean isDst;
        __data.OffsetAt(__Seconds(utc), out isDst);
        return isDst;
    }

    // The abbreviation of the zone at an instant that is UTC ("CEST").
    public String GetAbbreviation(DateTime utc)
    {
        return __isFixed ? __id : __data.NameAt(__Seconds(utc));
    }

    // The offsets that a time of the zone can have: the times of the zone that are made twice (the clocks go back) have two.
    private List<TimeSpan> __Candidates(DateTime local)
    {
        List<TimeSpan> candidates = new List<TimeSpan>();

        if (__isFixed)
        {
            candidates.Add(__fixedOffset);
            return candidates;
        }

        Int64 localSeconds = __Seconds(local);

        // The offsets of the day before and the day after tell the ones around; each is good when the instant that it makes has that offset.
        Int32[] around = new Int32[] { -86400, 0, 86400 };
        for (Int32 i = 0; i < around.Length; i++)
        {
            Boolean isDst;
            Int32 offset = __data.OffsetAt(localSeconds + around[i] - 0, out isDst);

            // The offset at the instant of the guess (the local time taken as UTC, moved by the offset of the neighbors).
            Boolean other;
            Int32 check = __data.OffsetAt(localSeconds - offset, out other);

            if (check == offset)
            {
                TimeSpan span = TimeSpan.FromSeconds(offset);
                Boolean known = false;
                for (Int32 k = 0; k < candidates.Count; k++)
                    known = known || candidates[k] == span;

                if (!known)
                    candidates.Add(span);
            }
        }

        return candidates;
    }

    // Whether a time of the zone does not exist (the clocks go forward).
    public Boolean IsInvalidTime(DateTime local) => __Candidates(local).Count == 0;

    // Whether a time of the zone is made twice (the clocks go back).
    public Boolean IsAmbiguousTime(DateTime local) => __Candidates(local).Count > 1;

    public List<TimeSpan> GetAmbiguousTimeOffsets(DateTime local)
    {
        List<TimeSpan> offsets = __Candidates(local);
        if (offsets.Count < 2)
            throw new ArgumentException("The time is not ambiguous in the zone.");

        return offsets;
    }

    // The offset of a time of the zone (the standard one when it is made twice).
    public TimeSpan GetUtcOffsetOfLocal(DateTime local)
    {
        List<TimeSpan> offsets = __Candidates(local);

        if (offsets.Count == 0)
            return BaseUtcOffset;

        TimeSpan best = offsets[0];
        for (Int32 i = 1; i < offsets.Count; i++)
        {
            if (offsets[i] < best)
                best = offsets[i];
        }

        return best;
    }

    // ---- The conversions

    // The time of the zone at an instant that is UTC.
    public static DateTime ConvertTimeFromUtc(DateTime utc, TimeZoneInfo destinationTimeZone)
    {
        return utc + destinationTimeZone.GetUtcOffset(utc);
    }

    // The instant (UTC) of a time of the zone; ArgumentException when the time does not exist in the zone.
    public static DateTime ConvertTimeToUtc(DateTime local, TimeZoneInfo sourceTimeZone)
    {
        List<TimeSpan> offsets = sourceTimeZone.__Candidates(local);

        if (offsets.Count == 0)
            throw new ArgumentException("The time " + local.ToString() + " does not exist in the time zone " + sourceTimeZone.Id + ".");

        // A time that is made twice is the first one (the standard time: the least offset... the later instant).
        TimeSpan offset = offsets[0];
        for (Int32 i = 1; i < offsets.Count; i++)
        {
            if (offsets[i] < offset)
                offset = offsets[i];
        }

        return local - offset;
    }

    // The instant (UTC) of a time of the wall of the zone of the system; a time that does not exist there is taken as if the clocks had not gone forward.
    internal static DateTime ToUniversal(DateTime local)
    {
        TimeZoneInfo zone = Local;

        if (zone.IsInvalidTime(local))
            return local - zone.BaseUtcOffset;

        return ConvertTimeToUtc(local, zone);
    }

    public static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo sourceTimeZone, TimeZoneInfo destinationTimeZone)
    {
        return ConvertTimeFromUtc(ConvertTimeToUtc(dateTime, sourceTimeZone), destinationTimeZone);
    }

    public Boolean Equals(TimeZoneInfo? other) => other != null && other.__id == __id;

    public Boolean Equals(Object? obj) => obj is TimeZoneInfo && Equals((TimeZoneInfo)obj);

    public Int32 GetHashCode() => __id.GetHashCode();

    public String ToString() => __displayName;
}

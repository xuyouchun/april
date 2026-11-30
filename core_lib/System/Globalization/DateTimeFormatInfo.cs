/*
 *  System.dll
 *
 *  DateTimeFormatInfo: the names of the months and of the days, the words and the patterns that the text of a date and of a time has.
 */

using Collections;
using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

// The names and the patterns of the dates of a culture. InvariantInfo has the English names and the patterns MM/dd/yyyy and HH:mm:ss; the
// infos of the cultures (CultureInfo.GetCultureInfo("fr-FR").DateTimeFormat) and InvariantInfo are read only: Clone() makes an info that is
// changed, and it is given to the dates (t.ToString("D", info)). CurrentInfo is the info of the current culture (the invariant one unless
// the program sets an other).
public class DateTimeFormatInfo : IFormatProvider
{
    public DateTimeFormatInfo()
    {
        __monthNames = new String[] { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        __abbreviatedMonthNames = new String[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        __dayNames = new String[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        __abbreviatedDayNames = new String[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        __am = "AM";
        __pm = "PM";
        __dateSeparator = "/";
        __timeSeparator = ":";
        __shortDate = "MM/dd/yyyy";
        __longDate = "dddd, dd MMMM yyyy";
        __shortTime = "HH:mm";
        __longTime = "HH:mm:ss";
        __monthDay = "MMMM dd";
        __yearMonth = "yyyy MMMM";
        __firstDay = DayOfWeek.Sunday;
    }

    public static DateTimeFormatInfo InvariantInfo
    {
        get
        {
            if (__invariant == null)
            {
                DateTimeFormatInfo info = new DateTimeFormatInfo();
                info.__readOnly = true;
                __invariant = info;
            }

            return __invariant;
        }
    }

    // The info of the current culture: read only.
    public static DateTimeFormatInfo CurrentInfo => CultureInfo.CurrentCulture.DateTimeFormat;

    // The info of a provider: the provider is an info, or it gives one (GetFormat), or it is null (CurrentInfo).
    public static DateTimeFormatInfo GetInstance(IFormatProvider? provider)
    {
        if (provider == null)
            return CurrentInfo;

        DateTimeFormatInfo? info = provider as DateTimeFormatInfo;
        if (info != null)
            return info;

        info = provider.GetFormat(typeof(DateTimeFormatInfo)) as DateTimeFormatInfo;
        return info == null? CurrentInfo : info;
    }

    // The info of the record of a culture (see CultureData).
    internal static DateTimeFormatInfo FromRecord(Dictionary<String, String> record, Boolean readOnly)
    {
        DateTimeFormatInfo info = new DateTimeFormatInfo();

        info.__monthNames = __Names(record, "Months", info.__monthNames);
        info.__abbreviatedMonthNames = __Names(record, "MonthsShort", info.__abbreviatedMonthNames);
        info.__dayNames = __Names(record, "Days", info.__dayNames);
        info.__abbreviatedDayNames = __Names(record, "DaysShort", info.__abbreviatedDayNames);
        info.__am = CultureData.Value(record, "AM", "AM");
        info.__pm = CultureData.Value(record, "PM", "PM");
        info.__dateSeparator = CultureData.Value(record, "DateSeparator", "/");
        info.__timeSeparator = CultureData.Value(record, "TimeSeparator", ":");
        info.__shortDate = CultureData.Value(record, "ShortDate", info.__shortDate);
        info.__longDate = CultureData.Value(record, "LongDate", info.__longDate);
        info.__shortTime = CultureData.Value(record, "ShortTime", info.__shortTime);
        info.__longTime = CultureData.Value(record, "LongTime", info.__longTime);
        info.__monthDay = CultureData.Value(record, "MonthDay", info.__monthDay);
        info.__yearMonth = CultureData.Value(record, "YearMonth", info.__yearMonth);
        info.__firstDay = (DayOfWeek)CultureData.ValueInt(record, "FirstDay", 0);
        info.__readOnly = readOnly;

        return info;
    }

    private static String[] __Names(Dictionary<String, String> record, String key, String[] fallback)
    {
        String[] items = CultureData.Items(CultureData.Value(record, key, ""));
        return items.Length == fallback.Length? items : fallback;
    }

    // A copy that can be changed.
    public DateTimeFormatInfo Clone()
    {
        DateTimeFormatInfo info = new DateTimeFormatInfo();
        info.__monthNames = __Copy(__monthNames);
        info.__abbreviatedMonthNames = __Copy(__abbreviatedMonthNames);
        info.__dayNames = __Copy(__dayNames);
        info.__abbreviatedDayNames = __Copy(__abbreviatedDayNames);
        info.__am = __am;
        info.__pm = __pm;
        info.__dateSeparator = __dateSeparator;
        info.__timeSeparator = __timeSeparator;
        info.__shortDate = __shortDate;
        info.__longDate = __longDate;
        info.__shortTime = __shortTime;
        info.__longTime = __longTime;
        info.__monthDay = __monthDay;
        info.__yearMonth = __yearMonth;
        info.__firstDay = __firstDay;

        return info;
    }

    public Boolean IsReadOnly => __readOnly;

    // Returns the info itself for the type DateTimeFormatInfo.
    public Object? GetFormat(Type? formatType)
    {
        if (formatType != null && formatType.Equals(typeof(DateTimeFormatInfo)))
            return this;

        return null;
    }

    // The names of the 12 months, of the 7 days (Sunday first). The getters give a copy; the setters need 12 and 7 names.
    public String[] MonthNames
    {
        get => __Copy(__monthNames);
        set { __CheckWritable(); __monthNames = __CheckNames(value, 12); }
    }

    public String[] AbbreviatedMonthNames
    {
        get => __Copy(__abbreviatedMonthNames);
        set { __CheckWritable(); __abbreviatedMonthNames = __CheckNames(value, 12); }
    }

    public String[] DayNames
    {
        get => __Copy(__dayNames);
        set { __CheckWritable(); __dayNames = __CheckNames(value, 7); }
    }

    public String[] AbbreviatedDayNames
    {
        get => __Copy(__abbreviatedDayNames);
        set { __CheckWritable(); __abbreviatedDayNames = __CheckNames(value, 7); }
    }

    public String AMDesignator
    {
        get => __am;
        set { __CheckWritable(); __am = __NotNull(value); }
    }

    public String PMDesignator
    {
        get => __pm;
        set { __CheckWritable(); __pm = __NotNull(value); }
    }

    // What the "/" and the ":" of a pattern write.
    public String DateSeparator
    {
        get => __dateSeparator;
        set { __CheckWritable(); __dateSeparator = __NotNull(value); }
    }

    public String TimeSeparator
    {
        get => __timeSeparator;
        set { __CheckWritable(); __timeSeparator = __NotNull(value); }
    }

    // The patterns of the standard letters: d, D, t, T, M, Y (G and g join a date and a time with a space, f and F too).
    public String ShortDatePattern
    {
        get => __shortDate;
        set { __CheckWritable(); __shortDate = __NotNull(value); }
    }

    public String LongDatePattern
    {
        get => __longDate;
        set { __CheckWritable(); __longDate = __NotNull(value); }
    }

    public String ShortTimePattern
    {
        get => __shortTime;
        set { __CheckWritable(); __shortTime = __NotNull(value); }
    }

    public String LongTimePattern
    {
        get => __longTime;
        set { __CheckWritable(); __longTime = __NotNull(value); }
    }

    public String MonthDayPattern
    {
        get => __monthDay;
        set { __CheckWritable(); __monthDay = __NotNull(value); }
    }

    public String YearMonthPattern
    {
        get => __yearMonth;
        set { __CheckWritable(); __yearMonth = __NotNull(value); }
    }

    // The long date and the long time (F).
    public String FullDateTimePattern => __longDate + " " + __longTime;

    public String SortableDateTimePattern => "yyyy'-'MM'-'dd'T'HH':'mm':'ss";

    public String UniversalSortableDateTimePattern => "yyyy'-'MM'-'dd HH':'mm':'ss'Z'";

    public String RFC1123Pattern => "ddd, dd MMM yyyy HH':'mm':'ss' GMT'";

    public DayOfWeek FirstDayOfWeek
    {
        get => __firstDay;
        set
        {
            __CheckWritable();
            if ((Int32)value < 0 || (Int32)value > 6)
                throw new OutOfRangeException();

            __firstDay = value;
        }
    }

    // The name of the month (1 to 12), the name of the day of the week.
    public String GetMonthName(Int32 month)
    {
        __CheckMonth(month);
        return __monthNames[month - 1];
    }

    public String GetAbbreviatedMonthName(Int32 month)
    {
        __CheckMonth(month);
        return __abbreviatedMonthNames[month - 1];
    }

    public String GetDayName(DayOfWeek day) => __dayNames[(Int32)day];

    public String GetAbbreviatedDayName(DayOfWeek day) => __abbreviatedDayNames[(Int32)day];

    private static Void __CheckMonth(Int32 month)
    {
        if (month < 1 || month > 12)
            throw new OutOfRangeException();
    }

    private Void __CheckWritable()
    {
        if (__readOnly)
            throw new InvalidOperationException("the info is read only: Clone() makes one that can be changed");
    }

    private static String __NotNull(String? value)
    {
        if (value == null)
            throw new ArgumentException("the text is null");

        return value;
    }

    private static String[] __CheckNames(String[]? names, Int32 count)
    {
        if (names == null || names.Length != count)
            throw new ArgumentException("there must be " + count.ToString() + " names");

        for (Int32 k = 0; k < count; k++)
        {
            if (names[k] == null)
                throw new ArgumentException("a name is null");
        }

        return __Copy(names);
    }

    private static String[] __Copy(String[] names)
    {
        String[] copy = new String[names.Length];
        for (Int32 k = 0; k < names.Length; k++)
            copy[k] = names[k];

        return copy;
    }

    private String[] __monthNames;
    private String[] __abbreviatedMonthNames;
    private String[] __dayNames;
    private String[] __abbreviatedDayNames;
    private String __am;
    private String __pm;
    private String __dateSeparator;
    private String __timeSeparator;
    private String __shortDate;
    private String __longDate;
    private String __shortTime;
    private String __longTime;
    private String __monthDay;
    private String __yearMonth;
    private DayOfWeek __firstDay;
    private Boolean __readOnly;
    private static DateTimeFormatInfo? __invariant;
}

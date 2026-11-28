// The formats and the reading of DateTime (letters and patterns), DateOnly, TimeOnly, TimeZoneInfo, CultureInfo.

/* EXPECT

formats 03/09/2024 14:05:07 2024-03-09T14:05:07 2024-03-09T14:05:07.1234567Z Saturday, 09 March 2024 14:05 Sat Mar 9 24 2:05 PM
custom 09.03.2024 02:05:07.123 PM 2024-03-09 [x] March 09
parse 2024-03-09 14:05:07 True 2024-12-25 00:00:00 2000-01-02 03:04:05 False False
parse more 07/04/2021 08:09:10 2021-07-04 05:06:07.8000000 True True
exact 2023-02-28 13:45:00 2023-02-28 01:45:00 False False
dateonly 2024-02-29 03/01/2024 Thursday 60 2024-03-29 2025-02-28 True 2025
timeonly 23:59:00 00:30:00 True False 08:15 1.5 86399999
culture  en-US True False 5
zone UTC 00:00:00 True

*/

import System;

using System;
using System.Globalization;

class Program
{
    [EntryPoint]
    public static void Main()
    {
        DateTime t = new DateTime(2024, 3, 9, 14, 5, 7).AddTicks(1234567);
        Console.WriteLine("formats " + t.ToString("G") + " " + t.ToString("s") + " " + t.ToString("O") + " " + t.ToString("f") + " " + t.ToString("ddd MMM d yy h:mm tt"));

        Console.WriteLine("custom " + t.ToString("dd.MM.yyyy hh:mm:ss.fff tt") + " " + t.ToString("yyyy-MM-dd '[x]'") + " " + t.ToString("MMMM dd"));

        DateTime a = DateTime.Parse("2024-03-09 14:05:07");
        DateTime b = DateTime.Parse("12/25/2024");
        DateTime c = DateTime.Parse("2000-01-02T03:04:05Z");
        DateTime bad;
        Console.WriteLine("parse " + a.ToString("yyyy-MM-dd HH:mm:ss") + " " + (a == new DateTime(2024, 3, 9, 14, 5, 7)) + " " + b.ToString("yyyy-MM-dd HH:mm:ss") + " "
                          + c.ToString("yyyy-MM-dd HH:mm:ss") + " " + DateTime.TryParse("2024-02-30", out bad) + " " + DateTime.TryParse("hello", out bad));

        DateTime d = DateTime.ParseExact("04.07.2021 08:09:10", "dd.MM.yyyy HH:mm:ss", null);
        DateTime e = DateTime.Parse("2021-07-04T05:06:07.8Z");
        Console.WriteLine("parse more " + d.ToString("MM/dd/yyyy HH:mm:ss") + " " + e.ToString("yyyy-MM-dd HH:mm:ss.fffffff") + " "
                          + (e.Millisecond == 800) + " " + DateTime.TryParseExact("1:45 PM", "h:mm tt", null, out bad));

        DateTime x = DateTime.ParseExact("2023-02-28 13:45", "yyyy-MM-dd HH:mm", null);
        Console.WriteLine("exact " + x.ToString("yyyy-MM-dd HH:mm:ss") + " " + x.ToString("yyyy-MM-dd hh:mm:ss") + " " + DateTime.TryParseExact("2023-02-28", "yyyy-MM-dd HH:mm", null, out bad) + " "
                          + DateTime.TryParseExact("2023-13-01", "yyyy-MM-dd", null, out bad));

        DateOnly leap = new DateOnly(2024, 2, 29);
        Console.WriteLine("dateonly " + leap.ToString("yyyy-MM-dd") + " " + leap.AddDays(1) + " " + leap.DayOfWeek + " " + leap.DayOfYear + " " + leap.AddMonths(1).ToString("yyyy-MM-dd")
                          + " " + leap.AddYears(1).ToString("yyyy-MM-dd") + " " + (DateOnly.Parse("2024-02-29") == leap) + " " + DateOnly.FromDayNumber(739310).Year);

        TimeOnly night = new TimeOnly(23, 59);
        Console.WriteLine("timeonly " + night.ToString("HH:mm:ss") + " " + night.AddMinutes(31).ToString("HH:mm:ss") + " " + new TimeOnly(10, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0)) + " "
                          + new TimeOnly(18, 0).IsBetween(new TimeOnly(9, 0), new TimeOnly(17, 0)) + " " + TimeOnly.Parse("8:15").ToString("t") + " " + new TimeOnly(1, 30).ToTimeSpan().TotalHours + " "
                          + TimeOnly.MaxValue.Ticks / 10000);

        CultureInfo culture = CultureInfo.GetCultureInfo("en-US");
        Boolean notFound = false;
        try
        {
            CultureInfo.GetCultureInfo("xx-YY");
        }
        catch (CultureNotFoundException)
        {
            notFound = true;
        }

        Console.WriteLine("culture " + CultureInfo.InvariantCulture.Name + " " + culture.Name + " " + notFound + " " + (culture == CultureInfo.InvariantCulture)
                          + " " + DateTimeFormatInfo.InvariantInfo.GetMonthName(3).Length);

        Console.WriteLine("zone " + TimeZoneInfo.Utc.Id + " " + TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow) + " " + (TimeZoneInfo.ConvertTimeFromUtc(t, TimeZoneInfo.Local) == t));
    }
}

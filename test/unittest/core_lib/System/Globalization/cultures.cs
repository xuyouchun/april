// CultureInfo (83 cultures of CLDR), NumberFormatInfo (separators, groups, the places of the signs), DateTimeFormatInfo (names, patterns),
// the numbers and the dates with a culture, the current culture. The text is written with the code of the characters that are not ASCII.

/* EXPECT

de de-DE|German (Germany)|Deutsch (Deutschland)|de|deu|DE|EUR
ja ja-JP|Japanese (Japan)|\u65e5\u672c\u8a9e (\u65e5\u672c)|False|ja|True|JPY
invariant []|True||iv
same True|True|pt-BR|zh-CN
counts 36 48 84
notfound True True
N2 us 1,234,567.89
N2 de 1.234.567,89
N2 fr 1\u202f234\u202f567,89
N2 ru 1\u00a0234\u00a0567,89
N2 in 12,34,567.89
N0 in 12,34,56,789
F2 de 1234567,89
custom in 1,23,45,678.00
custom de 1.234.567,9
E de 1,23E+003
default de 1234,5
nan de NaN|\u221e|-\u221e
C us $1,234.50|-$1,234.50
C de 1.234,50\u00a0\u20ac|-1.234,50\u00a0\u20ac
C fr 1\u202f234,50\u00a0\u20ac|-1\u202f234,50\u00a0\u20ac
C ja \uffe51,234|\uffe51,234.50
C in \u20b912,34,567.50
P us 25.6%|-25.6%
P de 25,6\u00a0%|-25,6\u00a0%
P int 2.500\u00a0%|3,0|-7\u00a0\u20ac
nf de ,|.|\u20ac|1|0|3|8|1|True
nf in 3 2|\u20b9|0|1
clone 1_23_45_67;9|(EUR5;50)|True|False
readonly True
mine 1'234'568|2024.03.09|09.03.2024
d 3/9/2024|09.03.2024|09/03/2024|2024/03/09|09/03/2024
D us Saturday, March 9, 2024
D de Samstag, 9. M\u00e4rz 2024
D fr samedi 9 mars 2024
D ja 2024\u5e743\u67089\u65e5\u571f\u66dc\u65e5
D ru \u0441\u0443\u0431\u0431\u043e\u0442\u0430, 9 \u043c\u0430\u0440\u0442\u0430 2024\u202f\u0433.
G 3/9/2024 2:05:07\u202fPM|09.03.2024 14:05:07|2024/03/09 14:05:07
g 3/9/2024 2:05\u202fPM|09.03.2024 14:05
t 2:05\u202fPM|2:05:07\u202fPM|14:05|14:05:07
MY March 9|March 2024|9. M\u00e4rz|M\u00e4rz 2024
names Samstag, 9 M\u00e4rz 2024|sam. mars|\u5348\u5f8c
iso 2024-03-09T14:05:07|2024-03-09T14:05:07.0000000Z
df de M\u00e4rz|M\u00e4rz|Samstag|Mo.|Monday|dd.MM.yyyy|HH:mm:ss
df us Sunday|M/d/yyyy|AM|h:mm:ss\u202ftt|\u5348\u5f8c
df clone 9-3-24|a3|True|False
parse de 03/09/2024 14:05:07|03/09/2024 00:00:00|03/09/2024 14:05:07
parse us 03/09/2024 14:05:07|03/09/2024 14:05:07|03/09/2024 14:05:07
parse ja 03/09/2024 14:05:07|03/09/2024|14:05:07
exact 03/09/2024 00:00:00|03/09/2024|14:05:00
bad False|False|True
dateonly 09.03.2024|samedi 9 mars 2024|2024/03/09|3/9/2024
timeonly 2:05\u202fPM|2:05:07\u202fPM|14:05:07|14:05:07
offset 09.03.2024 14:05:07 +01:00|3/9/2024 2:05\u202fPM +01:00|2024-03-09T14:05:07.0000000+01:00
format 1.234,6 9,50\u00a0\u20ac 09.03.2024
current0 |1,234.5|03/09/2024 14:05:07
current de de-DE|1.234,5|1.234.567|09.03.2024 14:05:07|Samstag, 9. M\u00e4rz 2024|09.03.2024|14:05:07
current parse 2024-03-09T14:05:07|no
current ja \uffe51,234|2024\u5e743\u67089\u65e5\u571f\u66dc\u65e5|2024/03/09 14:05:07
current other Saturday, March 9, 2024|1,234.5
current back |1,234.5|$1,234.50|03/09/2024 14:05:07

*/

import System;

using System;
using System.Collections;
using System.Globalization;

class Program
{
    // The text with \uXXXX for the characters that are not ASCII (so that the output does not depend on the console).
    static String Esc(String text)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (Int32 i = 0; i < text.Length; i++)
        {
            Int32 c = (Int32)text[i];
            if (c < 128)
            {
                sb.Append(text[i]);
            }
            else
            {
                String hex = c.ToString("x");
                sb.Append("\\u" + "0000".Substring(hex.Length) + hex);
            }
        }

        return sb.ToString();
    }

    static Void Show(String label, String text)
    {
        Console.WriteLine(label + " " + Esc(text));
    }

    [EntryPoint]
    public static void Main()
    {
        CultureInfo de = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo fr = CultureInfo.GetCultureInfo("fr-FR");
        CultureInfo ja = CultureInfo.GetCultureInfo("ja-JP");
        CultureInfo india = CultureInfo.GetCultureInfo("en-IN");
        CultureInfo us = CultureInfo.GetCultureInfo("en-US");
        CultureInfo ru = CultureInfo.GetCultureInfo("ru-RU");

        // The culture.
        Show("de", de.Name + "|" + de.EnglishName + "|" + de.NativeName + "|" + de.TwoLetterISOLanguageName + "|" + de.ThreeLetterISOLanguageName + "|" + de.RegionName + "|" + de.ISOCurrencySymbol);
        Show("ja", ja.Name + "|" + ja.EnglishName + "|" + ja.NativeName + "|" + ja.IsNeutralCulture + "|" + ja.Parent.Name + "|" + ja.Parent.IsNeutralCulture + "|" + ja.ISOCurrencySymbol);
        Show("invariant", "[" + CultureInfo.InvariantCulture.Name + "]|" + CultureInfo.InvariantCulture.IsNeutralCulture + "|" + CultureInfo.InvariantCulture.Parent.Name + "|" + CultureInfo.InvariantCulture.TwoLetterISOLanguageName);
        Show("same", (CultureInfo.GetCultureInfo("DE-de") == de) + "|" + (de.Equals(new CultureInfo("de-DE"))) + "|" + CultureInfo.CreateSpecificCulture("pt").Name + "|" + CultureInfo.CreateSpecificCulture("zh").Name);
        Show("counts", CultureInfo.GetCultures(CultureTypes.NeutralCultures).Length + " " + CultureInfo.GetCultures(CultureTypes.SpecificCultures).Length + " " + CultureInfo.GetCultures(CultureTypes.AllCultures).Length);

        Boolean notFound = false;
        try
        {
            CultureInfo.GetCultureInfo("xx-YY");
        }
        catch (CultureNotFoundException)
        {
            notFound = true;
        }

        Boolean newNotFound = false;
        try
        {
            CultureInfo bad = new CultureInfo("zz");
        }
        catch (CultureNotFoundException)
        {
            newNotFound = true;
        }

        Show("notfound", notFound + " " + newNotFound);

        // The numbers: separators, groups.
        Double x = 1234567.891;
        Show("N2 us", x.ToString("N2", us));
        Show("N2 de", x.ToString("N2", de));
        Show("N2 fr", x.ToString("N2", fr));
        Show("N2 ru", x.ToString("N2", ru));
        Show("N2 in", x.ToString("N2", india));
        Show("N0 in", (123456789).ToString("N0", india));
        Show("F2 de", x.ToString("F2", de));
        Show("custom in", (12345678).ToString("#,##0.00", india));
        Show("custom de", x.ToString("#,##0.0", de));
        Show("E de", (1234.5).ToString("E2", de));
        Show("default de", (1234.5).ToString(null, de));
        Show("nan de", Double.NaN.ToString(null, de) + "|" + Double.PositiveInfinity.ToString("F2", de) + "|" + Double.NegativeInfinity.ToString("F2", us));

        // The currency and the percent: the places.
        Show("C us", (1234.5).ToString("C", us) + "|" + (-1234.5).ToString("C", us));
        Show("C de", (1234.5).ToString("C", de) + "|" + (-1234.5).ToString("C", de));
        Show("C fr", (1234.5).ToString("C", fr) + "|" + (-1234.5).ToString("C", fr));
        Show("C ja", (1234.5).ToString("C", ja) + "|" + (1234.5).ToString("C2", ja));
        Show("C in", (1234567.5).ToString("C", india));
        Show("P us", (0.256).ToString("P1", us) + "|" + (-0.256).ToString("P1", us));
        Show("P de", (0.256).ToString("P1", de) + "|" + (-0.256).ToString("P1", de));
        Show("P int", (25).ToString("P0", de) + "|" + (3).ToString("N1", de) + "|" + (-7).ToString("C0", fr));

        // The patterns of the info.
        NumberFormatInfo nf = de.NumberFormat;
        Show("nf de", nf.NumberDecimalSeparator + "|" + nf.NumberGroupSeparator + "|" + nf.CurrencySymbol + "|" + nf.NumberNegativePattern + "|" + nf.PercentPositivePattern + "|" + nf.CurrencyPositivePattern + "|" + nf.CurrencyNegativePattern + "|" + nf.NumberGroupSizes.Length + "|" + nf.IsReadOnly);
        Show("nf in", india.NumberFormat.NumberGroupSizes[0] + " " + india.NumberFormat.NumberGroupSizes[1] + "|" + india.NumberFormat.CurrencySymbol + "|" + ja.NumberFormat.CurrencyDecimalDigits + "|" + us.NumberFormat.CurrencyNegativePattern);

        // A copy that is changed.
        NumberFormatInfo copy = us.NumberFormat.Clone();
        copy.NumberGroupSeparator = "_";
        copy.NumberDecimalSeparator = ";";
        copy.NumberGroupSizes = new Int32[] { 2 };
        copy.CurrencyNegativePattern = 0;
        copy.CurrencySymbol = "EUR";
        Show("clone", x.ToString("N1", copy) + "|" + (-5.5).ToString("C", copy) + "|" + us.NumberFormat.IsReadOnly + "|" + copy.IsReadOnly);

        Boolean readOnlyError = false;
        try
        {
            us.NumberFormat.NumberGroupSeparator = "x";
        }
        catch (InvalidOperationException)
        {
            readOnlyError = true;
        }

        Show("readonly", readOnlyError + "");

        CultureInfo mine = new CultureInfo("de-DE");
        mine.NumberFormat.NumberGroupSeparator = "'";
        mine.DateTimeFormat.ShortDatePattern = "yyyy.MM.dd";
        Show("mine", x.ToString("N0", mine) + "|" + new DateTime(2024, 3, 9).ToString("d", mine) + "|" + new DateTime(2024, 3, 9).ToString("d", de));

        // The dates.
        DateTime t = new DateTime(2024, 3, 9, 14, 5, 7);
        Show("d", t.ToString("d", us) + "|" + t.ToString("d", de) + "|" + t.ToString("d", fr) + "|" + t.ToString("d", ja) + "|" + t.ToString("d", CultureInfo.GetCultureInfo("en-GB")));
        Show("D us", t.ToString("D", us));
        Show("D de", t.ToString("D", de));
        Show("D fr", t.ToString("D", fr));
        Show("D ja", t.ToString("D", ja));
        Show("D ru", t.ToString("D", ru));
        Show("G", t.ToString("G", us) + "|" + t.ToString("G", de) + "|" + t.ToString("G", ja));
        Show("g", t.ToString("g", us) + "|" + t.ToString("g", de));
        Show("t", t.ToString("t", us) + "|" + t.ToString("T", us) + "|" + t.ToString("t", de) + "|" + t.ToString("T", ja));
        Show("MY", t.ToString("M", us) + "|" + t.ToString("Y", us) + "|" + t.ToString("M", de) + "|" + t.ToString("Y", de));
        Show("names", t.ToString("dddd, d MMMM yyyy", de) + "|" + t.ToString("ddd MMM", fr) + "|" + t.ToString("tt", ja));
        Show("iso", t.ToString("s", de) + "|" + t.ToString("O", ja));

        DateTimeFormatInfo df = de.DateTimeFormat;
        Show("df de", df.GetMonthName(3) + "|" + df.GetAbbreviatedMonthName(3) + "|" + df.GetDayName(DayOfWeek.Saturday) + "|" + df.GetAbbreviatedDayName(DayOfWeek.Monday) + "|" + df.FirstDayOfWeek + "|" + df.ShortDatePattern + "|" + df.LongTimePattern);
        Show("df us", us.DateTimeFormat.FirstDayOfWeek + "|" + us.DateTimeFormat.ShortDatePattern + "|" + us.DateTimeFormat.AMDesignator + "|" + us.DateTimeFormat.LongTimePattern + "|" + ja.DateTimeFormat.PMDesignator);

        DateTimeFormatInfo clone = us.DateTimeFormat.Clone();
        clone.MonthNames = new String[] { "a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8", "a9", "a10", "a11", "a12" };
        clone.ShortDatePattern = "d-M-yy";
        Show("df clone", t.ToString("d", clone) + "|" + t.ToString("MMMM", clone) + "|" + us.DateTimeFormat.IsReadOnly + "|" + clone.IsReadOnly);

        // Reading the text.
        Show("parse de", DateTime.Parse("09.03.2024 14:05:07", de) + "|" + DateTime.Parse("9.3.2024", de) + "|" + DateTime.Parse("Samstag, 9. März 2024 14:05:07", de));
        Show("parse us", DateTime.Parse("3/9/2024 2:05:07 PM", us) + "|" + DateTime.Parse("March 9, 2024 2:05:07 PM", us) + "|" + DateTime.Parse("2024-03-09T14:05:07", de));
        Show("parse ja", DateTime.Parse("2024/03/09 14:05:07", ja) + "|" + DateOnly.Parse("2024/3/9", ja) + "|" + TimeOnly.Parse("14:05:07", ja));
        Show("exact", DateTime.ParseExact("09 mars 2024", "dd MMMM yyyy", fr) + "|" + DateOnly.ParseExact("09.03.2024", "d", de) + "|" + TimeOnly.ParseExact("2:05 PM", "t", us));

        DateTime bad;
        Show("bad", DateTime.TryParse("09.13.2024", de, out bad) + "|" + DateTime.TryParse("1/2/2024", de, out bad) + "|" + DateTime.TryParse("3/9/2024", us, out bad));

        // DateOnly, TimeOnly, DateTimeOffset.
        DateOnly d = new DateOnly(2024, 3, 9);
        TimeOnly tm = new TimeOnly(14, 5, 7);
        Show("dateonly", d.ToString("d", de) + "|" + d.ToString("D", fr) + "|" + d.ToString(null, ja) + "|" + d.ToString("d", us));
        Show("timeonly", tm.ToString("t", us) + "|" + tm.ToString("T", us) + "|" + tm.ToString("T", de) + "|" + tm.ToString(null, ja));
        DateTimeOffset o = new DateTimeOffset(t, TimeSpan.FromHours(1));
        Show("offset", o.ToString("G", de) + "|" + o.ToString("g", us) + "|" + DateTimeOffset.Parse("09.03.2024 14:05:07 +01:00", de).ToString("O"));

        // Formatting with String.Format.
        Show("format", String.Format(de, "{0:N1} {1:C} {2:d}", 1234.56, 9.5, t));

        // The current culture: the program sets it.
        Show("current0", CultureInfo.CurrentCulture.Name + "|" + (1234.5).ToString("N1") + "|" + t.ToString());
        CultureInfo.CurrentCulture = de;
        Show("current de", CultureInfo.CurrentCulture.Name + "|" + (1234.5).ToString("N1") + "|" + (1234567).ToString("N0") + "|" + t.ToString() + "|" + t.ToString("D") + "|" + d.ToString() + "|" + tm.ToString());
        Show("current parse", DateTime.Parse("09.03.2024 14:05:07").ToString("s") + "|" + (DateTime.TryParse("3/9/2024", out bad) ? "yes" : "no"));
        CultureInfo.CurrentCulture = ja;
        Show("current ja", (1234.5).ToString("C") + "|" + t.ToString("D") + "|" + t.ToString("G"));
        Show("current other", t.ToString("D", us) + "|" + (1234.5).ToString("N1", us));
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Show("current back", CultureInfo.CurrentCulture.Name + "|" + (1234.5).ToString("N1") + "|" + (1234.5).ToString("C") + "|" + t.ToString());
    }
}

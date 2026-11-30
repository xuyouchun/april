/*
 *  System.dll
 *
 *  CultureInfo: the culture of the text of the numbers and of the dates. The library has the invariant culture and 83 cultures of CLDR (35
 *  languages, the neutral ones "de" and the specific ones "de-DE", "de-AT", "en-IN", "zh-TW"...: see CultureData). A culture gives the symbols
 *  of the numbers (NumberFormat) and the names and the patterns of the dates (DateTimeFormat). The comparison of the text is by the code of
 *  the characters (there is no CompareInfo), and there are no calendars other than the gregorian one.
 */

using Collections;
using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

public class CultureNotFoundException : ArgumentException
{
    public CultureNotFoundException() { }

    public CultureNotFoundException(String? message) : base(message) { }
}

////////// ////////// ////////// ////////// //////////

public enum CultureTypes : Int32
{
    NeutralCultures = 1,
    SpecificCultures = 2,
    AllCultures = 7,
}

////////// ////////// ////////// ////////// //////////

// A culture. The cultures of GetCultureInfo are read only and are the same objects each time; `new CultureInfo(name)` makes a culture whose
// NumberFormat and DateTimeFormat can be changed.
//
// The current culture is one for the whole program (not one for each thread); it is the invariant culture until the program sets an other
// (CurrentCulture, DefaultThreadCurrentCulture). The invariant culture writes the numbers as the United States do (with the currency symbol $)
// and the dates as MM/dd/yyyy HH:mm:ss, with the English names.
public class CultureInfo : IFormatProvider
{
    public CultureInfo(String name)
    {
        if (name == null)
            throw new ArgumentException();

        String key = name.ToLower();
        if (key == "" || key == "invariant")
        {
            __name = "";
            __record = null;
        }
        else
        {
            Dictionary<String, String>? record = CultureData.Find(name);
            if (record == null)
                throw new CultureNotFoundException("The culture '" + name + "' is not known.");

            __name = CultureData.Value(record, "Name", name);
            __record = record;
        }

        __readOnly = false;
    }

    private CultureInfo(String name, Dictionary<String, String>? record, Boolean readOnly)
    {
        __name = name;
        __record = record;
        __readOnly = readOnly;
    }

    // The culture that does not depend on a language.
    public static CultureInfo InvariantCulture
    {
        get
        {
            if (__invariant == null)
                __invariant = new CultureInfo("", null, true);

            return __invariant;
        }
    }

    // The culture of the program: the one that was set, else the default of the threads, else the invariant one.
    public static CultureInfo CurrentCulture
    {
        get
        {
            if (__current != null)
                return __current;

            if (__default != null)
                return __default;

            return InvariantCulture;
        }
        set
        {
            if (value == null)
                throw new ArgumentException();

            __current = value;
        }
    }

    // The culture of the texts of the system; it has no effect on the library (it has no resources of a language).
    public static CultureInfo CurrentUICulture
    {
        get
        {
            if (__currentUI != null)
                return __currentUI;

            return CurrentCulture;
        }
        set
        {
            if (value == null)
                throw new ArgumentException();

            __currentUI = value;
        }
    }

    // The culture that is the current one when the program has not set it (null: the invariant one).
    public static CultureInfo? DefaultThreadCurrentCulture
    {
        get => __default;
        set => __default = value;
    }

    public static CultureInfo? DefaultThreadCurrentUICulture
    {
        get => __defaultUI;
        set => __defaultUI = value;
    }

    // The culture of the name ("de-DE", "de", "": the case does not matter); a name that is not known is a CultureNotFoundException.
    public static CultureInfo GetCultureInfo(String name)
    {
        if (name == null)
            throw new ArgumentException();

        String key = name.ToLower();
        if (key == "" || key == "invariant")
            return InvariantCulture;

        if (__cache == null)
            __cache = new Dictionary<String, CultureInfo>();

        CultureInfo culture;
        if (__cache.TryGetValue(key, out culture))
            return culture;

        Dictionary<String, String>? record = CultureData.Find(name);
        if (record == null)
            throw new CultureNotFoundException("The culture '" + name + "' is not known.");

        culture = new CultureInfo(CultureData.Value(record, "Name", name), record, true);
        __cache[key] = culture;
        return culture;
    }

    public static CultureInfo GetCultureInfoByIetfLanguageTag(String name) => GetCultureInfo(name);

    // The culture of a region: the name of a neutral culture ("de") gives the main specific one ("de-DE").
    public static CultureInfo CreateSpecificCulture(String name)
    {
        CultureInfo culture = GetCultureInfo(name);
        if (!culture.IsNeutralCulture)
            return culture;

        List<String> names = CultureData.Names;
        for (Int32 k = 0; k < names.Count; k++)
        {
            Dictionary<String, String>? record = CultureData.Find(names[k]);
            if (record != null && names[k].IndexOf('-') > 0 && CultureData.Value(record, "Language", "") == culture.Name)
                return GetCultureInfo(names[k]);
        }

        return culture;
    }

    // The cultures that have the types (neutral, specific; the invariant culture is a neutral one).
    public static CultureInfo[] GetCultures(CultureTypes types)
    {
        List<CultureInfo> list = new List<CultureInfo>();

        if (((Int32)types & (Int32)CultureTypes.NeutralCultures) != 0)
            list.Add(InvariantCulture);

        List<String> names = CultureData.Names;
        for (Int32 k = 0; k < names.Count; k++)
        {
            Boolean specific = names[k].IndexOf('-') > 0;

            if ((specific && ((Int32)types & (Int32)CultureTypes.SpecificCultures) != 0)
                    || (!specific && ((Int32)types & (Int32)CultureTypes.NeutralCultures) != 0))
            {
                list.Add(GetCultureInfo(names[k]));
            }
        }

        return list.ToArray();
    }

    // "de-DE", "de", "" for the invariant culture.
    public String Name => __name;

    public String EnglishName => __record == null? "Invariant Language (Invariant Country)" : CultureData.Value(__record, "EnglishName", __name);

    // The name in the language of the culture ("Deutsch (Deutschland)").
    public String NativeName => __record == null? "Invariant Language (Invariant Country)" : CultureData.Value(__record, "NativeName", __name);

    public String DisplayName => EnglishName;

    public String TwoLetterISOLanguageName => __record == null? "iv" : CultureData.Value(__record, "Language", "");

    public String ThreeLetterISOLanguageName => __record == null? "ivl" : CultureData.Value(__record, "Iso3", "");

    // The code of the region of a specific culture ("DE"); "" for a neutral culture.
    public String RegionName => __record == null? "" : CultureData.Value(__record, "Region", "");

    // The code of the currency of the culture ("EUR").
    public String ISOCurrencySymbol => __record == null? "XDR" : CultureData.Value(__record, "CurrencyCode", "XDR");

    // The neutral culture ("de-DE" -> "de", "de" -> the invariant culture).
    public CultureInfo Parent
    {
        get
        {
            Int32 dash = __name.IndexOf('-');
            return dash > 0? GetCultureInfo(__name.Substring(0, dash)) : InvariantCulture;
        }
    }

    // The invariant culture is neutral too.
    public Boolean IsNeutralCulture => __name.IndexOf('-') < 0;

    public Boolean IsReadOnly => __readOnly;

    public NumberFormatInfo NumberFormat
    {
        get
        {
            if (__number == null)
                __number = __record == null? (__readOnly? NumberFormatInfo.DefaultInfo : NumberFormatInfo.DefaultInfo.Clone())
                                            : NumberFormatInfo.FromRecord(__record, __readOnly);

            return __number;
        }
        set
        {
            if (__readOnly)
                throw new InvalidOperationException("the culture is read only: new CultureInfo(name) makes one that can be changed");

            if (value == null)
                throw new ArgumentException();

            __number = value;
        }
    }

    public DateTimeFormatInfo DateTimeFormat
    {
        get
        {
            if (__date == null)
                __date = __record == null? (__readOnly? DateTimeFormatInfo.InvariantInfo : DateTimeFormatInfo.InvariantInfo.Clone())
                                           : DateTimeFormatInfo.FromRecord(__record, __readOnly);

            return __date;
        }
        set
        {
            if (__readOnly)
                throw new InvalidOperationException("the culture is read only: new CultureInfo(name) makes one that can be changed");

            if (value == null)
                throw new ArgumentException();

            __date = value;
        }
    }

    // The NumberFormat for the type NumberFormatInfo, the DateTimeFormat for DateTimeFormatInfo.
    public Object? GetFormat(Type? formatType)
    {
        if (formatType == null)
            return null;

        if (formatType.Equals(typeof(DateTimeFormatInfo)))
            return DateTimeFormat;

        if (formatType.Equals(typeof(NumberFormatInfo)))
            return NumberFormat;

        return null;
    }

    public Boolean Equals(Object? obj)
    {
        CultureInfo? other = obj as CultureInfo;
        return other != null && other.__name == __name;
    }

    public Int32 GetHashCode() => __name.GetHashCode();

    public String ToString() => __name;

    private String __name;
    private Dictionary<String, String>? __record;
    private Boolean __readOnly;
    private NumberFormatInfo? __number;
    private DateTimeFormatInfo? __date;

    private static CultureInfo? __invariant;
    private static CultureInfo? __current;
    private static CultureInfo? __currentUI;
    private static CultureInfo? __default;
    private static CultureInfo? __defaultUI;
    private static Dictionary<String, CultureInfo>? __cache;
}

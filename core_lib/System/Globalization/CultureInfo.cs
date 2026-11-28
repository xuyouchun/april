/*
 *  System.dll
 *
 *  CultureInfo: the culture of the text of the numbers and of the dates. There is one, the invariant one (the symbols of the English
 *  of the United States for the numbers, English names for the dates); a name of an other culture is an error, and the comparison of
 *  the text is by the code of the characters.
 */

using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

public class CultureNotFoundException : ArgumentException
{
    public CultureNotFoundException() { }

    public CultureNotFoundException(String? message) : base(message) { }
}

////////// ////////// ////////// ////////// //////////

public class CultureInfo : IFormatProvider
{
    private CultureInfo(String name)
    {
        __name = name;
    }

    // The culture that does not depend on a language, and the one of the program: both are the invariant one.
    public static CultureInfo InvariantCulture
    {
        get
        {
            if (__invariant == null)
                __invariant = new CultureInfo("");

            return __invariant;
        }
    }

    public static CultureInfo CurrentCulture => InvariantCulture;

    public static CultureInfo CurrentUICulture => InvariantCulture;

    public static CultureInfo DefaultThreadCurrentCulture => InvariantCulture;

    // "" (invariant), "en" and "en-US" are the culture of the library; the others are a CultureNotFoundException.
    public static CultureInfo GetCultureInfo(String name)
    {
        if (name == null)
            throw new ArgumentException();

        String lower = name.ToLower();
        if (lower == "" || lower == "invariant")
            return InvariantCulture;

        if (lower == "en" || lower == "en-us")
        {
            if (__english == null)
                __english = new CultureInfo("en-US");

            return __english;
        }

        throw new CultureNotFoundException("The culture '" + name + "' is not known.");
    }

    public String Name => __name;

    public String DisplayName => __name == ""? "Invariant Language (Invariant Country)" : "English";

    public String TwoLetterISOLanguageName => __name == ""? "iv" : "en";

    public Boolean IsNeutralCulture => false;

    public NumberFormatInfo NumberFormat => NumberFormatInfo.CurrentInfo;

    public DateTimeFormatInfo DateTimeFormat => DateTimeFormatInfo.InvariantInfo;

    public Object? GetFormat(Type? formatType) => formatType != null && formatType.Equals(typeof(DateTimeFormatInfo))? (Object)DateTimeFormat : NumberFormat;

    public String ToString() => __name;

    private String __name;
    private static CultureInfo? __invariant;
    private static CultureInfo? __english;
}

/*
 *  System.dll
 *
 *  NumberFormatInfo: the symbols that the text of a number has (the signs, the separators, the currency, the groups and the places of the
 *  signs of N, P and C).
 */

using Collections;
using Reflection;

namespace Globalization;

////////// ////////// ////////// ////////// //////////

// The symbols of the text of a number. CurrentInfo is the info of the current culture (CultureInfo.CurrentCulture: the invariant one unless
// the program sets an other, and the number info of the invariant culture is the one of the United States: the point, the comma, $);
// InvariantInfo has the same but the currency symbol (¤). The infos of the cultures (CultureInfo.GetCultureInfo("de-DE").NumberFormat) and
// InvariantInfo are read only: Clone() makes an info that is changed, and it is given to the numbers (n.ToString("N2", info)) and to
// String.Format(info, format, args).
//
// The decimal separator and the group separator of N, P and C are the same ones (NumberDecimalSeparator, NumberGroupSeparator).
public class NumberFormatInfo : IFormatProvider
{
    public NumberFormatInfo()
    {
        __negativeSign = "-";
        __decimalSeparator = ".";
        __groupSeparator = ",";
        __percentSymbol = "%";
        __currencySymbol = "$";
        __nanSymbol = "NaN";
        __positiveInfinitySymbol = "Infinity";
        __negativeInfinitySymbol = "-Infinity";
        __numberDecimalDigits = 2;
        __percentDecimalDigits = 2;
        __currencyDecimalDigits = 2;
        __numberGroupSizes = new Int32[] { 3 };
        __percentGroupSizes = new Int32[] { 3 };
        __currencyGroupSizes = new Int32[] { 3 };
        __numberNegativeShape = "-#";
        __percentPositiveShape = "#%";
        __percentNegativeShape = "-#%";
        __currencyPositiveShape = "¤#";
        __currencyNegativeShape = "-¤#";
    }

    // The info of the current culture: read only.
    public static NumberFormatInfo CurrentInfo => CultureInfo.CurrentCulture.NumberFormat;

    // The info of the United States, read only: the symbols of the invariant culture of the program.
    internal static NumberFormatInfo DefaultInfo
    {
        get
        {
            if (__default == null)
            {
                NumberFormatInfo info = new NumberFormatInfo();
                info.__readOnly = true;
                __default = info;
            }

            return __default;
        }
    }

    // The info that does not depend on a culture, read only; its currency symbol is ¤.
    public static NumberFormatInfo InvariantInfo
    {
        get
        {
            if (__invariant == null)
            {
                NumberFormatInfo info = new NumberFormatInfo();
                info.__currencySymbol = "¤";
                info.__readOnly = true;
                __invariant = info;
            }

            return __invariant;
        }
    }

    // The info of a provider: the provider is an info, or it gives one (GetFormat), or it is null (CurrentInfo).
    public static NumberFormatInfo GetInstance(IFormatProvider? provider)
    {
        if (provider == null)
            return CurrentInfo;

        NumberFormatInfo? info = provider as NumberFormatInfo;
        if (info != null)
            return info;

        info = provider.GetFormat(typeof(NumberFormatInfo)) as NumberFormatInfo;
        return info == null? CurrentInfo : info;
    }

    // The info of the record of a culture (see CultureData).
    internal static NumberFormatInfo FromRecord(Dictionary<String, String> record, Boolean readOnly)
    {
        NumberFormatInfo info = new NumberFormatInfo();

        info.__decimalSeparator = CultureData.Value(record, "Decimal", ".");
        info.__groupSeparator = CultureData.Value(record, "Group", ",");
        info.__negativeSign = CultureData.Value(record, "Minus", "-");
        info.__percentSymbol = CultureData.Value(record, "Percent", "%");
        info.__nanSymbol = CultureData.Value(record, "NaN", "NaN");
        info.__positiveInfinitySymbol = CultureData.Value(record, "PositiveInfinity", "Infinity");
        info.__negativeInfinitySymbol = CultureData.Value(record, "NegativeInfinity", "-Infinity");
        info.__currencySymbol = CultureData.Value(record, "CurrencySymbol", "¤");
        info.__currencyDecimalDigits = CultureData.ValueInt(record, "CurrencyDecimals", 2);

        Int32[] sizes = CultureData.Ints(CultureData.Value(record, "GroupSizes", "3"));
        info.__numberGroupSizes = sizes;
        info.__percentGroupSizes = sizes;
        info.__currencyGroupSizes = sizes;

        info.__numberNegativeShape = CultureData.Value(record, "NumberNegative", "-#");
        info.__percentPositiveShape = CultureData.Value(record, "PercentPositive", "#%");
        info.__percentNegativeShape = CultureData.Value(record, "PercentNegative", "-#%");
        info.__currencyPositiveShape = CultureData.Value(record, "CurrencyPositive", "¤#");
        info.__currencyNegativeShape = CultureData.Value(record, "CurrencyNegative", "-¤#");
        info.__readOnly = readOnly;

        return info;
    }

    // A copy that can be changed.
    public NumberFormatInfo Clone()
    {
        NumberFormatInfo info = new NumberFormatInfo();
        info.__negativeSign = __negativeSign;
        info.__decimalSeparator = __decimalSeparator;
        info.__groupSeparator = __groupSeparator;
        info.__percentSymbol = __percentSymbol;
        info.__currencySymbol = __currencySymbol;
        info.__nanSymbol = __nanSymbol;
        info.__positiveInfinitySymbol = __positiveInfinitySymbol;
        info.__negativeInfinitySymbol = __negativeInfinitySymbol;
        info.__numberDecimalDigits = __numberDecimalDigits;
        info.__percentDecimalDigits = __percentDecimalDigits;
        info.__currencyDecimalDigits = __currencyDecimalDigits;
        info.__numberGroupSizes = __Copy(__numberGroupSizes);
        info.__percentGroupSizes = __Copy(__percentGroupSizes);
        info.__currencyGroupSizes = __Copy(__currencyGroupSizes);
        info.__numberNegativeShape = __numberNegativeShape;
        info.__percentPositiveShape = __percentPositiveShape;
        info.__percentNegativeShape = __percentNegativeShape;
        info.__currencyPositiveShape = __currencyPositiveShape;
        info.__currencyNegativeShape = __currencyNegativeShape;

        return info;
    }

    public Boolean IsReadOnly => __readOnly;

    // Returns the info itself for the type NumberFormatInfo.
    public Object? GetFormat(Type? formatType)
    {
        if (formatType != null && formatType.Equals(typeof(NumberFormatInfo)))
            return this;

        return null;
    }

    public String NegativeSign
    {
        get => __negativeSign;
        set { __CheckWritable(); __negativeSign = __NotNull(value); }
    }

    public String NumberDecimalSeparator
    {
        get => __decimalSeparator;
        set { __CheckWritable(); __decimalSeparator = __NotNull(value); }
    }

    public String NumberGroupSeparator
    {
        get => __groupSeparator;
        set { __CheckWritable(); __groupSeparator = __NotNull(value); }
    }

    public String PercentSymbol
    {
        get => __percentSymbol;
        set { __CheckWritable(); __percentSymbol = __NotNull(value); }
    }

    public String CurrencySymbol
    {
        get => __currencySymbol;
        set { __CheckWritable(); __currencySymbol = __NotNull(value); }
    }

    public String NaNSymbol
    {
        get => __nanSymbol;
        set { __CheckWritable(); __nanSymbol = __NotNull(value); }
    }

    public String PositiveInfinitySymbol
    {
        get => __positiveInfinitySymbol;
        set { __CheckWritable(); __positiveInfinitySymbol = __NotNull(value); }
    }

    public String NegativeInfinitySymbol
    {
        get => __negativeInfinitySymbol;
        set { __CheckWritable(); __negativeInfinitySymbol = __NotNull(value); }
    }

    // The digits after the point of F, N (NumberDecimalDigits), P (PercentDecimalDigits) and C (CurrencyDecimalDigits)
    // when the format has no number of digits.
    public Int32 NumberDecimalDigits
    {
        get => __numberDecimalDigits;
        set { __CheckWritable(); __numberDecimalDigits = __CheckDigits(value); }
    }

    public Int32 PercentDecimalDigits
    {
        get => __percentDecimalDigits;
        set { __CheckWritable(); __percentDecimalDigits = __CheckDigits(value); }
    }

    public Int32 CurrencyDecimalDigits
    {
        get => __currencyDecimalDigits;
        set { __CheckWritable(); __currencyDecimalDigits = __CheckDigits(value); }
    }

    // The sizes of the groups of the digits of the integer part, from the right: {3} is 1,234,567; {3, 2} is 12,34,567. The last size
    // repeats, unless it is 0 (the digits that are left are not grouped).
    public Int32[] NumberGroupSizes
    {
        get => __Copy(__numberGroupSizes);
        set { __CheckWritable(); __numberGroupSizes = __CheckSizes(value); }
    }

    public Int32[] PercentGroupSizes
    {
        get => __Copy(__percentGroupSizes);
        set { __CheckWritable(); __percentGroupSizes = __CheckSizes(value); }
    }

    public Int32[] CurrencyGroupSizes
    {
        get => __Copy(__currencyGroupSizes);
        set { __CheckWritable(); __currencyGroupSizes = __CheckSizes(value); }
    }

    // The places of the sign and of the symbols, as the numbers of .NET: the tables below give the text of each (n is the number).
    //   NumberNegativePattern    0 (n)  1 -n  2 - n  3 n-  4 n -
    //   PercentPositivePattern   0 n %  1 n%  2 %n  3 % n
    //   PercentNegativePattern   0 -n %  1 -n%  2 -%n  3 %-n  4 %n-  5 n-%  6 n%-  7 -% n  8 n %-  9 % n-  10 % -n  11 n- %
    //   CurrencyPositivePattern  0 $n  1 n$  2 $ n  3 n $
    //   CurrencyNegativePattern  0 ($n)  1 -$n  2 $-n  3 $n-  4 (n$)  5 -n$  6 n-$  7 n$-  8 -n $  9 -$ n  10 n $-  11 $ n-  12 $ -n  13 n- $
    //                            14 ($ n)  15 (n $)  16 $- n
    // A culture can have a pattern that is not in the table: the getter gives the nearest (the first of the same text without the spaces).
    public Int32 NumberNegativePattern
    {
        get => __IndexOf(__numberNegatives, __numberNegativeShape, 1);
        set { __CheckWritable(); __numberNegativeShape = __ShapeAt(__numberNegatives, value); }
    }

    public Int32 PercentPositivePattern
    {
        get => __IndexOf(__percentPositives, __percentPositiveShape, 1);
        set { __CheckWritable(); __percentPositiveShape = __ShapeAt(__percentPositives, value); }
    }

    public Int32 PercentNegativePattern
    {
        get => __IndexOf(__percentNegatives, __percentNegativeShape, 1);
        set { __CheckWritable(); __percentNegativeShape = __ShapeAt(__percentNegatives, value); }
    }

    public Int32 CurrencyPositivePattern
    {
        get => __IndexOf(__currencyPositives, __currencyPositiveShape, 0);
        set { __CheckWritable(); __currencyPositiveShape = __ShapeAt(__currencyPositives, value); }
    }

    public Int32 CurrencyNegativePattern
    {
        get => __IndexOf(__currencyNegatives, __currencyNegativeShape, 1);
        set { __CheckWritable(); __currencyNegativeShape = __ShapeAt(__currencyNegatives, value); }
    }

    // The texts of the places (the number is #, the currency ¤, the percent %, the sign -): the formats N, P and C use them.
    internal String NumberNegativeShape => __numberNegativeShape;

    internal String PercentPositiveShape => __percentPositiveShape;

    internal String PercentNegativeShape => __percentNegativeShape;

    internal String CurrencyPositiveShape => __currencyPositiveShape;

    internal String CurrencyNegativeShape => __currencyNegativeShape;

    internal Int32[] NumberGroups => __numberGroupSizes;

    internal Int32[] PercentGroups => __percentGroupSizes;

    internal Int32[] CurrencyGroups => __currencyGroupSizes;

    private Void __CheckWritable()
    {
        if (__readOnly)
            throw new InvalidOperationException("the info is read only: Clone() makes one that can be changed");
    }

    private static String __NotNull(String? value)
    {
        if (value == null)
            throw new ArgumentException("the symbol is null");

        return value;
    }

    private static Int32 __CheckDigits(Int32 value)
    {
        if (value < 0 || value > 99)
            throw new OutOfRangeException();

        return value;
    }

    private static Int32[] __Copy(Int32[] sizes)
    {
        Int32[] copy = new Int32[sizes.Length];
        for (Int32 k = 0; k < sizes.Length; k++)
            copy[k] = sizes[k];

        return copy;
    }

    private static Int32[] __CheckSizes(Int32[]? sizes)
    {
        if (sizes == null || sizes.Length == 0)
            throw new ArgumentException("the sizes of the groups are null or empty");

        for (Int32 k = 0; k < sizes.Length; k++)
        {
            if (sizes[k] < 0 || sizes[k] > 9 || (sizes[k] == 0 && k != sizes.Length - 1))
                throw new ArgumentException("a size of a group is from 1 to 9 (0 only at the end)");
        }

        return __Copy(sizes);
    }

    private static String __ShapeAt(String[] table, Int32 index)
    {
        if (index < 0 || index >= table.Length)
            throw new OutOfRangeException();

        return table[index];
    }

    // The index of the shape in the table (the spaces and the marks of the direction do not matter); `fallback` when it is not there.
    private static Int32 __IndexOf(String[] table, String shape, Int32 fallback)
    {
        String key = __Normal(shape);

        for (Int32 k = 0; k < table.Length; k++)
        {
            if (table[k] == key)
                return k;
        }

        return fallback;
    }

    private static String __Normal(String shape)
    {
        Text.StringBuilder text = new Text.StringBuilder();

        for (Int32 k = 0; k < shape.Length; k++)
        {
            Char c = shape[k];

            if (c == '‎' || c == '‏' || c == '؜')
                continue;

            text.Append(c == ' ' || c == ' '? " " : c.ToString());
        }

        return text.ToString();
    }

    private static String[] __numberNegatives => new String[] { "(#)", "-#", "- #", "#-", "# -" };

    private static String[] __percentPositives => new String[] { "# %", "#%", "%#", "% #" };

    private static String[] __percentNegatives => new String[] { "-# %", "-#%", "-%#", "%-#", "%#-", "#-%", "#%-", "-% #", "# %-", "% #-", "% -#", "#- %" };

    private static String[] __currencyPositives => new String[] { "¤#", "#¤", "¤ #", "# ¤" };

    private static String[] __currencyNegatives => new String[] { "(¤#)", "-¤#", "¤-#", "¤#-", "(#¤)", "-#¤", "#-¤", "#¤-", "-# ¤", "-¤ #", "# ¤-", "¤ #-",
                                                                 "¤ -#", "#- ¤", "(¤ #)", "(# ¤)", "¤- #" };

    private String __negativeSign;

    private String __decimalSeparator;

    private String __groupSeparator;

    private String __percentSymbol;

    private String __currencySymbol;

    private String __nanSymbol;

    private String __positiveInfinitySymbol;

    private String __negativeInfinitySymbol;

    private Int32 __numberDecimalDigits;

    private Int32 __percentDecimalDigits;

    private Int32 __currencyDecimalDigits;

    private Int32[] __numberGroupSizes;

    private Int32[] __percentGroupSizes;

    private Int32[] __currencyGroupSizes;

    private String __numberNegativeShape;

    private String __percentPositiveShape;

    private String __percentNegativeShape;

    private String __currencyPositiveShape;

    private String __currencyNegativeShape;

    private Boolean __readOnly;

    private static NumberFormatInfo? __default;

    private static NumberFormatInfo? __invariant;
}

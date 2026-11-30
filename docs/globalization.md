# Cultures and time zones

## `CultureInfo`

The library has the invariant culture and 83 cultures of CLDR: 35 languages (neutral: `de`, `fr`, `ja` ...) and 48 specific ones (`de-DE`, `de-AT`,
`de-CH`, `en-GB`, `en-IN`, `fr-CA`, `pt-BR`, `zh-TW` ...); `CultureInfo.GetCultures(CultureTypes)` lists them. The data is the resource
`System.Globalization.cultures.bin` (15 KB compressed, made by `tools/gen_cultures.py` from the CLDR files: the script downloads nothing, the file is
committed).

* `CultureInfo.GetCultureInfo("de-DE")` (read only, the same object each time; the case of the name does not matter), `new CultureInfo(name)` (its
  `NumberFormat` and `DateTimeFormat` can be changed), `CreateSpecificCulture("pt")`, `Name`, `EnglishName`, `NativeName`, `DisplayName`,
  `TwoLetterISOLanguageName`, `ThreeLetterISOLanguageName`, `RegionName`, `ISOCurrencySymbol`, `Parent`, `IsNeutralCulture`.
  A name that is not known is a `CultureNotFoundException`.
* `CultureInfo.CurrentCulture` (and `CurrentUICulture`, `DefaultThreadCurrentCulture`) is **one for the program, not one for each thread**, and it is
  the invariant culture until the program sets another: the numbers and the dates are written as they were before the cultures (`$1,234.50`,
  `MM/dd/yyyy HH:mm:ss`). `ToString`, `Parse`, `String.Format` and the interpolated strings use it when they are not given a provider.
* A culture is an `IFormatProvider`: `x.ToString("N2", culture)`, `date.ToString("D", culture)`, `String.Format(culture, "{0:C}", price)`,
  `DateTime.Parse(text, culture)`.

## `NumberFormatInfo`

`NumberDecimalSeparator`, `NumberGroupSeparator`, `NegativeSign`, `PercentSymbol`, `CurrencySymbol`, `NaNSymbol`, the infinities,
`NumberDecimalDigits`, `PercentDecimalDigits`, `CurrencyDecimalDigits`; `NumberGroupSizes` (`{3}`, or `{3, 2}` for `12,34,567.89` in `en-IN`),
`PercentGroupSizes`, `CurrencyGroupSizes`; the places of the signs as the numbers of .NET: `NumberNegativePattern`, `PercentPositivePattern`,
`PercentNegativePattern`, `CurrencyPositivePattern`, `CurrencyNegativePattern`. The formats `N`, `P`, `C` and the custom `#,##0.00` follow them
(`1.234.567,89`, `1 234 567,89` with U+202F in `fr-FR`, `1.234,50 €` in `de-DE`, `￥1,234` in `ja-JP`). The decimal and the group separator of `P` and
`C` are the ones of `N`. `Clone()` gives an info that can be changed; the infos of the cultures and `InvariantInfo` are read only.

## `DateTimeFormatInfo`

`MonthNames`, `AbbreviatedMonthNames`, `DayNames`, `AbbreviatedDayNames`, `AMDesignator`, `PMDesignator`, `DateSeparator`, `TimeSeparator`,
`ShortDatePattern`, `LongDatePattern`, `ShortTimePattern`, `LongTimePattern`, `MonthDayPattern`, `YearMonthPattern`, `FirstDayOfWeek`. The letters of
`DateTime.ToString` are made of them: `d` short date, `D` long date, `t`/`T` short/long time, `G`/`g` date and time, `f`/`F` long date and time, `M`,
`Y`. The CLDR patterns are made .NET patterns (`yyyy年M月d日`, `dddd, d. MMMM yyyy`). The reading (`Parse`, `TryParse`) tries the short and the long
dates and times of the culture (the day, the month and the hour may have one digit), then ISO 8601. The no-break spaces and the narrow
no-break spaces (CLDR writes one before `AM`/`PM`) are the same as a space for the reading. The calendars other than the Gregorian one are not there.

`DateTime`, `DateTimeOffset`, `DateOnly` and `TimeOnly` implement `IFormattable` (`{0:d}` in `String.Format`).

## Time zones: `TimeZoneInfo`

The zones of the IANA database (the resource `tzdata.bin`, made by `tools/gen_tzdata.py`): the history of each zone and the POSIX rule of the years after
the last change. `TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris")` (the names of Windows too: `"Pacific Standard Time"`), `Local` (the zone of the system:
the native `Environment_TimeZone`), `Utc`, `GetSystemTimeZones()`, `GetUtcOffset`, `IsDaylightSavingTime`, `IsAmbiguousTime`, `IsInvalidTime`,
`ConvertTime`, `ConvertTimeFromUtc`, `ConvertTimeToUtc`, `BaseUtcOffset`, `SupportsDaylightSavingTime`. Checked against Python `zoneinfo` (888 instants and the
edges of six transitions).

A `DateTime` has **no kind** (it is a point of the calendar): the methods say what they take. `GetUtcOffset(DateTime)`, `IsDaylightSavingTime` and
`ConvertTimeFromUtc` take a UTC time; `ConvertTimeToUtc`, `IsAmbiguousTime` and `IsInvalidTime` take a time of the zone. `DateTime.Now`, `Today`,
`ToLocalTime()`, `ToUniversalTime()` use `TimeZoneInfo.Local`.

`DateTimeOffset` (a time and its offset): the operators, `ToOffset`, `UtcDateTime`, `ToUnixTimeSeconds/Milliseconds`, the formats (`zzz`, `K`, `O`, `R`)
and the reading of `+02:00`, `Z`.

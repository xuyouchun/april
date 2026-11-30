#!/usr/bin/env python3
"""Makes core_lib/System/Globalization/cultures.bin, the data of System.Globalization.CultureInfo: the names, the numbers and the dates of 90 cultures.

    python tools/gen_cultures.py <directory of the files of CLDR>

The directory has root.xml, en.xml ... (common/main of https://github.com/unicode-org/cldr) and supplementalData.xml (common/supplemental). The script
downloads nothing. The values of a culture are those of its file, then of the files that it inherits from (the region, the language, root).

The file is a raw deflate stream (zlib level 9) of text: the cultures one after the other, each of "@name" and lines "Key=Value" (the values do not
have a line break; "|" separates the items of a list). The file is committed: the build does not run this script.
"""
import os
import re
import sys
import unicodedata
import xml.etree.ElementTree as ET
import zlib

# name, the chain of the files (the first that has a value gives it), the territory (for the currency and the first day of the week).
CULTURES = [
    ("en-US", ["en"], "US"), ("en-GB", ["en_GB", "en_001", "en"], "GB"), ("en-AU", ["en_AU", "en_001", "en"], "AU"), ("en-CA", ["en_CA", "en_001", "en"], "CA"),
    ("en-IN", ["en_IN", "en_001", "en"], "IN"), ("de-DE", ["de"], "DE"), ("de-AT", ["de_AT", "de"], "AT"), ("de-CH", ["de_CH", "de"], "CH"),
    ("fr-FR", ["fr"], "FR"), ("fr-CA", ["fr_CA", "fr"], "CA"), ("fr-CH", ["fr_CH", "fr"], "CH"), ("es-ES", ["es_ES", "es"], "ES"),
    ("es-MX", ["es_MX", "es_419", "es"], "MX"), ("es-AR", ["es_AR", "es_419", "es"], "AR"), ("it-IT", ["it"], "IT"), ("pt-BR", ["pt"], "BR"),
    ("pt-PT", ["pt_PT", "pt"], "PT"), ("nl-NL", ["nl"], "NL"), ("sv-SE", ["sv"], "SE"), ("nb-NO", ["nb"], "NO"), ("da-DK", ["da"], "DK"),
    ("fi-FI", ["fi"], "FI"), ("pl-PL", ["pl"], "PL"), ("cs-CZ", ["cs"], "CZ"), ("hu-HU", ["hu"], "HU"), ("ru-RU", ["ru"], "RU"), ("uk-UA", ["uk"], "UA"),
    ("tr-TR", ["tr"], "TR"), ("el-GR", ["el"], "GR"), ("he-IL", ["he"], "IL"), ("ar-SA", ["ar"], "SA"), ("hi-IN", ["hi"], "IN"), ("th-TH", ["th"], "TH"),
    ("ja-JP", ["ja"], "JP"), ("ko-KR", ["ko"], "KR"), ("zh-CN", ["zh_Hans", "zh"], "CN"), ("zh-TW", ["zh_Hant"], "TW"), ("zh-HK", ["zh_Hant_HK", "zh_Hant"], "HK"),
    ("vi-VN", ["vi"], "VN"), ("id-ID", ["id"], "ID"), ("ro-RO", ["ro"], "RO"), ("bg-BG", ["bg"], "BG"), ("sk-SK", ["sk"], "SK"), ("hr-HR", ["hr"], "HR"),
    ("sl-SI", ["sl"], "SI"), ("lt-LT", ["lt"], "LT"), ("lv-LV", ["lv"], "LV"), ("et-EE", ["et"], "EE"),
]

# The neutral cultures: the language alone (the territory for the currency is the one of the main region).
NEUTRAL = [("en", ["en"], "US"), ("de", ["de"], "DE"), ("fr", ["fr"], "FR"), ("es", ["es"], "ES"), ("it", ["it"], "IT"), ("pt", ["pt"], "BR"), ("nl", ["nl"], "NL"),
           ("sv", ["sv"], "SE"), ("nb", ["nb"], "NO"), ("da", ["da"], "DK"), ("fi", ["fi"], "FI"), ("pl", ["pl"], "PL"), ("cs", ["cs"], "CZ"), ("hu", ["hu"], "HU"),
           ("ru", ["ru"], "RU"), ("uk", ["uk"], "UA"), ("tr", ["tr"], "TR"), ("el", ["el"], "GR"), ("he", ["he"], "IL"), ("ar", ["ar"], "SA"), ("hi", ["hi"], "IN"),
           ("th", ["th"], "TH"), ("ja", ["ja"], "JP"), ("ko", ["ko"], "KR"), ("zh", ["zh"], "CN"), ("vi", ["vi"], "VN"), ("id", ["id"], "ID"), ("ro", ["ro"], "RO"),
           ("bg", ["bg"], "BG"), ("sk", ["sk"], "SK"), ("hr", ["hr"], "HR"), ("sl", ["sl"], "SI"), ("lt", ["lt"], "LT"), ("lv", ["lv"], "LV"), ("et", ["et"], "EE")]

ISO3 = {"en": "eng", "de": "deu", "fr": "fra", "es": "spa", "it": "ita", "pt": "por", "nl": "nld", "sv": "swe", "nb": "nob", "da": "dan", "fi": "fin", "pl": "pol",
        "cs": "ces", "hu": "hun", "ru": "rus", "uk": "ukr", "tr": "tur", "el": "ell", "he": "heb", "ar": "ara", "hi": "hin", "th": "tha", "ja": "jpn", "ko": "kor",
        "zh": "zho", "vi": "vie", "id": "ind", "ro": "ron", "bg": "bul", "sk": "slk", "hr": "hrv", "sl": "slv", "lt": "lit", "lv": "lav", "et": "est"}

DAYS = ["sun", "mon", "tue", "wed", "thu", "fri", "sat"]


class Files:
    def __init__(self, directory):
        self.directory = directory
        self.cache = {}

    def get(self, name):
        if name not in self.cache:
            path = os.path.join(self.directory, name + ".xml")
            self.cache[name] = ET.parse(path).getroot() if os.path.exists(path) else None
        return self.cache[name]


def first(files, chain, xpath):
    """The text of the first element that the path finds in the files of the chain (an element that has `alt` is a variant: it is skipped)."""
    for name in chain + ["root"]:
        root = files.get(name)
        if root is None:
            continue

        for element in root.findall(xpath):
            if element.get("alt") is not None or element.get("draft") in ("unconfirmed", "provisional") and False:
                continue
            # The text that is three arrows says: the value of the parent (CLDR, the marker of inheritance).
            if element.text is not None and element.text != "" and element.text != "↑↑↑":
                return element.text
    return None


def standard_pattern(files, chain, container, length, item, extra=""):
    """The pattern of the format of a number that has no type (CLDR: the standard one; the others are the compact forms)."""
    for name in chain + ["root"]:
        root = files.get(name)
        if root is None:
            continue

        for holder in root.findall(".//numbers/" + container + "[@numberSystem='latn']/" + length):
            if holder.get("type") is not None:
                continue

            for format_element in holder.findall(item + extra):
                pattern = format_element.find("pattern")
                if pattern is not None and pattern.text and pattern.text != "↑↑↑":
                    return pattern.text
    return None


def gregorian(path):
    return ".//dates/calendars/calendar[@type='gregorian']/" + path


def to_net_date(pattern):
    """The pattern of CLDR as a pattern of .NET: y is yyyy, E is ddd, a is tt, L is M, the literals stay."""
    out = []
    i = 0
    while i < len(pattern):
        c = pattern[i]
        if c == "'":
            end = pattern.find("'", i + 1)
            while end >= 0 and end + 1 < len(pattern) and pattern[end + 1] == "'":
                end = pattern.find("'", end + 2)
            if end < 0:
                end = len(pattern) - 1
            out.append(pattern[i:end + 1])
            i = end + 1
            continue

        run = 1
        while i + run < len(pattern) and pattern[i + run] == c:
            run += 1

        if c == "y":
            out.append("yyyy" if run != 2 else "yy")
        elif c in ("M", "L"):
            out.append("M" * min(run, 4))
        elif c == "d":
            out.append("d" * min(run, 2))
        elif c in ("E", "c"):
            out.append("dddd" if run == 4 else "ddd")
        elif c in ("a", "b", "B"):
            out.append("tt")
        elif c == "H" or c == "k":
            out.append("H" * min(run, 2))
        elif c == "h" or c == "K":
            out.append("h" * min(run, 2))
        elif c in ("m", "s"):
            out.append(c * min(run, 2))
        elif c in ("z", "Z", "v", "V", "O", "X", "x"):
            pass
        elif c == "G":
            pass
        elif c.isascii() and c.isalpha():
            out.append("'" + c * run + "'")
        else:
            out.append(c * run)
        i += run

    return "".join(out).strip()


def number_pattern(pattern):
    """The groups of the integer part ("#,##0.###" -> [3]), the decimals (the least and the most)."""
    positive = pattern.split(";")[0]
    integer = positive.split(".")[0]
    groups = []
    if "," in integer:
        parts = integer.split(",")
        sizes = [len(p) for p in parts[1:]]
        groups = list(reversed(sizes))
        # the sizes are written from the right: the first is the primary group, the last one repeats
        groups = [sizes[-1]] + ([sizes[-2]] if len(sizes) > 1 else [])
    return groups


def build(files, name, chain, territory, english, supplemental):
    values = {}
    language = chain[-1].split("_")[0] if chain else name.split("-")[0]
    lang = name.split("-")[0]

    values["Name"] = name
    values["Language"] = lang
    values["Iso3"] = ISO3.get(lang, lang)
    values["Region"] = territory if "-" in name else ""

    # The names: English (the file en) and its own.
    english_language = first(files, ["en"], ".//localeDisplayNames/languages/language[@type='%s']" % lang) or lang
    english_territory = first(files, ["en"], ".//localeDisplayNames/territories/territory[@type='%s']" % territory) if "-" in name else None
    native_language = first(files, chain, ".//localeDisplayNames/languages/language[@type='%s']" % lang) or english_language
    native_territory = first(files, chain, ".//localeDisplayNames/territories/territory[@type='%s']" % territory) if "-" in name else None
    if name in ("zh-TW", "zh-HK"):
        english_language = "Chinese (Traditional)"

    values["EnglishName"] = english_language + (" (" + english_territory + ")" if english_territory else "")
    values["NativeName"] = native_language + (" (" + native_territory + ")" if native_territory else "")

    # The numbers.
    base = ".//numbers/symbols[@numberSystem='latn']/"
    values["Decimal"] = first(files, chain, base + "decimal") or "."
    values["Group"] = first(files, chain, base + "group") or ","
    values["Minus"] = first(files, chain, base + "minusSign") or "-"
    values["Percent"] = first(files, chain, base + "percentSign") or "%"
    values["NaN"] = first(files, chain, base + "nan") or "NaN"
    infinity = first(files, chain, base + "infinity") or "∞"
    values["PositiveInfinity"] = infinity
    values["NegativeInfinity"] = values["Minus"] + infinity

    decimal_pattern = standard_pattern(files, chain, "decimalFormats", "decimalFormatLength", "decimalFormat") or "#,##0.###"
    percent_pattern = standard_pattern(files, chain, "percentFormats", "percentFormatLength", "percentFormat") or "#,##0%"
    currency_pattern = standard_pattern(files, chain, "currencyFormats", "currencyFormatLength", "currencyFormat", "[@type='standard']") or "¤#,##0.00"

    sizes = number_pattern(decimal_pattern)
    values["GroupSizes"] = "|".join(str(s) for s in (sizes or [3]))

    def shape(pattern):
        """The pattern of the text of a number: # is the number, ¤ the currency symbol, % the sign of percent, - the minus sign."""
        parts = pattern.split(";")
        positive = parts[0]
        negative = parts[1] if len(parts) > 1 else "-" + positive
        positive = re.sub(r"[#,0.]+", "#", positive)
        negative = re.sub(r"[#,0.]+", "#", negative)
        return positive, negative

    values["NumberNegative"] = shape(decimal_pattern)[1]
    values["PercentPositive"], values["PercentNegative"] = shape(percent_pattern)
    values["CurrencyPositive"], values["CurrencyNegative"] = shape(currency_pattern)

    # The currency of the territory (and its digits: the yen has none).
    currency = supplemental["currency"].get(territory, "USD")
    values["CurrencyDecimals"] = str(supplemental["digits"].get(currency, supplemental["digits"].get("DEFAULT", 2)))
    symbol = first(files, chain, ".//numbers/currencies/currency[@type='%s']/symbol" % currency) or currency
    values["CurrencyCode"] = currency
    values["CurrencySymbol"] = symbol

    # The dates.
    months = []
    abbreviated = []
    for m in range(1, 13):
        months.append(first(files, chain, gregorian("months/monthContext[@type='format']/monthWidth[@type='wide']/month[@type='%d']" % m)) or str(m))
        abbreviated.append(first(files, chain, gregorian("months/monthContext[@type='format']/monthWidth[@type='abbreviated']/month[@type='%d']" % m)) or months[-1])
    values["Months"] = "|".join(months)
    values["MonthsShort"] = "|".join(abbreviated)

    days = []
    days_short = []
    for d in DAYS:
        days.append(first(files, chain, gregorian("days/dayContext[@type='format']/dayWidth[@type='wide']/day[@type='%s']" % d)) or d)
        days_short.append(first(files, chain, gregorian("days/dayContext[@type='format']/dayWidth[@type='abbreviated']/day[@type='%s']" % d)) or days[-1])
    values["Days"] = "|".join(days)
    values["DaysShort"] = "|".join(days_short)

    values["AM"] = first(files, chain, gregorian("dayPeriods/dayPeriodContext[@type='format']/dayPeriodWidth[@type='abbreviated']/dayPeriod[@type='am']")) or "AM"
    values["PM"] = first(files, chain, gregorian("dayPeriods/dayPeriodContext[@type='format']/dayPeriodWidth[@type='abbreviated']/dayPeriod[@type='pm']")) or "PM"

    def date_format(kind):
        return first(files, chain, gregorian("dateFormats/dateFormatLength[@type='%s']/dateFormat[@type='standard']/pattern" % kind)) or \
               first(files, chain, gregorian("dateFormats/dateFormatLength[@type='%s']/dateFormat/pattern" % kind))

    def time_format(kind):
        return first(files, chain, gregorian("timeFormats/timeFormatLength[@type='%s']/timeFormat[@type='standard']/pattern" % kind)) or \
               first(files, chain, gregorian("timeFormats/timeFormatLength[@type='%s']/timeFormat/pattern" % kind))

    short_date = to_net_date(date_format("short") or "M/d/y")
    # The short date of .NET has the year of 4 digits (the pattern "dd/MM/yy" of CLDR is "dd/MM/yyyy").
    short_date = short_date.replace("yyyy", "yy").replace("yy", "yyyy")
    values["ShortDate"] = short_date
    # LongDatePattern of .NET is the full format of CLDR (with the day of the week): "dddd, MMMM d, yyyy".
    values["LongDate"] = to_net_date(date_format("full") or "EEEE, MMMM d, y")
    values["ShortTime"] = to_net_date(time_format("short") or "h:mm a")
    values["LongTime"] = to_net_date(time_format("medium") or "h:mm:ss a")

    glue = first(files, chain, gregorian("dateTimeFormats/dateTimeFormatLength[@type='short']/dateTimeFormat[@type='standard']/pattern")) or \
        first(files, chain, gregorian("dateTimeFormats/dateTimeFormatLength[@type='short']/dateTimeFormat/pattern")) or "{1} {0}"
    glue_long = first(files, chain, gregorian("dateTimeFormats/dateTimeFormatLength[@type='long']/dateTimeFormat[@type='standard']/pattern")) or \
        first(files, chain, gregorian("dateTimeFormats/dateTimeFormatLength[@type='long']/dateTimeFormat/pattern")) or "{1} {0}"
    values["DateTimeGlue"] = to_net_date(glue.replace("{1}", "\x01").replace("{0}", "\x02")).replace("\x01", "{0}").replace("\x02", "{1}")
    values["DateTimeGlueLong"] = to_net_date(glue_long.replace("{1}", "\x01").replace("{0}", "\x02")).replace("\x01", "{0}").replace("\x02", "{1}")

    values["MonthDay"] = to_net_date(first(files, chain, gregorian("dateTimeFormats/availableFormats/dateFormatItem[@id='MMMMd']")) or "MMMM d")
    values["YearMonth"] = to_net_date(first(files, chain, gregorian("dateTimeFormats/availableFormats/dateFormatItem[@id='yMMMM']")) or "MMMM y")

    # The separators: the first character of the short date that is not a letter, and the one of the short time.
    separator = "/"
    for c in values["ShortDate"]:
        if not c.isalpha() and c not in "'" and unicodedata.category(c) != "Cf":
            separator = c
            break
    values["DateSeparator"] = separator
    values["TimeSeparator"] = ":"
    values["FirstDay"] = str(supplemental["first_day"].get(territory, 1))
    return values


def read_supplemental(path):
    root = ET.parse(path).getroot()
    currency = {}
    for region in root.findall(".//currencyData/region"):
        for item in region.findall("currency"):
            if item.get("to") is None and item.get("tender") != "false":
                currency[region.get("iso3166")] = item.get("iso4217")
                break

    digits = {}
    for item in root.findall(".//currencyData/fractions/info"):
        digits[item.get("iso4217")] = int(item.get("digits"))

    first_day = {}
    names = {"sun": 0, "mon": 1, "tue": 2, "wed": 3, "thu": 4, "fri": 5, "sat": 6}
    for item in root.findall(".//weekData/firstDay"):
        if item.get("alt") is not None:
            continue
        for territory in item.get("territories", "").split():
            first_day[territory] = names[item.get("day")]
    return {"currency": currency, "first_day": first_day, "digits": digits}


def main():
    directory = sys.argv[1]
    files = Files(directory)
    supplemental = read_supplemental(os.path.join(directory, "supplementalData.xml"))

    out = []
    for name, chain, territory in NEUTRAL + CULTURES:
        values = build(files, name, chain, territory, files.get("en"), supplemental)
        if "-" not in name:
            values["CurrencySymbol"] = "¤"
        out.append("@" + name)
        for key, value in values.items():
            out.append("%s=%s" % (key, value.replace("\n", " ")))
        out.append("")

    text = "\n".join(out).encode("utf-8")
    compressor = zlib.compressobj(9, zlib.DEFLATED, -15)
    packed = compressor.compress(text) + compressor.flush()

    here = os.path.dirname(os.path.abspath(__file__))
    path = os.path.join(here, "..", "core_lib", "System", "Globalization", "cultures.bin")
    with open(path, "wb") as f:
        f.write(packed)

    print("%d cultures, %d bytes (%d before the compression)" % (len(NEUTRAL) + len(CULTURES), len(packed), len(text)))


if __name__ == "__main__":
    main()

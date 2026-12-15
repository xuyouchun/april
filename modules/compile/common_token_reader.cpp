
#include <compile.h>
#include <algorithm.h>
#include <modules/common_token.h>
#include "common_token_chars.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;
    using namespace compile;

    typedef token_error_code_t e_t;
    typedef common_token_value_t w_t;

    ////////// ////////// ////////// ////////// //////////

    #define __Wt(value)  ((core::token_value_t)common_token_value_t::value)

    #define __NewObj(value, data)                                           \
        __new_token(value, p0, __p - p0, data) 

    #define __Nw_(value, data) (d = data, __NewObj(__Wt(value), d))         \

    #define __Nw(value)  __Nw_(value, nullptr)

    #define __Nws(value, values...)                                         \
        __NewObj(__Wt(__unknown__), __new_token_values_data(value, ##values))

    #define __Eqk_(keyword, data)                                           \
        do {                                                                \
            if (__equals_keyword(__p, _S(keyword)))                         \
            {                                                               \
                const size_t keyword_size = string_length(_S(keyword));     \
                __p += keyword_size - 1;                                    \
                return __new_token(__Wt(k_##keyword),                       \
                        p0, keyword_size, data);                            \
            }                                                               \
        } while (false)

    #define __Eqk(keyword)  __Eqk_(keyword, nullptr)

    #define __Eqks(keyword, value, values...)                               \
        do {                                                                \
            if (__equals_keyword(__p, _S(keyword)))                         \
            {                                                               \
                const size_t keyword_size = string_length(_S(keyword));     \
                __p += keyword_size - 1;                                    \
                return __Nws(value, ##values);                              \
            }                                                               \
        } while (false)


    namespace
    {
        // Parses the digits as a number of 128 bits (the two halves): false when it does not fit.
        bool __parse_u128(const string_t & digits, uint64_t & upper, uint64_t & lower)
        {
            upper = lower = 0;
            for (char_t c : digits)
            {
                uint64_t low_part  = (lower & 0xFFFFFFFFull) * 10 + (uint64_t)(c - _T('0'));
                uint64_t high_part = (lower >> 32) * 10 + (low_part >> 32);
                uint64_t carry = high_part >> 32;

                if (upper > (UINT64_MAX - carry) / 10)
                    return false;

                upper = upper * 10 + carry;
                lower = (high_part << 32) | (low_part & 0xFFFFFFFFull);
            }

            return true;
        }

        bool __is_hex(char_t c)
        {
            return (c >= _T('0') && c <= _T('9')) || (c >= _T('a') && c <= _T('f')) || (c >= _T('A') && c <= _T('F'));
        }

        // "0aff"hex: an even count of hexadecimal digits.
        bool __valid_hex(const string_t & s)
        {
            if (s.length() % 2 != 0)
                return false;

            for (char_t c : s)
            {
                if (!__is_hex(c))
                    return false;
            }

            return true;
        }

        // "AQID"b64: groups of four, = only at the end (one or two).
        bool __valid_base64(const string_t & s)
        {
            if (s.length() % 4 != 0)
                return false;

            size_t padding = 0;
            for (size_t k = 0; k < s.length(); k++)
            {
                char_t c = s[k];
                if (c == _T('='))
                {
                    if (k + 2 < s.length() || ++padding > 2)
                        return false;

                    continue;
                }

                if (padding > 0)
                    return false;

                if (!(al::is_digit(c) || (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('+') || c == _T('/')))
                    return false;
            }

            return true;
        }

        // "6f9619ff-8b86-d011-b42d-00c04fc964ff"guid: 32 digits, or the groups of 8-4-4-4-12, in braces or parentheses or not.
        bool __valid_guid(string_t s)
        {
            while (!s.empty() && al::is_whitespace(s.front()))
                s.erase(s.begin());

            while (!s.empty() && al::is_whitespace(s.back()))
                s.pop_back();

            if (s.length() >= 2 && ((s.front() == _T('{') && s.back() == _T('}')) || (s.front() == _T('(') && s.back() == _T(')'))))
                s = s.substr(1, s.length() - 2);

            if (s.length() == 36)
            {
                if (s[8] != _T('-') || s[13] != _T('-') || s[18] != _T('-') || s[23] != _T('-'))
                    return false;

                s.erase(23, 1);
                s.erase(18, 1);
                s.erase(13, 1);
                s.erase(8, 1);
            }

            return s.length() == 32 && __valid_hex(s);
        }

        // "1.2.3"v: two to four numbers that are separated by points.
        bool __valid_version(const string_t & s)
        {
            int parts = 1, digits = 0;
            for (char_t c : s)
            {
                if (c == _T('.'))
                {
                    if (digits == 0)
                        return false;

                    parts++;
                    digits = 0;
                }
                else if (al::is_digit(c))
                {
                    if (++digits > 9)
                        return false;
                }
                else
                {
                    return false;
                }
            }

            return digits > 0 && parts >= 2 && parts <= 4;
        }

        // The date, the time and the address of a literal are checked as the library reads them (System.DateOnly, TimeOnly, DateTime, TimeSpan,
        // Net.Uri): the forms that do not depend on the culture, so that the value of the literal is the same everywhere.

        // Reads from `s` at `k` between `min` and `max` digits as a number (the number of digits is `count`): false if there are fewer than `min`.
        bool __read_digits(const string_t & s, size_t & k, int min, int max, int & value, int * count = nullptr)
        {
            int n = 0;
            value = 0;

            while (k < s.length() && n < max && al::is_digit(s[k]))
            {
                value = value * 10 + (int)(s[k] - _T('0'));
                k++;
                n++;
            }

            if (count != nullptr)
                *count = n;

            return n >= min;
        }

        bool __valid_ymd(const string_t & s, size_t & k)
        {
            int y, m, d;
            if (!__read_digits(s, k, 4, 4, y) || k >= s.length() || s[k++] != _T('-') || !__read_digits(s, k, 1, 2, m)
                || k >= s.length() || s[k++] != _T('-') || !__read_digits(s, k, 1, 2, d))
                return false;

            if (y < 1 || m < 1 || m > 12 || d < 1)
                return false;

            static const int days[] = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
            bool leap = (y % 4 == 0 && y % 100 != 0) || y % 400 == 0;

            return d <= days[m - 1] + (m == 2 && leap? 1 : 0);
        }

        // H:mm:ss.FFFFFFF, H:mm:ss, H:mm (the seconds and the fraction are optional when `seconds` is not required).
        bool __valid_hms(const string_t & s, size_t & k, bool seconds_required)
        {
            int h, mi, se;
            if (!__read_digits(s, k, 1, 2, h) || h > 23 || k >= s.length() || s[k++] != _T(':') || !__read_digits(s, k, 2, 2, mi) || mi > 59)
                return false;

            if (k < s.length() && s[k] == _T(':'))
            {
                k++;
                if (!__read_digits(s, k, 2, 2, se) || se > 59)
                    return false;

                if (k < s.length() && s[k] == _T('.'))
                {
                    k++;
                    int f;
                    if (!__read_digits(s, k, 1, 7, f))
                        return false;
                }

                return true;
            }

            return !seconds_required;
        }

        string_t __trim_text(string_t s)
        {
            while (!s.empty() && al::is_whitespace(s.front()))
                s.erase(s.begin());

            while (!s.empty() && al::is_whitespace(s.back()))
                s.pop_back();

            return s;
        }

        // "2024-01-02"d: yyyy-M-d.
        bool __valid_date(const string_t & text)
        {
            string_t s = __trim_text(text);
            size_t k = 0;
            return __valid_ymd(s, k) && k == s.length();
        }

        // "10:30"t: H:mm, H:mm:ss, H:mm:ss.FFFFFFF.
        bool __valid_time(const string_t & text)
        {
            string_t s = __trim_text(text);
            size_t k = 0;
            return __valid_hms(s, k, false) && k == s.length();
        }

        // "2024-01-02T10:30:00"dt: yyyy-M-d, yyyy-M-d H:mm[:ss[.FFFFFFF]], yyyy-M-d'T'H:mm:ss[.FFFFFFF]['Z'].
        bool __valid_date_time(const string_t & text)
        {
            string_t s = __trim_text(text);
            size_t k = 0;
            if (!__valid_ymd(s, k))
                return false;

            if (k == s.length())
                return true;

            if (s[k] == _T(' '))
            {
                k++;
                return __valid_hms(s, k, false) && k == s.length();
            }

            if (s[k] != _T('T'))
                return false;

            k++;
            if (!__valid_hms(s, k, true))
                return false;

            if (k < s.length() && s[k] == _T('Z'))
                k++;

            return k == s.length();
        }

        // "1.02:03:04"ts: [-][d.]hh:mm[:ss[.fffffff]], or the days alone (as TimeSpan.Parse).
        bool __valid_time_span(const string_t & text)
        {
            string_t s = __trim_text(text);
            if (!s.empty() && s[0] == _T('-'))
                s.erase(s.begin());

            if (s.empty())
                return false;

            std::vector<string_t> parts;
            size_t from = 0;
            while (true)
            {
                string_t::size_type colon = s.find(_T(':'), from);
                if (colon == string_t::npos)
                {
                    parts.push_back(s.substr(from));
                    break;
                }

                parts.push_back(s.substr(from, colon - from));
                from = colon + 1;
            }

            auto digits = [](const string_t & x, size_t min, size_t max, int & value) {
                size_t k = 0;
                int n = 0;
                return __read_digits(x, k, (int)min, (int)max, value, &n) && k == x.length();
            };

            int days = 0, v;
            if (parts.size() == 1)
                return digits(parts[0], 1, 8, days) && days <= 10675199;

            if (parts.size() != 2 && parts.size() != 3)
                return false;

            string_t first = parts[0];
            string_t::size_type dot = first.find(_T('.'));
            if (dot != string_t::npos)
            {
                if (!digits(first.substr(0, dot), 1, 8, days))
                    return false;

                first = first.substr(dot + 1);
            }

            if (!digits(first, 1, 2, v) || v > 23 || !digits(parts[1], 1, 2, v) || v > 59)
                return false;

            if (parts.size() == 3)
            {
                string_t sec = parts[2];
                string_t::size_type point = sec.find(_T('.'));
                if (point != string_t::npos)
                {
                    if (!digits(sec.substr(point + 1), 1, 7, v))
                        return false;

                    sec = sec.substr(0, point);
                }

                if (!digits(sec, 1, 2, v) || v > 59)
                    return false;
            }

            return days <= 10675199;
        }

        // "http://example.com:8080/a?b"uri: an absolute http, https, ws or wss address that has a host (and a port of at most 65535).
        bool __valid_uri(const string_t & s)
        {
            size_t skip = 0;
            if (s.compare(0, 8, _T("https://")) == 0)
                skip = 8;
            else if (s.compare(0, 7, _T("http://")) == 0)
                skip = 7;
            else if (s.compare(0, 6, _T("wss://")) == 0)
                skip = 6;
            else if (s.compare(0, 5, _T("ws://")) == 0)
                skip = 5;
            else
                return false;

            string_t rest = s.substr(skip);
            string_t::size_type slash = rest.find(_T('/'));
            string_t::size_type question = rest.find(_T('?'));
            string_t::size_type cut = rest.length();

            if (slash == string_t::npos || (question != string_t::npos && question < slash))
                cut = question != string_t::npos? question : (slash != string_t::npos? slash : rest.length());
            else
                cut = slash;

            rest = rest.substr(0, cut);

            string_t::size_type colon = rest.rfind(_T(':'));
            if (colon != string_t::npos)
            {
                string_t port = rest.substr(colon + 1);
                if (port.empty() || port.length() > 5)
                    return false;

                int value = 0;
                for (char_t c : port)
                {
                    if (!al::is_digit(c))
                        return false;

                    value = value * 10 + (int)(c - _T('0'));
                }

                if (value > 65535)
                    return false;

                rest = rest.substr(0, colon);
            }

            return !rest.empty();
        }
    }

    // The suffix after a string ("abc"u8, "0aff"hex): the token has the text of the literal, the character 2, the suffix, the character 2, and the string.
    token_t * common_token_enumerator_t::__string_suffix(token_t * token)
    {
        if (token == nullptr || !__forms_on() || token->value != __Wt(cvalue))
            return token;

        token_data_t * data = token->data;
        if (data == nullptr || data->error != nullptr || data->value_type != cvalue_type_t::string || data->value == nullptr || !is_name_prefix(*__p))
            return token;

        const char_t * q = __p;
        while (al::is_word(*q))
            q++;

        string_t suffix(__p, (size_t)(q - __p));
        static const char_t * const suffixes[] = {
            _T("u8"), _T("d"), _T("t"), _T("ts"), _T("dt"), _T("guid"), _T("v"), _T("uri"), _T("hex"), _T("b64"), _T("re"),
        };

        bool known = false;
        for (const char_t * s : suffixes)
            known = known || suffix == s;

        // A word that is not a suffix is what it is (a name after a string is a mistake of the grammar, not of the lexer).
        if (!known)
            return token;

        string_t text = data->string_length == (size_t)-1?
                            string_t((const char_t *)data->value) : string_t((const char_t *)data->value, data->string_length);

        const char_t * error = nullptr;
        if (suffix == _T("guid") && !__valid_guid(text))
            error = _T("the text is not a guid");
        else if (suffix == _T("hex") && !__valid_hex(text))
            error = _T("the text is not an even count of hexadecimal digits");
        else if (suffix == _T("b64") && !__valid_base64(text))
            error = _T("the text is not in base 64");
        else if (suffix == _T("v") && !__valid_version(text))
            error = _T("the text is not a version (two to four numbers that are separated by points)");
        else if (suffix == _T("d") && !__valid_date(text))
            error = _T("the text is not a date (yyyy-M-d, a day that the month has)");
        else if (suffix == _T("t") && !__valid_time(text))
            error = _T("the text is not a time (H:mm, H:mm:ss or H:mm:ss.fffffff)");
        else if (suffix == _T("dt") && !__valid_date_time(text))
            error = _T("the text is not a date and a time (yyyy-M-d, yyyy-M-d H:mm:ss or yyyy-M-dTH:mm:ss, with a fraction of seconds and a Z at the end if wanted)");
        else if (suffix == _T("ts") && !__valid_time_span(text))
            error = _T("the text is not a time span ([-][d.]hh:mm[:ss[.fffffff]])");
        else if (suffix == _T("uri") && !__valid_uri(text))
            error = _T("the text is not an absolute http, https, ws or wss address");

        string_t result(1, (char_t)2);
        result += suffix;
        result += (char_t)2;
        result += text;

        const char_t * begin = token->code_unit.s;
        __p = q;

        token_data_t * suffixed = __new_token_data(result, error != nullptr? e_t::string_format_error : e_t::__default__, error);
        __form_read = true;
        return __new_token(__Wt(cvalue), begin, (int32_t)(__p - begin), suffixed);
    }

    // Reads a number, or a decimal (1.5m, 2m, 1e3m): the data is the text, with the character 1 before it.
    token_data_t * common_token_enumerator_t::__read_number_or_decimal()
    {
        const char_t * start = __p;
        const char_t * q = start;

        if (*q == _T('-') || *q == _T('+'))
            q++;

        // 0x1F, 0b101: not a decimal.
        if (*q == _T('0') && (q[1] == _T('x') || q[1] == _T('X') || q[1] == _T('b') || q[1] == _T('B')))
            return __read_number();

        int digits = 0;
        while (al::is_digit(*q) || *q == _T('_'))
        {
            if (*q != _T('_'))
                digits++;

            q++;
        }

        bool integer = true;
        if (*q == _T('.') && al::is_digit(q[1]))
        {
            integer = false;
            q++;
            while (al::is_digit(*q) || *q == _T('_'))
                q++;
        }

        if (*q == _T('e') || *q == _T('E'))
        {
            const char_t * r = q + 1;
            if (*r == _T('+') || *r == _T('-'))
                r++;

            if (al::is_digit(*r))
            {
                integer = false;
                while (al::is_digit(*r))
                    r++;

                q = r;
            }
        }

        // The forms of the language literals: 1.5f16 (Half), 2i (imaginary), 123i128 and 123u128 (Int128, UInt128), 123n (BigInteger).
        if (digits > 0 && __forms_on())
        {
            string_t form;
            if (q[0] == _T('f') && q[1] == _T('1') && q[2] == _T('6'))
                form = _T("f16");
            else if (integer && (q[0] == _T('i') || q[0] == _T('u')) && q[1] == _T('1') && q[2] == _T('2') && q[3] == _T('8'))
                form = string_t(q, 4);
            else if (integer && q[0] == _T('n'))
                form = _T("n");
            else if (q[0] == _T('i'))
                form = _T("i");

            if (!form.empty() && !al::is_word(q[form.length()]))
            {
                string_t text;
                for (const char_t * c = start; c < q; c++)
                {
                    if (*c != _T('_'))
                        text += *c;
                }

                e_t error_code = e_t::__default__;
                string_t value = text;

                // The integers of 128 bits are given as the two halves of 64 bits (the call of the library has no number of 128 bits).
                if (form == _T("i128") || form == _T("u128"))
                {
                    bool negative = text[0] == _T('-');
                    string_t digits_text = (text[0] == _T('-') || text[0] == _T('+'))? text.substr(1) : text;

                    uint64_t upper = 0, lower = 0;
                    bool fits = __parse_u128(digits_text, upper, lower);

                    if (form == _T("u128"))
                    {
                        if (negative)
                            error_code = e_t::numeric_format_error;
                        else if (!fits)
                            error_code = e_t::numeric_overflow;
                    }
                    else
                    {
                        // The largest is 2^127 - 1, and the smallest is -2^127.
                        const uint64_t sign_bit = (uint64_t)1 << 63;
                        if (!fits || upper > sign_bit || (upper == sign_bit && (lower != 0 || !negative)))
                            error_code = e_t::numeric_overflow;
                        else if (negative)
                        {
                            lower = ~lower + 1;
                            upper = ~upper + (lower == 0? 1 : 0);
                        }
                    }

                    std::string upper_text = std::to_string(upper), lower_text = std::to_string(lower);
                    value = string_t(upper_text.begin(), upper_text.end());
                    value += _T(',');
                    value += string_t(lower_text.begin(), lower_text.end());
                }

                string_t result(1, (char_t)2);
                result += form;
                result += (char_t)2;
                result += value;

                __p += (q + form.length() - start);
                __form_read = true;
                return __new_token_data(result, error_code);
            }
        }

        if (digits > 0 && (*q == _T('m') || *q == _T('M')) && !al::is_word(q[1]))
        {
            string_t text(1, (char_t)1);
            for (const char_t * c = start; c < q; c++)
            {
                if (*c != _T('_'))
                    text += *c;
            }

            __p += (q + 1 - start);
            return __new_token_data(text);
        }

        return __read_number();
    }

    // Starts again at a place: the left side is the token that was read before.
    void common_token_enumerator_t::restart(const char_t * place, const token_t * left)
    {
        __form_read = false;
        __p = place;
        __pending.clear();
        __next_token = nullptr;

        __left = left;
        __left_given = true;

        // The things that the token before says (see next()).
        // The token before can have more values (`and` that a language of the file also reads as a word): one of them is enough.
        auto is_word = [&](token_value_t value) {
            return value == __Wt(k_is) || value == __Wt(k_and) || value == __Wt(k_or) || value == __Wt(k_not);
        };

        __word_pending = false;
        if (left != nullptr)
        {
            __word_pending = is_word(left->value);

            const token_data_t * data = left->data;
            if (!__word_pending && data != nullptr && data->possible_values != nullptr)
            {
                for (const token_value_t * v = data->possible_values; *v != unknown_token_value && !__word_pending; v++)
                    __word_pending = is_word(*v);
            }
        }

        __square_pending = left != nullptr && left->value == __Wt(left_square);
    }

    // Returns the token that was made with the one that was read.
    token_t * common_token_enumerator_t::next_in_chain()
    {
        if (!__pending.empty())
        {
            token_t * token = __pending.front();
            __pending.pop_front();

            return token;
        }

        if (__next_token != nullptr)
        {
            token_t * token = __next_token;
            __next_token = nullptr;

            return token;
        }

        return nullptr;
    }

    // Returns whether it is the token of what cannot be read.
    bool common_token_enumerator_t::is_unknown(const token_t * token)
    {
        return token->value == __Wt(__default__);
    }

    // Reads at a place.
    void common_token_probe_t::read_at(const char_t * place, const token_t * left, token_candidates_t & candidates)
    {
        if (place >= __end)
            return;

        // The reader of the forms of the language literals: it reads at the places where a form can start, with the last token of the path (the token
        // before it may be one that another language read).
        bool forms_only = __enumerator->options.forms == common_forms_t::only;
        if (forms_only)
        {
            const char_t * p = place;
            while (p < __end && al::is_whitespace(*p))
                p++;

            if (p >= __end)
                return;

            char_t c = *p;
            if (!(c == _T('"') || c == _T('@') || c == _T('$') || c == _T('<') || c == _T('+') || c == _T('-') || is_numeric_prefix(c)
                    || __enumerator->tag_at(p) != nullptr))
                return;

            left = this->previous;
        }

        __enumerator->restart(place, left);

        token_t * token = __enumerator->next();
        if (token == nullptr)       // Only spaces are left.
            return;

        // A character that the language cannot read: it does not read here (the merged reader makes the token of the error when no one reads it).
        if (common_token_enumerator_t::is_unknown(token))
            return;

        // What the reader of the forms reads is the forms, the other readings are the ones of the languages that have them.
        if (forms_only && !__enumerator->form_read())
            return;

        token_candidate_t candidate;
        candidate.begin = token->code_unit.s;
        candidate.trivia = token->value == __Wt(comment);
        candidate.extends = forms_only;
        candidate.tokens.push_back(token);

        while (token_t * more = __enumerator->next_in_chain())
            candidate.tokens.push_back(more, __memory);

        candidate.length = (uint32_t)(__enumerator->position() - candidate.begin);
        candidates.push_back(std::move(candidate));
    }

    // The tag of a raw string at the place: the name of a tag, then the $ of the holes, then three quotes (no space between).
    const common_tag_t * common_token_enumerator_t::__tag_at(const char_t * p) const
    {
        if (options.tags == nullptr || !__forms_on())
            return nullptr;

        for (const common_tag_t & tag : *options.tags)
        {
            size_t length = 0;
            while (tag.name[length] != _T('\0') && p[length] == tag.name[length])
                length++;

            if (tag.name[length] != _T('\0'))
                continue;

            const char_t * q = p + length;
            while (*q == _T('$'))
                q++;

            if (q[0] == _T('"') && q[1] == _T('"') && q[2] == _T('"'))
                return &tag;
        }

        return nullptr;
    }

    // Reads the raw string that has a tag: p0 is at the name.
    token_t * common_token_enumerator_t::__read_tagged(const char_t * p0, const common_tag_t * tag)
    {
        __p = p0 + std::char_traits<char_t>::length(tag->name);

        int dollars = 0;
        while (*__p == _T('$'))
        {
            dollars++;
            __p++;
        }

        __tag = tag;
        token_t * token = __read_interpolated(p0, dollars, false);
        __form_read = true;

        return token;
    }

    // Whether this reader reads the forms of the language literals.
    bool common_token_enumerator_t::__forms_on() const
    {
        switch (options.forms)
        {
            case common_forms_t::none:
                return false;

            case common_forms_t::only:
                return true;

            default:
                return __file != nullptr && __file->has_literal_forms();
        }
    }

    // The value of the token before: a token that more languages read has more values, the one of them that tells the operand is taken.
    token_value_t common_token_enumerator_t::__left_value()
    {
        if (!__left_given)
            return __last_value();

        if (__left == nullptr)
            return unknown_token_value;

        if (__left->value == unknown_token_value && __left->data != nullptr && __left->data->possible_values != nullptr)
        {
            for (const token_value_t * v = __left->data->possible_values; *v != unknown_token_value; v++)
            {
                if (*v == __Wt(name) || *v == __Wt(cvalue) || *v == __Wt(right_bracket) || *v == __Wt(right_square))
                    return *v;
            }
        }

        return __left->value;
    }

    // Returns the next token.
    token_t * common_token_enumerator_t::next()
    {
        token_t * next_token;

        if (!__pending.empty())
        {
            next_token = __pending.front();
            __pending.pop_front();

            return next_token;
        }

        if (__next_token != nullptr)
            return next_token = __next_token, __next_token = nullptr, next_token;

        if (!__skip_whitespace())
            return nullptr;

        // The token after is, and, or, not: not is a keyword there (x is not null, x is int and not long), and not a name.
        bool __after_word = __word_pending;
        __word_pending = false;

        // The token after [.
        bool __after_square = __square_pending;
        __square_pending = false;

        char_t c;
        token_data_t * d;
        const __cptr_t p0 = __p;
        common_token_value_t value;

        // json"""...""" and the other tags of the raw strings.
        if (options.tags != nullptr)
        {
            if (const common_tag_t * tag = __tag_at(p0))
                return __read_tagged(p0, tag);
        }

        switch ((c = *__p++))
        {
            case _T('a'):
                __Eqk(abstract);
                __Eqk(as);
                __Eqks(await, __Wt(k_await), __Wt(name));
                __Eqks(add, __Wt(k_add), __Wt(name));
                __Eqks(async, __Wt(k_async), __Wt(name));
                if (__equals_keyword(__p, _S(and)))
                    __word_pending = true;

                __Eqks(and, __Wt(k_and), __Wt(name));

                // assembly is a keyword in [assembly: Attribute]: after [, and before :.
                if (__after_square && __equals_keyword(__p, _S(assembly)))
                {
                    const char_t * q = __p + 7;
                    while (al::is_whitespace(*q))
                        q++;

                    if (*q == _T(':'))
                    {
                        __p += 7;
                        return __new_token(__Wt(k_assembly), p0, 8, nullptr);
                    }
                }

                break;

            case _T('b'):
                __Eqk(base);
                __Eqk(break);
                __Eqk(byte);
                __Eqk(bool);
                break;

            case _T('c'):
                __Eqk(case);
                __Eqk(catch);
                __Eqk(char);
                __Eqk(checked);
                __Eqk(class);
                __Eqk(const);
                __Eqk(continue);
                break;

            case _T('d'):
                __Eqk(decimal);
                __Eqk(default);
                __Eqk(delegate);
                __Eqk(do);
                __Eqk(double);
                break;

            case _T('e'):
                __Eqk(else);
                __Eqk(enum);
                __Eqk(event);
                __Eqk(explicit);
                __Eqk(extern);
                break;

            case _T('f'):
                __Eqk(false);
                __Eqk(finally);
                __Eqk(fixed);
                __Eqk(float);
                __Eqk(for);
                __Eqk(foreach);
                __Eqk(from);
                break;

            case _T('g'):
                __Eqk(goto);
                __Eqks(get, __Wt(k_get), __Wt(name));
                __Eqks(global, __Wt(k_global), __Wt(name));
                break;

            case _T('i'):
                __Eqk(if);
                __Eqk(implicit);
                __Eqk(in);
                __Eqk(int);
                __Eqk(interface);
                __Eqk(internal);
                __Eqks(init, __Wt(k_init), __Wt(name));

                if (__equals_keyword(__p, _S(is)))
                {
                    __p += 1;
                    __word_pending = true;
                    return __new_token(__Wt(k_is), p0, 2, nullptr);
                }

                __Eqk(import);
                break;

            case _T('l'):
                __Eqk(lock);
                __Eqk(long);
                break;

            case _T('n'):
                __Eqk(namespace);
                __Eqk(new);
                __Eqks(nuint, __Wt(k_nuint), __Wt(name));
                __Eqks(nint, __Wt(k_nint), __Wt(name));

                // not is a keyword after is, and, or, not (x is not null, x is int and not long): not a name, a type that is declared
                // (x is not Int32 is not the declaration of Int32 of the type not). Elsewhere it is a keyword or a name, as and, or.
                if (__equals_keyword(__p, _S(not)))
                    __word_pending = true;

                if (__after_word)
                {
                    __Eqk(not);
                }
                else
                {
                    __Eqks(not, __Wt(k_not), __Wt(name));
                }

                __Eqk(null);
                break;

            case _T('o'):
                __Eqk(object);
                __Eqk(operator);
                __Eqk(out);
                __Eqk(override);
                if (__equals_keyword(__p, _S(or)))
                    __word_pending = true;

                __Eqks(or, __Wt(k_or), __Wt(name));
                break;

            case _T('p'):
                __Eqk(params);

                // partial is a keyword only before class, struct, interface and void (a partial method).
                if (__equals_keyword(__p, _S(partial)))
                {
                    const char_t * q = __p + 6;
                    while (al::is_whitespace(*q))
                        q++;

                    if ((*q == _T('c') && __equals_keyword(q + 1, _S(class)))
                        || (*q == _T('s') && __equals_keyword(q + 1, _S(struct)))
                        || (*q == _T('i') && __equals_keyword(q + 1, _S(interface)))
                        || (*q == _T('v') && __equals_keyword(q + 1, _S(void))))
                    {
                        __p += 6;
                        return __new_token(__Wt(k_partial), p0, 7, nullptr);
                    }
                }

                __Eqk(private);
                __Eqk(protected);
                __Eqk(public);
                break;

            case _T('r'):
                __Eqk(readonly);
                __Eqks(required, __Wt(k_required), __Wt(name));
                __Eqk(ref);
                __Eqk(return);
                __Eqks(remove, __Wt(k_remove), __Wt(name));
                __Eqks(raise, __Wt(k_raise), __Wt(name));
                break;

            case _T('s'):
                __Eqk(sbyte);
                __Eqk(sealed);
                __Eqks(scoped, __Wt(k_scoped), __Wt(name));
                __Eqk(short);
                __Eqk(sizeof);
                __Eqk(stackalloc);
                __Eqk(static);
                __Eqk(string);
                __Eqk(struct);
                __Eqk(switch);
                __Eqks(set, __Wt(k_set), __Wt(name));
                break;

            case _T('t'):
                __Eqk(this);
                __Eqk(throw);
                __Eqk(true);
                __Eqk(try);
                __Eqk(typeof);
                __Eqk(typedef);
                break;

            case _T('u'):
                __Eqk(uint);
                __Eqk(unchecked);
                __Eqk(ulong);
                __Eqk(unsafe);
                __Eqk(ushort);
                __Eqk(using);
                break;

            case _T('v'):
                __Eqk(virtual);
                __Eqk(void);
                __Eqk(volatile);
                __Eqk(var);
                break;

            case _T('w'):
                __Eqk(while);
                __Eqks(where, __Wt(k_where), __Wt(name));
                __Eqks(when, __Wt(k_when), __Wt(name));
                __Eqks(with, __Wt(k_with), __Wt(name));
                break;

            case _T('y'):
                __Eqks(yield, __Wt(k_yield), __Wt(name));
                break;

            case _T('('):   // (
                return __Nw(left_bracket);

            case _T(')'):   // )
                return __Nw(right_bracket);

            case _T('['):   // [
                __square_pending = true;
                return __Nw(left_square);

            case _T(']'):   // ]
                return __Nw(right_square);

            case _T('{'):   // {
                return __Nw(left_brace);

            case _T('}'):   // }
                return __Nw(right_brace);

            case _T('.'):   // .
                if (*__p == _T('.') && *(__p + 1) == _T('.'))
                {
                    __p += 2;
                    return __Nw(three_dots);
                }

                // The range: 1..3 .
                if (*__p == _T('.'))
                {
                    __p++;
                    return __Nw(dot_dot);
                }

                return __Nw(member_point);

            case _T(';'):   // ;
                return __Nw(semicolon);

            case _T(','):   // ,
                return __Nw(comma);

            case _T('?'):   // ?
                switch (*__p)
                {
                    case _T('?'):
                        if (*++__p == _T('='))
                        {
                            __p++;
                            return __Nw(null_coalescing_assign);
                        }
                        else
                        {
                            return __Nw(null_coalescing);
                        }

                    // ?. but not ?.5 (a condition that has a number).
                    case _T('.'):
                        if (!al::is_digit(*(__p + 1)))
                        {
                            __p++;
                            return __Nw(null_conditional);
                        }

                        return __Nw(question_mark);

                    // ?[ is the index of a member that can be null, but not the type int?[] .
                    case _T('['): {
                        const char_t * q = __p + 1;
                        while (al::is_whitespace(*q))
                            q++;

                        if (*q == _T(']') || *q == _T(','))
                            return __Nw(question_mark);

                        __p++;
                        return __Nw(question_square);
                    }

                    default:
                        return __Nw(question_mark);
                }
                break;

            case _T(':'):   // :
                switch (*__p)
                {
                    case _T(':'):
                        __p++;
                        return __Nw(double_colon);

                    default:
                        return __Nws(__Wt(question_colon), __Wt(base_mark));
                }
                break;

            case _T('<'):   // < <= << <<=
                switch (*__p)
                {
                    case _T('<'):
                        // A here document: <<END, the lines of the text, END.
                        if (is_name_prefix(__p[1]) && __forms_on())
                        {
                            token_value_t before = __left_value();
                            if (before != __Wt(name) && before != __Wt(cvalue) && before != __Wt(right_bracket) && before != __Wt(right_square))
                            {
                                if (token_data_t * here = __read_here_document())
                                {
                                    __form_read = true;
                                    return __Nw_(cvalue, here);
                                }
                            }
                        }

                        if (*++__p == _T('='))                   // <<=
                        {
                            __p++;
                            return __Nw(left_shift_assign);
                        }
                        else                                    // <<
                        {
                            return __Nw(left_shift);
                        }

                    case _T('='):
                        __p++;
                        return __Nw(less_equal);                // <=

                    default:
                        return __Nws(__Wt(less), __Wt(left_angle));
                }
                break;

            case _T('>'):   // > >= >> >>=
                switch (*__p)
                {
                    case _T('>'):
                        if (*++__p == _T('='))                  // >>=
                        {
                            __p++;
                            return __Nw(right_shift_assign);
                        }
                        else if (*__p == _T('>'))               // >>> >>>=
                        {
                            if (*++__p == _T('='))              // >>>=
                            {
                                __p++;
                                return __Nw(unsigned_right_shift_assign);
                            }

                            // Maybe > > > (three right angles) or >>> (unsigned right shift)
                            token_t * token = __Nws(__Wt(unsigned_right_shift), __Wt(right_angle));
                            __pending.push_back(__Nws(__Wt(empty), __Wt(right_angle)));
                            __pending.push_back(__Nws(__Wt(empty), __Wt(right_angle)));

                            return token;
                        }
                        else                                    // >>
                        {
                            // Maybe > > (two right angles) or >> (right shift)
                            token_t * token = __Nws(__Wt(right_shift), __Wt(right_angle));
                            __next_token = __Nws(__Wt(empty), __Wt(right_angle));

                            return token;
                        }

                    case _T('='):
                        __p++;
                        return __Nw(greater_equal);             // >=

                    default:
                        return __Nws(__Wt(greater), __Wt(right_angle));
                }
                break;

            case _T('+'):   // + ++ +=
                switch (*__p)
                {
                    case _T('+'):   // ++
                        __p++;
                        return __Nws(__Wt(left_increment), __Wt(right_increment));

                    case _T('='):   // +=
                        __p++;
                        return __Nw(add_assign);

                    default:
                        if (is_numeric_prefix(*__p)
                            && (value = (w_t)__left_value()) != w_t::name && value != w_t::cvalue)
                        {
                            __p--;
                            return __Nw_(cvalue, __read_number_or_decimal());
                        }

                        return __Nws(__Wt(add), __Wt(positive));
                }
                break;

            case _T('-'):   // - -- -=
                switch (*__p)
                {
                    case _T('-'):   // --
                        __p++;
                        return __Nws(__Wt(left_decrement), __Wt(right_decrement));

                    case _T('='):   // -=
                        __p++;
                        return __Nw(sub_assign);

                    // -> (C): a > that is alone (not >> or >=) after the - .
                    case _T('>'):
                        if (options.arrow != unknown_token_value && __p[1] != _T('>') && __p[1] != _T('='))
                        {
                            __p++;
                            return __NewObj(options.arrow, nullptr);
                        }

                        [[fallthrough]];

                    default:
                        if (is_numeric_prefix(*__p)
                            && (value = (w_t)__left_value()) != w_t::name && value != w_t::cvalue)
                        {
                            __p--;
                            return __Nw_(cvalue, __read_number_or_decimal());
                        }

                        return __Nws(__Wt(sub), __Wt(minus));
                }
                break;

            case _T('*'):   // * *=
                switch (*__p)
                {
                    case _T('='):   // *=
                        __p++;
                        return __Nw(mul_assign);

                    default:
                        return __Nw(mul);
                }
                break;

            case _T('#'):   // A directive is a comment: #nullable enable. Its effect is made when the token is on the code that is left.
            {
                token_data_t * directive = __read_line_comment();
                if (directive == nullptr)
                    directive = __new_data();

                directive->effects |= token_effect_nullable_directive;
                return __Nw_(comment, directive);
            }

            case _T('/'):   // // /* /= /
                switch (*__p)
                {
                    case _T('/'):   // //
                        __p++;
                        return __Nw_(comment, __read_line_comment());

                    case _T('*'):   // /*
                        __p++;
                        return __Nw_(comment, __read_multiline_comment());

                    case _T('='):   // /=
                        __p++;
                        return __Nw(div_assign);

                    default:        // /
                        return __Nw(div);
                }
                break;

            case _T('%'):   // % %=
                switch (*__p)
                {
                    case _T('='):   // %=
                        __p++;
                        return __Nw(mod_assign);

                    default:
                        return __Nw(mod);
                }
                break;

            case _T('"'):   // string
                // Three quotes: a raw string ("""...""").
                if (__p[0] == _T('"') && __p[1] == _T('"') && options.forms != common_forms_t::none)
                {
                    __p--;
                    return __string_suffix(__literal_form(__read_interpolated(p0, 0, false)));
                }

                return __string_suffix(__Nw_(cvalue, __read_string()));

            case _T('$'): {     // $"..{x}.."   $@"..."   $"""..{x}.."""   $$"""..{{x}}..""", or the token $
                if (options.forms == common_forms_t::none)
                    return __Nw(dollar);

                int dollars = 1, read = 0;
                while (*__p == _T('$'))
                {
                    dollars++;
                    __p++;
                    read++;
                }

                bool verbatim = false;
                if (*__p == _T('@'))
                {
                    verbatim = true;
                    __p++;
                    read++;
                }

                if (*__p == _T('"') && (dollars == 1 || (!verbatim && __p[1] == _T('"') && __p[2] == _T('"'))))
                    return __literal_form(__read_interpolated(p0, dollars, verbatim));

                // Not a string: the $ is the token that it was.
                for (; read > 0; read--)
                    __p--;

                return __Nw(dollar);
            }

            case _T('@'):   // multiline string
                if (options.forms == common_forms_t::none)
                    break;

                if (*__p == _T('$') && __p[1] == _T('"'))       // @$"..."
                {
                    __p++;
                    return __literal_form(__read_interpolated(p0, 1, true));
                }

                if (*__p == _T('"'))
                {
                    __p++;
                    return __string_suffix(__literal_form(__Nw_(cvalue, __read_multiline_string())));
                }
                else if (is_name_prefix(*__p))
                {
                    // @name: a verbatim identifier. It is a name, never a keyword, and its text has no @ (its place has it).
                    __read_name();
                    return __new_token_with_text(__Wt(name), p0, (int32_t)(__p - p0),
                                                    __new_string(string_t(p0 + 1, __p - p0 - 1)));
                }
                break;

            case _T('&'):   // & && &=
                switch (*__p)
                {
                    case _T('&'):
                        __p++;
                        return __Nw(logic_and);

                    case _T('='):
                        __p++;
                        return __Nw(bit_and_assign);

                    default:
                        return __Nw(bit_and);
                }
                break;

            case _T('|'):   // | || |=
                switch (*__p)
                {
                    case _T('|'):
                        __p++;
                        return __Nw(logic_or);

                    case _T('='):
                        __p++;
                        return __Nw(bit_or_assign);

                    default:
                        return __Nw(bit_or);
                }
                break;

            case _T('~'):   // ~
                return __Nw(bit_not);

            case _T('^'):   // ^ ^=
                switch (*__p)
                {
                    case _T('='):
                        __p++;
                        return __Nw(bit_xor_assign);

                    default:
                        return __Nw(bit_xor);
                }
                break;

            case _T('!'):   // ! !=
                switch (*__p)
                {
                    case _T('='):
                        __p++;
                        return __Nw(not_equal);

                    default:
                        return __Nws(__Wt(logic_not), __Wt(null_forgiving));
                }
                break;

            case _T('='):   // = ==
                switch (*__p)
                {
                    case _T('='):
                        __p++;
                        return __Nw(equal);

                    case _T('>'):
                        __p++;
                        return __Nw(arrow);                     // =>

                    default:
                        return __Nw(assign);
                }
                break;

            case _T('\''):  // char
                return __Nw_(cvalue, __read_char());

            case _T('`'):   // ``lq : the start of the code of an embedded language
                if (*__p == _T('`') && is_name_prefix(__p[1]))
                {
                    const char_t * q = __p + 1;
                    // The full name of a language has the namespace: ``System.Compiler.Languages.Linq .
                    while (al::is_word(*q) || (*q == _T('.') && is_name_prefix(q[1])))
                        q++;

                    // The parameters of the language, against its name: ``lq(case: insensitive) from ...
                    if (*q == _T('('))
                    {
                        // The parameters are short: up to their `)` (the text ends with a zero).
                        size_t n = 0;
                        while (n < 512 && q[n] != _T('\0') && q[n] != _T(')'))
                            n++;

                        if (q[n] == _T(')'))
                            n++;

                        lang_params_t ignored;
                        string_t message;
                        int used = parse_lang_params(q, n, ignored, message);
                        if (used > 0)
                            q += used;
                    }

                    if (al::is_whitespace(*q))
                    {
                        __p = q;
                        return __new_token(embed_token_value, p0, __p - p0, nullptr);
                    }
                }
                break;

        }

        if (is_numeric_prefix(c))
        {
            __p--;
            return __Nw_(cvalue, __read_number_or_decimal());
        }

        if (is_name_prefix(c))
            return __Nw_(name, __read_name());

        return __Nw_(__default__, __read_unknown());
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile


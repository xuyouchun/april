#include <compile.h>
#include <lib.h>
#include <algorithm.h>
#include <deque>
#include <functional>
#include <iostream>
#include "utils.h"
#include <modules/common_token.h>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef token_error_code_t e_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor.
    token_enumerator_base_t::token_enumerator_base_t(token_reader_context_t & context,
        lang_t * lang, const char_t * code, size_t length, const code_file_t * file)
       : __context(context), __lang(lang), __p(al::cptr(code, length)), __file(file)
       , __logger(context.compile_context, lang)
    { }

    // Returns the last token.
    const token_t * token_enumerator_base_t::__last()
    {
        return __tokens.last();
    }

    // Returns the last value.
    token_value_t token_enumerator_base_t::__last_value()
    {
        const token_t * w = __last();
        return w? w->value : unknown_token_value;
    }

    // Skips whitespaces.
    bool token_enumerator_base_t::__skip_whitespace()
    {
        char_t c;
        while ((c = *__p))
        {
            if (al::is_whitespace(c))
                __p++;
            else
                return true;
        }

        return false;
    }

    // Creates new token error.
    token_error_t * token_enumerator_base_t::__new_token_error(token_error_code_t error_code,
        const char_t * error_message)
    {
        if (error_code != token_error_code_t::__default__)
            return __token_errors.new_obj(error_code, error_message);

        return nullptr;
    }

    // Creates new token data.
    token_data_t * token_enumerator_base_t::__new_token_data(
        token_error_code_t error_code, const char_t * error_message)
    {
        token_data_t * data = __token_datas.new_obj();
        data->error = __new_token_error(error_code, error_message);
        return data;
    }

    // Creates new token data.
    token_data_t * token_enumerator_base_t::__new_token_data(
        cvalue_type_t value_type, const void * value,
        token_error_code_t error_code, const char_t * error_message)
    {
        token_data_t * data = __token_datas.new_obj();
        data->value_type = value_type;
        if (value_type == cvalue_type_t::number)
        {
            data->value = __values.new_obj(*(tvalue_t *)value);
        }
        else if (value_type == cvalue_type_t::string)
        {
            const string_t & s = *(const string_t *)value;
            data->value = __new_string(s);
            data->string_length = s.length();
        }
        else
        {
            data->value = value;
        }

        data->error = __new_token_error(error_code, error_message);
        return data;
    }

    // Creates new token data.
    token_data_t * token_enumerator_base_t::__new_token_data(const tvalue_t & value,
        token_error_code_t error_code, const char_t * error_message)
    {
        return __new_token_data(cvalue_type_t::number, (const void *)&value,
            error_code, error_message);
    }

    // Creates new token data.
    token_data_t * token_enumerator_base_t::__new_token_data(const string_t & value,
        token_error_code_t error_code, const char_t * error_message)
    {
        return __new_token_data(cvalue_type_t::string, (const void *)&value,
            error_code, error_message);
    }

    // Creates a string.
    const char_t * token_enumerator_base_t::__new_string(const string_t & s)
    {
        char_t * s0 = __strings.acquire(s.length() + 1);
        std::char_traits<char_t>::copy(s0, s.c_str(), s.length() + 1);
        return s0;
    }

    // Reads comment.
    token_data_t * token_enumerator_base_t::__read_line_comment()
    {
        char_t c;
        while ((c = *__p))
        {
            if (al::is_lineend(c))
                break;
            __p++;
        }

        return nullptr;
    }

    // Reads multi-line comment.
    token_data_t * token_enumerator_base_t::__read_multiline_comment()
    {
        char_t c;
        while ((c = *__p++))
        {
            if (c == _T('*') && *__p == _T('/'))
            {
                __p++;
                return nullptr;
            }
        }

        return __new_token_data(e_t::comment_end_missing);
    }

    // Reads a number.
    token_data_t * token_enumerator_base_t::__read_number()
    {
        typedef al::parse_numeric_error_code_t ne_t;

        tvalue_t * value = __values.new_obj();
        ne_t code = al::try_parse_numeric(__p, value);
        e_t error_code;

        switch (code)
        {
            case ne_t::success:
            case ne_t::__default__:
                error_code = e_t::__default__;
                break;

            case ne_t::overflow:
                error_code = e_t::numeric_overflow;
                break;

            case ne_t::format_error:
            default:
                error_code = e_t::numeric_format_error;
                break;
        }

        return __new_token_data(*value, error_code);
    }

    // Reads a name.
    token_data_t * token_enumerator_base_t::__read_name()
    {
        while (al::is_word(*__p))
        {
            __p++;
        }

        return nullptr;
    }

    // Reads unknown token.
    token_data_t * token_enumerator_base_t::__read_unknown()
    {
        char_t first_c = *(__p - 1);
        char_t c;

        while ((c = *__p))
        {
            if (c != first_c && !al::is_word(c))
            {
                break;
            }

            __p++;
        }

        return __new_token_data(e_t::unknown_token);
    }

    // Tries to escape char. \uXXXX is a character of 16 bits, \UXXXXXXXX is a character of the whole
    // Unicode: when the host has 16 bits it is two units (a pair of surrogates), the second is out_c2
    // (a character literal has none, it cannot have such a character).
    bool token_enumerator_base_t::__try_escape_char(char_t * out_c, char_t * out_c2)
    {
        if (out_c2 != nullptr)
            *out_c2 = _T('\0');

        switch (*__p++)
        {
            case _T('u'):
            case _T('U'): {
                int digits = *(__p - 1) == _T('u')? 4 : 8;
                uint32_t value = 0;

                for (int k = 0; k < digits; k++, __p++)
                {
                    char_t h = *__p;
                    uint32_t d;

                    if (h >= _T('0') && h <= _T('9'))       d = h - _T('0');
                    else if (h >= _T('a') && h <= _T('f'))  d = h - _T('a') + 10;
                    else if (h >= _T('A') && h <= _T('F'))  d = h - _T('A') + 10;
                    else                                    return false;

                    value = (value << 4) | d;
                }

                if (value > 0x10FFFF)
                    return false;

                if (value <= 0xFFFF || sizeof(char_t) > 2)
                {
                    *out_c = (char_t)value;
                    break;
                }

                // A host of 16 bits: a pair of surrogates.
                if (out_c2 == nullptr)
                    return false;

                value -= 0x10000;
                *out_c = (char_t)(0xD800 + (value >> 10));
                *out_c2 = (char_t)(0xDC00 + (value & 0x3FF));
            }   break;

            // The escapes of the language literals: \xHH (two hexadecimal digits) and \e (the character 27, escape).
            case _T('x'): {
                if (__file != nullptr && !__file->has_literal_forms())
                    return false;

                uint32_t value = 0;
                for (int k = 0; k < 2; k++, __p++)
                {
                    char_t h = *__p;
                    uint32_t d;

                    if (h >= _T('0') && h <= _T('9'))       d = h - _T('0');
                    else if (h >= _T('a') && h <= _T('f'))  d = h - _T('a') + 10;
                    else if (h >= _T('A') && h <= _T('F'))  d = h - _T('A') + 10;
                    else                                    return false;

                    value = (value << 4) | d;
                }

                *out_c = (char_t)value;
            }   break;

            case _T('e'):
                if (__file != nullptr && !__file->has_literal_forms())
                    return false;

                *out_c = (char_t)27;
                break;

            case _T('n'):
                *out_c = _T('\n');
                break;

            case _T('r'):
                *out_c = _T('\r');
                break;

            case _T('t'):
                *out_c = _T('\t');
                break;

            case _T('b'):
                *out_c = _T('\b');
                break;

            case _T('a'):
                *out_c = _T('\a');
                break;

            case _T('0'):
                *out_c = _T('\0');
                break;

            case _T('\\'):
                *out_c = _T('\\');
                break;

            case _T('"'):
                *out_c = _T('"');
                break;

            case _T('\''):
                *out_c = _T('\'');
                break;

            case _T('v'):
                *out_c = _T('\v');
                break;

            case _T('?'):
                *out_c = _T('?');
                break;

            case _T('f'):
                *out_c = _T('\f');
                break;

            default:
                return false;
        }

        return true;
    }

    // Reads a string.
    token_data_t * token_enumerator_base_t::__read_string()
    {
        char_t c, c1, c2;
        stringstream_t s;
        e_t error_code = e_t::__default__;
        const char_t * error_message = nullptr;

        while (true)
        {
            switch ((c = *__p))
            {
                case _T('\\'):
                    if ((c = *(++__p)) == _T('\0'))
                    {
                        error_code = e_t::string_format_error;
                        error_message = _T("unterminated string literal");
                        goto __end;
                    }
                    else if (__try_escape_char(&c1, &c2))
                    {
                        s << c1;

                        if (c2 != _T('\0'))
                            s << c2;
                    }
                    else
                    {
                        error_code = e_t::string_format_error;
                        error_message = __new_string(_T("unknown escape sequence \"\\%1%\""), c);
                    }
                    break;

                case _T('"'):
                    __p++;
                    goto __end;

                case _T('\0'):
                    error_code = e_t::string_format_error;
                    error_message = _T("unterminated string literal");
                    goto __end;

                default:
                    s << c;
                    __p++;
                    break;
            }
        }

    __end:
        return __new_token_data(s.str(), error_code, error_message);
    }

    // Reads multi-line string.
    token_data_t * token_enumerator_base_t::__read_multiline_string()
    {
        char_t c, c1;
        stringstream_t s;
        e_t error_code = e_t::__default__;
        const char_t * error_message = nullptr;

        while (true)
        {
            switch ((c = *__p))
            {
                case _T('"'):
                    if (*(++__p) == _T('"'))
                        s << *(__p++);
                    else
                        goto __end;

                    break;

                case _T('\0'):
                    error_code = e_t::string_format_error;
                    error_message = _T("unterminated string literal");
                    goto __end;

                default:
                    s << c;
                    __p++;
                    break;
            }
        }

    __end:
        return __new_token_data(s.str(), error_code, error_message);
    }

    // Reads a char.
    token_data_t * token_enumerator_base_t::__read_char()
    {
        char_t c;
        char_t ret_c = _T('\0');
        int c_count = 0;
        e_t error_code = e_t::__default__;
        const char_t * error_message;

        while (true)
        {
            switch ((c = *__p))
            {
                case _T('\''):
                    __p++;
                    goto __end;

                case _T('\\'):
                    if ((c = *(++__p)) == _T('\0'))
                    {
                        error_code = e_t::char_format_error;
                        error_message = _T("unterminated character literal");
                        goto __end;
                    }
                    else if (!__try_escape_char(&ret_c))
                    {
                        error_code = e_t::char_format_error;
                        error_message = __new_string(_T("unknown escape sequence \"\\%1%\""), c);
                    }
                    c_count++;
                    break;

                case _T('\r'): case _T('\n'): case _T('\0'):
                    error_code = e_t::char_format_error;
                    error_message = _T("unterminated character literal");
                    goto __end;

                default:
                    ret_c = *__p++;
                    c_count++;
                    break;
            }
        }

    __end:
        if (c_count == 0)
        {
            error_code = e_t::char_format_error;
            error_message = _T("empty character literal");
        }
        else if (c_count > 1)
        {
            error_code = e_t::char_format_error;
            error_message = _T("too many characters in a character literal");
        }

        // A Char has 16 bits: a character of the code that does not fit is a string.
        if (error_code == e_t::__default__ && (uint32_t)ret_c > 0xFFFF)
        {
            error_code = e_t::char_format_error;
            error_message = _T("the character does not fit in a Char, it is a string of two");
        }

        tvalue_t * value = __values.new_obj();
        *value = (rt_char_t)ret_c;
        return __new_token_data(*value, error_code, error_message);
    }

    ////////// ////////// ////////// ////////// //////////
    // contextual_keywords_t

    // Adds a keyword.
    void contextual_keywords_t::add(const char_t * text, token_value_t value, bool reserved)
    {
        _A(!al::is_empty(text));

        __items.push_back(__item_t {
            text, (size_t)string_t(text).length(), { value, reserved? unknown_token_value : __name_value, unknown_token_value }
            , { value, unknown_token_value }, { }
        });
    }

    // Adds a keyword that is reserved after some words.
    void contextual_keywords_t::add_after(const char_t * text, token_value_t value, std::vector<const char_t *> words)
    {
        add(text, value);
        __items.back().after = std::move(words);
    }

    // Returns the values of the token of a word that follows a word, or null.
    const token_value_t * contextual_keywords_t::find(const char_t * s, size_t length, const char_t * before, size_t before_length) const
    {
        for (const __item_t & item : __items)
        {
            if (item.length != length)
                continue;

            auto equal = [&](const char_t * a, const char_t * b, size_t n) {
                return __ignore_case?
                    std::equal(a, a + n, b, [](char_t x, char_t y) { return std::towlower((wint_t)x) == std::towlower((wint_t)y); })
                    : std::equal(a, a + n, b);
            };

            if (!equal(item.text, s, length))
                continue;

            if (before != nullptr)
            {
                for (const char_t * word : item.after)
                {
                    size_t n = string_t(word).length();
                    if (n == before_length && equal(word, before, n))
                        return item.reserved;
                }
            }

            return item.values;
        }

        return nullptr;
    }

    // Returns the values of the token of a word, or null.
    const token_value_t * contextual_keywords_t::find(const char_t * s, size_t length) const
    {
        for (const __item_t & item : __items)
        {
            if (item.length != length)
                continue;

            bool same = __ignore_case?
                std::equal(item.text, item.text + length, s, [](char_t a, char_t b) { return std::towlower((wint_t)a) == std::towlower((wint_t)b); })
                : std::equal(item.text, item.text + length, s);

            if (same)
                return item.values;
        }

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // contextual_keyword_reader_t

    namespace
    {
        // Token enumerator of a language that has contextual keywords: the names that are keywords are marked.
        class __keyword_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __keyword_enumerator_t(token_reader_context_t & context, token_enumerator_t * base,
                                                        const contextual_keywords_t & keywords)
                : __context(context), __base(base), __keywords(keywords)
            { }

            // Reads the next token.
            virtual token_t * next() override
            {
                token_t * token = __base->next();

                if (token != nullptr)
                {
                    const code_unit_t before = token->code_unit;
                    __mark(token);
                    __before_s = before.s;
                    __before_length = before.length > 0? (size_t)before.length : 0;
                }

                return token;
            }

            X_TO_STRING_IMPL(_T("keyword_enumerator_t"))

        private:
            token_reader_context_t &        __context;
            token_enumerator_t *            __base;
            const contextual_keywords_t &   __keywords;
            const char_t *                  __before_s = nullptr;       // The token before: the words that are reserved after it.
            size_t                          __before_length = 0;

            // The values of a token that has more than one (the keyword and the name of the contextual words of the host), or the one that it has.
            struct __values_t
            {
                token_value_t items[8];
            };

            static bool __is_word(const code_unit_t & cu)
            {
                if (cu.length <= 0)
                    return false;

                const char_t * s = cu.s;
                if (!((s[0] >= _T('a') && s[0] <= _T('z')) || (s[0] >= _T('A') && s[0] <= _T('Z')) || s[0] == _T('_')))
                    return false;

                for (int32_t k = 1; k < cu.length; k++)
                {
                    char_t c = s[k];
                    if (!((c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_') || (c >= _T('0') && c <= _T('9'))))
                        return false;
                }

                return true;
            }

            // Marks the word of the language: the token is its keyword, and what it was (a name, or a keyword of the host: the words belong to the language that
            // names them, the host has its own, docs/lang-vb.md), the analyzer takes the one that fits.
            void __mark(token_t * token)
            {
                const code_unit_t & cu = token->code_unit;

                if (token->value != __keywords.name_value())
                {
                    // A keyword of the host (or a name that the host reads with more values): the word of the language is one more value.
                    if (!__is_word(cu))
                        return;

                    const token_value_t * mine = __keywords.find(cu.s, (size_t)cu.length);
                    if (mine == nullptr)
                        return;

                    std::vector<token_value_t> originals;
                    if (token->value != unknown_token_value)
                    {
                        originals.push_back(token->value);
                    }
                    else if (token->data != nullptr && token->data->possible_values != nullptr)
                    {
                        for (const token_value_t * p = token->data->possible_values; *p != unknown_token_value && originals.size() < 6; p++)
                            originals.push_back(*p);
                    }
                    else
                    {
                        return;
                    }

                    auto * values = __context.new_obj<__values_t>();
                    size_t count = 0;
                    values->items[count++] = mine[0];
                    for (token_value_t value : originals)
                    {
                        if (value != mine[0])
                            values->items[count++] = value;
                    }

                    values->items[count] = unknown_token_value;

                    token_data_t * data = token->data != nullptr?
                        __context.new_obj<token_data_t>(*token->data)
                      : __context.new_obj<token_data_t>();

                    data->possible_values = values->items;

                    token->data  = data;
                    token->value = unknown_token_value;
                    return;
                }

                const token_value_t * values = __keywords.find(cu.s, (size_t)cu.length, __before_s, __before_length);
                if (values == nullptr)
                    return;

                token_data_t * data = token->data != nullptr?
                    __context.new_obj<token_data_t>(*token->data)
                  : __context.new_obj<token_data_t>();

                data->possible_values = values;

                token->data  = data;
                token->value = unknown_token_value;
            }
        };
    }

    // Returns token enumerator.
    token_enumerator_t * contextual_keyword_reader_t::read(const char_t * code, size_t length,
                                                            const code_file_t * file)
    {
        return new_contextual_keyword_enumerator(__context, __base->read(code, length, file), __keywords);
    }

    namespace
    {
        // The probe of the words: see new_contextual_keyword_probe.
        class __keyword_probe_t : public token_probe_t, public object_t
        {
        public:
            __keyword_probe_t(token_reader_context_t & context, const contextual_keywords_t & keywords, const char_t * code, size_t length,
                              const code_file_t * file)
                : __context(context), __keywords(keywords), __code(code), __length(length), __file(file)
            { }

            virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override
            {
                const char_t * end = __code + __length;
                if (place < __code || place >= end)
                    return;

                const char_t * p = place;
                while (p < end && al::is_whitespace(*p))
                    p++;

                if (p >= end || !__is_name_start(*p))
                    return;

                const char_t * q = p + 1;
                while (q < end && __is_name_char(*q))
                    q++;

                // The word before is the last token of the code on the path (of any language), not the last one that this language read.
                const token_t * before = previous;
                const token_value_t * values = before != nullptr && before->code_unit.length > 0?
                    __keywords.find(p, (size_t)(q - p), before->code_unit.s, (size_t)before->code_unit.length)
                  : __keywords.find(p, (size_t)(q - p));
                if (values == nullptr)
                    return;

                token_candidate_t candidate;
                candidate.begin = p;
                candidate.length = (uint32_t)(q - p);

                // A word that is not a name here (reserved): it has no name among its values.
                candidate.replaces = values[1] == unknown_token_value;
                candidate.tokens.push_back(__context.compile_context.new_obj<token_t>(
                    values[0], p, (int32_t)(q - p), (token_data_t *)nullptr, __file
                ));

                candidates.push_back(std::move(candidate));
            }

            X_TO_STRING_IMPL(_T("keyword_probe_t"))

        private:
            static bool __is_name_start(char_t c) { return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_'); }
            static bool __is_name_char(char_t c) { return __is_name_start(c) || (c >= _T('0') && c <= _T('9')); }

            token_reader_context_t &        __context;
            const contextual_keywords_t &   __keywords;
            const char_t *                  __code;
            size_t                          __length;
            const code_file_t *             __file;
        };
    }

    namespace
    {
        // Puts the tokens of the common vocabulary in the range of a language: a value of the vocabulary (a kind: 0 to common_size - 1) is `base + kind`. A value
        // that is already in a range is not changed (the tokens that are read twice are changed once).
        void __to_range(token_t * token, element_value_t base)
        {
            if (token == nullptr)
                return;

            if (token->value >= 0 && token->value < lang_token_range_t::common_size)
            {
                token->value = (token_value_t)(token->value + base);
            }
            else if (token->value == unknown_token_value && token->data != nullptr && token->data->possible_values != nullptr)
            {
                for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
                {
                    if (*v >= 0 && *v < lang_token_range_t::common_size)
                        *const_cast<token_value_t *>(v) = (token_value_t)(*v + base);
                }
            }
        }

        // The tokens of an enumerator, in the range of a language.
        class __ranged_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __ranged_enumerator_t(token_enumerator_t * base, element_value_t range) : __base(base), __range(range) { }

            virtual token_t * next() override
            {
                token_t * token = __base->next();
                __to_range(token, __range);
                return token;
            }

            X_TO_STRING_IMPL(_T("ranged_enumerator_t"))

        private:
            token_enumerator_t *    __base;
            element_value_t         __range;
        };

        // The probes of the readers of a member (in the order that they are given): what each reads at the place, the tokens of the common vocabulary in the
        // range of the language when the probe is the one of the common vocabulary.
        class __member_probe_t : public token_probe_t, public object_t
        {
        public:
            struct item_t { token_probe_t * probe; bool ranged; };

            __member_probe_t(std::vector<item_t> items, element_value_t range) : __items(std::move(items)), __range(range) { range_base = range; }

            virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override
            {
                for (item_t & item : __items)
                {
                    item.probe->previous = previous;
                    item.probe->newlines_are_tokens = newlines_are_tokens;

                    size_t count = candidates.size();
                    item.probe->read_at(place, left, candidates);

                    if (!item.ranged)
                        continue;

                    // What the vocabulary reads as more than one token (the `>>>` that can be a pair of `>`, a string with holes) is the reading of the language
                    // of the code: it is not read twice in a range that has no rule of it.
                    candidates.erase(std::remove_if(candidates.begin() + count, candidates.end(), [](const token_candidate_t & c) { return c.tokens.size() > 1; }), candidates.end());

                    for (size_t k = count; k < candidates.size(); k++)
                    {
                        for (token_t * token : candidates[k].tokens)
                        {
                            __to_range(token, __range);

                            // What the common vocabulary reads wrong is a reading that another language of the code can win over (the `'` of a comment of vb is
                            // not the beginning of a character).
                            if (token != nullptr && token->data != nullptr && token->data->error != nullptr)
                                candidates[k].unknown = true;
                        }
                    }
                }
            }

            virtual void literal_forms_elsewhere() override
            {
                for (item_t & item : __items)
                    item.probe->literal_forms_elsewhere();
            }

            X_TO_STRING_IMPL(_T("member_probe_t"))

        private:
            std::vector<item_t>     __items;
            element_value_t         __range;
        };

        // The reader of a member: the reader of the common vocabulary in the range of the language, and the reader of the words and the symbols of the language.
        class __member_reader_t : public token_reader_t, public object_t
        {
        public:
            __member_reader_t(token_reader_context_t & context, element_value_t range, token_reader_t * common, token_reader_t * own)
                : __context(context), __range(range), __common(common), __own(own)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
            {
                // A member is read at the places (probe): the merged reader puts the readings of the languages together. In a row only the common vocabulary is read.
                return __context.new_obj<__ranged_enumerator_t>(__common->read(code, length, file), __range);
            }

            virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
            {
                std::vector<__member_probe_t::item_t> items;

                if (token_probe_t * probe = __common->probe(code, length, file))
                    items.push_back({ probe, true });

                if (token_probe_t * probe = __own->probe(code, length, file))
                    items.push_back({ probe, false });

                return __context.new_obj<__member_probe_t>(std::move(items), __range);
            }

            virtual bool reads_literal_forms() override { return __common->reads_literal_forms() || __own->reads_literal_forms(); }
            virtual bool reads_newlines() override { return __common->reads_newlines() || __own->reads_newlines(); }

            X_TO_STRING_IMPL(_T("member_reader_t"))

        private:
            token_reader_context_t &    __context;
            element_value_t             __range;
            token_reader_t *            __common;
            token_reader_t *            __own;
        };
    }

    // The reader of a member of a file that reads the common vocabulary in its own range.
    token_reader_t * new_member_token_reader(token_reader_context_t & context, element_value_t base, token_reader_t * own)
    {
        token_reader_t * common = context.new_obj<common_token_reader_t>(context, nullptr);
        return context.new_obj<__member_reader_t>(context, base, common, own);
    }

    // The reader of a language over the services below it.
    token_reader_t * new_layered_token_reader(token_reader_context_t & context, token_reader_t * below, token_reader_t * member, token_reader_t * fallback)
    {
        std::vector<merged_token_member_t> members = { merged_token_member_t { below }, merged_token_member_t { member } };
        if (!merged_token_reader_t::can_read_all(members))
            return fallback;

        return context.new_obj<merged_token_reader_t>(context, std::move(members));
    }

    // The probe of the words of a language.
    token_probe_t * new_contextual_keyword_probe(token_reader_context_t & context, const contextual_keywords_t & keywords,
                                                            const char_t * code, size_t length, const code_file_t * file)
    {
        return context.new_obj<__keyword_probe_t>(context, keywords, code, length, file);
    }

    namespace
    {
        // The probe of the words and the symbols of a language: see new_contextual_symbol_probe.
        class __symbol_probe_t : public token_probe_t, public object_t
        {
        public:
            __symbol_probe_t(token_reader_context_t & context, token_probe_t * words, std::vector<contextual_symbol_t> symbols,
                             const char_t * code, size_t length, const code_file_t * file)
                : __context(context), __words(words), __symbols(std::move(symbols)), __code(code), __length(length), __file(file)
            { }

            virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override
            {
                __words->previous = previous;
                __words->newlines_are_tokens = newlines_are_tokens;
                __words->read_at(place, left, candidates);

                const char_t * end = __code + __length;
                if (place < __code || place >= end)
                    return;

                const char_t * p = place;
                while (p < end && al::is_whitespace(*p))
                    p++;

                for (const contextual_symbol_t & symbol : __symbols)
                {
                    size_t n = string_t(symbol.text).length();
                    if (p + n > end || !std::equal(symbol.text, symbol.text + n, p))
                        continue;

                    // `..` is not the beginning of `...`, `|` not of `||` and `|=`.
                    if (p + n < end && string_t(symbol.not_before).find(p[n]) != string_t::npos)
                        continue;

                    token_candidate_t candidate;
                    candidate.begin = p;
                    candidate.length = (uint32_t)n;
                    candidate.extends = symbol.extends;
                    candidate.tokens.push_back(__context.compile_context.new_obj<token_t>(
                        symbol.value, p, (int32_t)n, (token_data_t *)nullptr, __file
                    ));

                    candidates.push_back(std::move(candidate));
                    return;
                }
            }

            X_TO_STRING_IMPL(_T("symbol_probe_t"))

        private:
            token_reader_context_t &            __context;
            token_probe_t *                     __words;
            std::vector<contextual_symbol_t>    __symbols;
            const char_t *                      __code;
            size_t                              __length;
            const code_file_t *                 __file;
        };
    }

    token_probe_t * new_contextual_symbol_probe(token_reader_context_t & context, const contextual_keywords_t & keywords,
                                                std::vector<contextual_symbol_t> symbols,
                                                const char_t * code, size_t length, const code_file_t * file)
    {
        return context.new_obj<__symbol_probe_t>(
            context, new_contextual_keyword_probe(context, keywords, code, length, file), std::move(symbols), code, length, file
        );
    }

    // The enumerator that marks the names that are keywords of the tokens of another enumerator.
    token_enumerator_t * new_contextual_keyword_enumerator(token_reader_context_t & context, token_enumerator_t * base,
                                                            const contextual_keywords_t & keywords)
    {
        return context.new_obj<__keyword_enumerator_t>(context, base, keywords);
    }

    ////////// ////////// ////////// ////////// //////////
    // merged_token_reader_t

    namespace
    {
        // The tokens of a code that is read at a place by the probes of the languages, one token after the other.
        class __merged_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __merged_enumerator_t(token_reader_context_t & context, std::vector<token_probe_t *> probes, const char_t * code,
                                  size_t length, const code_file_t * file, std::function<string_t (token_value_t)> describe)
                : __context(context), __probes(std::move(probes)), __code(code), __place(code), __end(code + length)
                , __file(file), __describe(std::move(describe)), __lefts(__probes.size() + 1, nullptr)
            {
                // APRIL_DUMP_LANG=merged_tokens: all the tokens of the code are written when the code is read (the analyzer reads them one after
                // the other and stops at its first error), then they are given.
                const char * dump = std::getenv("APRIL_DUMP_LANG");
                if (dump != nullptr && std::string(dump) == "merged_tokens" && __describe != nullptr && !symbol_query_paused())
                {
                    while (token_t * token = __next())
                    {
                        __write(*token);
                        __loaded.push_back(token);
                    }

                    __dump = true;
                }
            }

            // Reads the next token.
            virtual token_t * next() override
            {
                if (__dump)
                {
                    if (__loaded.empty())
                        return nullptr;

                    token_t * token = __loaded.front();
                    __loaded.pop_front();

                    return token;
                }

                return __next();
            }

            X_TO_STRING_IMPL(_T("merged_enumerator_t"))

        private:
            token_reader_context_t &            __context;
            std::vector<token_probe_t *>        __probes;
            const char_t *                      __code;
            const char_t *                      __place;
            const char_t *                      __end;
            const code_file_t *                 __file;
            std::function<string_t (token_value_t)> __describe;
            std::vector<const token_t *>        __lefts;        // The last token that each language read on the path (null: it did not read the one before); the last one is the last token of the path.
            std::deque<token_t *>               __queue;
            std::deque<token_t *>               __loaded;       // The tokens that were written (APRIL_DUMP_LANG=merged_tokens).
            bool                                __dump = false;

            al::heap_t<token_t>                 __tokens;
            al::heap_t<token_data_t>            __datas;
            al::heap_t<token_error_t>           __errors;
            al::heap_t<token_value_t[]>         __values;
            std::deque<std::vector<std::vector<token_t *>>> __fork_lanes;   // The lanes of the fork tokens.

            struct __item_t
            {
                size_t              member;
                token_candidate_t   candidate;
            };

            // Whether a data says something about the token (a value, a text, an error), not only the values that the token can have.
            static bool __has_meaning(const token_data_t * data)
            {
                return data != nullptr && (data->value != nullptr || data->text != nullptr || data->error != nullptr);
            }

            // The token that has the values of the tokens: they are the same characters, read by more languages.
            token_t * __merge(const std::vector<__item_t> & group)
            {
                std::vector<token_value_t> values;

                for (const __item_t & item : group)
                {
                    // (A reading that has no token, a comment, gives no value.)
                    if (item.candidate.tokens.size() == 0)
                        continue;

                    const token_t * token = item.candidate.tokens[0];

                    // (A value is once in the list: two languages can read the same token, as the dots of a range.)
                    auto add = [&values](token_value_t value) {
                        if (std::find(values.begin(), values.end(), value) == values.end())
                            values.push_back(value);
                    };

                    if (token->value != unknown_token_value)
                    {
                        add(token->value);
                    }
                    else if (token->data != nullptr && token->data->possible_values != nullptr)
                    {
                        for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
                            add(*v);
                    }
                }

                const token_data_t * source = nullptr;
                for (const __item_t & item : group)
                {
                    if (item.candidate.tokens.size() > 0 && __has_meaning(item.candidate.tokens[0]->data))
                    {
                        source = item.candidate.tokens[0]->data;
                        break;
                    }
                }

                token_data_t * data = source != nullptr? __datas.new_obj(*source) : __datas.new_obj();
                data->possible_values = nullptr;

                // The same value read by all of them (the mark of a block, ``lq, that every reader of the code reads): it is a token of one value.
                if (values.size() == 1)
                {
                    const char_t * one_begin = group[0].candidate.begin;
                    return __tokens.new_obj(values[0], one_begin, (int32_t)(group[0].candidate.end() - one_begin), data, __file);
                }

                token_value_t * array = __values.acquire(values.size() + 1);
                std::copy(values.begin(), values.end(), array);
                array[values.size()] = unknown_token_value;
                data->possible_values = array;

                const char_t * begin = group[0].candidate.begin;
                const char_t * end = group[0].candidate.end();

                return __tokens.new_obj(unknown_token_value, begin, (int32_t)(end - begin), data, __file);
            }

            // What is read at a place: the tokens that the languages agree on, and the other readings.
            struct __read_t
            {
                token_chain_t                   tokens;         // The chain (the languages that read the same characters give one token).
                const char_t *                  begin = nullptr;
                const char_t *                  end = nullptr;
                bool                            ends_code = false;
                bool                            trivia = false; // A comment: no token.
                std::vector<const token_t *>    lefts;          // The last token that each language read, after it.
                std::vector<__item_t>           alternatives;   // The other readings of the place.
            };

            // The buffers of __read: they keep their memory between the readings (a reading is made for every token).
            token_candidates_t              __candidates;
            std::vector<__item_t>           __items_buffer, __alternatives_buffer, __group_buffer;
            std::vector<size_t>             __late_buffer;
            std::vector<char>               __present_buffer;
            __read_t                        __current;

            // The token of a character that no language reads: the character and the ones after it that are the same or are of a word (as the reader
            // of C reads an unknown token). False when only spaces are left.
            bool __unreadable(const char_t * place, const std::vector<const token_t *> & lefts, __read_t & out)
            {
                const char_t * begin = place;
                while (begin < __end && al::is_whitespace(*begin))
                    begin++;

                if (begin >= __end)
                    return false;

                const char_t * end = begin + 1;
                while (end < __end && (*end == *begin || al::is_word(*end)))
                    end++;

                token_data_t * data = __datas.new_obj();
                data->error = __errors.new_obj(token_error_code_t::unknown_token, (const char_t *)nullptr);

                out.tokens = token_chain_t();
                out.tokens.push_back(__tokens.new_obj(unreadable_token_value, begin, (int32_t)(end - begin), data, __file));
                out.begin = begin;
                out.end = end;
                out.ends_code = __probes.size() == 1 && __probes[0]->stops_at_unreadable();
                out.trivia = false;
                out.lefts.assign(lefts.size(), nullptr);
                out.alternatives.clear();

                return true;
            }

            // The languages that did not read the first reading of a place, and skipped it: they read an invisible token over it, as another reading of
            // the same characters. It is so when the first reading is made of blanks only (the end of a line of a language that has it as a token): the
            // languages that read a token after it (they begin after its end), and the ones that read nothing when only blanks are left. The reading of the
            // language that is first in the code is the first one, the others are alternatives.
            void __add_invisible_readings(std::vector<__item_t> & items, const std::vector<size_t> & late_members, const std::vector<char> & present,
                                          std::vector<__item_t> & alternatives)
            {
                if (items.empty())
                    return;

                size_t x = 0;
                for (size_t k = 1; k < items.size(); k++)
                {
                    if (items[k].candidate.end() < items[x].candidate.end())
                        x = k;
                }

                const token_candidate_t & first = items[x].candidate;
                if (first.trivia || first.tokens.empty() || first.length == 0)
                    return;

                for (const char_t * p = first.begin; p < first.end(); p++)
                {
                    if (!al::is_whitespace(*p))
                        return;
                }

                std::vector<size_t> members = late_members;

                // The languages that read nothing: nothing is left after the reading but blanks, they skipped it.
                bool blank_tail = true;
                for (const char_t * p = first.end(); p < __end; p++)
                {
                    if (!al::is_whitespace(*p))
                    {
                        blank_tail = false;
                        break;
                    }
                }

                if (blank_tail)
                {
                    for (size_t m = 0; m < present.size(); m++)
                    {
                        if (!present[m])
                            members.push_back(m);
                    }
                }

                if (members.empty())
                    return;

                std::sort(members.begin(), members.end());
                members.erase(std::unique(members.begin(), members.end()), members.end());

                std::vector<__item_t> invisible;
                for (size_t m : members)
                {
                    token_candidate_t candidate;
                    candidate.begin = first.begin;
                    candidate.length = first.length;
                    candidate.trivia = true;
                    invisible.push_back(__item_t { m, std::move(candidate) });
                }

                // The first language of the code has the first reading when it is one of the languages that skipped it.
                if (items.size() == 1 && invisible[0].member < items[0].member)
                {
                    alternatives.push_back(std::move(items[0]));
                    items.clear();
                    items.push_back(std::move(invisible[0]));
                    invisible.erase(invisible.begin());
                }

                for (__item_t & item : invisible)
                    alternatives.push_back(std::move(item));
            }

            // Reads at a place, with the tokens that the languages read before it. False when there is nothing to read.
            bool __read(const char_t * place, const std::vector<const token_t *> & lefts, bool with_alternatives, __read_t & out)
            {
                std::vector<__item_t> & items = __items_buffer, & alternatives = __alternatives_buffer, & group = __group_buffer;
                items.clear();
                alternatives.clear();
                group.clear();

                for (size_t m = 0; m < __probes.size(); m++)
                {
                    __candidates.clear();
                    __probes[m]->previous = lefts.back();
                    __probes[m]->read_at(place, lefts[m], __candidates);

                    for (token_candidate_t & candidate : __candidates)
                    {
                        if (__probes[m]->reads_forms)
                        {
                            for (token_t * token : candidate.tokens)
                                __spread_form(token);
                        }

                        bool alternative = candidate.alternative;
                        (alternative? alternatives : items).push_back(__item_t { m, std::move(candidate) });
                    }
                }

                // A reading that is an error of a language does not stop the readings of the others that begin after it (the `'` of a comment of vb is
                // the beginning of a character for the common vocabulary): it is left before the languages are put in order.
                if (items.size() > 1 && std::any_of(items.begin(), items.end(), [](const __item_t & item) { return !item.candidate.unknown; }))
                    items.erase(std::remove_if(items.begin(), items.end(), [](const __item_t & item) { return item.candidate.unknown; }), items.end());

                // No language reads the place: only spaces are left, or it is a character that no language can read (the token of the error is
                // made here, not by the languages: most of them cannot read most of the places).
                if (items.empty())
                    return __unreadable(place, lefts, out);

                // A reserved word of a language: the other readings of the same characters (the name) are dropped.
                if (items.size() > 1)
                {
                    for (size_t r = 0; r < items.size(); r++)
                    {
                        if (!items[r].candidate.replaces)
                            continue;

                        const char_t * r_begin = items[r].candidate.begin, * r_end = items[r].candidate.end();
                        items.erase(std::remove_if(items.begin(), items.end(), [&](const __item_t & item) {
                            return !item.candidate.replaces && item.candidate.begin == r_begin && item.candidate.end() == r_end;
                        }), items.end());

                        break;
                    }
                }

                // A reading that begins after another one ended is not read yet: the tokens are one after the other, it is read at the place where the other
                // ends. What it skipped (the characters before its first token) is not read by it: when the other reading is made of blanks only (the end of a line
                // of a language that has it as a token), the language skipped it as blanks, which is another reading of the same characters: it reads nothing there
                // (an invisible token). Both readings are given, the grammar tells which one the code is (a fork); the first language of the code is the first one.
                std::vector<size_t> & late_members = __late_buffer;
                late_members.clear();

                if (items.size() > 1)
                {
                    const char_t * first_end = nullptr;
                    for (const __item_t & item : items)
                    {
                        if (first_end == nullptr || item.candidate.end() < first_end)
                            first_end = item.candidate.end();
                    }

                    if (with_alternatives)
                    {
                        for (const __item_t & item : items)
                        {
                            if (item.candidate.begin >= first_end && item.candidate.length > 0)
                                late_members.push_back(item.member);
                        }
                    }

                    items.erase(std::remove_if(items.begin(), items.end(), [&](const __item_t & item) {
                        return item.candidate.begin >= first_end && item.candidate.length > 0;
                    }), items.end());
                }

                if (with_alternatives && __probes.size() > 1 && !items.empty() && al::is_whitespace(*items[0].candidate.begin))
                {
                    std::vector<char> & present = __present_buffer;
                    present.assign(__probes.size(), 0);
                    for (const __item_t & item : items)
                        present[item.member] = 1;

                    for (size_t m : late_members)
                        present[m] = 1;

                    __add_invisible_readings(items, late_members, present, alternatives);
                }

                // A reading that is an error of a language (a comment that is not closed) loses to the readings that are not.
                if (items.size() > 1 || !alternatives.empty())
                {
                    auto is_unknown = [](const __item_t & item) { return item.candidate.unknown; };

                    if (std::any_of(items.begin(), items.end(), [](const __item_t & item) { return !item.candidate.unknown; }))
                        items.erase(std::remove_if(items.begin(), items.end(), is_unknown), items.end());

                    alternatives.erase(std::remove_if(alternatives.begin(), alternatives.end(), is_unknown), alternatives.end());
                }

                if (items.size() > 1 || !alternatives.empty())
                {
                    // What the readings say about themselves, before any of them is dropped.
                    struct __view_t { const char_t * begin; const char_t * end; bool extends; bool error; bool single; };

                    auto view_of = [](const __item_t & item) {
                        const token_candidate_t & c = item.candidate;
                        bool single = c.tokens.size() == 1;
                        return __view_t { c.begin, c.end(), (bool)c.extends, single && c.tokens.size() > 0 && c.tokens[0]->data != nullptr && c.tokens[0]->data->error != nullptr, single };
                    };

                    std::vector<__view_t> views;
                    for (const __item_t & item : items)
                        views.push_back(view_of(item));

                    std::vector<__view_t> alternative_views;
                    for (const __item_t & item : alternatives)
                        alternative_views.push_back(view_of(item));

                    // A reading that extends the others (a suffix after a string): the readings that start at the same place and end before it are
                    // dropped, they are part of what it reads.
                    auto shorter = [&](const __view_t & v) {
                        for (const __view_t & other : views)
                        {
                            if (other.extends && other.begin == v.begin && other.end > v.end)
                                return true;
                        }

                        return false;
                    };

                    // A reading that has a lexical error (a number that has a suffix it does not know) loses to the reading of the same characters that has none.
                    auto loses = [&](const __view_t & v) {
                        if (!v.error)
                            return false;

                        for (const __view_t & other : views)
                        {
                            if (&other != &v && other.single && !other.error && other.begin == v.begin && other.end == v.end)
                                return true;
                        }

                        return false;
                    };

                    auto compact = [&](std::vector<__item_t> & list, const std::vector<__view_t> & list_views) {
                        size_t kept = 0;
                        for (size_t k = 0; k < list.size(); k++)
                        {
                            if (shorter(list_views[k]) || loses(list_views[k]))
                                continue;

                            if (kept != k)
                                list[kept] = std::move(list[k]);

                            kept++;
                        }

                        list.resize(kept);
                    };

                    compact(items, views);
                    compact(alternatives, alternative_views);
                }

                // The first language wins; the candidates that have the same end are the same characters.
                const char_t * end = items[0].candidate.end();
                bool merge = false;

                if (items.size() == 1)
                {
                    group.push_back(std::move(items[0]));
                }
                else
                {
                    // The languages that read the same characters give one token; the ones that read other characters are other readings of
                    // the place (the grammar tells which one the code is, docs/common-lexer.md L4).
                    for (__item_t & item : items)
                    {
                        if (item.candidate.end() == end)
                            group.push_back(std::move(item));
                        else if (with_alternatives)
                            alternatives.push_back(std::move(item));
                    }

                    // The chains are not put together (an interpolated string): the first one is taken. The same for what has a meaning of its own twice.
                    merge = group.size() > 1;
                    int meaning = 0;
                    int meaning_kind = -2;      // The token of the common vocabulary that the readings that have a meaning are: -2 none, -1 not the same.

                    for (const __item_t & item : group)
                    {
                        if (item.candidate.tokens.size() != 1 || item.candidate.trivia != group[0].candidate.trivia)
                            merge = false;

                        if (item.candidate.tokens.size() > 0 && __has_meaning(item.candidate.tokens[0]->data))
                        {
                            meaning++;

                            // Two languages that read the same characters as a constant (each in its range) give one token: the meaning is the one of the first.
                            int kind = lang_token_range_t::kind_of(item.candidate.tokens[0]->value);
                            meaning_kind = meaning_kind == -2 || meaning_kind == kind? kind : -1;
                        }
                    }

                    if (meaning > 1 && meaning_kind < 0)
                        merge = false;

                    if (!merge && group.size() > 1)
                        group.resize(1);
                }

                // The languages that read it have it as the token before.
                out.lefts.assign(lefts.begin(), lefts.end());
                out.begin = group[0].candidate.begin;
                out.end = end;
                out.ends_code = group[0].candidate.ends_code;
                out.trivia = group[0].candidate.trivia;
                out.tokens = token_chain_t();

                if (!group[0].candidate.tokens.empty())
                {
                    std::fill(out.lefts.begin(), out.lefts.end(), nullptr);
                    for (const __item_t & item : group)
                        out.lefts[item.member] = item.candidate.tokens.back();
                }

                if (merge)
                    out.tokens.push_back(__merge(group));
                else
                    out.tokens = group[0].candidate.tokens;

                // The last token of the path, whichever language read it.
                if (!out.tokens.empty())
                    out.lefts.back() = out.tokens.back();

                if (with_alternatives)
                    out.alternatives = alternatives;
                else
                    out.alternatives.clear();

                return true;
            }

            // The end of a line is read by the language of the file that has lines, and it ends the statements of every language that is a member of the
            // file: its token has the line end of each of them as a value (the names and the words are not shared, only this structure).
            void __spread_line_end(token_t * token)
            {
                if (token == nullptr || token->value == unknown_token_value)
                    return;

                const int line_end = (int)common_token_value_t::line_end;
                if (lang_token_range_t::kind_of(token->value) != line_end)
                    return;

                __spread(token, line_end);
            }

            // The token that the reader of the forms of the literals read (plain values, one or more: `+` of a lowered string has two): it is the same in every language
            // of the code.
            void __spread_form(token_t * token)
            {
                if (token == nullptr)
                    return;

                std::vector<int> kinds;
                if (token->value >= 0 && token->value < lang_token_range_t::common_size)
                {
                    kinds.push_back(token->value);
                }
                else if (token->value == unknown_token_value && token->data != nullptr && token->data->possible_values != nullptr)
                {
                    for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
                    {
                        if (*v >= 0 && *v < lang_token_range_t::common_size)
                            kinds.push_back(*v);
                    }
                }

                __spread(token, kinds);
            }

            void __spread(token_t * token, int kind)
            {
                __spread(token, std::vector<int> { kind });
            }

            // The token has the values of the kinds in the range of each language of the code.
            void __spread(token_t * token, const std::vector<int> & kinds)
            {
                std::vector<token_value_t> values;
                if (token->value != unknown_token_value)
                {
                    values.push_back(token->value);
                }
                else if (token->data != nullptr && token->data->possible_values != nullptr)
                {
                    for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
                        values.push_back(*v);
                }

                size_t original = values.size();
                for (token_probe_t * probe : __probes)
                {
                    if (probe == nullptr || probe->range_base < 0)
                        continue;

                    for (int kind : kinds)
                    {
                        token_value_t value = (token_value_t)(probe->range_base + kind);
                        if (std::find(values.begin(), values.end(), value) == values.end())
                            values.push_back(value);
                    }
                }

                if (values.size() == original)
                    return;

                token_data_t * data = token->data != nullptr? __datas.new_obj(*token->data) : __datas.new_obj();
                token_value_t * array = __values.acquire(values.size() + 1);
                std::copy(values.begin(), values.end(), array);
                array[values.size()] = unknown_token_value;
                data->possible_values = array;

                token->data = data;
                token->value = unknown_token_value;
            }

            // Takes what was read: the token (the rest of its chain is queued).
            token_t * __take(const __read_t & read)
            {
                for (token_t * token : read.tokens)
                    __spread_line_end(token);

                _A(read.end > __place);

                __lefts = read.lefts;
                __place = read.end;

                // A lexicon stops at its first error: when it is the only reader, nothing is read after it (as `tokenize` does).
                if (__probes.size() == 1 && read.ends_code)
                    __place = __end;

                // A comment that has no other reading is spaces.
                if (read.tokens.empty())
                    return __next();

                for (size_t k = 1; k < read.tokens.size(); k++)
                    __queue.push_back(read.tokens[k]);

                return read.tokens[0];
            }

            // The readings of a place that disagree: the lanes go on, each one with its own tokens, until they end in the same place.
            // After that the tokens are read once (with the tokens of the first lane before them: the readings of what follows are the same
            // in most of the languages, docs/common-lexer.md L2).
            token_t * __fork(const __read_t & first)
            {
                struct __lane_t
                {
                    token_chain_t                   tokens;
                    const char_t *                  pos;
                    bool                            ends_code;
                    std::vector<const token_t *>    lefts;
                };

                // The first thing of the code is a comment that a language reads as a token and another one reads as other tokens (`// x` and the two `/` of vb): there is
                // nothing before it that the grammar could go on from in a lane, the comment is the code (a file begins with its comment).
                if (std::all_of(__lefts.begin(), __lefts.end(), [](const token_t * left) { return left == nullptr; }))
                {
                    auto is_comment = [](const token_chain_t & tokens) {
                        return tokens.size() == 1 && lang_token_range_t::kind_of(tokens[0]->value) == (int)common_token_value_t::comment;
                    };

                    if (is_comment(first.tokens))
                    {
                        __read_t pick = first;
                        pick.alternatives.clear();
                        return __take(pick);
                    }

                    for (const __item_t & alternative : first.alternatives)
                    {
                        if (!is_comment(alternative.candidate.tokens))
                            continue;

                        __read_t pick = first;
                        pick.alternatives.clear();
                        pick.tokens = alternative.candidate.tokens;
                        pick.begin = alternative.candidate.begin;
                        pick.end = alternative.candidate.end();
                        pick.ends_code = alternative.candidate.ends_code;
                        return __take(pick);
                    }
                }

                std::vector<__lane_t> lanes;
                lanes.push_back(__lane_t { first.tokens, first.end, first.ends_code, first.lefts });

                const char_t * begin = first.begin;

                for (const __item_t & alternative : first.alternatives)
                {
                    const token_candidate_t & candidate = alternative.candidate;

                    __lane_t lane { candidate.tokens, candidate.end(), candidate.ends_code, __lefts };
                    if (!candidate.tokens.empty())
                    {
                        std::fill(lane.lefts.begin(), lane.lefts.end(), nullptr);
                        lane.lefts[alternative.member] = candidate.tokens.back();
                        lane.lefts.back() = candidate.tokens.back();
                    }

                    begin = std::min(begin, candidate.begin);
                    lanes.push_back(std::move(lane));
                }

                bool synced = false;
                for (int step = 0; step < 64 && !synced; step++)
                {
                    const char_t * low = lanes[0].pos, * high = lanes[0].pos;
                    for (const __lane_t & lane : lanes)
                    {
                        low = std::min(low, lane.pos);
                        high = std::max(high, lane.pos);
                    }

                    if (low == high)
                    {
                        synced = true;
                        break;
                    }

                    for (__lane_t & lane : lanes)
                    {
                        if (lane.pos != low)
                            continue;

                        __read_t more;
                        if (lane.pos >= __end || !__read(lane.pos, lane.lefts, false, more))
                        {
                            lane.pos = __end;
                            continue;
                        }

                        for (token_t * token : more.tokens)
                            lane.tokens.push_back(token, __context.memory());

                        lane.lefts = more.lefts;
                        lane.pos = (__probes.size() == 1 && more.ends_code)? __end : more.end;
                    }
                }

                // The code of a block (<%x ... %>) is read by the language that opens it, where the reader of the elements finds it: it is not in
                // a lane (a lane that has the opening of a block makes the first reading the one).
                for (const __lane_t & lane : lanes)
                {
                    for (const token_t * token : lane.tokens)
                    {
                        if (token != nullptr && token->value == embed_token_value)
                            synced = false;
                    }
                }

                // The lanes do not meet: the first reading is the one.
                if (!synced)
                    return __take(first);

                std::vector<std::vector<token_t *>> & lane_tokens = __fork_lanes.emplace_back();
                for (__lane_t & lane : lanes)
                {
                    for (token_t * token : lane.tokens)
                        __spread_line_end(token);

                    lane_tokens.push_back(std::vector<token_t *>(lane.tokens.begin(), lane.tokens.end()));
                }

                const char_t * join = lanes[0].pos;
                _A(join > __place);

                token_data_t * data = __datas.new_obj();
                data->lanes = &lane_tokens;

                __lefts = lanes[0].lefts;
                __place = join;

                return __tokens.new_obj(fork_token_value, begin, (int32_t)(join - begin), data, __file);
            }

            // Reads the next token of the code.
            token_t * __next()
            {
                if (!__queue.empty())
                {
                    token_t * token = __queue.front();
                    __queue.pop_front();

                    return token;
                }

                if (__place >= __end)
                    return nullptr;

                __read_t & read = __current;
                if (!__read(__place, __lefts, true, read))
                {
                    __place = __end;
                    return nullptr;
                }

                if (read.alternatives.empty())
                    return __take(read);

                return __fork(read);
            }

            // Writes a token: the languages that read it, the name of its value, its text, its place.
            void __write(const token_t & token, const char * indent = "")
            {
                string_t names;

                if (token.value == fork_token_value)
                {
                    std::cout << indent << "fork '" << string_convert<char_t, char>((string_t)token) << "'" << std::endl;

                    size_t lane_index = 0;
                    for (const std::vector<token_t *> & lane : *token.data->lanes)
                    {
                        std::cout << indent << "  lane " << lane_index++ << std::endl;
                        for (const token_t * lane_token : lane)
                            __write(*lane_token, "    ");
                    }

                    return;
                }

                // APRIL_DUMP_VALUES=1: the numbers of the values are written too (the range of the language that read a token is the number / 1024).
                static const bool numbers = std::getenv("APRIL_DUMP_VALUES") != nullptr;
                auto describe = [&](token_value_t v) { return numbers? __describe(v) + _T("#") + string_convert<char, char_t>(std::to_string((int)v)) : __describe(v); };

                if (token.value != unknown_token_value)
                {
                    names = describe(token.value);
                }
                else if (token.data != nullptr && token.data->possible_values != nullptr)
                {
                    for (const token_value_t * v = token.data->possible_values; *v != unknown_token_value; v++)
                        names += (names.empty()? _T("") : _T("|")) + describe(*v);
                }

                int line = 1, column = 1;
                for (const char_t * p = __code; p < token.code_unit.s; p++)
                {
                    if (*p == _T('\n'))
                        line++, column = 1;
                    else
                        column++;
                }

                string_t text((string_t)token);
                string_t shown;
                for (char_t c : text)
                {
                    switch (c)
                    {
                        case _T('\n'): shown += _T("\\n"); break;
                        case _T('\r'): shown += _T("\\r"); break;
                        case _T('\t'): shown += _T("\\t"); break;
                        default:       shown += c; break;
                    }
                }

                std::cout << indent << string_convert<char_t, char>(names) << " '" << string_convert<char_t, char>(shown) << "' " << line << ":" << column << std::endl;
            }
        };
    }

    // Returns whether all the readers can read at a place.
    bool merged_token_reader_t::can_read_all(const std::vector<merged_token_member_t> & members)
    {
        for (const merged_token_member_t & member : members)
        {
            if (member.reader == nullptr || member.reader->probe(_T(""), 0, nullptr) == nullptr)
                return false;
        }

        return true;
    }

    // The probe of all the members: what each of them reads at a place.
    token_probe_t * merged_token_reader_t::probe(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<__member_probe_t::item_t> items;
        for (const merged_token_member_t & member : __members)
        {
            if (token_probe_t * probe = member.reader->probe(code, length, file))
                items.push_back({ probe, false });
        }

        return __context.new_obj<__member_probe_t>(std::move(items), (element_value_t)-1);
    }

    bool merged_token_reader_t::reads_literal_forms()
    {
        for (const merged_token_member_t & member : __members)
        {
            if (member.reader->reads_literal_forms())
                return true;
        }

        return false;
    }

    bool merged_token_reader_t::reads_newlines()
    {
        for (const merged_token_member_t & member : __members)
        {
            if (member.reader->reads_newlines())
                return true;
        }

        return false;
    }

    // Returns token enumerator.
    token_enumerator_t * merged_token_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<token_probe_t *> probes;
        bool literal_forms = false;
        bool newlines = false;

        for (const merged_token_member_t & member : __members)
        {
            probes.push_back(member.reader->probe(code, length, file));
            literal_forms = literal_forms || member.reader->reads_literal_forms();
            newlines = newlines || member.reader->reads_newlines();
        }

        for (size_t k = 0; k < probes.size(); k++)
        {
            if (probes[k] != nullptr)
            {
                probes[k]->newlines_are_tokens = newlines;
                probes[k]->reads_forms = __members[k].reader->reads_literal_forms();
            }
        }

        // The forms of the language literals are read by the reader that has them: the others leave them.
        for (size_t k = 0; literal_forms && k < probes.size(); k++)
        {
            if (probes[k] != nullptr && !__members[k].reader->reads_literal_forms())
                probes[k]->literal_forms_elsewhere();
        }

        return __context.new_obj<__merged_enumerator_t>(__context, std::move(probes), code, length, file, __describe);
    }

    ////////// ////////// ////////// ////////// //////////

    // The tokens of a code that a probe reads at a place, one after the other.
    token_enumerator_t * new_probe_enumerator(token_reader_context_t & context, token_probe_t * probe,
                                              const char_t * code, size_t length, const code_file_t * file)
    {
        return context.new_obj<__merged_enumerator_t>(context, std::vector<token_probe_t *> { probe }, code, length, file, nullptr);
    }

    ////////// ////////// ////////// ////////// //////////
    // probe_driven_reader_t

    // Returns token enumerator.
    token_enumerator_t * probe_driven_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        token_probe_t * probe = __base->probe(code, length, file);
        if (probe == nullptr)
            return __base->read(code, length, file);

        return __context.new_obj<__merged_enumerator_t>(__context, std::vector<token_probe_t *> { probe }, code, length, file, nullptr);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile


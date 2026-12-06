#include <compile.h>
#include <lib.h>
#include <algorithm.h>
#include <deque>
#include <functional>
#include <iostream>
#include "utils.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef token_error_code_t e_t;

    ////////// ////////// ////////// ////////// //////////

    // Constructor.
    token_enumerator_base_t::token_enumerator_base_t(token_reader_context_t & context,
        lang_t * lang, const char_t * code, size_t length, const code_file_t * file)
       : __context(context), __lang(lang), __p(al::cptr(code, length)), __file(file)
       , __logger(context.compile_context, lang)
    {
        _A(lang != nullptr);
    }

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
    void contextual_keywords_t::add(const char_t * text, token_value_t value)
    {
        _A(!al::is_empty(text));

        __items.push_back(__item_t {
            text, (size_t)string_t(text).length(), { value, __name_value, unknown_token_value }
        });
    }

    // Returns the values of the token of a word, or null.
    const token_value_t * contextual_keywords_t::find(const char_t * s, size_t length) const
    {
        for (const __item_t & item : __items)
        {
            if (item.length == length && std::equal(item.text, item.text + length, s))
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

                if (token != nullptr && token->value == __keywords.name_value())
                    __mark(token);

                return token;
            }

            X_TO_STRING_IMPL(_T("keyword_enumerator_t"))

        private:
            token_reader_context_t &        __context;
            token_enumerator_t *            __base;
            const contextual_keywords_t &   __keywords;

            // Marks the name that is a keyword: the token is a keyword or a name, the analyzer takes the one that fits.
            void __mark(token_t * token)
            {
                const code_unit_t & cu = token->code_unit;

                const token_value_t * values = __keywords.find(cu.s, (size_t)cu.length);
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
        return __context.new_obj<__keyword_enumerator_t>(
            __context, __base->read(code, length, file), __keywords
        );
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
                , __file(file), __describe(std::move(describe)), __lefts(__probes.size(), nullptr)
            {
                // APRIL_DUMP_LANG=merged_tokens: all the tokens of the code are written when the code is read (the analyzer reads them one after
                // the other and stops at its first error), then they are given.
                const char * dump = std::getenv("APRIL_DUMP_LANG");
                if (dump != nullptr && std::string(dump) == "merged_tokens" && __describe != nullptr)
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
            std::vector<const token_t *>        __lefts;        // The last token that each language read on the path (null: it did not read the one before).
            std::deque<token_t *>               __queue;
            std::deque<token_t *>               __loaded;       // The tokens that were written (APRIL_DUMP_LANG=merged_tokens).
            bool                                __dump = false;

            al::heap_t<token_t>                 __tokens;
            al::heap_t<token_data_t>            __datas;
            al::heap_t<token_value_t[]>         __values;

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
                    const token_t * token = item.candidate.tokens[0];

                    if (token->value != unknown_token_value)
                    {
                        values.push_back(token->value);
                    }
                    else if (token->data != nullptr && token->data->possible_values != nullptr)
                    {
                        for (const token_value_t * v = token->data->possible_values; *v != unknown_token_value; v++)
                            values.push_back(*v);
                    }
                }

                const token_data_t * source = nullptr;
                for (const __item_t & item : group)
                {
                    if (__has_meaning(item.candidate.tokens[0]->data))
                    {
                        source = item.candidate.tokens[0]->data;
                        break;
                    }
                }

                token_data_t * data = source != nullptr? __datas.new_obj(*source) : __datas.new_obj();

                token_value_t * array = __values.acquire(values.size() + 1);
                std::copy(values.begin(), values.end(), array);
                array[values.size()] = unknown_token_value;
                data->possible_values = array;

                const char_t * begin = group[0].candidate.begin;
                const char_t * end = group[0].candidate.end;

                return __tokens.new_obj(unknown_token_value, begin, (int32_t)(end - begin), data, __file);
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

                std::vector<__item_t> items;
                for (size_t m = 0; m < __probes.size(); m++)
                {
                    token_candidates_t candidates;
                    __probes[m]->read_at(__place, __lefts[m], candidates);

                    for (token_candidate_t & candidate : candidates)
                        items.push_back(__item_t { m, std::move(candidate) });
                }

                if (items.empty())      // Only spaces are left.
                {
                    __place = __end;
                    return nullptr;
                }

                // What a language cannot read is taken when no language reads it.
                bool known = std::any_of(items.begin(), items.end(), [](const __item_t & item) { return !item.candidate.unknown; });
                if (known)
                    items.erase(std::remove_if(items.begin(), items.end(), [](const __item_t & item) { return item.candidate.unknown; }), items.end());

                // The first language wins; the candidates that have the same end are the same characters.
                std::vector<__item_t> group;
                const char_t * end = items[0].candidate.end;

                for (__item_t & item : items)
                {
                    if (item.candidate.end == end)
                        group.push_back(std::move(item));
                }

                // The chains are not put together (an interpolated string): the first one is taken. The same for what has a meaning of its own twice.
                bool merge = group.size() > 1;
                int meaning = 0;

                for (const __item_t & item : group)
                {
                    if (item.candidate.tokens.size() != 1 || item.candidate.trivia != group[0].candidate.trivia)
                        merge = false;

                    if (item.candidate.tokens.size() > 0 && __has_meaning(item.candidate.tokens[0]->data))
                        meaning++;
                }

                if (meaning > 1)
                    merge = false;

                if (!merge && group.size() > 1)
                    group.resize(1);

                // The languages that read it have it as the token before.
                std::fill(__lefts.begin(), __lefts.end(), nullptr);
                for (const __item_t & item : group)
                    __lefts[item.member] = item.candidate.tokens.back();

                _A(end > __place);
                __place = end;

                // A lexicon stops at its first error: when it is the only reader, nothing is read after it (as `tokenize` does).
                if (__probes.size() == 1 && group[0].candidate.ends_code)
                    __place = __end;

                if (merge)
                    return __merge(group);

                for (size_t k = 1; k < group[0].candidate.tokens.size(); k++)
                    __queue.push_back(group[0].candidate.tokens[k]);

                return group[0].candidate.tokens[0];
            }

            // Writes a token: the languages that read it, the name of its value, its text, its place.
            void __write(const token_t & token)
            {
                string_t names;

                if (token.value != unknown_token_value)
                {
                    names = __describe(token.value);
                }
                else if (token.data != nullptr && token.data->possible_values != nullptr)
                {
                    for (const token_value_t * v = token.data->possible_values; *v != unknown_token_value; v++)
                        names += (names.empty()? _T("") : _T("|")) + __describe(*v);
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

                std::cout << string_convert<char_t, char>(names) << " '" << string_convert<char_t, char>(shown) << "' " << line << ":" << column << std::endl;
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

    // Returns token enumerator.
    token_enumerator_t * merged_token_reader_t::read(const char_t * code, size_t length, const code_file_t * file)
    {
        std::vector<token_probe_t *> probes;
        for (const merged_token_member_t & member : __members)
            probes.push_back(member.reader->probe(code, length, file));

        return __context.new_obj<__merged_enumerator_t>(__context, std::move(probes), code, length, file, __describe);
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


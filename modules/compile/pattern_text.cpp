#include "compile.h"

// The text of a pattern that has parameters: the common way to write it (docs/lang-params.md). The merging of the patterns takes the text of a language as it
// is: a language that uses this makes the final text before it gives it.

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        // A line that is a directive: `%if key == value`, `%if key != value`, `%else`, `%end` (the spaces before it are free).
        struct __directive_t
        {
            enum class kind_t { none, if_, else_, end_ } kind = kind_t::none;
            string_t key, value;
            bool equal = true;
        };

        static bool __read_word(const char_t *& p, string_t & word)
        {
            while (*p == _T(' ') || *p == _T('\t'))
                p++;

            const char_t * begin = p;
            while (al::is_word(*p) || *p == _T('.') || *p == _T('-'))
                p++;

            word.assign(begin, p - begin);
            return !word.empty();
        }

        static bool __parse_directive(const string_t & line, __directive_t & d, string_t & error)
        {
            const char_t * p = line.c_str();
            while (*p == _T(' ') || *p == _T('\t'))
                p++;

            if (*p != _T('%'))
                return true;

            p++;
            string_t name;
            if (!__read_word(p, name))
                return true;

            if (name == _T("else") || name == _T("end"))
            {
                d.kind = name == _T("else")? __directive_t::kind_t::else_ : __directive_t::kind_t::end_;
                return true;
            }

            if (name != _T("if"))
                return true;           // (%public_end, %language: the directives of the patterns.)

            d.kind = __directive_t::kind_t::if_;
            if (!__read_word(p, d.key))
            {
                error = _T("%if needs a key");
                return false;
            }

            while (*p == _T(' ') || *p == _T('\t'))
                p++;

            if (p[0] == _T('=') && p[1] == _T('='))
                d.equal = true;
            else if (p[0] == _T('!') && p[1] == _T('='))
                d.equal = false;
            else
            {
                error = _T("%if needs == or != after the key");
                return false;
            }

            p += 2;
            if (!__read_word(p, d.value))
            {
                error = _T("%if needs a value after the operator");
                return false;
            }

            return true;
        }
    }

    // The final text of a pattern that has parameters.
    bool expand_pattern_text(const string_t & text, const lang_params_t & params, string_t & result, string_t & error)
    {
        struct frame_t { bool parent_on; bool cond; bool seen_else; };
        std::vector<frame_t> frames;

        result.clear();
        result.reserve(text.size());

        size_t pos = 0, line_no = 0;
        auto fail = [&](const string_t & message) {
            error = sprintf(_T("line %1%: %2%"), line_no, message);
            return false;
        };

        while (pos <= text.size())
        {
            string_t::size_type end = text.find(_T('\n'), pos);
            bool last = end == string_t::npos;
            string_t line = text.substr(pos, last? string_t::npos : end - pos);
            pos = last? text.size() + 1 : end + 1;
            line_no++;

            __directive_t d;
            string_t message;
            if (!__parse_directive(line, d, message))
                return fail(message);

            bool on = frames.empty() || (frames.back().parent_on && frames.back().cond);

            switch (d.kind)
            {
                case __directive_t::kind_t::if_: {
                    auto it = params.find(d.key);
                    if (it == params.end())
                        return fail(sprintf(_T("the key \"%1%\" is not a parameter of the language"), d.key));

                    frames.push_back(frame_t { on, (it->second == d.value) == d.equal, false });
                    line.clear();
                    break;
                }

                case __directive_t::kind_t::else_:
                    if (frames.empty() || frames.back().seen_else)
                        return fail(_T("%else without %if"));

                    frames.back().cond = !frames.back().cond;
                    frames.back().seen_else = true;
                    line.clear();
                    break;

                case __directive_t::kind_t::end_:
                    if (frames.empty())
                        return fail(_T("%end without %if"));

                    frames.pop_back();
                    line.clear();
                    break;

                default:
                    if (!on)
                    {
                        line.clear();
                        break;
                    }

                    // ${key}
                    for (string_t::size_type at = line.find(_T("${")); at != string_t::npos; at = line.find(_T("${"), at))
                    {
                        string_t::size_type close = line.find(_T('}'), at + 2);
                        if (close == string_t::npos)
                            return fail(_T("${ without }"));

                        string_t key = line.substr(at + 2, close - at - 2);
                        auto it = params.find(key);
                        if (it == params.end())
                            return fail(sprintf(_T("the key \"%1%\" is not a parameter of the language"), key));

                        line.replace(at, close - at + 1, it->second);
                        at += it->second.size();
                    }
                    break;
            }

            result += line;
            if (!last)
                result += _T('\n');
        }

        if (!frames.empty())
            return fail(_T("%if without %end"));

        return true;
    }

    // The parameters that a language is given where it is used: (key: value, key: "value").
    int parse_lang_params(const char_t * text, size_t length, lang_params_t & params, string_t & error)
    {
        if (length == 0 || text[0] != _T('('))
            return 0;

        auto is_space = [](char_t c) { return c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n'); };
        auto is_word  = [](char_t c) { return c == _T('_') || c == _T('.') || c == _T('-') || al::is_word(c) || c > 127; };

        size_t p = 1;
        auto skip = [&]() { while (p < length && is_space(text[p])) p++; };
        auto fail = [&](const char_t * message) { error = message; return -1; };

        while (true)
        {
            skip();
            if (p >= length)
                return fail(_T("the parameters are not closed: `)` is missing"));

            if (text[p] == _T(')'))
                return (int)(p + 1);

            size_t begin = p;
            while (p < length && is_word(text[p]))
                p++;

            if (p == begin)
                return fail(_T("a parameter has the form key: value"));

            string_t key(text + begin, p - begin);
            skip();
            if (p >= length || text[p] != _T(':'))
                return fail(_T("a parameter has the form key: value"));

            p++;
            skip();

            string_t value;
            if (p < length && text[p] == _T('"'))
            {
                size_t close = p + 1;
                while (close < length && text[close] != _T('"'))
                    close++;

                if (close >= length)
                    return fail(_T("the text of a value is not closed"));

                value.assign(text + p + 1, close - p - 1);
                p = close + 1;
            }
            else
            {
                size_t value_begin = p;
                while (p < length && is_word(text[p]))
                    p++;

                value.assign(text + value_begin, p - value_begin);
            }

            if (value.empty())
                return fail(_T("a parameter has the form key: value"));

            params[key] = value;
            skip();
            if (p < length && text[p] == _T(','))
                p++;
        }
    }

}   // X_ROOT_NS::modules::compile

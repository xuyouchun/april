#include "literal_check.h"
#include <set>

namespace X_ROOT_NS::modules::lang_literals {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        const char_t hole_value  = (char_t)0xE000;      // A hole where a value is (JSON), or in a content (XML).
        const char_t hole_string = (char_t)0xE001;      // A hole in a string (JSON), or in the value of an attribute (XML).

        // The reading of a text: the place, the template that is made, the error.
        class __checker_t
        {
        public:
            __checker_t(const string_t & text) : text(text) { }

            const string_t &    text;
            size_t              p = 0;
            string_t            out;
            string_t            error;
            int                 depth = 0;

            bool done() const { return p >= text.size(); }
            char_t peek(size_t k = 0) const { return p + k < text.size()? text[p + k] : (char_t)0; }

            // The error, with the line and the column of the place (they start at 1).
            bool fail(const string_t & message)
            {
                if (!error.empty())
                    return false;

                size_t line = 1, column = 1;
                for (size_t k = 0; k < p && k < text.size(); k++)
                {
                    if (text[k] == _T('\n'))
                        line++, column = 1;
                    else
                        column++;
                }

                error = message + _T(" (line ") + _F(_T("%1%"), line) + _T(", column ") + _F(_T("%1%"), column) + _T(")");
                return false;
            }

            // Where the text has what, from a place (none when it has not). The find of the string is not used: its npos is a 32-bit number in some builds.
            static const size_t none = (size_t)-1;

            size_t index_of(const char_t * what, size_t from) const
            {
                size_t n = std::char_traits<char_t>::length(what);

                for (size_t k = from; k + n <= text.size(); k++)
                {
                    if (text.compare(k, n, what) == 0)
                        return k;
                }

                return none;
            }

            bool starts_with(const char_t * s) const
            {
                size_t n = std::char_traits<char_t>::length(s);
                return text.compare(p, n, s) == 0;
            }

            void copy(size_t count = 1)
            {
                out.append(text, p, count);
                p += count;
            }

            static const int max_depth = 512;
        };

        ////////// ////////// ////////// ////////// //////////
        // JSON

        class __json_t : public __checker_t
        {
        public:
            using __checker_t::__checker_t;

            bool run()
            {
                if (!value())
                    return false;

                spaces();
                if (!done())
                    return fail(_T("unexpected characters after the value"));

                return true;
            }

        private:
            void spaces()
            {
                while (!done() && (peek() == _T(' ') || peek() == _T('\t') || peek() == _T('\n') || peek() == _T('\r')))
                    copy();
            }

            bool value()
            {
                spaces();

                switch (peek())
                {
                    case _T('{'):   return object();
                    case _T('['):   return array();
                    case _T('"'):   return string();

                    case hole_value:
                        copy();
                        return true;

                    case _T('t'):   return word(_T("true"));
                    case _T('f'):   return word(_T("false"));
                    case _T('n'):   return word(_T("null"));

                    default:
                        if (peek() == _T('-') || al::is_digit(peek()))
                            return number();

                        return fail(done()? _T("a value is expected") : _T("a value is expected, it is not a JSON value"));
                }
            }

            bool word(const char_t * w)
            {
                if (!starts_with(w))
                    return fail(_T("it is not a JSON value"));

                copy(std::char_traits<char_t>::length(w));
                return true;
            }

            bool number()
            {
                if (peek() == _T('-'))
                    copy();

                if (peek() == _T('0'))
                    copy();
                else if (al::is_digit(peek()))
                    while (al::is_digit(peek()))
                        copy();
                else
                    return fail(_T("a digit is expected in a number"));

                if (peek() == _T('.'))
                {
                    copy();
                    if (!al::is_digit(peek()))
                        return fail(_T("a digit is expected after the point of a number"));

                    while (al::is_digit(peek()))
                        copy();
                }

                if (peek() == _T('e') || peek() == _T('E'))
                {
                    copy();
                    if (peek() == _T('+') || peek() == _T('-'))
                        copy();

                    if (!al::is_digit(peek()))
                        return fail(_T("a digit is expected in the exponent of a number"));

                    while (al::is_digit(peek()))
                        copy();
                }

                return true;
            }

            bool string()
            {
                copy();     // "

                while (true)
                {
                    char_t c = peek();

                    if (done())
                        return fail(_T("the string is not closed"));

                    if (c == _T('"'))
                    {
                        copy();
                        return true;
                    }

                    if (c == hole_value)
                    {
                        out += hole_string;
                        p++;
                        continue;
                    }

                    if (c < 0x20)
                        return fail(_T("a control character is not allowed in a string"));

                    if (c == _T('\\'))
                    {
                        copy();
                        char_t e = peek();

                        if (e == _T('"') || e == _T('\\') || e == _T('/') || e == _T('b') || e == _T('f') || e == _T('n') || e == _T('r') || e == _T('t'))
                        {
                            copy();
                        }
                        else if (e == _T('u'))
                        {
                            copy();
                            for (int k = 0; k < 4; k++)
                            {
                                if (!al::is_digit(peek(), 16))
                                    return fail(_T("four hexadecimal digits are expected after \\u"));

                                copy();
                            }
                        }
                        else
                        {
                            return fail(_T("unknown escape sequence in a string"));
                        }

                        continue;
                    }

                    copy();
                }
            }

            bool array()
            {
                if (++depth > max_depth)
                    return fail(_T("the value is nested too deep"));

                copy();     // [
                spaces();

                if (peek() == _T(']'))
                {
                    copy();
                    depth--;
                    return true;
                }

                while (true)
                {
                    if (!value())
                        return false;

                    spaces();

                    if (peek() == _T(','))
                    {
                        copy();
                        continue;
                    }

                    if (peek() == _T(']'))
                    {
                        copy();
                        depth--;
                        return true;
                    }

                    return fail(_T("a , or a ] is expected"));
                }
            }

            bool object()
            {
                if (++depth > max_depth)
                    return fail(_T("the value is nested too deep"));

                copy();     // {
                spaces();

                if (peek() == _T('}'))
                {
                    copy();
                    depth--;
                    return true;
                }

                while (true)
                {
                    spaces();

                    if (peek() == hole_value)
                        return fail(_T("a hole cannot be the name of a property: put it in the string of the name"));

                    if (peek() != _T('"'))
                        return fail(_T("the name of a property is expected"));

                    if (!string())
                        return false;

                    spaces();
                    if (peek() != _T(':'))
                        return fail(_T("a : is expected after the name of a property"));

                    copy();
                    if (!value())
                        return false;

                    spaces();

                    if (peek() == _T(','))
                    {
                        copy();
                        continue;
                    }

                    if (peek() == _T('}'))
                    {
                        copy();
                        depth--;
                        return true;
                    }

                    return fail(_T("a , or a } is expected"));
                }
            }
        };

        ////////// ////////// ////////// ////////// //////////
        // XML

        class __xml_t : public __checker_t
        {
        public:
            using __checker_t::__checker_t;

            bool run()
            {
                if (!misc(true))
                    return false;

                if (peek() != _T('<'))
                    return fail(done()? _T("the element is expected") : _T("the text must be inside the element"));

                if (!element())
                    return false;

                if (!misc(false))
                    return false;

                if (!done())
                    return fail(_T("there is more than one element at the top"));

                return true;
            }

        private:
            static bool is_space(char_t c) { return c == _T(' ') || c == _T('\t') || c == _T('\n') || c == _T('\r'); }

            void spaces()
            {
                while (!done() && is_space(peek()))
                    copy();
            }

            static bool is_name_start(char_t c)
            {
                return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_') || c == _T(':')
                        || (c >= 0x80 && c != hole_value && c != hole_string);
            }

            static bool is_name_char(char_t c)
            {
                return is_name_start(c) || (c >= _T('0') && c <= _T('9')) || c == _T('.') || c == _T('-');
            }

            // The comments and the instructions before and after the element, and the spaces.
            bool misc(bool before)
            {
                while (true)
                {
                    spaces();

                    if (starts_with(_T("<!--")))
                    {
                        if (!comment())
                            return false;
                    }
                    else if (starts_with(_T("<?")))
                    {
                        if (!instruction())
                            return false;
                    }
                    else if (starts_with(_T("<!")))
                    {
                        return fail(_T("a declaration of the type of the document is not allowed in the literal"));
                    }
                    else
                    {
                        return true;
                    }
                }
            }

            bool name(string_t * out_name)
            {
                if (!is_name_start(peek()))
                    return fail(peek() == hole_value? _T("a hole cannot be a name") : _T("a name is expected"));

                size_t begin = p;
                while (is_name_char(peek()))
                    copy();

                if (peek() == hole_value)
                    return fail(_T("a hole cannot be a part of a name"));

                if (out_name != nullptr)
                    *out_name = text.substr(begin, p - begin);

                return true;
            }

            bool comment()
            {
                size_t begin = p;
                size_t end = index_of(_T("-->"), p + 4);

                if (end == none)
                    return fail(_T("the comment is not closed"));

                for (size_t k = begin + 4; k < end; k++)
                {
                    if (text[k] == hole_value)
                    {
                        p = k;
                        return fail(_T("a hole cannot be in a comment"));
                    }

                    if (text[k] == _T('-') && k + 1 < end + 1 && text[k + 1] == _T('-') && k + 1 < end)
                    {
                        p = k;
                        return fail(_T("-- is not allowed in a comment"));
                    }
                }

                copy(end + 3 - p);
                return true;
            }

            bool instruction()
            {
                size_t end = index_of(_T("?>"), p + 2);
                if (end == none)
                    return fail(_T("the processing instruction is not closed"));

                string_t target;
                size_t begin = p;
                p += 2;

                // The target of the instruction is a name; xml is the declaration of the document.
                size_t keep = out.size();
                if (!name(&target))
                    return false;

                out.resize(keep);
                p = begin;

                if (target.size() == 3 && (target[0] | 0x20) == _T('x') && (target[1] | 0x20) == _T('m') && (target[2] | 0x20) == _T('l'))
                    return fail(_T("the declaration of the document is not allowed in the literal"));

                for (size_t k = begin; k < end; k++)
                {
                    if (text[k] == hole_value)
                    {
                        p = k;
                        return fail(_T("a hole cannot be in a processing instruction"));
                    }
                }

                copy(end + 2 - p);
                return true;
            }

            bool cdata()
            {
                size_t end = index_of(_T("]]>"), p + 9);
                if (end == none)
                    return fail(_T("the CDATA section is not closed"));

                for (size_t k = p; k < end; k++)
                {
                    if (text[k] == hole_value)
                    {
                        p = k;
                        return fail(_T("a hole cannot be in a CDATA section"));
                    }
                }

                copy(end + 3 - p);
                return true;
            }

            // &lt; &gt; &amp; &quot; &apos; &#65; &#x41;
            bool entity()
            {
                size_t end = index_of(_T(";"), p);
                if (end == none || end - p > 12)
                    return fail(_T("a & must be an entity (&amp; &lt; ...)"));

                string_t body = text.substr(p + 1, end - p - 1);
                bool right = body == _T("lt") || body == _T("gt") || body == _T("amp") || body == _T("quot") || body == _T("apos");

                if (!right && body.size() > 1 && body[0] == _T('#'))
                {
                    bool hex = body[1] == _T('x');
                    size_t from = hex? 2 : 1;
                    right = from < body.size();

                    for (size_t k = from; k < body.size(); k++)
                        right = right && al::is_digit(body[k], hex? 16 : 10);
                }

                if (!right)
                    return fail(_T("an unknown entity: write & as &amp;"));

                copy(end + 1 - p);
                return true;
            }

            bool attribute_value(char_t quote)
            {
                copy();     // The quote.

                while (true)
                {
                    char_t c = peek();

                    if (done())
                        return fail(_T("the value of the attribute is not closed"));

                    if (c == quote)
                    {
                        copy();
                        return true;
                    }

                    if (c == _T('<'))
                        return fail(_T("a < is not allowed in the value of an attribute: write &lt;"));

                    if (c == hole_value)
                    {
                        out += hole_string;
                        p++;
                        continue;
                    }

                    if (c == _T('&'))
                    {
                        if (!entity())
                            return false;

                        continue;
                    }

                    copy();
                }
            }

            bool element()
            {
                if (++depth > max_depth)
                    return fail(_T("the elements are nested too deep"));

                copy();     // <

                string_t tag;
                if (!name(&tag))
                    return false;

                std::set<string_t> names;

                while (true)
                {
                    bool had_space = is_space(peek());
                    spaces();

                    if (peek() == _T('>'))
                    {
                        copy();
                        break;
                    }

                    if (peek() == _T('/') && peek(1) == _T('>'))
                    {
                        copy(2);
                        depth--;
                        return true;
                    }

                    if (!had_space)
                        return fail(_T("a space, a > or a /> is expected"));

                    string_t attribute;
                    if (!name(&attribute))
                        return false;

                    if (!names.insert(attribute).second)
                        return fail(_T("the attribute \"") + attribute + _T("\" is twice in the element"));

                    spaces();
                    if (peek() != _T('='))
                        return fail(_T("a = is expected after the name of an attribute"));

                    copy();
                    spaces();

                    if (peek() != _T('"') && peek() != _T('\''))
                        return fail(_T("the value of an attribute is in quotes"));

                    if (!attribute_value(peek()))
                        return false;
                }

                // The content, up to the end tag.
                while (true)
                {
                    if (done())
                        return fail(_T("the element \"") + tag + _T("\" is not closed"));

                    char_t c = peek();

                    if (c == _T('<'))
                    {
                        if (peek(1) == _T('/'))
                        {
                            copy(2);

                            string_t closing;
                            if (!name(&closing))
                                return false;

                            if (closing != tag)
                                return fail(_T("the end tag \"") + closing + _T("\" does not match the start tag \"") + tag + _T("\""));

                            spaces();
                            if (peek() != _T('>'))
                                return fail(_T("a > is expected at the end tag"));

                            copy();
                            depth--;
                            return true;
                        }

                        if (starts_with(_T("<!--")))
                        {
                            if (!comment())
                                return false;
                        }
                        else if (starts_with(_T("<![CDATA[")))
                        {
                            if (!cdata())
                                return false;
                        }
                        else if (starts_with(_T("<?")))
                        {
                            if (!instruction())
                                return false;
                        }
                        else if (!element())
                        {
                            return false;
                        }

                        continue;
                    }

                    if (c == _T('&'))
                    {
                        if (!entity())
                            return false;

                        continue;
                    }

                    if (c == _T(']') && starts_with(_T("]]>")))
                        return fail(_T("]]> is not allowed in a text: write ]]&gt;"));

                    copy();
                }
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    bool check_json(const string_t & text, string_t & checked, string_t & error)
    {
        __json_t json(text);
        if (!json.run())
        {
            error = json.error;
            return false;
        }

        checked = json.out;
        return true;
    }

    bool check_xml(const string_t & text, string_t & checked, string_t & error)
    {
        __xml_t xml(text);
        if (!xml.run())
        {
            error = xml.error;
            return false;
        }

        checked = xml.out;
        return true;
    }

    // The tags that the reader of the forms knows.
    const lang_cfamily::cfamily_tags_t & literal_tags()
    {
        static const lang_cfamily::cfamily_tags_t tags = {
            { _T("json"), _T("System.Text.Json.JsonLiteral"), check_json },
            { _T("xml"),  _T("System.Text.Xml.Linq.XmlLiteral"), check_xml },
        };

        return tags;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_literals

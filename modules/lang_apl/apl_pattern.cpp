#include <modules/lang_apl.h>

namespace X_ROOT_NS::modules::lang_apl {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The chars that end a token of a pattern (analyze_tree_token_end of compile/utils.cpp).
        bool __is_token_end(char_t c)
        {
            switch (c)
            {
                case _T('('): case _T(')'): case _T('+'): case _T('*'): case _T('?'):
                case _T('|'): case _T(';'): case _T(' '): case _T('\t'): case _T('\r'):
                case _T('\n'): case _T('\0'):
                    return true;

                default:
                    return false;
            }
        }

        bool __is_space(char_t c)
        {
            return c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n');
        }

        bool __is_name_char(char_t c)
        {
            return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z'))
                || (c >= _T('0') && c <= _T('9')) || c == _T('_');
        }
    }

    // Reads the names of a pattern: the tokens (the words, the punctuators that have a backslash before) are the literals, the names after
    // $ are the branches.
    void scan_apl_pattern(const string_t & pattern, apl_pattern_info_t & info)
    {
        std::set<string_t> seen;
        string_t top;       // The branch that is read: the groups that have a name are its.

        const size_t n = pattern.length();
        size_t i = 0;

        while (i < n)
        {
            char_t c = pattern[i];

            if (__is_space(c))
            {
                i++;
                continue;
            }

            // A comment, to the end of the line.
            if (c == _T('#'))
            {
                while (i < n && pattern[i] != _T('\n'))
                    i++;

                continue;
            }

            // A group, that can have a name: ($name: ... ).
            if (c == _T('('))
            {
                i++;

                size_t j = i;
                while (j < n && __is_space(pattern[j]))
                    j++;

                if (j < n && pattern[j] == _T('$'))
                {
                    size_t k = j + 1;
                    while (k < n && __is_name_char(pattern[k]))
                        k++;

                    size_t m = k;
                    while (m < n && __is_space(pattern[m]))
                        m++;

                    if (k > j + 1 && m < n && pattern[m] == _T(':'))
                    {
                        info.branches.insert(top + _T(".") + string_t(pattern, j + 1, k - j - 1));
                        i = m + 1;
                    }
                }

                continue;
            }

            if (c == _T(')') || c == _T('+') || c == _T('*') || c == _T('?') || c == _T('|') || c == _T(';'))
            {
                i++;
                continue;
            }

            // A token: the text before the first colon is its flag (name:$expression, !:=), a backslash makes the char after it a char of the name.
            string_t s;
            bool dollar = false;

            while (i < n)
            {
                c = pattern[i];

                if (c == _T('\\'))
                {
                    if (i + 1 >= n)
                    {
                        i++;
                        break;
                    }

                    if (s.empty())
                        dollar = false;

                    s.push_back(pattern[i + 1]);
                    i += 2;
                }
                else if (c == _T(':'))
                {
                    // $name: starts a branch.
                    if (dollar && s.length() > 1)
                    {
                        top = s.substr(1);
                        info.branches.insert(top);
                    }

                    s.clear();
                    dollar = false;
                    i++;
                }
                else if (__is_token_end(c))
                {
                    break;
                }
                else
                {
                    if (s.empty())
                        dollar = (c == _T('$'));

                    s.push_back(c);
                    i++;
                }
            }

            if (s.empty() || dollar || s == _T("code_end") || s == _T("flag_start"))
                continue;

            if (seen.insert(s).second)
                info.literals.push_back(s);
        }
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

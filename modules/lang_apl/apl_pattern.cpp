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
        std::set<string_t> references;  // The rules that the pattern names.
        string_t extended;  // The public rule that `$+name:` adds alternatives to: the rules that it names are entries.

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
                if (c == _T(';'))
                    extended.clear();

                i++;
                continue;
            }

            // $+name: adds alternatives to a public rule of the file: the rules that it names are entries.
            if (c == _T('$') && i + 1 < n && pattern[i + 1] == _T('+'))
            {
                size_t k = i + 2;
                while (k < n && __is_name_char(pattern[k]))
                    k++;

                extended = pattern.substr(i + 2, k - i - 2);
                top = string_t();
                if (!extended.empty())
                    references.insert(extended);

                while (k < n && pattern[k] != _T(':'))
                    k++;

                i = k + 1;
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

            if (dollar && !extended.empty() && s.length() > 1)
                info.entries[s.substr(1)] = extended;

            if (dollar && s.length() > 1)
                references.insert(s.substr(1));

            if (s.empty() || dollar || s == _T("code_end") || s == _T("flag_start"))
                continue;

            if (seen.insert(s).second)
                info.literals.push_back(s);
        }

        // A rule that the pattern names and does not have is a public rule of the file (a rule of the group of a branch is not).
        std::set<string_t> own;
        for (const string_t & branch : info.branches)
        {
            own.insert(branch);

            size_t dot = branch.find(_T('.'));
            if (dot != string_t::npos)
                own.insert(branch.substr(dot + 1));
        }

        for (const string_t & name : references)
        {
            if (own.count(name) == 0)
                info.public_rules = true;
        }
    }

    // Takes the rules of a pattern out: the root (`$: ... ;`), or the extensions of the public rules (`$+name: ... ;`). A backslash makes the char after it a
    // char of a name (\;), a # starts a comment.
    static string_t __pattern_without(const string_t & pattern, bool extensions)
    {
        string_t result;
        const size_t n = pattern.length();
        size_t i = 0;
        bool at_rule_start = true;

        while (i < n)
        {
            char_t c = pattern[i];

            if (__is_space(c))
            {
                result.push_back(c);
                i++;
                continue;
            }

            if (c == _T('#'))
            {
                while (i < n && pattern[i] != _T('\n'))
                    result.push_back(pattern[i++]);

                continue;
            }

            // The start of a rule: the root has no name.
            bool root = at_rule_start && c == _T('$') && i + 1 < n && pattern[i + 1] == (extensions? _T('+') : _T(':'));
            size_t begin = i;

            // To the end of the rule.
            while (i < n)
            {
                c = pattern[i];

                if (c == _T('\\'))
                {
                    i += 2;
                }
                else if (c == _T('#'))
                {
                    while (i < n && pattern[i] != _T('\n'))
                        i++;
                }
                else if (c == _T(';'))
                {
                    i++;
                    break;
                }
                else
                {
                    i++;
                }
            }

            if (i > n)
                i = n;

            if (!root)
                result.append(pattern, begin, i - begin);

            at_rule_start = true;
        }

        return result;
    }

    // Takes the rule of the root (`$: ... ;`) out of a pattern.
    string_t apl_pattern_without_root(const string_t & pattern)
    {
        return __pattern_without(pattern, false);
    }

    // Takes the extensions of the public rules (`$+name: ... ;`) out of a pattern: they are where the language starts in a file, a block has no use of them.
    string_t apl_pattern_without_extensions(const string_t & pattern)
    {
        return __pattern_without(pattern, true);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

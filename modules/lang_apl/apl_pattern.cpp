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
        std::vector<size_t> opens;      // The places of the brackets that are not closed.
        bool rule_open = false;         // A rule has started and has not ended with its `;`.
        string_t owner;                 // The language of the segment that is read (%language).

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

            // A mark [complete: ...] before a rule: it is not a rule.
            if (c == _T('[') && pattern.compare(i, 10, _T("[complete:")) == 0)
            {
                while (i < n && pattern[i] != _T(']'))
                    i++;

                i++;
                continue;
            }

            // A group, that can have a name: ($name: ... ).
            if (c == _T('('))
            {
                opens.push_back(i);
                rule_open = true;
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
                if (c == _T(')'))
                {
                    if (opens.empty())
                        info.problems.push_back({ _T("\")\" has no \"(\" before it"), i });
                    else
                        opens.pop_back();
                }

                if (c == _T(';'))
                {
                    if (!opens.empty())
                    {
                        info.problems.push_back({ _T("\"(\" is not closed: the rule ends here, and \")\" is missing"), opens.front() });
                        opens.clear();
                    }

                    extended.clear();
                    rule_open = false;
                }
                else
                {
                    rule_open = true;
                }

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
                rule_open = true;
                if (!extended.empty())
                {
                    references.insert(extended);
                    info.extensions.push_back({ extended, i });
                }

                while (k < n && pattern[k] != _T(':'))
                    k++;

                i = k + 1;
                continue;
            }

            // A directive (%public_end, %language name): not a rule. The rules before %public_end are the public ones of this pattern.
            if (c == _T('%') && !rule_open)
            {
                size_t k = i + 1;
                while (k < n && __is_name_char(pattern[k]))
                    k++;

                string_t directive = pattern.substr(i + 1, k - i - 1);
                if (directive == _T("public_end"))
                {
                    info.has_public_end = true;
                    info.own_public_count = info.definitions.size();
                }
                else if (directive == _T("language"))
                {
                    while (k < n && __is_space(pattern[k]) && pattern[k] != _T('\n'))
                        k++;

                    size_t name_begin = k;
                    while (k < n && __is_name_char(pattern[k]))
                        k++;

                    owner = pattern.substr(name_begin, k - name_begin);
                    info.has_owners = true;
                }

                i = k;
                continue;
            }

            // A token: the text before the first colon is its flag (name:$expression, !:=), a backslash makes the char after it a char of the name.
            string_t s;
            bool dollar = false;
            bool fresh = !rule_open;        // The first token of a rule: `$name:` defines it.
            size_t start = i;               // The place of the name (after a flag: name:$rule).

            rule_open = true;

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
                    {
                        dollar = false;
                        start = i;
                    }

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

                        if (fresh && opens.empty())
                            info.definitions.push_back({ top, start, owner });
                    }
                    else if (dollar && s.length() == 1 && fresh && opens.empty())
                    {
                        info.definitions.push_back({ string_t(), start, owner });      // The root.
                    }

                    s.clear();
                    dollar = false;
                    fresh = false;
                    i++;
                }
                else if (__is_token_end(c))
                {
                    break;
                }
                else
                {
                    if (s.empty())
                    {
                        dollar = (c == _T('$'));
                        start = i;
                    }

                    s.push_back(c);
                    i++;
                }
            }

            if (dollar && !extended.empty() && s.length() > 1)
                info.entries[s.substr(1)] = extended;

            if (dollar && s.length() > 1)
            {
                references.insert(s.substr(1));
                info.references.push_back({ s.substr(1), start });
            }

            if (s.empty() || dollar || s == _T("code_end") || s == _T("flag_start"))
                continue;

            if (seen.insert(s).second)
                info.literals.push_back(s);
        }

        if (!opens.empty())
            info.problems.push_back({ _T("\"(\" is not closed: \")\" is missing"), opens.front() });

        if (rule_open)
            info.problems.push_back({ _T("the last rule does not end: \";\" is missing"), n });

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

    // The names of the public rules of the common patterns.
    std::set<string_t> apl_public_rule_names()
    {
        apl_pattern_info_t common;
        scan_apl_pattern(get_common_analyze_pattern(), common);

        std::set<string_t> names;
        for (const apl_pattern_note_t & definition : common.definitions)
            names.insert(definition.text);

        return names;
    }

    // Tells what is wrong in the pattern of a language.
    string_t apl_pattern_problem(const apl_pattern_info_t & info, const std::set<string_t> & common_names, size_t & offset)
    {
        std::vector<apl_pattern_note_t> found = info.problems;

        // The public rules: those of the common patterns, and the ones that a pattern that has %public_end says.
        std::set<string_t> public_names = common_names;
        for (size_t k = 0; k < info.own_public_count; k++)
            public_names.insert(info.definitions[k].text);

        const bool segmented = info.public_rules || info.has_public_end;

        // A rule is defined once, and a public rule is not defined again (the languages add alternatives to it).
        std::set<string_t> defined;
        for (size_t k = 0; k < info.definitions.size(); k++)
        {
            const apl_pattern_note_t & definition = info.definitions[k];
            bool after_public_end = !info.has_public_end || k >= info.own_public_count;

            if (!defined.insert(definition.owner + _T("::") + definition.text).second)
            {
                found.push_back({ definition.text.empty()? string_t(_T("the root $: is defined twice"))
                                                         : _T("the rule $") + definition.text + _T(" is defined twice"), definition.offset });
            }
            else if (segmented && after_public_end && public_names.count(definition.text) > 0)
            {
                found.push_back({ _T("$") + definition.text + _T(" is a public rule, it is not defined again: add the alternatives with $+")
                                                         + definition.text, definition.offset });
            }
        }

        // What `$+name:` extends is a public rule.
        for (const apl_pattern_note_t & extension : info.extensions)
        {
            if (extension.text[0] == _T('_'))
            {
                found.push_back({ _T("$+") + extension.text + _T(" extends a private rule: a name that begins with _ is not public"), extension.offset });
            }
            else if (public_names.count(extension.text) == 0)
            {
                found.push_back({ _T("$+") + extension.text + _T(" extends a rule that is not public: only the rules of the common patterns can be extended"),
                                                                                                                    extension.offset });
            }
        }

        // A rule that is used is the one of the language (or a group that has a name), or a public rule: the rules of cs that are not public are
        // not seen by a language (the file may not have cs).
        std::set<string_t> own;
        for (const apl_pattern_note_t & definition : info.definitions)
            own.insert(definition.text);

        for (const string_t & branch : info.branches)
        {
            own.insert(branch);

            size_t dot = branch.find(_T('.'));
            if (dot != string_t::npos)
                own.insert(branch.substr(dot + 1));
        }

        for (const apl_pattern_note_t & reference : info.references)
        {
            // The segments of the owners have private rules: the builder looks for them.
            if (info.has_owners)
                break;

            if (own.count(reference.text) > 0 || public_names.count(reference.text) > 0)
                continue;

            string_t message = _T("the rule $") + reference.text + _T(" is not defined");
            message += reference.text.compare(0, 5, _T("base_")) == 0?
                _T(" (the rules that begin with base_ build the nodes of the common contract and are private to it: a language names the public rules of the common patterns, `april lang rules` lists them)")
              : _T(" (the language does not define it, and it is not a public rule of the common patterns)");

            found.push_back({ message, reference.offset });
        }

        if (found.empty())
            return string_t();

        size_t best = 0;
        for (size_t k = 1; k < found.size(); k++)
        {
            if (found[k].offset < found[best].offset)
                best = k;
        }

        offset = found[best].offset;
        return found[best].text;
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

            if (c == _T('[') && pattern.compare(i, 10, _T("[complete:")) == 0)
            {
                while (i < n && pattern[i] != _T(']'))
                    result.push_back(pattern[i++]);

                if (i < n)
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


#include <lang_lexicon.h>
#include <algorithm>
#include <map>
#include <set>

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        ////////// ////////// ////////// ////////// //////////
        // The patterns of the rules: a tree, then a machine that reads the characters.

        // A class of characters: [a-z], [^"].
        struct __class_t
        {
            bool negated = false;
            std::vector<std::pair<char_t, char_t>> ranges;

            // \p{L}: a letter of Unicode that is not ASCII (it starts a name); \p{W}: a character that is not ASCII and can be in a name (a letter, a digit, a mark...).
            bool letters = false;
            bool words = false;

            bool contains(char_t c) const
            {
                bool found = (letters && (size_t)c >= 128 && al::is_unicode_ident_start(c)) || (words && (size_t)c >= 128 && al::is_unicode_ident_part(c));
                for (auto & r : ranges)
                {
                    if (c >= r.first && c <= r.second)
                    {
                        found = true;
                        break;
                    }
                }

                return found != negated;
            }
        };

        struct __node_t;
        typedef std::shared_ptr<__node_t> __node_ptr_t;

        enum class __kind_t { empty, text, char_class, any, seq, alt, repeat, nested };

        struct __node_t
        {
            __kind_t                    kind = __kind_t::empty;
            string_t                    text;           // text; nested: the opening
            string_t                    close;          // nested: the closing
            __class_t                   char_class;
            std::vector<__node_ptr_t>   items;          // seq, alt; repeat: one item
            int                         min = 0;        // repeat
            int                         max = -1;       // repeat: -1 is no limit
        };

        __node_ptr_t __make(__kind_t kind)
        {
            __node_ptr_t node = std::make_shared<__node_t>();
            node->kind = kind;
            return node;
        }

        // The machine: states, the one that follows a state is `next` (and `other` for a split).
        enum class __op_t { chr, cls, any, split, jump, match };

        struct __state_t
        {
            __op_t      op = __op_t::match;
            char_t      c = 0;
            int         cls = -1;
            int         next = -1;
            int         other = -1;
        };

        struct __program_t
        {
            std::vector<__state_t>  states;
            std::vector<__class_t>  classes;
            int                     start = 0;
        };

        // Makes the machine of a pattern. A repeat is copied: {n,m} makes n..m copies of the item.
        class __compiler_t
        {
        public:
            __compiler_t(__program_t & program) : __p(program) { }

            void compile(const __node_ptr_t & root)
            {
                int match = __add(__state_t());
                __p.states[match].op = __op_t::match;
                __p.start = __emit(root, match);
            }

        private:
            __program_t & __p;

            int __add(const __state_t & s)
            {
                __p.states.push_back(s);
                return (int)__p.states.size() - 1;
            }

            // Makes the states of the node that go on at `next`, returns the first one.
            int __emit(const __node_ptr_t & node, int next)
            {
                switch (node->kind)
                {
                    case __kind_t::empty:
                        return next;

                    case __kind_t::text: {
                        int target = next;
                        for (size_t k = node->text.length(); k > 0; k--)
                        {
                            __state_t s;
                            s.op = __op_t::chr;
                            s.c = node->text[k - 1];
                            s.next = target;
                            target = __add(s);
                        }

                        return target;
                    }

                    case __kind_t::char_class: {
                        __p.classes.push_back(node->char_class);

                        __state_t s;
                        s.op = __op_t::cls;
                        s.cls = (int)__p.classes.size() - 1;
                        s.next = next;
                        return __add(s);
                    }

                    case __kind_t::any: {
                        __state_t s;
                        s.op = __op_t::any;
                        s.next = next;
                        return __add(s);
                    }

                    case __kind_t::seq: {
                        int target = next;
                        for (size_t k = node->items.size(); k > 0; k--)
                            target = __emit(node->items[k - 1], target);

                        return target;
                    }

                    case __kind_t::alt: {
                        int target = __emit(node->items.back(), next);
                        for (size_t k = node->items.size() - 1; k > 0; k--)
                        {
                            __state_t s;
                            s.op = __op_t::split;
                            s.next = __emit(node->items[k - 1], next);
                            s.other = target;
                            target = __add(s);
                        }

                        return target;
                    }

                    case __kind_t::repeat: {
                        const __node_ptr_t & item = node->items[0];
                        int target = next;

                        if (node->max < 0)
                        {
                            // item*: a split that goes to the item, that goes back to the split, or goes on.
                            __state_t loop;
                            loop.op = __op_t::split;
                            int loop_index = __add(loop);

                            int body = __emit(item, loop_index);
                            __p.states[loop_index].next = body;
                            __p.states[loop_index].other = next;
                            target = loop_index;
                        }
                        else
                        {
                            // (item (item (item)?)?)?: the copies that are not required.
                            for (int k = node->max; k > node->min; k--)
                            {
                                __state_t s;
                                s.op = __op_t::split;
                                s.next = __emit(item, target);
                                s.other = next;
                                target = __add(s);
                            }
                        }

                        for (int k = 0; k < node->min; k++)
                            target = __emit(item, target);

                        return target;
                    }

                    case __kind_t::nested:
                        break;
                }

                return next;
            }
        };

        // The longest match of a program at a position: the length, or -1.
        class __matcher_t
        {
        public:
            __matcher_t(const __program_t & program) : __p(program), __mark(program.states.size(), -1) { }

            int longest(const char_t * code, size_t length, size_t position)
            {
                std::vector<int> current, following;
                int best = -1;
                int stamp = ++__stamp;

                __add(current, __p.start, stamp);
                __check_match(current, 0, best);

                size_t offset = 0;
                while (!current.empty() && position + offset < length)
                {
                    char_t c = code[position + offset];
                    stamp = ++__stamp;

                    following.clear();
                    for (int index : current)
                    {
                        const __state_t & s = __p.states[index];
                        bool ok = false;

                        switch (s.op)
                        {
                            case __op_t::chr: ok = s.c == c; break;
                            case __op_t::cls: ok = __p.classes[s.cls].contains(c); break;
                            case __op_t::any: ok = c != _T('\n') && c != _T('\r'); break;
                            default: break;
                        }

                        if (ok)
                            __add(following, s.next, stamp);
                    }

                    offset++;
                    current.swap(following);
                    __check_match(current, (int)offset, best);
                }

                return best;
            }

        private:
            const __program_t &     __p;
            std::vector<int>        __mark;
            int                     __stamp = 0;        // A number for every step: the marks of the steps before are not the ones of this.

            // Adds a state and the states that it leads to without a character.
            void __add(std::vector<int> & list, int index, int stamp)
            {
                if (index < 0 || __mark[index] == stamp)
                    return;

                __mark[index] = stamp;
                const __state_t & s = __p.states[index];

                if (s.op == __op_t::split)
                {
                    __add(list, s.next, stamp);
                    __add(list, s.other, stamp);
                }
                else if (s.op == __op_t::jump)
                {
                    __add(list, s.next, stamp);
                }
                else
                {
                    list.push_back(index);
                }
            }

            void __check_match(const std::vector<int> & list, int offset, int & best)
            {
                for (int index : list)
                {
                    if (__p.states[index].op == __op_t::match)
                        best = std::max(best, offset);
                }
            }
        };

        ////////// ////////// ////////// ////////// //////////
        // The conditions of a rule.

        enum class __cond_kind_t { prev_in, space_before, space_after, line_start, bracket, not_, and_ };

        struct __cond_t
        {
            __cond_kind_t                   kind = __cond_kind_t::space_before;
            std::vector<string_t>           names;      // prev_in: the rules
            std::vector<string_t>           texts;      // prev_in: the texts
            string_t                        bracket;    // bracket: ( [ {
            std::shared_ptr<__cond_t>       a, b;
            int                             line = 0, column = 0;
        };

        typedef std::shared_ptr<__cond_t> __cond_ptr_t;

        // `nocase when case == insensitive`: the words are read without the case when the parameter of the language has the value.
        struct __nocase_cond_t
        {
            bool        set = false;
            string_t    key, value;
            bool        equal = true;
        };

        struct __rule_t
        {
            string_t        name;
            bool            skip = false;
            bool            fragment = false;
            bool            nocase = false;             // The keywords are read without the case of their letters (`words nocase`).
            __nocase_cond_t nocase_cond;                // ... only when the parameter has the value (`words nocase when case == insensitive`).
            bool            words = false;              // The rule that makes the words: the keywords of the pattern are read as it (the rule `name` is it by default).
            bool            maybe = false;              // A reading that goes with the one that the longest rule gives, when it fits (docs/common-lexer.md): both are kept.
            string_t        op_kind;                    // binary, prefix or postfix: the token is an operator, that has the priority of the operator `op_like` of C#.
            string_t        op_like;                    // The text of an operator of C# (a string), or the name of another operator of the lexicon (a word: op_like_rule).
            bool            op_like_rule = false;
            char_t          op_relation = _T('=');      // = the same priority as op_like, > tighter, < looser.
            string_t        op_assoc;                   // left or right: the direction of the operator, when it is said.
            __node_ptr_t    pattern;
            __cond_ptr_t    cond;
            __program_t     program;
            bool            is_nested = false;
            int             nest = 0;                   // nested: 1 the texts and the comments of C# are skipped, 2 those of a lexicon.
            string_t        open, close;
            int             kind = -1;                  // The index of the kind of its tokens (a rule that makes tokens)
            int             line = 0, column = 0;
        };

        bool __is_word_char(char_t c)
        {
            return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || (c >= _T('0') && c <= _T('9')) || c == _T('_')
                    || ((size_t)c >= 128 && al::is_unicode_ident_part(c));
        }

        bool __is_word(const string_t & s)
        {
            if (s.empty() || (s[0] >= _T('0') && s[0] <= _T('9')))
                return false;

            for (char_t c : s)
            {
                if (!__is_word_char(c))
                    return false;
            }

            return true;
        }

        bool __is_space(char_t c) { return c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n'); }
    }

    ////////// ////////// ////////// ////////// //////////

    // The text without the case of its letters.
    static string_t __fold(const string_t & text)
    {
        string_t result = text;
        for (char_t & c : result)
            c = (char_t)std::towlower((wint_t)c);

        return result;
    }

    class lexicon_impl_t
    {
    public:
        bool                        base = false;
        string_t                    base_name;
        std::vector<string_t>       words;                  // The contextual words of a base lexicon.
        bool                        ignore_case = false;    // The words (and the keywords) are read without the case of their letters (when nocase_cond is true).
        __nocase_cond_t             nocase_cond;

        std::vector<__rule_t>       rules;
        std::vector<string_t>       kinds;
        std::map<string_t, int>     kind_index;
        int                         literal_first = 0;              // The first kind that is a literal

        // The literals that are punctuators, longest first; the keywords.
        std::vector<std::pair<string_t, int>>   punctuators;
        std::map<string_t, int>                 keywords;
        std::map<string_t, int>                 keywords_folded;    // The keywords with their letters in lower case (a lexicon that has `nocase`).
        int                                     name_rule = -1;     // The rule that makes the names (the keywords are read as it)
    };

    namespace
    {
        ////////// ////////// ////////// ////////// //////////
        // The reader of the text of a lexicon.

        class __reader_t
        {
        public:
            __reader_t(const string_t & text, lexicon_impl_t & lexicon, lexicon_error_t & error)
                : __s(text), __lex(lexicon), __error(error)
            { }

            bool read()
            {
                __skip();

                // base csharp
                if (__word_is(_T("base")))
                {
                    __word();
                    string_t name = __word();
                    if (name != _T("csharp"))
                        return __fail(_T("the base lexicon '") + name + _T("' is not known: csharp"), __last_line, __last_column);

                    __skip();
                    if (__peek() == _T(';'))
                        __p++;

                    // words shout, par ;   the contextual words of the language (its keywords: names in the code that has not the language)
                    __skip();
                    if (__word_is(_T("words")))
                    {
                        __word();

                        // words nocase a, b ;
                        __skip();
                        if (__word_is(_T("nocase")))
                        {
                            __word();
                            __lex.ignore_case = true;
                            __skip();
                            if (!__nocase_when(__lex.nocase_cond))
                                return false;
                        }

                        while (true)
                        {
                            string_t word = __word();
                            if (word.empty() || !__is_word(word))
                                return __fail(_T("a word is expected"), __last_line, __last_column);

                            if (std::find(__lex.words.begin(), __lex.words.end(), word) == __lex.words.end())
                                __lex.words.push_back(word);

                            __skip();
                            if (__peek() == _T(','))
                            {
                                __p++;
                                continue;
                            }

                            break;
                        }

                        __skip();
                        if (__peek() == _T(';'))
                            __p++;
                    }

                    __skip();
                    if (__p < __s.length())
                        return __fail(_T("a base lexicon has only words, no rules"));

                    __lex.base = true;
                    __lex.base_name = name;
                    return true;
                }

                while (true)
                {
                    __skip();
                    if (__p >= __s.length())
                        break;

                    if (!__rule())
                        return false;
                }

                return true;
            }

        private:
            const string_t &    __s;
            lexicon_impl_t &    __lex;
            lexicon_error_t &   __error;
            size_t              __p = 0;
            int                 __last_line = 0, __last_column = 0;

            std::map<string_t, __node_ptr_t> __fragments;

            char_t __peek(size_t offset = 0) const { return __p + offset < __s.length()? __s[__p + offset] : (char_t)0; }

            void __place(size_t position, int & line, int & column) const
            {
                line = 1, column = 1;
                for (size_t k = 0; k < position && k < __s.length(); k++)
                {
                    if (__s[k] == _T('\n'))
                        line++, column = 1;
                    else
                        column++;
                }
            }

            bool __fail(const string_t & message, int line = 0, int column = 0)
            {
                if (line == 0)
                    __place(__p, line, column);

                __error.message = message;
                __error.line = line;
                __error.column = column;
                return false;
            }

            bool __fail_at(size_t position, const string_t & message)
            {
                int line, column;
                __place(position, line, column);
                return __fail(message, line, column);
            }

            // Skips the spaces and the comments (# to the end of the line).
            void __skip()
            {
                while (__p < __s.length())
                {
                    if (__is_space(__s[__p]))
                        __p++;
                    else if (__s[__p] == _T('#'))
                    {
                        while (__p < __s.length() && __s[__p] != _T('\n'))
                            __p++;
                    }
                    else
                        break;
                }
            }

            // After `nocase`: `when key == value` (or !=), the words are not sensitive to the case only when the parameter of the language is so.
            bool __nocase_when(__nocase_cond_t & cond)
            {
                if (!__word_is(_T("when")))
                    return true;

                __word();
                cond.key = __word();
                if (cond.key.empty() || !__is_word(cond.key))
                    return __fail(_T("the key of the parameter is expected after `nocase when`"), __last_line, __last_column);

                __skip();
                if (__peek() == _T('=') && __peek(1) == _T('='))
                    cond.equal = true;
                else if (__peek() == _T('!') && __peek(1) == _T('='))
                    cond.equal = false;
                else
                    return __fail(_T("== or != is expected after the key of `nocase when`"), __last_line, __last_column);

                __p += 2;
                cond.value = __word();
                if (cond.value.empty() || !__is_word(cond.value))
                    return __fail(_T("the value of the parameter is expected after `nocase when key ==`"), __last_line, __last_column);

                cond.set = true;
                __skip();
                return true;
            }

            bool __word_is(const char_t * word)
            {
                size_t n = std::char_traits<char_t>::length(word);
                if (__s.compare(__p, n, word) != 0)
                    return false;

                return !__is_word_char(__peek(n));
            }

            string_t __word()
            {
                __skip();
                __place(__p, __last_line, __last_column);

                size_t start = __p;
                while (__p < __s.length() && __is_word_char(__s[__p]))
                    __p++;

                return __s.substr(start, __p - start);
            }

            bool __expect(char_t c)
            {
                __skip();
                if (__peek() != c)
                    return __fail_at(__p, string_t(_T("'")) + c + _T("' is expected"));

                __p++;
                return true;
            }

            // name [skip | fragment | words | maybe | binary "op" | prefix "op" | postfix "op"] = pattern [when condition] ;
            bool __rule()
            {
                __rule_t rule;
                size_t start = __p;
                __place(start, rule.line, rule.column);

                rule.name = __word();
                if (rule.name.empty() || !__is_word(rule.name))
                    return __fail_at(start, _T("the name of a rule is expected"));

                __skip();
                while (true)
                {
                    if (__word_is(_T("skip")))
                        rule.skip = true;
                    else if (__word_is(_T("fragment")))
                        rule.fragment = true;
                    else if (__word_is(_T("words")))
                        rule.words = true;
                    else if (__word_is(_T("nocase")))
                    {
                        rule.nocase = true;
                        __word();
                        __skip();
                        if (!__nocase_when(rule.nocase_cond))
                            return false;

                        continue;
                    }
                    else if (__word_is(_T("maybe")))
                        rule.maybe = true;
                    else if (__word_is(_T("binary")) || __word_is(_T("prefix")) || __word_is(_T("postfix")))
                    {
                        // An operator of the language: the text is the operator of C# that it is like (its priority, its direction).
                        if (!rule.op_kind.empty())
                            return __fail_at(__p, _T("the rule is an operator already"));

                        rule.op_kind = __word();

                        // The relation to the operator: = (the default) the same priority, > tighter, < looser.
                        __skip();
                        if (__peek() == _T('>') || __peek() == _T('<') || __peek() == _T('='))
                            rule.op_relation = __s[__p++];

                        // The operator: the text of an operator of C# ("*"), or the name of another operator of the lexicon (pow).
                        __skip();
                        if (__peek() == _T('"'))
                        {
                            if (!__string(rule.op_like))
                                return false;
                        }
                        else
                        {
                            rule.op_like = __word();
                            rule.op_like_rule = true;
                        }

                        if (rule.op_like.empty())
                            return __fail_at(__p, _T("the operator that it is like is empty"));

                        __skip();
                        continue;
                    }
                    else if (__word_is(_T("left")) || __word_is(_T("right")))
                    {
                        // The direction of the operator.
                        if (rule.op_kind.empty())
                            return __fail_at(__p, _T("left and right are for the rules that are operators (binary, prefix, postfix)"));

                        rule.op_assoc = __word();
                        __skip();
                        continue;
                    }
                    else
                        break;

                    __word();
                    __skip();
                }

                if (!__expect(_T('=')))
                    return false;

                for (const __rule_t & other : __lex.rules)
                {
                    if (other.name == rule.name)
                        return __fail_at(start, _T("the rule '") + rule.name + _T("' is defined twice"));
                }

                __skip();
                if (__word_is(_T("nested")))
                {
                    __word();
                    if (!__expect(_T('(')) || !__string(rule.open) || !__expect(_T(',')) || !__string(rule.close))
                        return false;

                    // nested("{", "}", csharp): the texts, the characters and the comments of C# (or of a lexicon: "...", [...], # ...) have no
                    // brackets for it.
                    __skip();
                    if (__peek() == _T(','))
                    {
                        __p++;
                        __skip();

                        if (__word_is(_T("csharp")))
                            rule.nest = 1;
                        else if (__word_is(_T("lexicon")))
                            rule.nest = 2;
                        else
                            return __fail_at(start, _T("nested: csharp or lexicon is expected after the closing"));

                        __word();
                    }

                    if (!__expect(_T(')')))
                        return false;

                    if (rule.open.empty() || rule.close.empty())
                        return __fail_at(start, _T("nested needs an opening and a closing"));

                    rule.is_nested = true;
                }
                else
                {
                    __node_ptr_t pattern;
                    if (!__alt(pattern))
                        return false;

                    rule.pattern = pattern;
                }

                __skip();
                if (__word_is(_T("when")))
                {
                    __word();
                    if (rule.fragment)
                        return __fail_at(start, _T("a fragment has no condition"));

                    if (!__condition(rule.cond))
                        return false;
                }

                if (!__expect(_T(';')))
                    return false;

                if (rule.fragment)
                {
                    if (rule.is_nested)
                        return __fail_at(start, _T("a fragment cannot be nested(...)"));

                    __fragments[rule.name] = rule.pattern;
                }
                else if (!rule.is_nested)
                {
                    __compiler_t(rule.program).compile(rule.pattern);

                    // A rule that reads nothing would never end.
                    __matcher_t matcher(rule.program);
                    if (matcher.longest(_T(""), 0, 0) >= 0)
                        return __fail_at(start, _T("the rule '") + rule.name + _T("' can read nothing"));
                }

                __lex.rules.push_back(rule);
                return true;
            }

            // A string: "..." with escapes.
            bool __string(string_t & out)
            {
                __skip();
                if (__peek() != _T('"'))
                    return __fail_at(__p, _T("a string \"...\" is expected"));

                size_t start = __p++;
                out.clear();

                while (true)
                {
                    if (__p >= __s.length() || __peek() == _T('\n'))
                        return __fail_at(start, _T("the string is not closed"));

                    char_t c = __s[__p++];
                    if (c == _T('"'))
                        return true;

                    if (c == _T('\\'))
                    {
                        char_t value;
                        if (!__escape(value))
                            return false;

                        out.push_back(value);
                    }
                    else
                        out.push_back(c);
                }
            }

            // The character after a backslash.
            bool __escape(char_t & value)
            {
                char_t c = __peek();
                size_t position = __p - 1;
                __p++;

                switch (c)
                {
                    case _T('n'): value = _T('\n'); return true;
                    case _T('t'): value = _T('\t'); return true;
                    case _T('r'): value = _T('\r'); return true;
                    case _T('0'): value = 0; return true;
                    case _T('x'): case _T('u'): {
                        int digits = c == _T('x')? 2 : 4;
                        unsigned number = 0;
                        for (int k = 0; k < digits; k++)
                        {
                            char_t h = __peek();
                            int d = (h >= _T('0') && h <= _T('9'))? h - _T('0') : (h >= _T('a') && h <= _T('f'))? h - _T('a') + 10
                                  : (h >= _T('A') && h <= _T('F'))? h - _T('A') + 10 : -1;

                            if (d < 0)
                                return __fail_at(position, _T("a hexadecimal number is expected after \\x or \\u"));

                            number = number * 16 + d;
                            __p++;
                        }

                        value = (char_t)number;
                        return true;
                    }

                    default:
                        if (c == 0 || __is_word_char(c))
                            return __fail_at(position, string_t(_T("the escape \\")) + c + _T(" is not known"));

                        value = c;
                        return true;
                }
            }

            // alt := seq ('|' seq)*
            bool __alt(__node_ptr_t & out)
            {
                std::vector<__node_ptr_t> items;

                while (true)
                {
                    __node_ptr_t item;
                    if (!__seq(item))
                        return false;

                    items.push_back(item);

                    __skip();
                    if (__peek() != _T('|'))
                        break;

                    __p++;
                }

                if (items.size() == 1)
                {
                    out = items[0];
                    return true;
                }

                out = __make(__kind_t::alt);
                out->items = items;
                return true;
            }

            bool __at_atom()
            {
                __skip();
                char_t c = __peek();
                return c == _T('"') || c == _T('[') || c == _T('.') || c == _T('(')
                    || (__is_word_char(c) && !__word_is(_T("when")));
            }

            // seq := repeat+
            bool __seq(__node_ptr_t & out)
            {
                std::vector<__node_ptr_t> items;

                while (__at_atom())
                {
                    __node_ptr_t item;
                    if (!__repeat(item))
                        return false;

                    items.push_back(item);
                }

                if (items.empty())
                    return __fail_at(__p, _T("a pattern is expected"));

                if (items.size() == 1)
                {
                    out = items[0];
                    return true;
                }

                out = __make(__kind_t::seq);
                out->items = items;
                return true;
            }

            // repeat := atom ('*' | '+' | '?' | '{' n [',' [m]] '}')?
            bool __repeat(__node_ptr_t & out)
            {
                __node_ptr_t atom;
                if (!__atom(atom))
                    return false;

                while (true)
                {
                    __skip();
                    char_t c = __peek();
                    int min, max;

                    if (c == _T('*')) { min = 0; max = -1; __p++; }
                    else if (c == _T('+')) { min = 1; max = -1; __p++; }
                    else if (c == _T('?')) { min = 0; max = 1; __p++; }
                    else if (c == _T('{'))
                    {
                        size_t start = __p++;
                        if (!__number(min))
                            return __fail_at(start, _T("a number is expected in {...}"));

                        max = min;
                        if (__peek() == _T(','))
                        {
                            __p++;
                            if (__peek() == _T('}'))
                                max = -1;
                            else if (!__number(max))
                                return __fail_at(start, _T("a number is expected in {...}"));
                        }

                        if (__peek() != _T('}'))
                            return __fail_at(start, _T("} is expected"));

                        __p++;

                        if (max >= 0 && max < min)
                            return __fail_at(start, _T("the repeat {n,m} has m less than n"));

                        if (min > 1000 || max > 1000)
                            return __fail_at(start, _T("the repeat is too big (1000 at most)"));
                    }
                    else
                        break;

                    __node_ptr_t node = __make(__kind_t::repeat);
                    node->items.push_back(atom);
                    node->min = min;
                    node->max = max;
                    atom = node;
                }

                out = atom;
                return true;
            }

            bool __number(int & value)
            {
                size_t start = __p;
                value = 0;
                while (__peek() >= _T('0') && __peek() <= _T('9'))
                {
                    value = value * 10 + (__peek() - _T('0'));
                    __p++;
                    if (value > 100000)
                        break;
                }

                return __p > start;
            }

            // atom := "text" | [class] | . | ( alt ) | fragment
            bool __atom(__node_ptr_t & out)
            {
                __skip();
                size_t start = __p;
                char_t c = __peek();

                if (c == _T('"'))
                {
                    out = __make(__kind_t::text);
                    return __string(out->text);
                }

                if (c == _T('.'))
                {
                    __p++;
                    out = __make(__kind_t::any);
                    return true;
                }

                if (c == _T('('))
                {
                    __p++;
                    if (!__alt(out) || !__expect(_T(')')))
                        return false;

                    return true;
                }

                if (c == _T('['))
                    return __class(out);

                string_t name = __word();
                auto it = __fragments.find(name);
                if (it == __fragments.end())
                    return __fail_at(start, _T("'") + name + _T("' is not a fragment (a rule that has fragment)"));

                out = it->second;
                return true;
            }

            // [a-z_] [^"\\] ; \d \w \s \n \t \r \\ \] \- \xHH \uHHHH
            bool __class(__node_ptr_t & out)
            {
                size_t start = __p++;
                out = __make(__kind_t::char_class);

                if (__peek() == _T('^'))
                {
                    out->char_class.negated = true;
                    __p++;
                }

                bool any = false;
                while (true)
                {
                    if (__p >= __s.length())
                        return __fail_at(start, _T("the class is not closed"));

                    char_t c = __s[__p++];
                    if (c == _T(']') && any)
                        return true;

                    any = true;
                    auto & ranges = out->char_class.ranges;

                    if (c == _T('\\'))
                    {
                        char_t e = __peek();
                        if (e == _T('d')) { __p++; ranges.push_back({ _T('0'), _T('9') }); continue; }
                        if (e == _T('w')) { __p++; ranges.push_back({ _T('a'), _T('z') }); ranges.push_back({ _T('A'), _T('Z') });
                                            ranges.push_back({ _T('0'), _T('9') }); ranges.push_back({ _T('_'), _T('_') }); continue; }
                        if (e == _T('s')) { __p++; ranges.push_back({ _T(' '), _T(' ') }); ranges.push_back({ _T('\t'), _T('\r') }); continue; }
                        if (e == _T('p'))
                        {
                            __p++;
                            if (__peek() == _T('{') && (__peek(1) == _T('L') || __peek(1) == _T('W')) && __peek(2) == _T('}'))
                            {
                                (__peek(1) == _T('L')? out->char_class.letters : out->char_class.words) = true;
                                __p += 3;
                                continue;
                            }

                            return __fail_at(start, _T("\\p is followed by {L} (a letter of Unicode) or {W} (a character of a name)"));
                        }

                        if (!__escape(c))
                            return false;
                    }

                    char_t last = c;
                    if (__peek() == _T('-') && __peek(1) != _T(']') && __peek(1) != 0)
                    {
                        __p++;
                        last = __s[__p++];
                        if (last == _T('\\') && !__escape(last))
                            return false;

                        if (last < c)
                            return __fail_at(start, _T("the range of the class is backwards"));
                    }

                    ranges.push_back({ c, last });
                }
            }

            // condition := term ('and' term)* ; term := 'not' term | prev in (...) | space_before | ...
            bool __condition(__cond_ptr_t & out)
            {
                if (!__term(out))
                    return false;

                while (true)
                {
                    __skip();
                    if (!__word_is(_T("and")))
                        return true;

                    __word();
                    __cond_ptr_t right;
                    if (!__term(right))
                        return false;

                    __cond_ptr_t node = std::make_shared<__cond_t>();
                    node->kind = __cond_kind_t::and_;
                    node->a = out;
                    node->b = right;
                    out = node;
                }
            }

            bool __term(__cond_ptr_t & out)
            {
                __skip();
                size_t start = __p;
                string_t word = __word();

                out = std::make_shared<__cond_t>();
                __place(start, out->line, out->column);

                if (word == _T("not"))
                {
                    __cond_ptr_t inner;
                    if (!__term(inner))
                        return false;

                    out->kind = __cond_kind_t::not_;
                    out->a = inner;
                    return true;
                }

                if (word == _T("space_before")) { out->kind = __cond_kind_t::space_before; return true; }
                if (word == _T("space_after"))  { out->kind = __cond_kind_t::space_after; return true; }
                if (word == _T("line_start"))   { out->kind = __cond_kind_t::line_start; return true; }

                if (word == _T("prev"))
                {
                    __skip();
                    if (__word() != _T("in"))
                        return __fail_at(start, _T("prev in (...) is expected"));

                    if (!__expect(_T('(')))
                        return false;

                    out->kind = __cond_kind_t::prev_in;

                    while (true)
                    {
                        __skip();
                        if (__peek() == _T('"'))
                        {
                            string_t text;
                            if (!__string(text))
                                return false;

                            out->texts.push_back(text);
                        }
                        else
                        {
                            size_t name_start = __p;
                            string_t name = __word();
                            if (name.empty())
                                return __fail_at(name_start, _T("a rule or a \"text\" is expected"));

                            out->names.push_back(name);
                        }

                        __skip();
                        if (__peek() == _T(','))
                        {
                            __p++;
                            continue;
                        }

                        return __expect(_T(')'));
                    }
                }

                if (word == _T("bracket"))
                {
                    __skip();
                    if (__peek() != _T('=') || __peek(1) != _T('='))
                        return __fail_at(start, _T("bracket == \"(\" is expected"));

                    __p += 2;

                    string_t text;
                    if (!__string(text))
                        return false;

                    if (text != _T("(") && text != _T("[") && text != _T("{"))
                        return __fail_at(start, _T("the bracket is ( [ or {"));

                    out->kind = __cond_kind_t::bracket;
                    out->bracket = text;
                    return true;
                }

                return __fail_at(start, _T("a condition is expected: prev in (...), space_before, space_after, line_start, bracket == \"(\", not ..."));
            }
        };

        // Checks the names that the conditions use.
        bool __check_condition(const __cond_ptr_t & cond, const lexicon_impl_t & lex, lexicon_error_t & error)
        {
            if (cond == nullptr)
                return true;

            if (cond->kind == __cond_kind_t::prev_in)
            {
                for (const string_t & name : cond->names)
                {
                    if (lex.kind_index.find(name) == lex.kind_index.end())
                    {
                        error.message = _T("'") + name + _T("' is not a rule that makes tokens");
                        error.line = cond->line;
                        error.column = cond->column;
                        return false;
                    }
                }
            }

            return __check_condition(cond->a, lex, error) && __check_condition(cond->b, lex, error);
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // lexicon_t

    lexicon_t::lexicon_t() : __impl(new lexicon_impl_t()) { }

    lexicon_t::~lexicon_t() = default;

    std::shared_ptr<lexicon_t> lexicon_t::parse(const string_t & text, const std::vector<string_t> & literals, lexicon_error_t & error)
    {
        std::shared_ptr<lexicon_t> lexicon(new lexicon_t());
        lexicon_impl_t & impl = *lexicon->__impl;

        if (!__reader_t(text, impl, error).read())
            return nullptr;

        if (impl.base)
            return lexicon;

        // The kinds: the rules that make tokens, then the literals of the pattern.
        int words_rule = -1, name_rule = -1;

        for (__rule_t & rule : impl.rules)
        {
            if (rule.fragment)
                continue;

            rule.kind = (int)impl.kinds.size();
            impl.kind_index[rule.name] = rule.kind;
            impl.kinds.push_back(rule.name);

            // The rule that makes the words: the one that says `words`, or `name`.
            if (rule.words && !rule.skip)
                words_rule = (int)(&rule - &impl.rules[0]);
            else if (rule.name == _T("name") && !rule.skip && name_rule < 0)
                name_rule = (int)(&rule - &impl.rules[0]);
        }

        impl.name_rule = words_rule >= 0? words_rule : name_rule;
        if (impl.name_rule >= 0 && impl.rules[impl.name_rule].nocase)
        {
            impl.ignore_case = true;
            impl.nocase_cond = impl.rules[impl.name_rule].nocase_cond;
        }

        for (const __rule_t & rule : impl.rules)
        {
            if (!__check_condition(rule.cond, impl, error))
                return nullptr;
        }

        impl.literal_first = (int)impl.kinds.size();

        for (const string_t & literal : literals)
        {
            if (literal.empty() || impl.kind_index.count(literal) > 0)
                continue;

            int kind = (int)impl.kinds.size();
            impl.kind_index[literal] = kind;
            impl.kinds.push_back(literal);

            if (__is_word(literal) && impl.name_rule >= 0)
            {
                impl.keywords[literal] = kind;
                if (impl.ignore_case)
                    impl.keywords_folded.emplace(__fold(literal), kind);
            }
            else
                impl.punctuators.push_back({ literal, kind });
        }

        // The longest first: the first one that fits is the longest.
        std::stable_sort(impl.punctuators.begin(), impl.punctuators.end(),
                         [](const auto & a, const auto & b) { return a.first.length() > b.first.length(); });

        return lexicon;
    }

    bool lexicon_t::has_maybe() const
    {
        for (const __rule_t & rule : __impl->rules)
        {
            if (rule.maybe)
                return true;
        }

        return false;
    }

    bool lexicon_t::operator_of(int kind, string_t & arity, string_t & like) const
    {
        for (const __rule_t & rule : __impl->rules)
        {
            if (rule.kind == kind && !rule.op_kind.empty())
            {
                arity = rule.op_kind;
                like = rule.op_like;
                return true;
            }
        }

        return false;
    }

    bool lexicon_t::operator_style_of(int kind, char_t & relation, bool & like_is_rule, string_t & assoc) const
    {
        for (const __rule_t & rule : __impl->rules)
        {
            if (rule.kind == kind && !rule.op_kind.empty())
            {
                relation = rule.op_relation;
                like_is_rule = rule.op_like_rule;
                assoc = rule.op_assoc;
                return true;
            }
        }

        return false;
    }

    bool lexicon_t::is_base() const { return __impl->base; }

    const string_t & lexicon_t::base_name() const { return __impl->base_name; }

    const std::vector<string_t> & lexicon_t::words() const { return __impl->words; }
    bool lexicon_t::ignore_case() const { return __impl->ignore_case && !__impl->nocase_cond.set; }

    // Whether the words are not sensitive to the case, with the parameters that the language has (the parameter that `nocase when` asks for).
    bool lexicon_t::ignore_case(const std::map<string_t, string_t> & params) const
    {
        const lexicon_impl_t & lex = *__impl;
        if (!lex.ignore_case)
            return false;

        if (!lex.nocase_cond.set)
            return true;

        auto it = params.find(lex.nocase_cond.key);
        return it != params.end() && (it->second == lex.nocase_cond.value) == lex.nocase_cond.equal;
    }

    // The parameter that `nocase when` asks for: false when the words have no condition.
    bool lexicon_t::ignore_case_condition(string_t & key, string_t & value, bool & equal) const
    {
        const lexicon_impl_t & lex = *__impl;
        if (!lex.ignore_case || !lex.nocase_cond.set)
            return false;

        key = lex.nocase_cond.key;
        value = lex.nocase_cond.value;
        equal = lex.nocase_cond.equal;
        return true;
    }

    const std::vector<string_t> & lexicon_t::kinds() const { return __impl->kinds; }

    int lexicon_t::kind_of(const string_t & name) const
    {
        auto it = __impl->kind_index.find(name);
        return it == __impl->kind_index.end()? -1 : it->second;
    }

    bool lexicon_t::is_literal(int kind) const { return kind >= __impl->literal_first; }

    namespace
    {
        // The state of the reading of the code: what the conditions ask.
        struct __scan_t
        {
            const char_t *  code;
            size_t          length;
            int             prev_kind = -1;
            string_t        prev_text;
            std::vector<char_t> brackets;
        };

        bool __eval(const __cond_ptr_t & cond, const lexicon_impl_t & lex, const __scan_t & scan, size_t begin, size_t end)
        {
            switch (cond->kind)
            {
                case __cond_kind_t::space_before:
                    return begin == 0 || __is_space(scan.code[begin - 1]);

                case __cond_kind_t::space_after:
                    return end >= scan.length || __is_space(scan.code[end]);

                case __cond_kind_t::line_start: {
                    for (size_t k = begin; k > 0; k--)
                    {
                        char_t c = scan.code[k - 1];
                        if (c == _T('\n'))
                            return true;

                        if (c != _T(' ') && c != _T('\t') && c != _T('\r'))
                            return false;
                    }

                    return true;
                }

                case __cond_kind_t::bracket:
                    return !scan.brackets.empty() && scan.brackets.back() == cond->bracket[0];

                case __cond_kind_t::prev_in: {
                    if (scan.prev_kind < 0)
                        return false;

                    for (const string_t & name : cond->names)
                    {
                        auto it = lex.kind_index.find(name);
                        if (it != lex.kind_index.end() && it->second == scan.prev_kind)
                            return true;
                    }

                    for (const string_t & text : cond->texts)
                    {
                        if (text == scan.prev_text)
                            return true;
                    }

                    return false;
                }

                case __cond_kind_t::not_:
                    return !__eval(cond->a, lex, scan, begin, end);

                case __cond_kind_t::and_:
                    return __eval(cond->a, lex, scan, begin, end) && __eval(cond->b, lex, scan, begin, end);
            }

            return false;
        }

        // The length of a nested comment that starts at the position (-1 when it does not start there, -2 when it is not closed).
        int __nested(const __rule_t & rule, const char_t * code, size_t length, size_t position)
        {
            if (rule.open.length() > length - position || string_t(code + position, rule.open.length()) != rule.open)
                return -1;

            size_t p = position + rule.open.length();
            int depth = 1;

            while (p < length)
            {
                // The texts, the characters and the comments that the brackets of them are not counted.
                if (rule.nest != 0)
                {
                    char_t c = code[p];
                    char_t next = p + 1 < length? code[p + 1] : _T('\0');
                    char_t quote = _T('\'');
                    char_t slash = _T('\\');

                    if (c == _T('"') || (rule.nest == 1 && c == quote) || (rule.nest == 2 && c == _T('[')))
                    {
                        char_t end = c == _T('[')? _T(']') : c;
                        size_t q = p + 1;

                        while (q < length && code[q] != end)
                            q += code[q] == slash? 2 : 1;

                        if (q >= length)
                            return -2;

                        p = q + 1;
                        continue;
                    }

                    if ((rule.nest == 1 && c == _T('/') && next == _T('/')) || (rule.nest == 2 && c == _T('#')))
                    {
                        while (p < length && code[p] != _T('\n'))
                            p++;

                        continue;
                    }

                    if (rule.nest == 1 && c == _T('/') && next == _T('*'))
                    {
                        p += 2;
                        while (p + 1 < length && !(code[p] == _T('*') && code[p + 1] == _T('/')))
                            p++;

                        if (p + 1 >= length)
                            return -2;

                        p += 2;
                        continue;
                    }
                }

                if (length - p >= rule.close.length() && string_t(code + p, rule.close.length()) == rule.close)
                {
                    p += rule.close.length();
                    if (--depth == 0)
                        return (int)(p - position);
                }
                else if (length - p >= rule.open.length() && string_t(code + p, rule.open.length()) == rule.open)
                {
                    p += rule.open.length();
                    depth++;
                }
                else
                    p++;
            }

            return -2;
        }
    }

    // The reading of one token at a position: the rule or the literal, the length. Returns false when nothing fits.
    namespace
    {
        struct __found_t
        {
            int     rule = -1;          // -1: a literal
            int     literal_kind = -1;
            int     length = 0;
            bool    unclosed = false;
        };
    }

    // mode: 0 all the rules, 1 the rules that are not maybe (and the literals), 2 the rules that are maybe.
    static bool __read_one(const lexicon_impl_t & lex, std::vector<__matcher_t> & matchers, const __scan_t & scan, size_t position,
                           __found_t & found, int mode = 0)
    {
        found = __found_t();

        for (size_t i = 0; i < lex.rules.size(); i++)
        {
            const __rule_t & rule = lex.rules[i];
            if (rule.fragment || (mode == 1 && rule.maybe) || (mode == 2 && !rule.maybe))
                continue;

            int length;
            if (rule.is_nested)
            {
                length = __nested(rule, scan.code, scan.length, position);
                if (length == -2)
                {
                    // Not closed: it is an error when no other rule reads more.
                    if (found.rule < 0 && found.literal_kind < 0)
                    {
                        found.rule = (int)i;
                        found.length = (int)rule.open.length();
                        found.unclosed = true;
                    }

                    continue;
                }
            }
            else
            {
                length = matchers[i].longest(scan.code, scan.length, position);
            }

            if (length <= found.length && !found.unclosed)
                continue;

            if (length <= 0)
                continue;

            if (rule.cond != nullptr && !__eval(rule.cond, lex, scan, position, position + length))
                continue;

            found.rule = (int)i;
            found.literal_kind = -1;
            found.length = length;
            found.unclosed = false;
        }

        for (const auto & punctuator : lex.punctuators)
        {
            if (mode == 2)
                break;

            const string_t & text = punctuator.first;
            if ((int)text.length() > found.length && text.length() <= scan.length - position
                    && string_t(scan.code + position, text.length()) == text)
            {
                found.rule = -1;
                found.literal_kind = punctuator.second;
                found.length = (int)text.length();
                found.unclosed = false;
                break;
            }
        }

        return found.length > 0;
    }

    bool lexicon_t::tokenize(const char_t * code, size_t length, std::vector<lexicon_token_t> & tokens, lexicon_error_t & error) const
    {
        return tokenize(code, length, tokens, error, ignore_case());
    }

    bool lexicon_t::tokenize(const char_t * code, size_t length, std::vector<lexicon_token_t> & tokens, lexicon_error_t & error, bool ignore_case) const
    {
        const lexicon_impl_t & lex = *__impl;

        std::vector<__matcher_t> matchers;
        for (const __rule_t & rule : lex.rules)
            matchers.push_back(__matcher_t(rule.program));

        __scan_t scan;
        scan.code = code;
        scan.length = length;

        size_t position = 0;
        int line = 1, column = 1;

        while (position < length)
        {
            __found_t found;
            if (!__read_one(lex, matchers, scan, position, found))
            {
                error.message = string_t(_T("the character '")) + code[position] + _T("' cannot be read");
                error.line = line;
                error.column = column;
                return false;
            }

            if (found.unclosed)
            {
                error.message = _T("the comment '") + lex.rules[found.rule].open + _T("' is not closed");
                error.unclosed = true;
                error.line = line;
                error.column = column;
                return false;
            }

            string_t text(code + position, found.length);

            if (found.rule < 0 || !lex.rules[found.rule].skip)
            {
                int kind = found.rule >= 0? lex.rules[found.rule].kind : found.literal_kind;

                if (found.rule == lex.name_rule && found.rule >= 0)
                {
                    bool folded = ignore_case && lex.ignore_case;
                    auto it = folded? lex.keywords_folded.find(__fold(text)) : lex.keywords.find(text);
                    if (it != (folded? lex.keywords_folded.end() : lex.keywords.end()))
                        kind = it->second;
                }

                lexicon_token_t token;
                token.kind = kind;
                token.begin = position;
                token.length = found.length;
                token.line = line;
                token.column = column;
                tokens.push_back(token);

                scan.prev_kind = kind;
                scan.prev_text = text;

                if (text == _T("(") || text == _T("[") || text == _T("{"))
                    scan.brackets.push_back(text[0]);
                else if ((text == _T(")") || text == _T("]") || text == _T("}")) && !scan.brackets.empty())
                    scan.brackets.pop_back();
            }

            for (int k = 0; k < found.length; k++)
            {
                if (code[position + k] == _T('\n'))
                    line++, column = 1;
                else
                    column++;
            }

            position += found.length;
        }

        return true;
    }

    class lexicon_reader_impl_t
    {
    public:
        lexicon_reader_impl_t(const lexicon_impl_t & lex, const char_t * code, size_t length, bool ignore_case)
            : lex(lex), code(code), length(length), ignore_case(ignore_case)
        {
            for (const __rule_t & rule : lex.rules)
                matchers.push_back(__matcher_t(rule.program));
        }

        const lexicon_impl_t &      lex;
        const char_t *              code;
        size_t                      length;
        bool                        ignore_case;        // The words are read without the case of their letters.
        std::vector<__matcher_t>    matchers;
    };

    lexicon_reader_t::lexicon_reader_t() { }
    lexicon_reader_t::~lexicon_reader_t() { }

    std::unique_ptr<lexicon_reader_t> lexicon_t::reader(const char_t * code, size_t length) const
    {
        return reader(code, length, ignore_case());
    }

    std::unique_ptr<lexicon_reader_t> lexicon_t::reader(const char_t * code, size_t length, bool ignore_case) const
    {
        std::unique_ptr<lexicon_reader_t> reader(new lexicon_reader_t());
        reader->__impl.reset(new lexicon_reader_impl_t(*__impl, code, length, ignore_case));

        return reader;
    }

    // Tells what a found token is.
    static void __fill_read(const lexicon_impl_t & lex, bool ignore_case, const char_t * code, size_t position, const __found_t & found,
                            const lexicon_state_t & state, lexicon_read_t & out)
    {
        out = lexicon_read_t();
        out.begin = position;
        out.state = state;
        out.length = (size_t)found.length;

        if (found.rule >= 0 && lex.rules[found.rule].skip)
        {
            out.comment = true;
            return;
        }

        string_t text(code + position, found.length);
        int kind = found.rule >= 0? lex.rules[found.rule].kind : found.literal_kind;

        if (found.rule == lex.name_rule && found.rule >= 0)
        {
            bool folded = ignore_case && lex.ignore_case;
            auto it = folded? lex.keywords_folded.find(__fold(text)) : lex.keywords.find(text);
            if (it != (folded? lex.keywords_folded.end() : lex.keywords.end()))
                kind = it->second;
        }

        out.kind = kind;
        out.state.prev_kind = kind;
        out.state.prev_text = text;

        if (text == _T("(") || text == _T("[") || text == _T("{"))
            out.state.brackets.push_back(text[0]);
        else if ((text == _T(")") || text == _T("]") || text == _T("}")) && !out.state.brackets.empty())
            out.state.brackets.pop_back();
    }

    // Reads at a place: the same rules as tokenize, the state is the one of the token before. The rules that are maybe give another
    // reading of the same place (in `others`) when they fit and a rule that is not maybe fits too.
    bool lexicon_reader_t::read_at(size_t position, const lexicon_state_t & state, lexicon_read_t & out)
    {
        lexicon_reader_impl_t & r = *__impl;
        const lexicon_impl_t & lex = r.lex;

        __scan_t scan;
        scan.code = r.code;
        scan.length = r.length;
        scan.prev_kind = state.prev_kind;
        scan.prev_text = state.prev_text;
        scan.brackets = state.brackets;

        while (position < r.length)
        {
            __found_t found;
            out = lexicon_read_t();
            out.begin = position;
            out.state = state;

            if (!__read_one(lex, r.matchers, scan, position, found))
            {
                out.length = 1;
                out.unreadable = true;
                return true;
            }

            if (found.unclosed)
            {
                out.length = r.length - position;
                out.unclosed = true;
                return true;
            }

            if (found.rule >= 0 && lex.rules[found.rule].skip)
            {
                string_t text(r.code + position, found.length);
                bool spaces = true;
                for (char_t c : text)
                {
                    if (!__is_space(c))
                    {
                        spaces = false;
                        break;
                    }
                }

                if (spaces)
                {
                    position += (size_t)found.length;
                    continue;
                }
            }

            __fill_read(lex, r.ignore_case, r.code, position, found, state, out);

            // The other reading: the best of the rules that are not maybe when the winner is one that is, the best maybe rule otherwise.
            bool winner_maybe = found.rule >= 0 && lex.rules[found.rule].maybe;
            __found_t other;

            if (__read_one(lex, r.matchers, scan, position, other, winner_maybe? 1 : 2) && !other.unclosed
                    && !(other.rule == found.rule && other.literal_kind == found.literal_kind && other.length == found.length))
            {
                lexicon_read_t other_read;
                __fill_read(lex, r.ignore_case, r.code, position, other, state, other_read);
                out.others.push_back(std::move(other_read));
            }

            return true;
        }

        return false;
    }

    bool lexicon_t::find_marker(const char_t * code, size_t length, size_t start, const char_t * const * markers, size_t marker_count,
                                size_t & position, size_t & marker_index) const
    {
        const lexicon_impl_t & lex = *__impl;

        std::vector<__matcher_t> matchers;
        for (const __rule_t & rule : lex.rules)
            matchers.push_back(__matcher_t(rule.program));

        __scan_t scan;
        scan.code = code;
        scan.length = length;

        // The code before the start is not read: the brackets and the previous token are not known (the code of a block starts after its name).
        size_t p = start;
        while (p < length)
        {
            for (size_t k = 0; k < marker_count; k++)
            {
                size_t n = std::char_traits<char_t>::length(markers[k]);
                if (n <= length - p && string_t(code + p, n) == markers[k])
                {
                    position = p;
                    marker_index = k;
                    return true;
                }
            }

            __found_t found;
            if (!__read_one(lex, matchers, scan, p, found) || found.unclosed)
            {
                // A character that is not a token, a comment that is not closed: the code goes on after it.
                p++;
                continue;
            }

            if (found.rule < 0 || !lex.rules[found.rule].skip)
            {
                int kind = found.rule >= 0? lex.rules[found.rule].kind : found.literal_kind;
                scan.prev_kind = kind;
                scan.prev_text = string_t(code + p, found.length);
            }

            p += found.length;
        }

        return false;
    }

}   // namespace X_ROOT_NS::modules::compile

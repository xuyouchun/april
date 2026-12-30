#include <modules/lang_dialect.h>
#include <algorithm>
#include <map>
#include <set>

// The compiler of a dialect (see include/modules/lang_dialect.h): reads the file, checks it, and writes the C# text of the class.

namespace X_ROOT_NS::modules::lang_dialect {

    using namespace core;
    using namespace compile;
    using namespace lang_apl;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        //-------- ---------- ---------- ---------- ----------
        // The model

        // An element of an alternative: a name or a literal, a label, a suffix.
        struct element_t
        {
            string_t    label;
            string_t    name;               // The name, or the text of the literal.
            bool        literal = false;    // A literal ("+").
            bool        implicit_label = false;
            char_t      suffix = 0;         // ? * + %
            bool        optional_list = false;  // %* : the list can be empty.
            string_t    separator;          // The literal of a list (x % ",").
            size_t      offset = 0;
        };

        // The rule that has the code of a flag.
        static const char_t * const FLAG_RULE = _T("dialect_flag");

        // when block == word: : the alternative is of the rule when the parameter has the value (or has not it: !=).
        struct guard_t
        {
            bool        present = false;
            string_t    key;
            string_t    value;
            bool        equal = true;
            size_t      offset = 0;
            size_t      value_offset = 0;
        };

        // param block = brace | word; : a parameter of the language: the first value is its default.
        struct param_t
        {
            string_t                key;
            std::vector<string_t>   values;
            std::vector<size_t>     value_offsets;
            size_t                  offset = 0;
        };

        struct alt_t
        {
            guard_t                 guard;
            std::vector<element_t>  elements;
            bool                    has_action = false;
            string_t                action;
            size_t                  action_offset = 0;
            size_t                  offset = 0;
        };

        struct rule_t
        {
            string_t                name;
            std::vector<alt_t>      alts;
            size_t                  offset = 0;
        };

        struct level_t
        {
            string_t                kind;       // left right prefix postfix
            std::vector<string_t>   ops;
            std::vector<size_t>     op_offsets;
            bool                    has_action = false;
            string_t                action;
            size_t                  action_offset = 0;
            size_t                  offset = 0;
        };

        struct operators_t
        {
            string_t                name;
            string_t                over;
            size_t                  over_offset = 0;
            std::vector<level_t>    levels;
            size_t                  offset = 0;
        };

        // A piece of the text that is made: it is put at the line and the column of the file.
        struct segment_t
        {
            size_t      offset;     // The place in the text of the dialect.
            string_t    text;
        };

        //-------- ---------- ---------- ---------- ----------
        // The text

        const char_t QUOTE = (char_t)39;        // '
        const char_t BACKSLASH = (char_t)92;
        const char_t NEWLINE = (char_t)10;

        string_t __num(size_t value)
        {
            if (value == 0)
                return _T("0");

            string_t s;
            while (value > 0)
            {
                s.insert(s.begin(), (char_t)(_T('0') + value % 10));
                value /= 10;
            }

            return s;
        }

        bool __is_ident_start(char_t c)
        {
            return (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z')) || c == _T('_') || ((size_t)c >= 128 && al::is_unicode_ident_start(c));
        }

        bool __is_ident_char(char_t c)
        {
            return __is_ident_start(c) || (c >= _T('0') && c <= _T('9')) || ((size_t)c >= 128 && al::is_unicode_ident_part(c));
        }

        bool __is_space(char_t c)
        {
            return c == _T(' ') || c == _T('\t') || c == _T('\r') || c == _T('\n');
        }

        // The text of a C# string literal (with the quotes).
        string_t __cs_literal(const string_t & s)
        {
            string_t r = _T("\"");

            for (char_t c : s)
            {
                switch (c)
                {
                    case _T('\\'):  r += _T("\\\\");    break;
                    case _T('"'):   r += _T("\\\"");    break;
                    case _T('\n'):  r += _T("\\n");     break;
                    case _T('\r'):  r += _T("\\r");     break;
                    case _T('\t'):  r += _T("\\t");     break;
                    default:        r.push_back(c);     break;
                }
            }

            return r + _T("\"");
        }

        // A literal in a pattern: the chars that are not letters have a backslash.
        string_t __pattern_literal(const string_t & s)
        {
            string_t r;

            for (char_t c : s)
            {
                if (!__is_ident_char(c))
                    r.push_back(_T('\\'));

                r.push_back(c);
            }

            return r;
        }

        string_t __xml_escape(const string_t & s)
        {
            string_t r;

            for (char_t c : s)
            {
                switch (c)
                {
                    case _T('&'):   r += _T("&amp;");   break;
                    case _T('<'):   r += _T("&lt;");    break;
                    case _T('>'):   r += _T("&gt;");    break;
                    default:        r.push_back(c);     break;
                }
            }

            return r;
        }

        string_t __join(const std::vector<string_t> & items, const string_t & separator)
        {
            string_t r;

            for (size_t k = 0; k < items.size(); k++)
            {
                if (k > 0)
                    r += separator;

                r += items[k];
            }

            return r;
        }

        // The types that the code that is made uses: they have the full names, so the usings of the file are the ones of the actions only.
        const char_t * const T_STRING   = _T("System.String");
        const char_t * const T_STRINGS  = _T("System.String[]");
        const char_t * const T_NODE     = _T("System.Compiler.Languages.ParseNode");
        const char_t * const T_TOKEN    = _T("System.Compiler.Languages.ParseToken");
        const char_t * const T_ELEMENT  = _T("System.Compiler.Languages.ParseElement");
        const char_t * const T_LIST     = _T("System.Collections.List<System.String>");

        //-------- ---------- ---------- ---------- ----------
        // The compiler

        class dialect_compiler_t
        {
        public:
            dialect_compiler_t(const string_t & text, std::vector<dialect_error_t> & errors)
                : __s(text), __errors(errors)
            {
                __line_starts.push_back(0);

                for (size_t k = 0; k < text.length(); k++)
                {
                    if (text[k] == _T('\n'))
                        __line_starts.push_back(k + 1);
                }
            }

            // The tree is what the pattern of the dialect (text.src) matched in the whole text of the file.
            bool run(const apl_syntax_t & root, string_t & code)
            {
                __read(root);

                if (!__errors.empty())
                    return false;

                __check();

                if (!__errors.empty())
                    return false;

                __generate(code);
                return true;
            }

        private:
            const string_t &                __s;
            std::vector<dialect_error_t> &  __errors;
            std::vector<size_t>             __line_starts;

            // The result of the reading.
            std::vector<segment_t>          __header;           // import and using.
            std::vector<segment_t>          __code_blocks;      // The members of the class that the file has: code { ... }.
            string_t                        __dialect_name;     // With the namespace.
            size_t                          __dialect_offset = 0;
            string_t                        __name;             // The name of the language (it can be told by its aliases and its full name only).
            size_t                          __name_offset = 0;
            bool                            __has_name = false;
            bool                            __has_target = false;   // target csharp; : the language of the code that the actions make.
            std::vector<string_t>           __aliases;
            std::vector<size_t>             __alias_offsets;
            std::vector<std::pair<string_t, string_t>> __info;
            std::vector<std::pair<string_t, string_t>> __docs;      // The documents: the language (empty: none) and the name of the resource.
            bool                            __has_doc = false;
            bool                            __has_tokens = false;
            string_t                        __lexicon;
            size_t                          __lexicon_offset = 0;
            std::vector<rule_t>             __rules;
            std::vector<param_t>            __params;           // The parameters of the language.
            std::vector<operators_t>        __operators;
            alt_t                           __root;
            bool                            __has_root = false;
            alt_t                           __flag;             // The code that follows a flag (``x code): its own alternative of the root.
            bool                            __has_flag = false;
            size_t                          __first_offset = 0;

            // entry primary expr; : a rule that is added to a public rule of the common patterns (where the language starts in a file).
            struct entry_t
            {
                string_t    kind;
                string_t    rule;
                size_t      kind_offset = 0;
                size_t      rule_offset = 0;
                bool        has_action = false;     // The entry of an operator: the code that it makes of the expression (left, right, operand).
                string_t    action;
                size_t      action_offset = 0;
            };

            std::vector<entry_t>            __entries;

            // The result of the checks.
            std::map<string_t, int>         __kinds;            // The names: 1 rule, 2 operators, 3 token.
            std::map<string_t, string_t>    __operator_arity;   // The tokens of the lexicon that are operators of the language: binary, prefix, postfix.
            std::set<string_t>              __token_names;
            std::set<string_t>              __literals;

            // The text that is made.
            std::vector<segment_t>          __segments;
            std::vector<string_t>           __tail;             // The members that are after the last line.
            std::vector<std::pair<string_t, string_t>> __dispatch;  // The node rule, and the call.
            std::vector<string_t>           __pattern;
            size_t                          __next_id = 1;

            //-------- ---------- ---------- ---------- ----------
            // The places

            void __place(size_t offset, int & line, int & column) const
            {
                size_t k = std::upper_bound(__line_starts.begin(), __line_starts.end(), offset) - __line_starts.begin();
                line = (int)k;
                column = (int)(offset - __line_starts[k - 1]) + 1;
            }

            void __error(size_t offset, const string_t & message)
            {
                dialect_error_t e;
                e.message = message;
                __place(offset, e.line, e.column);
                __errors.push_back(e);
            }


            //-------- ---------- ---------- ---------- ----------
            // The reading: the tree that the pattern of the dialect (text.src) matched becomes the model.

            typedef apl_syntax_t::element_t __el_t;

            static bool __is_token(const __el_t & e, const char_t * kind)
            {
                return e.token && e.kind == kind;
            }

            static bool __is_node(const __el_t & e, const char_t * rule)
            {
                return !e.token && e.node != nullptr && e.node->rule == rule;
            }

            // The place where a node starts: its first token.
            static size_t __start_of(const apl_syntax_t & node)
            {
                for (const __el_t & e : node.elements)
                {
                    if (e.token)
                        return e.offset;

                    if (e.node != nullptr)
                        return __start_of(*e.node);
                }

                return node.offset;
            }

            // The text of a literal "...": the escapes are \" \\ \n \t \r.
            static string_t __unquote(const string_t & text)
            {
                string_t r;

                for (size_t k = 1; k + 1 < text.length(); k++)
                {
                    char_t c = text[k];

                    if (c == BACKSLASH && k + 2 < text.length())
                    {
                        char_t e = text[++k];

                        switch (e)
                        {
                            case _T('n'):   c = NEWLINE;        break;
                            case _T('t'):   c = (char_t)9;      break;
                            case _T('r'):   c = (char_t)13;     break;
                            default:        c = e;              break;
                        }
                    }

                    r.push_back(c);
                }

                return r;
            }

            // The text of an action, without the spaces around it: where it starts is told.
            bool __action_of(const __el_t & token, string_t & text, size_t & offset)
            {
                size_t lead = 0;
                while (lead < token.text.length() && __is_space(token.text[lead]))
                    lead++;

                text = token.text.substr(lead);
                while (!text.empty() && __is_space(text.back()))
                    text.pop_back();

                offset = token.offset + lead;

                if (text.empty())
                {
                    __error(token.offset, _T("the action is empty"));
                    return false;
                }

                return true;
            }

            // `=> action`
            void __read_arrow(const apl_syntax_t & arrow, bool & has_action, string_t & action, size_t & action_offset)
            {
                for (const __el_t & e : arrow.elements)
                {
                    if (__is_token(e, _T("action")))
                        has_action = __action_of(e, action, action_offset);
                }
            }

            void __read_header(const apl_syntax_t & node)
            {
                string_t text;
                size_t offset = __start_of(node);

                for (const __el_t & e : node.elements)
                {
                    if (!e.token)
                        continue;

                    text += e.text;
                    if (text == _T("import") || text == _T("using"))
                        text += _T(" ");
                }

                __header.push_back({ offset, text });
            }

            element_t __read_element(const apl_syntax_t & node)
            {
                element_t e;
                e.offset = __start_of(node);

                for (const __el_t & part : node.elements)
                {
                    if (part.node == nullptr)
                        continue;

                    const apl_syntax_t & n = *part.node;

                    if (n.rule == _T("label") && !n.elements.empty())
                    {
                        e.label = n.elements[0].text;
                    }
                    else if (n.rule == _T("atom") && !n.elements.empty())
                    {
                        const __el_t & atom = n.elements[0];

                        if (atom.kind == _T("string"))
                        {
                            e.literal = true;
                            e.name = __unquote(atom.text);
                        }
                        else
                        {
                            e.name = atom.text;
                        }
                    }
                    else if (n.rule == _T("suffix") && !n.elements.empty())
                    {
                        e.suffix = n.elements[0].text[0];

                        if (e.suffix == _T('%'))
                        {
                            for (size_t k = 1; k < n.elements.size(); k++)
                            {
                                if (n.elements[k].kind == _T("*"))
                                    e.optional_list = true;
                                else if (n.elements[k].kind == _T("string"))
                                    e.separator = __unquote(n.elements[k].text);
                            }
                        }
                    }
                }

                // An element that is a name has its name as the label.
                if (e.label.empty() && !e.literal)
                {
                    e.label = e.name;
                    e.implicit_label = true;
                }

                return e;
            }

            alt_t __read_alt(const apl_syntax_t & node)
            {
                alt_t alt;
                alt.offset = __start_of(node);

                for (const __el_t & e : node.elements)
                {
                    if (__is_node(e, _T("element")))
                        alt.elements.push_back(__read_element(*e.node));
                    else if (__is_node(e, _T("guard")))
                    {
                        // when key == value :
                        const std::vector<__el_t> & g = e.node->elements;
                        alt.guard.present = true;
                        alt.guard.offset = __start_of(*e.node);
                        if (g.size() >= 4)
                        {
                            alt.guard.key = g[1].text;
                            alt.guard.equal = g[2].text == _T("==");
                            alt.guard.value = g[3].text;
                            alt.guard.value_offset = g[3].offset;
                        }
                    }
                    else if (__is_node(e, _T("arrow")))
                        __read_arrow(*e.node, alt.has_action, alt.action, alt.action_offset);
                }

                return alt;
            }

            level_t __read_level(const apl_syntax_t & node)
            {
                level_t level;
                level.offset = __start_of(node);

                for (const __el_t & e : node.elements)
                {
                    if (e.token && level.kind.empty())
                    {
                        level.kind = e.text;
                    }
                    else if (__is_token(e, _T("string")))
                    {
                        level.ops.push_back(__unquote(e.text));
                        level.op_offsets.push_back(e.offset);
                    }
                    else if (__is_node(e, _T("arrow")))
                    {
                        __read_arrow(*e.node, level.has_action, level.action, level.action_offset);
                    }
                }

                return level;
            }

            // The text between the braces of a block of the file (tokens, code): the braces are in the token.
            static string_t __inside(const string_t & block)
            {
                return block.length() >= 2? block.substr(1, block.length() - 2) : string_t();
            }

            // A document of the language: the language (an identifier or a string) and the string of the name of its resource.
            void __add_doc(const string_t & key, const __el_t & key_element, const __el_t & name_element)
            {
                string_t language = key;
                if (!language.empty() && language[0] == _T('"'))
                    language = __unquote(language);

                string_t name = __unquote(name_element.text);

                // The language is a culture: en, zh, zh-CN (letters, and digits after the first word, separated by -).
                bool right = true;
                for (size_t k = 0; k < language.length(); k++)
                {
                    char_t c = language[k];
                    bool letter = (c >= _T('a') && c <= _T('z')) || (c >= _T('A') && c <= _T('Z'));
                    bool digit = c >= _T('0') && c <= _T('9');

                    if (!(letter || (k > 0 && (digit || (c == _T('-') && k + 1 < language.length() && language[k - 1] != _T('-'))))))
                        right = false;
                }

                if (!right)
                    __error(key_element.offset, _T("the language of a document is a culture: en, zh, zh-CN"));

                if (name.empty() || name.find(_T(';')) < (size_t)0x7FFFFFFF || name.find(_T('=')) < (size_t)0x7FFFFFFF)
                    __error(name_element.offset, _T("the name of the resource of a document is not empty, and it has no ; or ="));

                for (auto & item : __docs)
                {
                    if (item.first == language)
                        __error(key_element.offset, language.empty()? string_t(_T("the document is told twice"))
                                                                    : string_t(_T("the document of the language '")) + language + _T("' is told twice"));
                }

                __docs.push_back({ language, name });
            }

            void __read_member(const apl_syntax_t & node)
            {
                const std::vector<__el_t> & els = node.elements;
                size_t start = __start_of(node);

                if (node.rule == _T("name_def"))
                {
                    if (__has_name)
                        __error(start, _T("name is told twice"));

                    if (els.size() >= 2)
                    {
                        __has_name = true;
                        __name_offset = els[1].offset;
                        __name = __unquote(els[1].text);
                    }
                }
                else if (node.rule == _T("param_def"))
                {
                    // param key = value | value ;
                    param_t param;
                    param.offset = start;
                    if (els.size() >= 2)
                        param.key = els[1].text;

                    for (size_t k = 3; k < els.size(); k++)
                    {
                        if (els[k].token && els[k].text != _T("|") && els[k].text != _T(";"))
                        {
                            param.values.push_back(els[k].text);
                            param.value_offsets.push_back(els[k].offset);
                        }
                    }

                    __params.push_back(param);
                }
                else if (node.rule == _T("target_def"))
                {
                    if (__has_target)
                        __error(start, _T("target is told twice"));

                    __has_target = true;

                    // The actions make C# now; the other languages are for the nodes that the compiler will read (docs/merged-languages.md).
                    if (els.size() >= 2 && els[1].text != _T("csharp"))
                        __error(els[1].offset, _T("target \"") + els[1].text + _T("\" is not supported yet: only csharp"));
                }
                else if (node.rule == _T("entry_def"))
                {
                    if (els.size() >= 3)
                    {
                        entry_t entry;
                        entry.kind = els[1].text;
                        entry.kind_offset = els[1].offset;
                        entry.rule = els[2].text;
                        entry.rule_offset = els[2].offset;

                        for (const __el_t & e : els)
                        {
                            if (__is_node(e, _T("arrow")))
                                __read_arrow(*e.node, entry.has_action, entry.action, entry.action_offset);
                        }

                        __entries.push_back(entry);
                    }
                }
                else if (node.rule == _T("alias_def"))
                {
                    for (size_t k = 1; k < els.size(); k++)
                    {
                        if (__is_token(els[k], _T("string")))
                        {
                            __alias_offsets.push_back(els[k].offset);
                            __aliases.push_back(__unquote(els[k].text));
                        }
                    }
                }
                else if (node.rule == _T("info"))
                {
                    for (const __el_t & e : els)
                    {
                        if (!__is_node(e, _T("info_item")) || e.node->elements.size() < 2)
                            continue;

                        __info.push_back({ e.node->elements[0].text, __unquote(e.node->elements[1].text) });
                    }
                }
                else if (node.rule == _T("doc"))
                {
                    if (__has_doc)
                        __error(start, _T("doc is told twice"));

                    __has_doc = true;

                    if (els.size() >= 2 && __is_token(els[1], _T("string")))
                    {
                        __add_doc(string_t(), els[1], els[1]);
                    }
                    else
                    {
                        for (const __el_t & e : els)
                        {
                            if (__is_node(e, _T("doc_item")) && e.node->elements.size() >= 2)
                                __add_doc(e.node->elements[0].text, e.node->elements[0], e.node->elements[1]);
                        }
                    }
                }
                else if (node.rule == _T("tokens"))
                {
                    if (__has_tokens)
                        __error(start, _T("tokens is told twice"));

                    __has_tokens = true;

                    if (els.size() >= 2 && __is_token(els[1], _T("base")))
                    {
                        __lexicon = _T("base csharp");
                        __lexicon_offset = start;
                    }
                    else if (els.size() >= 2)
                    {
                        __lexicon = __inside(els[1].text);
                        __lexicon_offset = els[1].offset + 1;
                    }
                }
                else if (node.rule == _T("code"))
                {
                    if (els.size() >= 2)
                        __code_blocks.push_back({ els[1].offset + 1, __inside(els[1].text) });
                }
                else if (node.rule == _T("operators"))
                {
                    operators_t op;
                    op.offset = start;

                    // operators name over name { levels }
                    if (els.size() >= 4)
                    {
                        op.name = els[1].text;
                        op.over = els[3].text;
                        op.over_offset = els[3].offset;
                    }

                    for (const __el_t & e : els)
                    {
                        if (__is_node(e, _T("level")))
                            op.levels.push_back(__read_level(*e.node));
                    }

                    __operators.push_back(op);
                }
                else if (node.rule == _T("rule"))
                {
                    rule_t rule;
                    rule.offset = start;

                    if (els.size() >= 2)
                        rule.name = els[1].text;

                    for (const __el_t & e : els)
                    {
                        if (__is_node(e, _T("alt")))
                            rule.alts.push_back(__read_alt(*e.node));
                    }

                    __rules.push_back(rule);
                }
                else if (node.rule == _T("flag"))
                {
                    if (__has_flag)
                        __error(start, _T("flag is told twice"));

                    __has_flag = true;

                    for (const __el_t & e : els)
                    {
                        if (__is_node(e, _T("alt")))
                            __flag = __read_alt(*e.node);
                    }
                }
                else if (node.rule == _T("root"))
                {
                    if (__has_root)
                        __error(start, _T("root is told twice"));

                    __has_root = true;

                    for (const __el_t & e : els)
                    {
                        if (__is_node(e, _T("alt")))
                            __root = __read_alt(*e.node);
                    }
                }
            }

            void __read(const apl_syntax_t & root)
            {
                const std::vector<__el_t> & els = root.elements;
                size_t k = 0;

                // import and using lines of the class.
                for (; k < els.size() && __is_node(els[k], _T("header")); k++)
                    __read_header(*els[k].node);

                // dialect Namespace.Name {
                if (k >= els.size() || !__is_token(els[k], _T("dialect")))
                {
                    __error(0, _T("expected dialect"));
                    return;
                }

                __dialect_offset = els[k++].offset;

                if (k < els.size())
                    __dialect_name = els[k++].text;

                while (k + 1 < els.size() && __is_token(els[k], _T(".")))
                {
                    __dialect_name += _T(".") + els[k + 1].text;
                    k += 2;
                }

                // The members of the body.
                for (; k < els.size(); k++)
                {
                    if (!els[k].token && els[k].node != nullptr)
                        __read_member(*els[k].node);
                }
            }

            //-------- ---------- ---------- ---------- ----------
            // The checks

            // Whether the name and the aliases of the language are right (the rules of LanguageNames of the library). None of them is needed: the language
            // is told by its full name.
            void __check_names()
            {
                if (__has_name)
                {
                    if (__name.empty() || __name.length() > 16)
                        __error(__name_offset, _T("the name must have 1 to 16 characters"));

                    for (char_t c : __name)
                    {
                        if (c < _T('a') || c > _T('z'))
                        {
                            __error(__name_offset, _T("the name must be lowercase letters"));
                            break;
                        }
                    }
                }

                std::set<string_t> seen;
                if (__has_name)
                    seen.insert(__name);

                for (size_t k = 0; k < __aliases.size(); k++)
                {
                    const string_t & alias = __aliases[k];
                    size_t at = __alias_offsets[k];

                    if (alias.empty() || alias.length() > 8)
                        __error(at, _T("the alias must have 1 to 8 characters"));

                    for (size_t j = 0; j < alias.length(); j++)
                    {
                        bool letter = alias[j] >= _T('a') && alias[j] <= _T('z');
                        bool digit = alias[j] >= _T('0') && alias[j] <= _T('9');

                        if (!letter && !(digit && j > 0))
                        {
                            __error(at, _T("the alias must be lowercase letters and digits, and start with a letter"));
                            break;
                        }
                    }

                    if (!seen.insert(alias).second)
                        __error(at, _T("the name \"") + alias + _T("\" is used twice"));
                }
            }

            void __declare(const string_t & name, int kind, size_t offset)
            {
                if (__kinds.count(name) > 0)
                    __error(offset, _T("the name \"") + name + _T("\" is used twice"));
                else
                    __kinds[name] = kind;
            }

            // The labels of an alternative: the explicit ones, and the names of the elements.
            void __check_alt(alt_t & alt)
            {
                std::set<string_t> labels;
                int values = 0;
                bool has_list = false;

                for (size_t k = 0; k < alt.elements.size(); k++)
                {
                    element_t & e = alt.elements[k];

                    if (e.literal)
                    {
                        if (e.name.empty())
                            __error(e.offset, _T("the literal is empty"));

                        for (char_t c : e.name)
                        {
                            if (__is_space(c))
                            {
                                __error(e.offset, _T("the literal has a space"));
                                break;
                            }
                        }

                        __literals.insert(e.name);

                        // A literal has a value only when it has a label.
                        if (e.implicit_label)
                            e.label.clear();
                    }
                    else
                    {
                        if (__kinds.count(e.name) == 0)
                        {
                            if (!__has_own_lexicon())
                            {
                                // The tokens of C#: they are not known here.
                                __kinds[e.name] = 3;
                            }
                            else
                            {
                                __error(e.offset, _T("the name \"") + e.name + _T("\" is not a rule or a token"));
                            }
                        }
                    }

                    if (!e.separator.empty())
                        __literals.insert(e.separator);

                    if (!e.label.empty())
                    {
                        if (e.label.length() >= 2 && e.label[0] == _T('_') && e.label[1] == _T('_'))
                            __error(e.offset, _T("a label cannot start with two underscores"));

                        if (!labels.insert(e.label).second)
                            __error(e.offset, _T("the label \"") + e.label + _T("\" is used twice: give a label to the element (label:name)"));

                        values++;

                        if (e.suffix == _T('*') || e.suffix == _T('+') || e.suffix == _T('%'))
                            has_list = true;
                    }
                }

                if (alt.elements.empty())
                    __error(alt.offset, _T("the alternative has no elements"));

                if (!alt.has_action && (values != 1 || has_list))
                    __error(alt.offset, _T("the alternative needs an action (=> expression): it has not one element that has a value"));

            }

            // The lexicon has rules of its own (`base csharp words a, b ;` has the lexer of C#, and words).
            bool __has_own_lexicon() const
            {
                if (!__has_tokens)
                    return false;

                size_t k = 0;
                while (k < __lexicon.length() && (__lexicon[k] == _T(' ') || __lexicon[k] == _T('\t') || __lexicon[k] == _T('\r') || __lexicon[k] == _T('\n')))
                    k++;

                bool base = __lexicon.compare(k, 4, _T("base")) == 0 && (k + 4 >= __lexicon.length() || !al::is_word(__lexicon[k + 4]));
                return !base;
            }

            // The text of the lexicon is not the default one: the class says it.
            bool __has_lexicon_text() const { return __has_tokens && __lexicon != _T("base csharp"); }

            // The parameters and the guards: the keys and the values are declared, and the pattern of each combination of the values has the alternatives that
            // its rules need (it is checked here, for each combination, and not when a file uses it).
            void __check_params()
            {
                std::set<string_t> keys;
                size_t combos = 1;
                for (const param_t & p : __params)
                {
                    if (!keys.insert(p.key).second)
                        __error(p.offset, _T("the parameter \"") + p.key + _T("\" is told twice"));

                    if (p.values.empty())
                        __error(p.offset, _T("the parameter \"") + p.key + _T("\" has no values"));

                    std::set<string_t> values;
                    for (size_t k = 0; k < p.values.size(); k++)
                    {
                        if (!values.insert(p.values[k]).second)
                            __error(p.value_offsets[k], _T("the value \"") + p.values[k] + _T("\" of the parameter \"") + p.key + _T("\" is told twice"));
                    }

                    combos *= std::max<size_t>(1, p.values.size());
                }

                if (combos > 256)
                    __error(__params.empty()? __dialect_offset : __params[0].offset, _T("the parameters have more than 256 combinations of values"));

                auto check_guard = [&](const guard_t & g) {
                    if (!g.present)
                        return;

                    auto param = std::find_if(__params.begin(), __params.end(), [&](const param_t & p) { return p.key == g.key; });
                    if (param == __params.end())
                    {
                        __error(g.offset, _T("\"") + g.key + _T("\" is not a parameter of the language (param ") + g.key + _T(" = ...;)"));
                        return;
                    }

                    if (std::find(param->values.begin(), param->values.end(), g.value) == param->values.end())
                        __error(g.value_offset, _T("\"") + g.value + _T("\" is not a value of the parameter \"") + g.key + _T("\""));
                };

                for (const rule_t & r : __rules)
                {
                    for (const alt_t & a : r.alts)
                        check_guard(a.guard);
                }

                if (__root.guard.present || __flag.guard.present)
                    __error(__root.guard.present? __root.guard.offset : __flag.guard.offset, _T("a guard (when) is for the alternatives of a rule: the root and the flag have none"));

                if (!__errors.empty() || __params.empty())
                    return;

                // Each combination: the rules have an alternative at least.
                for (size_t ordinal = 0; ordinal < combos; ordinal++)
                {
                    std::map<string_t, string_t> values = __values_of(ordinal);
                    for (const rule_t & r : __rules)
                    {
                        bool any = false;
                        for (const alt_t & a : r.alts)
                            any = any || __is_active(a.guard, &values);

                        if (!any && !r.alts.empty())
                        {
                            string_t when;
                            for (const auto & v : values)
                                when += (when.empty()? string_t() : string_t(_T(", "))) + v.first + _T(" = ") + v.second;

                            __error(r.offset, _T("the rule has no alternatives when ") + when);
                            return;
                        }
                    }
                }
            }

            // The values of a combination: the first parameter changes first (the same as LanguageHost.PatternVariantOf).
            std::map<string_t, string_t> __values_of(size_t ordinal) const
            {
                std::map<string_t, string_t> values;
                for (const param_t & p : __params)
                {
                    values[p.key] = p.values[ordinal % p.values.size()];
                    ordinal /= p.values.size();
                }

                return values;
            }

            // Whether the alternative is of the combination (all of them when there are no values).
            static bool __is_active(const guard_t & g, const std::map<string_t, string_t> * values)
            {
                if (!g.present || values == nullptr)
                    return true;

                auto it = values->find(g.key);
                return it != values->end() && (it->second == g.value) == g.equal;
            }

            void __check()
            {
                __check_names();

                // The names of the rules.
                for (const rule_t & r : __rules)
                    __declare(r.name, 1, r.offset);

                for (const operators_t & o : __operators)
                    __declare(o.name, 2, o.offset);

                if (!__has_root)
                    __error(__dialect_offset, _T("the dialect has no root"));

                // The literals first: the lexicon needs them.
                std::vector<string_t> lits;
                for (rule_t & r : __rules)
                {
                    for (alt_t & a : r.alts)
                    {
                        for (element_t & e : a.elements)
                        {
                            if (e.literal)
                                __literals.insert(e.name);

                            if (!e.separator.empty())
                                __literals.insert(e.separator);
                        }
                    }
                }

                for (operators_t & o : __operators)
                {
                    for (level_t & l : o.levels)
                    {
                        for (const string_t & op : l.ops)
                            __literals.insert(op);
                    }
                }

                for (const alt_t * a = &__root; a != nullptr; a = (a == &__root && __has_flag)? &__flag : nullptr)
                {
                    for (const element_t & e : a->elements)
                    {
                        if (e.literal)
                            __literals.insert(e.name);

                        if (!e.separator.empty())
                            __literals.insert(e.separator);
                    }
                }

                // The lexicon: its rules are the tokens.
                if (__has_own_lexicon())
                {
                    std::vector<string_t> literals(__literals.begin(), __literals.end());
                    lexicon_error_t error;
                    std::shared_ptr<lexicon_t> lexicon = lexicon_t::parse(__lexicon, literals, error);

                    if (lexicon == nullptr)
                    {
                        int line0, column0;
                        __place(__lexicon_offset, line0, column0);

                        dialect_error_t e;
                        e.message = error.message;
                        e.line = line0 + error.line - 1;
                        e.column = error.line <= 1? column0 + error.column - 1 : error.column;
                        __errors.push_back(e);
                    }
                    else
                    {
                        const std::vector<string_t> & kinds = lexicon->kinds();
                        for (size_t k = 0; k < kinds.size(); k++)
                        {
                            if (!lexicon->is_literal((int)k))
                            {
                                __token_names.insert(kinds[k]);

                                string_t arity, like;
                                if (lexicon->operator_of((int)k, arity, like))
                                    __operator_arity[kinds[k]] = arity;

                                if (__kinds.count(kinds[k]) == 0)
                                    __kinds[kinds[k]] = 3;
                                else if (__kinds[kinds[k]] != 3)
                                    __error(__lexicon_offset, _T("the token \"") + kinds[k] + _T("\" has the name of a rule"));
                            }
                        }
                    }
                }

                __check_params();

                // The rules.
                for (rule_t & r : __rules)
                {
                    if (r.alts.empty())
                        __error(r.offset, _T("the rule has no alternatives"));

                    for (alt_t & a : r.alts)
                    {
                        __check_alt(a);

                        if (!a.elements.empty() && !a.elements[0].literal && a.elements[0].name == r.name)
                            __error(a.elements[0].offset, _T("the rule starts with itself (a left recursion): use operators, or a list"));
                    }
                }

                for (operators_t & o : __operators)
                {
                    auto it = __kinds.find(o.over);

                    if (it == __kinds.end() || it->second == 3)
                        __error(o.over_offset, _T("\"") + o.over + _T("\" is not a rule"));
                    else if (o.over == o.name)
                        __error(o.over_offset, _T("the operands are the operators"));

                    if (o.levels.empty())
                        __error(o.offset, _T("the operators have no levels"));

                    for (level_t & l : o.levels)
                    {
                        for (size_t k = 0; k < l.ops.size(); k++)
                        {
                            if (l.ops[k].empty())
                                __error(l.op_offsets[k], _T("the operator is empty"));
                        }
                    }
                }

                // The entries: the kinds of code that a file can have of the language, and the rules that start them.
                std::set<string_t> entry_pairs;
                for (const entry_t & e : __entries)
                {
                    bool is_operator = __is_operator_kind(e.kind);

                    if (!__is_entry_kind(e.kind))
                        __error(e.kind_offset, _T("\"") + e.kind + _T("\" is not a kind of code that an entry can be: primary, operand, statement, member, declaration, namespace_item, type_name, binary_operator, prefix_operator, postfix_operator"));

                    auto it = __kinds.find(e.rule);
                    if (is_operator)
                    {
                        // The operator is a token of the lexicon that says it is one: `pow binary "*" = "**" ;`.
                        auto arity = __operator_arity.find(e.rule);
                        if (it == __kinds.end() || it->second != 3)
                            __error(e.rule_offset, _T("\"") + e.rule + _T("\" is not a token: an operator is a token of the lexicon (name binary \"*\" = \"**\" ;)"));
                        else if (arity == __operator_arity.end() || arity->second + _T("_operator") != e.kind)
                            __error(e.rule_offset, _T("the token \"") + e.rule + _T("\" is not a ") + e.kind.substr(0, e.kind.length() - 9) + _T(" operator in the lexicon"));

                        if (!e.has_action)
                            __error(e.kind_offset, _T("the entry of an operator has an action: => code"));
                    }
                    else
                    {
                        if (it == __kinds.end() || it->second == 3)
                            __error(e.rule_offset, _T("\"") + e.rule + _T("\" is not a rule"));

                        if (e.has_action)
                            __error(e.kind_offset, _T("only the entry of an operator has an action"));
                    }

                    if (!entry_pairs.insert(e.kind + _T(" ") + e.rule).second)
                        __error(e.kind_offset, _T("the entry is told twice"));
                }

                if (__has_root)
                    __check_alt(__root);

                if (__has_flag)
                    __check_alt(__flag);
            }

            // The entry of an operator: the expression that has it, and its operands.
            static bool __is_operator_kind(const string_t & kind)
            {
                return kind == _T("binary_operator") || kind == _T("prefix_operator") || kind == _T("postfix_operator");
            }

            // Is it a kind of code that the entries of a language can be?
            static bool __is_entry_kind(const string_t & kind)
            {
                static const char_t * const kinds[] = { _T("primary"), _T("operand"), _T("statement"), _T("member"), _T("declaration"), _T("namespace_item"), _T("type_name"),
                                                        _T("binary_operator"), _T("prefix_operator"), _T("postfix_operator") };

                for (const char_t * k : kinds)
                {
                    if (kind == k)
                        return true;
                }

                return false;
            }

            //-------- ---------- ---------- ---------- ----------
            // The generation

            // Rewrites the action: fail(label, ...) is the error at the element of the label. The labels that it uses are told.
            string_t __rewrite(const string_t & text, const std::set<string_t> & labels, std::set<string_t> & needed)
            {
                string_t out;
                size_t i = 0, n = text.length();

                while (i < n)
                {
                    char_t c = text[i];

                    if (c == _T('"') || c == _T('\''))
                    {
                        out.push_back(c);
                        i++;

                        while (i < n && text[i] != c)
                        {
                            if (text[i] == _T('\\') && i + 1 < n)
                                out.push_back(text[i++]);

                            out.push_back(text[i++]);
                        }

                        if (i < n)
                            out.push_back(text[i++]);

                        continue;
                    }

                    if (__is_ident_start(c) && (i == 0 || !(__is_ident_char(text[i - 1]) || text[i - 1] == _T('.'))))
                    {
                        size_t j = i;
                        while (j < n && __is_ident_char(text[j]))
                            j++;

                        string_t word = text.substr(i, j - i);
                        size_t k = j;
                        while (k < n && __is_space(text[k]))
                            k++;

                        // `context` is the context of the block (LanguageContext), unless a label has the name.
                        if (word == _T("context") && labels.count(word) == 0 && !(k < n && text[k] == _T('(')))
                        {
                            out += _T("Context");
                            i = j;
                            continue;
                        }

                        if ((word == _T("fail") || word == _T("warn")) && k < n && text[k] == _T('('))
                        {
                            out += word == _T("fail")? _T("Fail(") : _T("Warn(");
                            i = k + 1;

                            size_t a = i;
                            while (a < n && __is_space(text[a]))
                                a++;

                            size_t b = a;
                            while (b < n && __is_ident_char(text[b]))
                                b++;

                            size_t d = b;
                            while (d < n && __is_space(text[d]))
                                d++;

                            string_t label = text.substr(a, b - a);
                            if (b > a && labels.count(label) > 0 && d < n && text[d] == _T(','))
                            {
                                out += label + _T("__e");
                                needed.insert(label);
                                i = d;
                            }

                            continue;
                        }

                        // line(label) is the line of the element of the label (Int32), in the text of the block (the first one of a list).
                        if (word == _T("line") && labels.count(word) == 0 && k < n && text[k] == _T('('))
                        {
                            size_t a = k + 1;
                            while (a < n && __is_space(text[a]))
                                a++;

                            size_t b = a;
                            while (b < n && __is_ident_char(text[b]))
                                b++;

                            size_t d = b;
                            while (d < n && __is_space(text[d]))
                                d++;

                            string_t label = text.substr(a, b - a);
                            if (b > a && labels.count(label) > 0 && d < n && text[d] == _T(')'))
                            {
                                out += _T("(") + label + _T("__e.IsToken? ") + label + _T("__e.Token.Line : ") + label + _T("__e.Node.Line)");
                                needed.insert(label);
                                i = d + 1;
                                continue;
                            }
                        }

                        out += word;
                        i = j;
                        continue;
                    }

                    out.push_back(c);
                    i++;
                }

                return out;
            }

            // The text of a method of an action: where the action is, or after the end.
            string_t __action_method(size_t id, const std::vector<std::pair<string_t, bool>> & labels,
                        const string_t & action, bool has_action, size_t action_offset, const string_t & default_text,
                        std::set<string_t> & needed)
            {
                std::set<string_t> names;
                for (auto & l : labels)
                    names.insert(l.first);

                string_t body = has_action? __rewrite(action, names, needed) : default_text;

                string_t params;
                for (auto & l : labels)
                {
                    if (!params.empty())
                        params += _T(", ");

                    params += string_t(l.second? T_STRINGS : T_STRING) + _T(" ") + l.first;
                }

                for (auto & l : labels)
                {
                    if (needed.count(l.first) > 0)
                        params += _T(", ") + string_t(T_ELEMENT) + _T(" ") + l.first + _T("__e");
                }

                string_t text = _T("private static ") + string_t(T_STRING) + _T(" __Act") + __num(id) + _T("(") + params + _T(") { return ")
                                + body + _T("; }");

                if (has_action)
                    __segments.push_back({ action_offset, text });
                else
                    __tail.push_back(text);

                return text;
            }

            // The test that the child is the element.
            string_t __test(const element_t & e) const
            {
                if (e.literal || __kinds.at(e.name) == 3)
                    return _T("IsToken(__n, __i, ") + __cs_literal(e.name) + _T(")");

                return _T("IsNode(__n, __i, ") + __cs_literal(e.name) + _T(")");
            }

            // Takes the child (the text of the token, the value of the node) into __s.
            string_t __take(const element_t & e, const string_t & id) const
            {
                if (e.literal || __kinds.at(e.name) == 3)
                {
                    return string_t(_T("{ ")) + T_TOKEN + _T(" __t") + id + _T(" = __n.Token(__i); __s = __t") + id + _T(".Text; }");
                }

                return string_t(_T("{ ")) + T_NODE + _T(" __c") + id + _T(" = __n.Node(__i); __s = __Eval(__c") + id + _T("); }");
            }

            // The method that reads the children of a node of an alternative, and calls the action. Returns its id.
            size_t __alt_method(alt_t & alt)
            {
                size_t id = __next_id++;

                std::vector<std::pair<string_t, bool>> labels;
                for (const element_t & e : alt.elements)
                {
                    if (!e.label.empty())
                        labels.push_back({ e.label, e.suffix == _T('*') || e.suffix == _T('+') || e.suffix == _T('%') });
                }

                std::set<string_t> needed;
                string_t default_text;
                if (!alt.has_action && labels.size() == 1)
                    default_text = labels[0].first;

                if (alt.has_action)
                    __action_method(id, labels, alt.action, true, alt.action_offset, string_t(), needed);

                string_t code = _T("private static ") + string_t(T_STRING) + _T(" __Alt") + __num(id) + _T("(") + T_NODE + _T(" __n)\n{\n");
                code += string_t(_T("    System.Int32 __i = 0;\n    ")) + T_STRING + _T(" __s = null;\n");

                for (auto & l : labels)
                {
                    code += string_t(_T("    ")) + (l.second? T_STRINGS : T_STRING) + _T(" ") + l.first + _T(" = null;\n");

                    if (needed.count(l.first) > 0)
                        code += string_t(_T("    ")) + T_ELEMENT + _T(" ") + l.first + _T("__e = default(") + T_ELEMENT + _T(");\n");
                }

                for (size_t k = 0; k < alt.elements.size(); k++)
                {
                    const element_t & e = alt.elements[k];
                    string_t sid = __num(k);
                    bool has_value = !e.label.empty();
                    bool want_element = has_value && needed.count(e.label) > 0;
                    string_t set_element = want_element? e.label + _T("__e = __n[__i]; ") : string_t();

                    code += _T("    // ") + string_t(e.literal? __cs_literal(e.name) : e.name) + _T("\n");

                    if (e.suffix == 0)
                    {
                        if (has_value)
                            code += _T("    ") + __take(e, sid) + _T(" ") + e.label + _T(" = __s; ") + set_element + _T("__i++;\n");
                        else
                            code += _T("    __i++;\n");
                    }
                    else if (e.suffix == _T('?'))
                    {
                        code += _T("    if (") + __test(e) + _T(") { ");

                        if (has_value)
                            code += __take(e, sid) + _T(" ") + e.label + _T(" = __s; ") + set_element;

                        code += _T("__i++; }\n");
                    }
                    else if (e.suffix == _T('*') || e.suffix == _T('+'))
                    {
                        if (has_value)
                        {
                            code += string_t(_T("    { ")) + T_LIST + _T(" __l = new ") + T_LIST + _T("(); while (") + __test(e) + _T(") { ")
                                    + __take(e, sid) + _T(" if (__l.Count == 0) { ") + set_element + _T("} __l.Add(__s); __i++; } ")
                                    + e.label + _T(" = __l.ToArray(); }\n");
                        }
                        else
                        {
                            code += _T("    while (") + __test(e) + _T(") __i++;\n");
                        }
                    }
                    else    // %
                    {
                        string_t sep_test = _T("IsToken(__n, __i, ") + __cs_literal(e.separator) + _T(")");
                        string_t guard_open = e.optional_list? _T("if (") + __test(e) + _T(") { ") : string_t();
                        string_t guard_close = e.optional_list? _T("} ") : string_t();

                        if (has_value)
                        {
                            code += string_t(_T("    { ")) + T_LIST + _T(" __l = new ") + T_LIST + _T("(); ") + guard_open + __take(e, sid) + _T(" ") + set_element
                                    + _T("__l.Add(__s); __i++; while (") + sep_test + _T(") { __i++; ") + __take(e, sid) + _T(" __l.Add(__s); __i++; } ")
                                    + guard_close + e.label + _T(" = __l.ToArray(); }\n");
                        }
                        else
                        {
                            code += _T("    ") + guard_open + _T("__i++; while (") + sep_test + _T(") { __i += 2; } ") + guard_close + _T("\n");
                        }
                    }
                }

                if (alt.has_action)
                {
                    string_t args;
                    for (auto & l : labels)
                    {
                        if (!args.empty())
                            args += _T(", ");

                        args += l.first;
                    }

                    for (auto & l : labels)
                    {
                        if (needed.count(l.first) > 0)
                            args += (args.empty()? _T("") : _T(", ")) + l.first + _T("__e");
                    }

                    code += _T("    return __Act") + __num(id) + _T("(") + args + _T(");\n");
                }
                else
                {
                    code += _T("    return ") + default_text + _T(";\n");
                }

                code += _T("}");
                __tail.push_back(code);
                return id;
            }

            // The text of an element of a pattern.
            string_t __pattern_of(const element_t & e) const
            {
                string_t atom;

                if (e.literal)
                    atom = __pattern_literal(e.name);
                else if (__kinds.at(e.name) == 3)
                    atom = e.name;
                else
                    atom = _T("$") + e.name;

                if (e.suffix == _T('%'))
                {
                    string_t list = atom + _T(" (") + __pattern_literal(e.separator) + _T(" ") + atom + _T(")*");
                    return e.optional_list? _T("(") + list + _T(")?") : list;
                }

                if (e.suffix != 0)
                    atom.push_back(e.suffix);

                return atom;
            }

            string_t __pattern_of(const alt_t & alt) const
            {
                string_t s;

                for (const element_t & e : alt.elements)
                {
                    if (!s.empty())
                        s += _T(" ");

                    s += __pattern_of(e);
                }

                return s;
            }

            // A line of the pattern that belongs to an alternative that has a guard: the guard is before it (the characters 1 and 2 mark it), the final text of
            // each combination of the parameters keeps the lines whose guard is true.
            static string_t __guarded(const alt_t & alt, const string_t & text)
            {
                if (!alt.guard.present)
                    return text;

                return string_t(1, (char_t)1) + alt.guard.key + string_t(1, (char_t)2) + (alt.guard.equal? _T("=") : _T("!")) + string_t(1, (char_t)2)
                        + alt.guard.value + string_t(1, (char_t)1) + text;
            }

            // The text of a line of the pattern for a combination (null: all of them): empty when the line is not of it.
            static long __index_of(const string_t & s, char_t c, size_t from = 0)
            {
                for (size_t k = from; k < s.length(); k++)
                {
                    if (s[k] == c)
                        return (long)k;
                }

                return -1;
            }

            static string_t __final_line(const string_t & line, const std::map<string_t, string_t> * values)
            {
                string_t text = line;
                guard_t guard;

                auto take_guard = [&](string_t & s) {
                    guard = guard_t();
                    if (s.empty() || s[0] != (char_t)1)
                        return;

                    long close = __index_of(s, (char_t)1, 1);
                    string_t spec = s.substr(1, (size_t)close - 1);
                    long a = __index_of(spec, (char_t)2);
                    long b = __index_of(spec, (char_t)2, (size_t)a + 1);

                    guard.present = true;
                    guard.key = spec.substr(0, (size_t)a);
                    guard.equal = spec[(size_t)a + 1] == _T('=');
                    guard.value = spec.substr((size_t)b + 1);
                    s = s.substr((size_t)close + 1);
                };

                // The line of a rule that has alternatives: prefix, the references (each one can have a guard) and the end.
                long open = __index_of(text, (char_t)3);
                if (open >= 0)
                {
                    long close = __index_of(text, (char_t)3, (size_t)open + 1);
                    string_t refs = text.substr((size_t)open + 1, (size_t)(close - open - 1));
                    string_t kept;

                    size_t from = 0;
                    while (from <= refs.length())
                    {
                        long bar = __index_of(refs, (char_t)4, from);
                        string_t ref = refs.substr(from, bar < 0? refs.length() - from : (size_t)bar - from);
                        from = bar < 0? refs.length() + 1 : (size_t)bar + 1;

                        take_guard(ref);
                        if (__is_active(guard, values))
                            kept += (kept.empty()? string_t() : string_t(_T(" | "))) + ref;
                    }

                    return text.substr(0, (size_t)open) + kept + text.substr((size_t)close + 1);
                }

                take_guard(text);
                return __is_active(guard, values)? text : string_t();
            }

            // The text of the pattern for a combination of the values of the parameters (null: all the alternatives).
            string_t __pattern_text(const std::map<string_t, string_t> * values) const
            {
                string_t text;
                for (const string_t & line : __pattern)
                    text += __final_line(line, values) + _T("\n");

                return text;
            }

            void __generate_rule(rule_t & rule)
            {
                if (rule.alts.size() == 1)
                {
                    size_t id = __alt_method(rule.alts[0]);
                    __dispatch.push_back({ rule.name, _T("__Alt") + __num(id) + _T("(__n)") });
                    __pattern.push_back(_T("$") + rule.name + _T(": ") + __pattern_of(rule.alts[0]) + _T(" ;"));
                    return;
                }

                size_t rule_id = __next_id++;
                string_t method = string_t(_T("private static ")) + T_STRING + _T(" __Rule") + __num(rule_id) + _T("(") + T_NODE + _T(" __n)\n{\n    ")
                                + T_NODE + _T(" __a = __n.Node(0);\n");
                std::vector<string_t> refs;

                for (size_t k = 0; k < rule.alts.size(); k++)
                {
                    string_t name = rule.name + _T("__") + __num(k + 1);
                    size_t id = __alt_method(rule.alts[k]);

                    method += _T("    if (__a.Is(") + __cs_literal(name) + _T(")) return __Alt") + __num(id) + _T("(__a);\n");
                    refs.push_back(__guarded(rule.alts[k], _T("$") + name));
                    __pattern.push_back(__guarded(rule.alts[k], _T("$") + name + _T(": ") + __pattern_of(rule.alts[k]) + _T(" ;")));
                }

                method += string_t(_T("    throw new System.Compiler.Languages.LanguageException(\"unexpected alternative\", __n);\n}"));
                __tail.push_back(method);

                __pattern.insert(__pattern.end() - rule.alts.size(), _T("$") + rule.name + _T(": ") + string_t(1, (char_t)3) + __join(refs, string_t(1, (char_t)4))
                                                    + string_t(1, (char_t)3) + _T(" ;"));
                __dispatch.push_back({ rule.name, _T("__Rule") + __num(rule_id) + _T("(__n)") });
            }

            void __generate_operators(operators_t & ops)
            {
                for (size_t k = 0; k < ops.levels.size(); k++)
                {
                    level_t & level = ops.levels[k];
                    string_t name = k == 0? ops.name : ops.name + _T("__") + __num(k + 1);
                    string_t next = _T("$") + (k + 1 < ops.levels.size()? ops.name + _T("__") + __num(k + 2) : ops.over);

                    std::vector<string_t> lits;
                    for (const string_t & op : level.ops)
                        lits.push_back(__pattern_literal(op));

                    string_t group = _T("(") + __join(lits, _T(" | ")) + _T(")");
                    string_t pattern;

                    if (level.kind == _T("left"))
                        pattern = next + _T(" (") + group + _T(" ") + next + _T(")*");
                    else if (level.kind == _T("right"))
                        pattern = next + _T(" (") + group + _T(" $") + name + _T(")?");
                    else if (level.kind == _T("prefix"))
                        pattern = group + _T("* ") + next;
                    else
                        pattern = next + _T(" ") + group + _T("*");

                    __pattern.push_back(_T("$") + name + _T(": ") + pattern + _T(" ;"));

                    // The action: a, op, b (binary), or op, a (prefix), a, op (postfix).
                    size_t id = __next_id++;
                    bool binary = level.kind == _T("left") || level.kind == _T("right");
                    std::vector<std::pair<string_t, bool>> labels;
                    string_t default_text;

                    if (binary)
                    {
                        labels = { { _T("a"), false }, { _T("op"), false }, { _T("b"), false } };
                        default_text = _T("\"(\" + a + \" \" + op + \" \" + b + \")\"");
                    }
                    else if (level.kind == _T("prefix"))
                    {
                        labels = { { _T("op"), false }, { _T("a"), false } };
                        default_text = _T("\"(\" + op + a + \")\"");
                    }
                    else
                    {
                        labels = { { _T("a"), false }, { _T("op"), false } };
                        default_text = _T("\"(\" + a + op + \")\"");
                    }

                    std::set<string_t> needed;
                    __action_method(id, labels, level.action, level.has_action, level.action_offset, default_text, needed);

                    // The elements that the action wants (fail(a, ...)).
                    auto elements_of = [&](const string_t & a_index, const string_t & op_index, const string_t & b_index) {
                        string_t s;
                        if (needed.count(_T("a")) > 0)  s += string_t(T_ELEMENT) + _T(" __ae = __n[") + a_index + _T("]; ");
                        if (needed.count(_T("op")) > 0) s += string_t(T_ELEMENT) + _T(" __oe = __n[") + op_index + _T("]; ");
                        if (needed.count(_T("b")) > 0)  s += string_t(T_ELEMENT) + _T(" __be = __n[") + b_index + _T("]; ");
                        return s;
                    };

                    auto call = [&](const std::vector<string_t> & order) {
                        string_t args;
                        for (const string_t & label : order)
                        {
                            if (!args.empty())
                                args += _T(", ");

                            args += label == _T("a")? _T("__a") : label == _T("op")? _T("__o") : _T("__b");
                        }

                        for (const string_t & label : order)
                        {
                            if (needed.count(label) > 0)
                                args += _T(", ") + string_t(label == _T("a")? _T("__ae") : label == _T("op")? _T("__oe") : _T("__be"));
                        }

                        return _T("__Act") + __num(id) + _T("(") + args + _T(")");
                    };

                    string_t head = string_t(_T("private static ")) + T_STRING + _T(" __Lvl") + __num(id) + _T("(") + T_NODE + _T(" __n)\n{\n");
                    string_t operand_next = string_t(_T("    ")) + T_NODE;
                    string_t method;

                    if (level.kind == _T("left"))
                    {
                        method = head + operand_next + _T(" __f = __n.Node(0);\n    ") + T_STRING + _T(" __a = __Eval(__f);\n")
                            + _T("    for (System.Int32 __k = 1; __k + 1 < __n.ChildCount; __k += 2)\n    {\n        ") + T_TOKEN
                            + _T(" __t = __n.Token(__k);\n        ") + T_STRING + _T(" __o = __t.Text;\n        ") + T_NODE
                            + _T(" __g = __n.Node(__k + 1);\n        ") + T_STRING + _T(" __b = __Eval(__g);\n        ")
                            + elements_of(_T("0"), _T("__k"), _T("__k + 1")) + _T("\n        __a = ") + call({ _T("a"), _T("op"), _T("b") })
                            + _T(";\n    }\n\n    return __a;\n}");
                    }
                    else if (level.kind == _T("right"))
                    {
                        method = head + operand_next + _T(" __f = __n.Node(0);\n    ") + T_STRING + _T(" __a = __Eval(__f);\n")
                            + _T("    if (__n.ChildCount >= 3)\n    {\n        ") + T_TOKEN + _T(" __t = __n.Token(1);\n        ") + T_STRING
                            + _T(" __o = __t.Text;\n        ") + T_NODE + _T(" __g = __n.Node(2);\n        ") + T_STRING
                            + _T(" __b = __Eval(__g);\n        ") + elements_of(_T("0"), _T("1"), _T("2")) + _T("\n        return ")
                            + call({ _T("a"), _T("op"), _T("b") }) + _T(";\n    }\n\n    return __a;\n}");
                    }
                    else if (level.kind == _T("prefix"))
                    {
                        method = head + _T("    System.Int32 __c = __n.ChildCount;\n") + operand_next + _T(" __f = __n.Node(__c - 1);\n    ")
                            + T_STRING + _T(" __a = __Eval(__f);\n    for (System.Int32 __k = __c - 2; __k >= 0; __k--)\n    {\n        ")
                            + T_TOKEN + _T(" __t = __n.Token(__k);\n        ") + T_STRING + _T(" __o = __t.Text;\n        ")
                            + elements_of(_T("__c - 1"), _T("__k"), _T("0")) + _T("\n        __a = ") + call({ _T("op"), _T("a") })
                            + _T(";\n    }\n\n    return __a;\n}");
                    }
                    else
                    {
                        method = head + operand_next + _T(" __f = __n.Node(0);\n    ") + T_STRING + _T(" __a = __Eval(__f);\n")
                            + _T("    for (System.Int32 __k = 1; __k < __n.ChildCount; __k++)\n    {\n        ") + T_TOKEN
                            + _T(" __t = __n.Token(__k);\n        ") + T_STRING + _T(" __o = __t.Text;\n        ")
                            + elements_of(_T("0"), _T("__k"), _T("0")) + _T("\n        __a = ") + call({ _T("a"), _T("op") })
                            + _T(";\n    }\n\n    return __a;\n}");
                    }

                    __tail.push_back(method);
                    __dispatch.push_back({ name, _T("__Lvl") + __num(id) + _T("(__n)") });
                }
            }

            void __generate(string_t & code)
            {
                for (const segment_t & h : __header)
                    __segments.push_back(h);

                for (const segment_t & c : __code_blocks)
                    __segments.push_back(c);

                for (rule_t & r : __rules)
                    __generate_rule(r);

                for (operators_t & o : __operators)
                    __generate_operators(o);

                // The root: it has the rule of the empty name.
                size_t root_id = __alt_method(__root);

                // The entries: `$+kind: $rule ;`, the rule is added to the public rule of the common patterns (an operator is a token of the lexicon).
                std::vector<string_t> operator_dispatch;
                bool has_rule_entry = false;

                for (const entry_t & e : __entries)
                {
                    if (!__is_operator_kind(e.kind))
                    {
                        __pattern.push_back(_T("$+") + e.kind + _T(": $") + e.rule + _T(" ;"));
                        has_rule_entry = true;
                        continue;
                    }

                    __pattern.push_back(_T("$+") + e.kind + _T(": ") + e.rule + _T(" ;"));

                    // The code of the expression is the operator and its operands in the order of the code: left op right, op operand, operand op.
                    bool binary = e.kind == _T("binary_operator"), prefix = e.kind == _T("prefix_operator");
                    string_t operator_index = prefix? _T("0") : _T("1");
                    std::vector<std::pair<string_t, bool>> labels;
                    std::vector<string_t> operands;

                    if (binary)
                    {
                        labels = { { _T("left"), false }, { _T("right"), false } };
                        operands = { _T("0"), _T("2") };
                    }
                    else
                    {
                        labels = { { _T("operand"), false } };
                        operands = { prefix? _T("1") : _T("0") };
                    }

                    size_t id = __next_id++;
                    std::set<string_t> needed;
                    __action_method(id, labels, e.action, true, e.action_offset, string_t(), needed);

                    string_t args;
                    for (const string_t & index : operands)
                        args += (args.empty()? string_t() : string_t(_T(", "))) + _T("__r.Node(") + index + _T(").Text");

                    for (size_t k = 0; k < labels.size(); k++)
                    {
                        if (needed.count(labels[k].first) > 0)
                            args += _T(", __r[") + operands[k] + _T("]");
                    }

                    __tail.push_back(string_t(_T("private static ")) + T_STRING + _T(" __Op") + __num(id) + _T("(") + T_NODE + _T(" __r) { return __Act") + __num(id)
                                     + _T("(") + args + _T("); }"));

                    operator_dispatch.push_back(_T("        if (__r.ChildCount > ") + operator_index + _T(" && __r.IsToken(") + operator_index + _T(") && __r.Token(")
                                     + operator_index + _T(").Is(") + __cs_literal(e.rule) + _T(")) return __Op") + __num(id) + _T("(__r);\n"));
                }

                // The code of a flag (``x code) is an alternative of the root, that starts with the token of the flag: the rule that has it is a branch of its own.
                if (__has_flag)
                {
                    rule_t flag_rule;
                    flag_rule.name = FLAG_RULE;
                    flag_rule.alts.push_back(__flag);
                    __generate_rule(flag_rule);

                    __pattern.push_back(_T("$: flag_start $") + string_t(FLAG_RULE) + _T(" code_end? | ") + __pattern_of(__root) + _T(" code_end? ;"));
                }
                else
                {
                    __pattern.push_back(_T("$: ") + __pattern_of(__root) + _T(" code_end? ;"));
                }

                // The class.
                string_t full = __dialect_name;
                string_t ns, cls = full;
                auto dot = full.rfind(_T('.'));

                if (dot != string_t::npos)
                {
                    ns = full.substr(0, dot);
                    cls = full.substr(dot + 1);
                }

                string_t attribute = _T("[System.Compiler.Languages.Language(") + __cs_literal(__name);

                if (!__aliases.empty())
                    attribute += _T(", Aliases = ") + __cs_literal(__join(__aliases, _T(", ")));

                // `support` is not of the details: it is what the IDE knows of the language (LanguageAttribute.Support, "File.apl:Class").
                string_t support;
                for (auto & item : __info)
                    if (item.first == _T("support"))
                        support = item.second;

                if (!__info.empty() && !(__info.size() == 1 && !support.empty()))
                {
                    string_t info = _T("<info>");
                    for (auto & item : __info)
                        if (item.first != _T("support"))
                            info += _T("<") + item.first + _T(">") + __xml_escape(item.second) + _T("</") + item.first + _T(">");

                    info += _T("</info>");
                    attribute += _T(", Info = ") + __cs_literal(info);
                }

                if (!support.empty())
                    attribute += _T(", Support = ") + __cs_literal(support);

                if (!__docs.empty())
                {
                    string_t doc;
                    for (auto & item : __docs)
                        doc += (doc.empty()? string_t() : string_t(_T(";"))) + (item.first.empty()? string_t() : item.first + _T("=")) + item.second;

                    attribute += _T(", Doc = ") + __cs_literal(doc);
                }

                attribute += _T(")]");

                string_t head;
                if (!ns.empty())
                    head += _T("namespace ") + ns + _T(" { ");

                head += attribute + _T(" public partial class ") + cls + _T(" : System.Compiler.Languages.DialectLanguage {");
                __segments.push_back({ __dialect_offset, head });

                // The members that are after the lines of the file.
                // The pattern of all the alternatives (the names of the rules and of the branches of all the combinations), and, when there are parameters, the
                // final text of each combination.
                string_t pattern_text = __pattern_text(nullptr);

                string_t tail;
                tail += _T("public override System.String GetPattern() { return ") + __cs_literal(pattern_text) + _T("; }\n");

                if (!__params.empty())
                {
                    string_t decls;
                    for (const param_t & p : __params)
                        decls += (decls.empty()? string_t() : string_t(_T("\n"))) + p.key + _T("=") + __join(p.values, _T("|"));

                    tail += _T("public override System.String GetParams() { return ") + __cs_literal(decls) + _T("; }\n");

                    size_t combos = 1;
                    for (const param_t & p : __params)
                        combos *= p.values.size();

                    string_t method = string_t(_T("public override System.String? GetPatternFor(System.Collections.Dictionary<System.String, System.String> __v)\n{\n    System.String __k = "));
                    for (size_t k = 0; k < __params.size(); k++)
                        method += (k > 0? string_t(_T(" + \"\\n\" + ")) : string_t()) + _T("__v[") + __cs_literal(__params[k].key) + _T("]");

                    method += _T(";\n");

                    for (size_t ordinal = 0; ordinal < combos; ordinal++)
                    {
                        std::map<string_t, string_t> values = __values_of(ordinal);
                        string_t key;
                        for (size_t k = 0; k < __params.size(); k++)
                            key += (k > 0? string_t(_T("\n")) : string_t()) + values[__params[k].key];

                        method += _T("    if (__k == ") + __cs_literal(key) + _T(") return ") + __cs_literal(__pattern_text(&values)) + _T(";\n");
                    }

                    method += _T("    return null;\n}\n");
                    tail += method;
                }

                if (__has_lexicon_text())
                    tail += _T("public override System.String GetLexicon() { return ") + __cs_literal(__lexicon) + _T("; }\n");

                string_t flag_branch;
                if (__has_flag)
                    flag_branch = string_t(_T("    if (IsNode(__r, 0, \"")) + FLAG_RULE + _T("\")) return __Eval(__r.Node(0));\n");

                // The code of an entry (a file that has the language): the root of the tree is made by the compiler (the rule `@entry`), its node is the rule.
                if (!__entries.empty())
                {
                    flag_branch += _T("    if (__r.Is(\"@entry\"))\n    {\n");
                    for (const string_t & line : operator_dispatch)
                        flag_branch += line;

                    if (has_rule_entry)
                        flag_branch += _T("        return __Eval(__r.Node(0));\n");
                    else
                        flag_branch += _T("        throw new System.Compiler.Languages.LanguageException(\"unexpected entry\", __r);\n");

                    flag_branch += _T("    }\n");
                }

                tail += string_t(_T("public override System.String Translate(System.Compiler.Languages.ParseTree tree, System.Compiler.Languages.LanguageContext context)\n{\n    "))
                    + T_NODE + _T(" __r = tree.Root;\n") + flag_branch + _T("    return __Alt") + __num(root_id) + _T("(__r);\n}\n");

                tail += string_t(_T("private static ")) + T_STRING + _T(" __Eval(") + T_NODE + _T(" __n)\n{\n");
                for (auto & d : __dispatch)
                    tail += _T("    if (__n.Is(") + __cs_literal(d.first) + _T(")) return ") + d.second + _T(";\n");

                tail += _T("    throw new System.Compiler.Languages.LanguageException(\"unexpected node \" + __n.Rule, __n);\n}\n");

                for (const string_t & m : __tail)
                    tail += m + _T("\n");

                tail += _T("}");
                if (!ns.empty())
                    tail += _T(" }");

                // The text: the segments at their lines, then the tail.
                std::stable_sort(__segments.begin(), __segments.end(), [](const segment_t & a, const segment_t & b) { return a.offset < b.offset; });

                string_t out;
                int current = 1;

                for (const segment_t & seg : __segments)
                {
                    int line, column;
                    __place(seg.offset, line, column);

                    while (current < line)
                    {
                        out += _T("\n");
                        current++;
                    }

                    if (!out.empty() && out.back() != _T('\n'))
                        out += _T(" ");

                    out += seg.text;
                    current += (int)std::count(seg.text.begin(), seg.text.end(), _T('\n'));
                }

                code = out + _T("\n") + tail + _T("\n");
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Turns the tree of a dialect to the C# text of its class.
    bool compile_dialect(const apl_syntax_t & root, const string_t & text, string_t & code, std::vector<dialect_error_t> & errors)
    {
        errors.clear();
        dialect_compiler_t compiler(text, errors);

        return compiler.run(root, code);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dialect

#include "vb_service.h"
#include <mutex>
#include <algorithm>
#include <functional>
#include <map>
#include <set>
#include <list>
#include <unordered_map>
#include <modules/common_ast_maker.h>
#include <modules/lang_april.h>

namespace X_ROOT_NS::modules::lang_vb {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t __cs_token_t;

    namespace
    {
        // The lexicon of vb (read once).
        std::shared_ptr<lexicon_t> __lexicon()
        {
            static std::shared_ptr<lexicon_t> lexicon = [] {
                lexicon_error_t error;
                auto result = lexicon_t::parse(vb_lexicon_text(), vb_literals(), error);

                if (result == nullptr)
                {
                    throw _E(compile::compile_error_code_t::unknown_lang, sprintf(
                        _T("the lexicon of vb is not right: %1% (%2%:%3%)"), error.message, error.line, error.column));
                }

                return result;
            }();

            return lexicon;
        }

        // Whether the literal is a word (Module, End), not punctuation.
        bool __is_word_literal(const string_t & text)
        {
            return !text.empty() && ((text[0] >= _T('A') && text[0] <= _T('Z')) || (text[0] >= _T('a') && text[0] <= _T('z')));
        }

        // A token of the common vocabulary as vb reads it: the value is in the range of vb (the name that vb reads is not the name that cs reads, see
        // lang_token_range_t).
        token_value_t __common(const lang_token_range_t & range, __cs_token_t kind)
        {
            return range.common_value((element_value_t)kind);
        }

        // The tokens of the lexicon of vb: the words are tokens of vb, the name, the constants, the end of a line and the punctuation are those of the common
        // vocabulary (the patterns of the small languages name them: `name`, `(`, `,` are the same in every language).
        class __token_maker_t : public lexicon_token_maker_t, public object_t
        {
        public:
            __token_maker_t(const lexicon_t & lexicon, const lang_token_range_t & range)
                : __lexicon(lexicon), __range(range)
            { }

            virtual token_t * make(token_reader_context_t & context, int kind, const char_t * begin, int32_t length, const code_file_t * file) override
            {
                std::call_once(__once, [&] { __prepare(context); });

                compile_context_t & cc = context.compile_context;
                const __entry_t & entry = __entries[kind];

                // Let y = x * 2 (the clause of the language lq): the = gives a value, it does not compare (the token of the word is read two tokens before).
                {
                    string_t text(begin, length);
                    for (char_t & c : text)
                        c = (char_t)((c >= _T('A') && c <= _T('Z'))? c + 32 : c);

                    bool is_assign = text == _T("=") && __before_last == _T("let");
                    __before_last = __last;
                    __last = text;

                    if (is_assign)
                        return cc.new_obj<token_t>(__common(__range, __cs_token_t::assign), begin, length, (token_data_t *)nullptr, file);
                }

                // Date is the type DateTime of System.
                if (entry.value == __common(__range, __cs_token_t::name) && length == 4 && (begin[0] | 0x20) == _T('d') && (begin[1] | 0x20) == _T('a')
                        && (begin[2] | 0x20) == _T('t') && (begin[3] | 0x20) == _T('e'))
                {
                    static const char_t date_time[] = _T("DateTime");
                    return cc.new_obj<token_t>(entry.value, date_time, 8, (token_data_t *)nullptr, file);
                }

                switch (entry.action)
                {
                    case __action_t::constant: {
                        // The constants are read by the reader of the common vocabulary, from the text of C# that is the same value: it makes the value (the
                        // number, the string) and the errors.
                        token_t * read = __read_common(context, entry.name == _T("date") || entry.name == _T("xml")? string_t(_T("\"\"")) : __csharp_text(entry.name, begin, length));
                        if (read != nullptr && read->value == (token_value_t)__cs_token_t::cvalue)
                            return cc.new_obj<token_t>(__common(__range, __cs_token_t::cvalue), begin, length, read->data, file);

                        return cc.new_obj<token_t>(entry.value, begin, length, (token_data_t *)nullptr, file);
                    }

                    default:
                        return cc.new_obj<token_t>(entry.value, begin, length, (token_data_t *)nullptr, file);
                }
            }

            X_TO_STRING_IMPL(_T("vb_token_maker_t"))

        private:
            enum class __action_t { value, constant };

            struct __entry_t
            {
                __action_t      action = __action_t::value;
                token_value_t   value = unknown_token_value;
                string_t        name;                           // The name of the kind (a constant).
            };

            const lexicon_t &       __lexicon;
            lang_token_range_t      __range;
            std::once_flag          __once;
            std::vector<__entry_t>  __entries;
            string_t                __last, __before_last;

            // Reads a text with the reader of the common vocabulary: the first token.
            token_t * __read_common(token_reader_context_t & context, const string_t & text)
            {
                common_token_reader_t reader(context, nullptr);
                token_enumerator_t * enumerator = reader.read(text.c_str(), text.length(), nullptr);
                return enumerator->next();
            }

            // The text of C# that has the value of a constant of vb: 1, 1.5, &H1F, "a""b".
            static string_t __csharp_text(const string_t & kind, const char_t * begin, int32_t length)
            {
                string_t text(begin, length);

                // The suffix of a number: L U UL are those of C#, F is f, D is m (decimal), R (double) is none, and S I US UI are the plain integers.

                if (kind == _T("hex"))
                {
                    // &H1F, &HFFL: the letters of the digits are part of the number, so the suffix is told by the last letters only when they are L S I U.
                    string_t digits = text.substr(2);
                    string_t suffix;
                    while (!digits.empty())
                    {
                        char_t c = digits.back();
                        if (c == _T('L') || c == _T('l') || c == _T('S') || c == _T('s') || c == _T('I') || c == _T('i') || c == _T('U') || c == _T('u'))
                        {
                            suffix.insert(suffix.begin(), c);
                            digits.pop_back();
                        }
                        else
                            break;
                    }

                    string_t cs_suffix;
                    for (char_t c : suffix)
                    {
                        if (c == _T('L') || c == _T('l'))
                            cs_suffix += _T("L");
                        else if (c == _T('U') || c == _T('u'))
                            cs_suffix += _T("U");
                    }

                    // UL, LU are the same: U goes before L.
                    if (cs_suffix == _T("LU"))
                        cs_suffix = _T("UL");

                    return string_t(_T("0x")) + digits + cs_suffix;
                }

                if (kind == _T("integer") || kind == _T("real"))
                {
                    string_t digits = text, suffix;
                    while (!digits.empty() && ((digits.back() >= _T('A') && digits.back() <= _T('Z')) || (digits.back() >= _T('a') && digits.back() <= _T('z')))
                                           && !(digits.size() > 1 && (digits[digits.size() - 2] == _T('e') || digits[digits.size() - 2] == _T('E')) && false))
                    {
                        suffix.insert(suffix.begin(), digits.back());
                        digits.pop_back();
                    }

                    string_t lower;
                    for (char_t c : suffix)
                        lower += (char_t)((c >= _T('A') && c <= _T('Z'))? c + 32 : c);

                    if (lower == _T("l"))       return digits + _T("L");
                    if (lower == _T("ul"))      return digits + _T("UL");
                    if (lower == _T("ui"))      return digits + _T("U");
                    if (lower == _T("f"))       return digits + _T("f");
                    if (lower == _T("d"))       return digits + _T("m");
                    return digits;              // S I US R
                }

                if (kind == _T("char"))
                {
                    string_t inner;
                    for (size_t k = 1; k + 2 < text.length(); k++)
                    {
                        char_t c = text[k];
                        if (c == _T('"'))
                            k++;

                        inner += c;
                    }

                    if (inner.length() != 1)
                        return _T("''");

                    if (inner[0] == _T('\\') || inner[0] == _T('\''))
                        return string_t(_T("'\\")) + inner + _T("'");

                    return string_t(_T("'")) + inner + _T("'");
                }

                if (kind == _T("string"))
                {
                    string_t result = _T("\"");
                    for (size_t k = 1; k + 1 < text.length(); k++)
                    {
                        char_t c = text[k];
                        if (c == _T('"'))
                        {
                            result += _T("\\\"");
                            k++;
                        }
                        else if (c == _T('\\'))
                        {
                            result += _T("\\\\");
                        }
                        else
                        {
                            result += c;
                        }
                    }

                    return result + _T("\"");
                }

                return text;
            }

            // What each kind of the lexicon is.
            void __prepare(token_reader_context_t & context)
            {
                const std::vector<string_t> & kinds = __lexicon.kinds();
                __entries.resize(kinds.size());

                for (size_t k = 0; k < kinds.size(); k++)
                {
                    const string_t & name = kinds[k];
                    __entry_t & entry = __entries[k];
                    entry.name = name;

                    if (!__lexicon.is_literal((int)k))
                    {
                        if (name == _T("name"))
                            entry.value = __common(__range, __cs_token_t::name);
                        else if (name == _T("line_end"))
                            entry.value = __common(__range, __cs_token_t::line_end);
                        else if (name == _T("integer") || name == _T("date") || name == _T("xml") || name == _T("real") || name == _T("hex") || name == _T("string") || name == _T("char"))
                            entry.action = __action_t::constant, entry.value = __common(__range, __cs_token_t::cvalue);
                        else
                            entry.value = __range.value((int)k + 1);

                        continue;
                    }

                    // The words are tokens of vb, or the tokens of cs when they mean what a word of cs means (the builders of cs know them).
                    if (__is_word_literal(name))
                    {
                        int cs_token = vb_cs_token_of(name);
                        entry.value = cs_token >= 0? __range.common_value((element_value_t)cs_token) : __range.value((int)k + 1);
                        continue;
                    }

                    // The punctuation: the token of the common vocabulary that the text of C# has, and the forms that C# has not (\ ^ & ...) are tokens of vb.
                    entry.value = __punctuation(context, name, (int)k);
                }
            }

            token_value_t __punctuation(token_reader_context_t & context, const string_t & text, int kind)
            {
                // vb has only the comparison where C# has `<` and `>` also as the brackets of the generic arguments.
                if (text == _T("<"))
                    return __common(__range, __cs_token_t::less);

                if (text == _T(">"))
                    return __common(__range, __cs_token_t::greater);

                string_t csharp = text;
                if (text == _T("<>"))
                    csharp = _T("!=");

                int cs_token = vb_cs_token_of(text);
                if (cs_token >= 0)
                    return __range.common_value((element_value_t)cs_token);

                if (text == _T("^") || text == _T("^="))
                    return __range.value(kind + 1);

                token_t * read = __read_common(context, csharp);
                return read != nullptr && read->value >= 0 && read->value < lang_token_range_t::common_size? __range.common_value(read->value) : __range.value(kind + 1);
            }
        };

        // Lines that go on, and the colon: the reader of the lexicon is wrapped. The end of a line after a comma, an operator or an open bracket is not
        // the end of a statement (a line can go on without the `_`), nor is the one before a closing bracket; a colon separates statements (it is the end of
        // a line); a line end after another one (a line that has nothing but a colon) is not read.
        class __lines_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __lines_enumerator_t(token_reader_context_t & context, token_enumerator_t * base, const lang_token_range_t & range)
                : __context(context), __base(base), __range(range) { }

            virtual token_t * next() override
            {
                for (;;)
                {
                    token_t * token = __pending != nullptr? __pending : __base->next();
                    __pending = nullptr;

                    // The code ends in a line that has no end of line (the code of a block, `<%vb Print(1) %>`): the end of the code is the end of the line.
                    if (token == nullptr)
                    {
                        if (__last_line_end || __last_token == nullptr)
                            return nullptr;

                        const code_unit_t & last = __last_token->code_unit;
                        __last_line_end = true;
                        return __context.compile_context.new_obj<token_t>(__common(__range, __cs_token_t::line_end), last.s + last.length, 0, last.file);
                    }

                    __last_token = token;

                    string_t text = __text(token);

                    // `:` (not `:=`, that is a token of its own) is the end of a line.
                    // `Top:` alone on a line is a label (the colon stays); the other colons end a statement.
                    bool label = false;
                    if (text == _T(":") && __line_tokens == 1 && __last_was_name)
                    {
                        token_t * following = __base->next();
                        label = following != nullptr && following->value == __common(__range, __cs_token_t::line_end);
                        __pending = following;
                    }

                    if (text == _T(":") && !label)
                    {
                        const code_unit_t & cu = token->code_unit;
                        token = __context.compile_context.new_obj<token_t>(__common(__range, __cs_token_t::line_end), cu.s, (int32_t)cu.length, cu.file);
                    }

                    bool is_line_end = token->value == __common(__range, __cs_token_t::line_end);
                    if (is_line_end)
                    {
                        // After a token that wants more, or after a line end: nothing.
                        if (__last_line_end || __continues)
                            continue;

                        // Before a closing bracket: the next token tells.
                        token_t * following = __base->next();
                        if (following != nullptr && (__text(following) == _T(")") || __text(following) == _T("}")))
                            return __emit(following, text);

                        __pending = following;
                    }

                    return __emit(token, text);
                }
            }

        private:
            token_reader_context_t &    __context;
            token_enumerator_t *        __base;
            lang_token_range_t          __range;
            token_t *                   __pending = nullptr;
            token_t *                   __last_token = nullptr;
            bool                        __last_line_end = true;     // the start of a file is like a line end
            bool                        __continues = false;
            int                         __line_tokens = 0;          // the tokens of the line that are read
            bool                        __last_was_name = false;

            static string_t __text(const token_t * token)
            {
                string_t text(token->code_unit.s, (size_t)token->code_unit.length);
                for (char_t & c : text)
                    c = (char_t)((c >= _T('A') && c <= _T('Z'))? c + 32 : c);

                return text;
            }

            token_t * __emit(token_t * token, const string_t & text)
            {
                static const char_t * continuing[] = {
                    _T(","), _T("("), _T("{"), _T("+"), _T("-"), _T("*"), _T("/"), _T("\\"), _T("^"), _T("&"), _T("="), _T("<="), _T(">="), _T("<>"),
                    _T("+="), _T("-="), _T("*="), _T("/="), _T("\\="), _T("^="), _T("&="), _T("<<"), _T(">>"), _T(":="), _T("?."),
                    _T("and"), _T("andalso"), _T("or"), _T("orelse"), _T("xor"), _T("not"), _T("is"), _T("isnot"), _T("mod"), _T("like"),
                };

                __last_line_end = token->value == __common(__range, __cs_token_t::line_end);
                __line_tokens = __last_line_end? 0 : __line_tokens + 1;
                __last_was_name = token->value == __common(__range, __cs_token_t::name);
                string_t own = __text(token);
                __continues = false;
                for (const char_t * word : continuing)
                {
                    if (own == word)
                    {
                        __continues = true;
                        break;
                    }
                }

                return token;
            }
        };

        class __lines_reader_t : public token_reader_t, public object_t
        {
        public:
            __lines_reader_t(token_reader_context_t & context, token_reader_t * base, const lang_token_range_t & range)
                : __context(context), __base(base), __range(range) { }

            virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
            {
                return __context.new_obj<__lines_enumerator_t>(__context, __base->read(code, length, file), __range);
            }

            virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
            {
                token_probe_t * probe = __base->probe(code, length, file);
                if (probe != nullptr)
                    probe->range_base = __range.base;

                return probe;
            }

            virtual bool reads_literal_forms() override { return __base->reads_literal_forms(); }
            virtual bool reads_newlines() override { return __base->reads_newlines(); }

            X_TO_STRING_IMPL(_T("vb_lines_reader_t"))

        private:
            token_reader_context_t &    __context;
            token_reader_t *            __base;
            lang_token_range_t          __range;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // The words and the punctuation of the grammar (text.src) are literals of the lexicon: a rule names a word the way it is written there.
    vb_lang_service_t::vb_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id)
        : __super_t(base_service), __range(lang_id), __branches(lang_id)
    { }

    // What a main language gives to the languages that are written in it.
    void vb_lang_service_t::publish_default_params(lang_params_t & defaults)
    {
        defaults[_T("case")]    = _T("insensitive");
        defaults[_T("block")]   = _T("end");
        defaults[_T("phrases")] = _T("split");
        defaults[_T("index")]   = _T("paren");
    }

    // The functions of vb (Len, Mid, vbCrLf ...) are names of the files of vb: the static members of the classes of the library.
    void vb_lang_service_t::publish_default_usings(std::vector<string_t> & usings)
    {
        for (const char_t * type_name : { _T("Strings"), _T("Conversion"), _T("Information"), _T("Constants"), _T("Conversions") })
            usings.push_back(string_t(_T("static System.Compiler.Languages.VisualBasic.")) + type_name);
    }

    // Returns token reader.
    token_reader_t * vb_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        static std::shared_ptr<lexicon_t> lexicon = __lexicon();

        auto * maker = context.new_obj<__token_maker_t>(*lexicon, __range);
        return context.new_obj<__lines_reader_t>(context, new_lexicon_token_reader(context, *lexicon, __range, true, maker), __range);
    }

    // The `=` of vb is the comparison (the kind `equal`): a language that reads the same character as an assignment says it differently.
    string_t vb_lang_service_t::get_ambiguous_token_note(token_value_t chosen, token_value_t other)
    {
        if (lang_token_range_t::kind_of(chosen) == (int)__cs_token_t::equal && lang_token_range_t::kind_of(other) == (int)__cs_token_t::assign)
            return _T("\"=\" is read as the comparison of vb, it can be the assignment of the other language of the file");

        return string_t();
    }

    // The service of vb over the services of the languages before it in a file.
    lang_service_base_t * vb_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<vb_lang_service_t>(base, lang_id);
        service->__merged = true;

        return service;
    }

    // Adds the patterns of vb to the patterns of a file.
    void vb_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_vb_analyze_pattern(pattern);
    }

    // The patterns of vb as the language of a block: its rules and the root of the form (the statements between `<%vb` and `%>`, an expression after `` `vb ``).
    bool vb_lang_service_t::merge_block_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        return merge_block_analyze_pattern_for_form(context, pattern, 0);
    }

    bool vb_lang_service_t::merge_block_analyze_pattern_for_form(global_context_t & context, string_t & pattern, int form)
    {
        merge_vb_analyze_pattern(pattern);
        pattern += form == 1? _T("$: $expression line_end? code_end? ;\n") : _T("$: $statement* code_end? ;\n");
        return true;
    }

    // The tokens of vb are keywords: they are not operators, they are seen.
    static const token_property_t __keyword_property = { false, false, false };

    // Returns token property.
    const token_property_t * vb_lang_service_t::get_token_property(token_value_t value)
    {
        if (__range.contains(value))
            return &__keyword_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t vb_lang_service_t::get_token_string(token_value_t value)
    {
        if (__range.contains(value))
        {
            int kind = __range.code(value) - 1;
            const std::vector<string_t> & kinds = __lexicon()->kinds();

            if (kind >= 0 && kind < (int)kinds.size())
                return kinds[kind];
        }

        return __super_t::get_token_string(value);
    }

    // Gets node value.
    analyze_node_value_t vb_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // In a file the rules of the segment of vb have its name before them (vb::name).
        string_t own = name;
        bool mine = !__merged;

        if (__merged)
        {
            string_t prefix = string_t(vb_owner_name) + _T("::");
            if (name.compare(0, prefix.length(), prefix) == 0)
            {
                own = name.substr(prefix.length());
                mine = true;
            }
        }

        if (mine && node_type == analyze_node_type_t::token)
        {
            // The words of vb: the token of cs that the word is, or its own.
            int kind = __lexicon()->kind_of(own);
            if (kind >= 0 && __lexicon()->is_literal(kind))
            {
                int cs_token = vb_cs_token_of(own);
                if (cs_token >= 0)
                    return (analyze_node_value_t)__range.common_value((element_value_t)cs_token);

                // The words, and the signs that cs has not as vb has them (^ is the power, not the xor of cs): the tokens of vb.
                if (__is_word_literal(own) || own == _T("^") || own == _T("^="))
                    return (analyze_node_value_t)__range.value(kind + 1);
            }

            // In vb `<` and `>` are the comparison (and the brackets of an attribute): the generic arguments are written (Of T).
            if (own == _T("<"))
                return (analyze_node_value_t)__common(__range, common_token_value_t::less);

            if (own == _T(">"))
                return (analyze_node_value_t)__common(__range, common_token_value_t::greater);
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            vb_branch_t branch = find_vb_branch(own);
            if (branch != vb_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);

            // A rule vb_x is the rule base_x (its builder makes the node); the imports are the usings of april.
            if (own.compare(0, 3, _T("vb_")) == 0)
            {
                // The rule of an implementation node is named base_impl_x.
                analyze_node_value_t target = __super_t::get_node_value(context, _T("base_impl_") + own.substr(3), node_type);
                if ((int)target == -1)
                    target = __super_t::get_node_value(context, _T("base_") + own.substr(3), node_type);
                if ((int)target == -1)
                    return target;

                auto found = __alias_values.find(own);
                if (found != __alias_values.end())
                    return found->second;

                // The codes after the ones of the branches that have a builder of their own.
                const int first_alias = 512;
                int code = first_alias + (int)__alias_values.size();
                _A(code < lang_value_range_t::size);

                analyze_node_value_t value = (analyze_node_value_t)__branches.value(code);
                __alias_values[own] = value;
                __alias_target[value] = target;
                __alias_names[value] = own;

                return value;
            }
        }

        analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

        // The tokens of the common vocabulary (the name, the constants, the punctuation) that a rule of vb names are the ones that vb reads: in its range.
        if (mine && node_type == analyze_node_type_t::token && (int)value >= 0 && (int)value < lang_token_range_t::common_size)
            return (analyze_node_value_t)__range.common_value((element_value_t)value);

        return value;
    }

    // Returns string description of branch.
    const string_t vb_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        auto alias = __alias_names.find(value);
        if (alias != __alias_names.end())
            return alias->second;

        if (__branches.contains(value))
            return _title((vb_branch_t)__branches.code(value));

        return __super_t::get_branch_string(value);
    }

    namespace
    {
        // The elements that a builder reads: the first token that is a class is kept (the word Module).
        class __recorder_t : public ast_build_elements_t
        {
        public:
            __recorder_t(ast_build_elements_t & base) : __base(base) { }

            virtual analyze_element_t * next() override
            {
                analyze_element_t * element = __base.next();

                if (element != nullptr && element->type == analyze_element_type_t::token)
                {
                    if (__class_token == nullptr)
                        __class_token = element->token;

                    if (__name_token == nullptr && element->token->value == (token_value_t)common_token_value_t::name)
                        __name_token = element->token;
                }

                return element;
            }

            token_t * class_token() const { return __class_token; }
            token_t * name_token() const { return __name_token; }

        private:
            ast_build_elements_t &  __base;
            token_t *               __class_token = nullptr;
            token_t *               __name_token = nullptr;
        };

        // The elements that a builder reads, but the type names: the first one is kept (the type of a field is written after its name, the item
        // of the field reads it, the builder of cs wants it at the fields).
        class __type_filter_t : public ast_build_elements_t
        {
        public:
            __type_filter_t(ast_build_elements_t & base, analyze_node_value_t type_value) : __base(base), __type_value(type_value) { }

            virtual analyze_element_t * next() override
            {
                analyze_element_t * element;
                while ((element = __base.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node && element->ast_node->value() == (element_value_t)__type_value)
                    {
                        if (__type == nullptr)
                            __type = element->ast_node;
                        continue;
                    }

                    return element;
                }

                return nullptr;
            }

            ast_node_t * type() const { return __type; }

        private:
            ast_build_elements_t &  __base;
            analyze_node_value_t    __type_value;
            ast_node_t *            __type = nullptr;
        };

        // As New T(args) of a Dim: the = of the initial value comes before the New (the type of the variable is the one of the value).
        class __dim_new_filter_t : public ast_build_elements_t
        {
        public:
            __dim_new_filter_t(ast_build_elements_t & base, ast_context_t & context, analyze_node_value_t new_value, bool as_expression = false)
                : __base(base), __context(context), __new_value(new_value), __as_expression(as_expression) { }

            virtual analyze_element_t * next() override
            {
                if (__pending)
                {
                    __pending = false;
                    return &__node;
                }

                analyze_element_t * element = __base.next();
                if (element != nullptr && element->type == analyze_element_type_t::ast_node
                        && element->ast_node->value() == (element_value_t)__new_value)
                {
                    common_node_maker_t maker(__context);
                    __node = *element;
                    __new_node = element->ast_node;

                    // (The initial value of a field is an expression.)
                    if (__as_expression)
                        __node = analyze_element_t(maker.expression(element->ast_node, element->ast_node));

                    __pending = true;
                    __assign = analyze_element_t(maker.token(common_token_value_t::assign, element->ast_node));
                    return &__assign;
                }

                return element;
            }

            // The node of New T(args), when there was one.
            ast_node_t * new_node() const { return __new_node; }

        private:
            ast_build_elements_t &  __base;
            ast_context_t &         __context;
            analyze_node_value_t    __new_value;
            analyze_element_t       __node, __assign;
            ast_node_t *            __new_node = nullptr;
            bool                    __as_expression = false;
            bool                    __pending = false;
        };

        // The constraints of the generic parameters (Of T As IComparable): the node of a parameter has the constraint of it, the node of the parameters has the
        // node of all the constraints; the declaration (a type, a method) takes it (where of cs). The files are read by many threads.
        std::mutex                                  __constraints_mutex;
        std::unordered_map<const ast_node_t *, ast_node_t *> __constraints;

        void __set_constraints(const ast_node_t * owner, ast_node_t * constraints)
        {
            std::lock_guard<std::mutex> lock(__constraints_mutex);
            __constraints[owner] = constraints;
        }

        ast_node_t * __take_constraints(const ast_node_t * owner)
        {
            std::lock_guard<std::mutex> lock(__constraints_mutex);
            auto it = __constraints.find(owner);
            if (it == __constraints.end())
                return nullptr;

            ast_node_t * constraints = it->second;
            __constraints.erase(it);
            return constraints;
        }

        // The clause Implements IShape.Area: the node of the type of the interface has the name of the method; the method takes it.
        // (A clause can have more than one: Implements IShape.Area, IDrawable.Draw; the first node has all of them.)
        typedef std::vector<std::pair<ast_node_t *, name_t>> __implements_list_t;
        std::unordered_map<const ast_node_t *, __implements_list_t> __implements;

        void __set_implements(ast_node_t * type_name, name_t name)
        {
            std::lock_guard<std::mutex> lock(__constraints_mutex);
            __implements[type_name] = { { type_name, name } };
        }

        // Joins the items of a clause: the list is kept for the first one.
        void __join_implements(const std::vector<ast_node_t *> & items)
        {
            std::lock_guard<std::mutex> lock(__constraints_mutex);
            __implements_list_t list;
            for (ast_node_t * item : items)
            {
                auto it = __implements.find(item);
                if (it == __implements.end())
                    continue;

                list.insert(list.end(), it->second.begin(), it->second.end());
                __implements.erase(it);
            }

            if (!list.empty())
                __implements[list[0].first] = list;
        }

        bool __take_implements(const ast_node_t * type_name, __implements_list_t & list)
        {
            std::lock_guard<std::mutex> lock(__constraints_mutex);
            auto it = __implements.find(type_name);
            if (it == __implements.end())
                return false;

            list = it->second;
            __implements.erase(it);
            return true;
        }

        // The elements of a vector.
        class __vector_elements_t : public ast_build_elements_t
        {
        public:
            std::vector<analyze_element_t> items;

            virtual analyze_element_t * next() override
            {
                return __index < items.size()? &items[__index++] : nullptr;
            }

        private:
            size_t __index = 0;
        };

        // The elements that a builder of a declaration reads: after the node of the generic parameters comes the node of their constraints (where of cs).
        class __constraints_elements_t : public ast_build_elements_t
        {
        public:
            __implements_list_t implements;                     // The clause Implements of a method.

            __constraints_elements_t(ast_build_elements_t & base) : __base(base) { }

            virtual analyze_element_t * next() override
            {
                if (__pending != nullptr)
                {
                    analyze_element_t * element = &__extra;
                    __pending = nullptr;
                    return element;
                }

                analyze_element_t * element = __base.next();
                if (element != nullptr && element->type == analyze_element_type_t::ast_node)
                {
                    if (implements.empty())
                        __take_implements(element->ast_node, implements);

                    __pending = __take_constraints(element->ast_node);
                    if (__pending != nullptr)
                        __extra = analyze_element_t(__pending);
                }

                return element;
            }

        private:
            ast_build_elements_t &  __base;
            ast_node_t *            __pending = nullptr;
            analyze_element_t       __extra;
        };

        // The elements that a builder reads, with the value of some tokens changed (the first token of an expression that is - or + is the sign, the = of an assignment assigns).
        class __token_map_t : public ast_build_elements_t
        {
        public:
            __token_map_t(ast_build_elements_t & base, ast_context_t & context, bool first_only,
                          std::initializer_list<std::pair<common_token_value_t, common_token_value_t>> map)
                : __base(base), __context(context), __first_only(first_only), __map(map)
            { }

            // The & of vb turns the left side to a string: a & b is a + "" + b (1 & 2 is "12", not 3).
            __token_map_t & concat() { __concat = true; return *this; }

            virtual analyze_element_t * next() override
            {
                if (!__queue.empty())
                {
                    __holder = __queue.back();
                    __queue.pop_back();
                    return &__holder;
                }

                analyze_element_t * element = __base.next();
                if (element == nullptr || element->type != analyze_element_type_t::token || (__first_only && __seen))
                {
                    __seen = true;
                    return element;
                }

                __seen = true;
                for (auto & pair : __map)
                {
                    if (element->token->value == (token_value_t)pair.first)
                    {
                        const code_unit_t & cu = element->token->code_unit;
                        __holder = *element;
                        __holder.token = __context.compile_context.new_obj<token_t>((token_value_t)pair.second, cu.s, (int32_t)cu.length, cu.file);

                        if (__concat && pair.first == common_token_value_t::ampersand)
                        {
                            analyze_element_t plus = __holder;
                            common_node_maker_t maker(__context);
                            auto * empty_value = maker.new_node<cvalue_ast_node_t>();
                            empty_value->set_value(cvalue_t(_T("")));
                            empty_value->on_commit();
                            auto * empty = maker.new_node<expression_ast_node_t>();
                            empty->append_cvalue(empty_value);
                            empty->code_unit = __context.compile_context.new_obj<code_unit_t>(cu);
                            empty->on_commit();
                            analyze_element_t text(empty);

                            __queue.push_back(plus);        // The last one comes first (it is popped from the back).
                            __queue.push_back(text);
                        }

                        return &__holder;
                    }
                }

                return element;
            }

        private:
            ast_build_elements_t &  __base;
            ast_context_t &         __context;
            bool                    __first_only;
            bool                    __seen = false;
            bool                    __concat = false;
            std::vector<analyze_element_t> __queue;
            analyze_element_t       __holder;
            std::vector<std::pair<common_token_value_t, common_token_value_t>> __map;
        };

        // The label of a case that vb has: Case 1 To 5 (lo <= value <= hi), Case Is > 5 (value > 5). The statement of the switch asks it for the test about the value.
        class __case_pattern_t : public common_pattern_expression_t
        {
        public:
            __case_pattern_t(name_t hidden) : __hidden(hidden) { }

            operator_t      op = operator_t::__unknown__;       // A comparison (Is > 5); unknown for a range.
            expression_t *  low = nullptr;
            expression_t *  high = nullptr;                     // The comparison has the value in `low`.

            virtual expression_t * lower(lang_expression_build_context_t & ctx, expression_t * object, token_t * is_token) override
            {
                code_unit_t * unit = combine_all_code_units(ctx.memory, is_token, object, (expression_t *)this);

                if (op != operator_t::__unknown__)
                    return __binary(ctx, unit, op, object, low);

                // The value is kept in a hidden variable: it is used twice.
                auto * declared = ctx.create_system_expression<name_expression_t>(__hidden);
                declared->declare_type_name = ctx.create_expression<type_name_t>((type_t *)uncertain_type_t::instance());
                declared->code_unit = unit;

                auto use = [&]() -> expression_t * {
                    auto * name = ctx.create_system_expression<name_expression_t>(__hidden);
                    name->code_unit = unit;
                    return name;
                };

                expression_t * keep = __binary(ctx, unit, operator_t::is, object, declared);
                expression_t * test = __binary(ctx, unit, operator_t::logic_and,
                    __binary(ctx, unit, operator_t::greater_equal, use(), low),
                    __binary(ctx, unit, operator_t::less_equal, use(), high)
                );

                return __binary(ctx, unit, operator_t::logic_and, keep, test);
            }

            virtual const string_t to_string() const override { return _T("[vb case]"); }

        private:
            name_t __hidden;

            expression_t * __binary(lang_expression_build_context_t & ctx, code_unit_t * unit, operator_t op, expression_t * left, expression_t * right)
            {
                expression_t * exp = ctx.create_system_expression<binary_expression_t>(op, left, right);
                exp->code_unit = unit;
                return exp;
            }
        };

        // The node of the label: the nodes of the expressions that it has are its children (they are walked).
        class __case_node_t : public common_single_node_t
        {
            typedef common_single_node_t __super_t;

        public:
            using __super_t::__super_t;

            __case_pattern_t * expression = nullptr;

            virtual void on_commit() override { }

            virtual expression_t * to_eobject() override
            {
                if (expression != nullptr && expression->code_unit == nullptr)
                    expression->code_unit = this->code_unit;

                return expression;
            }

            virtual const string_t to_string() const override { return _T("[vb case ast]"); }
        };

        // The Is of a pattern with its pattern (x Is > 3): a node of its own, the expression takes it apart (the operator Is has no pattern).
        class __is_pattern_node_t : public single_ast_node_t
        {
        public:
            __is_pattern_node_t(ast_context_t & context) { }
            __is_pattern_node_t(ast_context_t & context, ast_value_t value) : __value(value) { }

            virtual ast_value_t value() const override { return __value; }

            token_t *       is = nullptr;
            ast_node_t *    pattern = nullptr;

            virtual const string_t to_string() const override { return _T("[vb is pattern]"); }

        private:
            ast_value_t __value = 0;
        };

        // The elements of an expression that has the patterns of the language patterns: the node of an Is and its pattern is the is of cs and the pattern.
        class __is_pattern_map_t : public ast_build_elements_t
        {
        public:
            __is_pattern_map_t(ast_build_elements_t & base, ast_context_t & context) : __base(base), __context(context) { }

            virtual analyze_element_t * next() override
            {
                if (__pending)
                {
                    __pending = false;
                    __holder = analyze_element_t(__node->pattern);
                    return &__holder;
                }

                analyze_element_t * element = __base.next();
                if (element == nullptr || element->type != analyze_element_type_t::ast_node)
                    return element;

                auto * node = dynamic_cast<__is_pattern_node_t *>(element->ast_node);
                if (node == nullptr)
                    return element;

                const code_unit_t & cu = node->is->code_unit;
                __node = node;
                __pending = true;
                __holder = analyze_element_t(__context.compile_context.new_obj<token_t>((token_value_t)common_token_value_t::k_is, cu.s, (int32_t)cu.length, cu.file));
                return &__holder;
            }

        private:
            ast_build_elements_t &  __base;
            ast_context_t &         __context;
            analyze_element_t       __holder;
            __is_pattern_node_t *   __node = nullptr;
            bool                    __pending = false;
        };

        // The text of a token in lower case: the words of vb are told by it.
        string_t __lower_text(token_t * token)
        {
            string_t text(token->code_unit.s, token->code_unit.length);
            for (char_t & ch : text)
            {
                if (ch >= _T('A') && ch <= _T('Z'))
                    ch = (char_t)(ch + (_T('a') - _T('A')));
            }

            return text;
        }

        // The flag of an element (the label before it in the rule).
        string_t __flag_of(analyze_element_t * element)
        {
            return element->matched_node == nullptr? string_t() : string_t(element->matched_node->flag);
        }

        // An expression of the operators: a (operator) b, or (operator) a .
        ast_node_t * __operation(common_node_maker_t & maker, ast_node_t * position, token_t * name, ast_node_t * left, common_token_value_t op, ast_node_t * right)
        {
            auto * exp = maker.new_node<expression_ast_node_t>();
            if (name != nullptr)
                exp->append_name(maker.name_of(name), name);
            else if (left != nullptr)
                exp->append_expression(left);

            exp->append_token(maker.token(op, position));
            if (right != nullptr)
                exp->append_expression(right);

            maker.at(exp, position);
            exp->on_commit();
            return exp;
        }

        // The type `var` (it is told by the value): Dim x = 1 .
        ast_node_t * __var_type(common_node_maker_t & maker, ast_node_t * position)
        {
            auto * uncertain = maker.new_node<uncertain_type_name_ast_node_t>();
            uncertain->code_unit = position->code_unit;
            uncertain->on_commit();

            auto * type_name = maker.new_node<type_name_ast_node_t>();
            type_name->set_child(type_name_ast_node_t::__underlying__, uncertain);
            type_name->code_unit = position->code_unit;
            type_name->on_commit();

            return type_name;
        }

        // The type of the item of the field that was built last (the item is built before the fields that have it).
        thread_local ast_node_t * __field_type = nullptr;

        // The result of a Function is a variable that has its name (F = 7, Exit Function). The statements of a body are built before the method, so
        // what they say is kept until the method is built: the texts of the left sides of the assignments (lower case), and the returns of the
        // Exit Function (a return that has no value yet).
        // Whether the Select Case that is built has the value True (its labels are conditions): one flag for each Select that is open.
        thread_local std::vector<bool>                  __select_true;

        // The braces {1, 2} of an initializer of an array that has no New (Dim a() As Integer = {1, 2}): the node, for the item of the declaration.
        thread_local ast_node_t *                       __brace_initializer = nullptr;
        thread_local std::vector<string_t>              __assigned_texts;

        // Static n As Integer: the fields that the statements of the bodies made (they belong to the type), by the method that has them.
        thread_local std::vector<ast_node_t *>          __static_fields;
        thread_local std::map<ast_node_t *, std::vector<ast_node_t *>> __method_static_fields;

        // On Error of the statements of a body: the statement that stands for it, the kind (0 Resume Next, 1 GoTo 0, 2 GoTo label) and the label.
        struct __on_error_t { ast_node_t * node; int kind; const token_t * label; };
        thread_local std::vector<__on_error_t> __on_error_pending;

        // Handles of the methods (by the node of the method): the names of the field and of the event, and the name of the method.
        struct __handler_t { string_t field, event; const token_t * where; };
        thread_local std::map<ast_node_t *, std::vector<__handler_t>> __method_handlers;
        thread_local std::vector<return_st_ast_node_t *> __exit_function_returns;

        string_t __lower_text(const code_unit_t * unit)
        {
            string_t text;
            if (unit != nullptr && unit->s != nullptr)
            {
                for (size_t k = 0; k < (size_t)unit->length; k++)
                    text.push_back((char_t)((unit->s[k] >= _T('A') && unit->s[k] <= _T('Z'))? unit->s[k] + 32 : unit->s[k]));
            }

            return text;
        }

        // The elements of a method, and what it is: a Function (the word is among its tokens) and the token of its name.
        class __method_scan_t : public ast_build_elements_t
        {
        public:
            __method_scan_t(ast_build_elements_t & base) : __base(base) { }

            virtual analyze_element_t * next() override
            {
                analyze_element_t * element = __base.next();

                // Handles src.Changed, src.Other: the clause is kept apart (the tokens of it are not for the node of the method).
                while (element != nullptr && element->type == analyze_element_type_t::token)
                {
                    token_t * token = element->token;
                    if (!__handles && __lower_text(&token->code_unit) == _T("handles"))
                        __handles = true;
                    else if (__handles && token->value == (token_value_t)common_token_value_t::line_end)
                    {
                        __handles = false;
                        break;
                    }
                    else if (!__handles)
                        break;

                    if (__handles && token->value == (token_value_t)common_token_value_t::name && __lower_text(&token->code_unit) != _T("handles"))
                    {
                        if (__handles_field == nullptr)
                            __handles_field = token;
                        else
                        {
                            handles.push_back({ __handles_field, token });
                            __handles_field = nullptr;
                        }
                    }

                    element = __base.next();
                }

                if (element != nullptr && element->type == analyze_element_type_t::token)
                {
                    token_t * token = element->token;
                    if (is_function == false && __lower_text(&token->code_unit) == _T("function"))
                        is_function = true;

                    if (name_token == nullptr && token->value == (token_value_t)common_token_value_t::name)
                        name_token = token;
                }

                return element;
            }

            bool        is_function = false;
            token_t *   name_token = nullptr;
            std::vector<std::pair<token_t *, token_t *>> handles;   // Handles field.Event: the tokens of the field and of the event.

        private:
            ast_build_elements_t &  __base;
            bool                    __handles = false;
            token_t *               __handles_field = nullptr;
        };

        // The first node of the elements (the left side of an assignment).
        class __first_node_scan_t : public ast_build_elements_t
        {
        public:
            __first_node_scan_t(ast_build_elements_t & base) : __base(base) { }

            virtual analyze_element_t * next() override
            {
                analyze_element_t * element = __base.next();
                if (element != nullptr && first == nullptr && element->type == analyze_element_type_t::ast_node)
                    first = element->ast_node;

                return element;
            }

            ast_node_t * first = nullptr;

        private:
            ast_build_elements_t &  __base;
        };

        // A member that has no access is public in vb (the methods, the constructors and the properties of a class; the fields are private).
        void __make_public(common_node_maker_t & maker, ast_node_t * member, int decorate_child, token_t * token)
        {
            auto * decorate = (decorate_ast_node_t *)member->child_at(decorate_child);

            if (decorate == nullptr)
            {
                decorate = maker.new_node<decorate_ast_node_t>();
                decorate->set_access(access_value_t::public_, token);
                member->set_child(decorate_child, decorate);
            }
            else if (decorate->get_access() == access_value_t::__default__)
                decorate->set_access(access_value_t::public_, token);
            else
                return;

            decorate->on_commit();
            member->on_commit();
        }

        // Makes the decorate of a member static, and public when it has no access (the members of a module are static: Public Shared).
        void __make_static(common_node_maker_t & maker, ast_node_t * member, int decorate_child, token_t * token)
        {
            auto * decorate = (decorate_ast_node_t *)member->child_at(decorate_child);
            bool created = decorate == nullptr;

            if (created)
            {
                decorate = maker.new_node<decorate_ast_node_t>();
                decorate->set_access(access_value_t::public_, token);
                member->set_child(decorate_child, decorate);
            }

            if (!decorate->is_static)
                decorate->set_static(token);

            // The nodes are committed already: what they took from their children is taken again.
            decorate->on_commit();
            member->on_commit();
        }
    }

    // Builds the node of a cs rule from the elements of a rule of vb, and makes it a statement.
    ast_node_t * vb_lang_service_t::__forward_as_statement(ast_context_t & context, lang_ast_build_args_t & args, const char_t * cs_rule)
    {
        lang_ast_build_args_t group_args(__super_t::get_node_value(
            context.compile_context.global_context, cs_rule, analyze_node_type_t::branch
        ), args.elements);

        ast_node_t * node = __super_t::build_ast(context, group_args);
        if (node == nullptr)
            return nullptr;

        return __as_statement(context, node);
    }

    // The types of the parameters of a node (a params node), in the order that they are written.
    static std::vector<ast_node_t *> __param_types(ast_node_t * params)
    {
        std::vector<ast_node_t *> types;
        std::function<void(ast_node_t *)> collect = [&](ast_node_t * node) {
            if (node == nullptr)
                return;

            if (auto * param = dynamic_cast<param_ast_node_t *>(node))
            {
                types.push_back(param->child_at(param_ast_node_t::__type_name__));
                return;
            }

            for (size_t k = 0, n = node->child_count(); k < n; k++)
                collect(node->child_at(k));
        };

        collect(params);
        return types;
    }

    // The type name System.Name<types>: the type of an event (Action) or of a delegate (Delegate).
    ast_node_t * vb_lang_service_t::__system_type(ast_context_t & context, const char_t * name, const std::vector<ast_node_t *> & types,
                                                  ast_node_t * position, const code_file_t * file)
    {
        common_node_maker_t maker(context);

        // The text of a token must live as long as the token does: the words are kept (a set does not move its items).
        auto word = [&](const char_t * text) {
            static thread_local std::set<string_t> kept;
            const string_t & stable = *kept.insert(text).first;
            return analyze_element_t(context.compile_context.new_obj<token_t>(
                (token_value_t)common_token_value_t::name, stable.c_str(), (int32_t)stable.length(), file
            ));
        };

        auto build = [&](const char_t * rule, __vector_elements_t & elements) {
            lang_ast_build_args_t build_args(__super_t::get_node_value(
                context.compile_context.global_context, rule, analyze_node_type_t::branch
            ), elements);

            return __super_t::build_ast(context, build_args);
        };

        __vector_elements_t system_unit;
        system_unit.items.push_back(word(_T("System")));
        ast_node_t * unit_system = build(_T("base_name_unit"), system_unit);

        // Name is the path after System: Action, Runtime.InteropServices.DllImport (the last unit has the generic arguments).
        static thread_local std::vector<string_t> path_storage;
        path_storage.clear();
        {
            string_t text = name, part;
            for (char_t c : text)
            {
                if (c == _T('.')) { path_storage.push_back(part); part.clear(); }
                else part += c;
            }

            path_storage.push_back(part);
        }

        std::vector<ast_node_t *> units;
        units.push_back(unit_system);
        for (size_t k = 0; k + 1 < path_storage.size(); k++)
        {
            __vector_elements_t middle;
            middle.items.push_back(word(path_storage[k].c_str()));
            units.push_back(build(_T("base_name_unit"), middle));
        }

        __vector_elements_t named_unit;
        named_unit.items.push_back(word(path_storage.back().c_str()));

        if (!types.empty())
        {
            __vector_elements_t generic;
            generic.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_bracket, position)));
            for (size_t k = 0; k < types.size(); k++)
            {
                if (k > 0)
                    generic.items.push_back(analyze_element_t(maker.token(common_token_value_t::comma, position)));

                __vector_elements_t one;
                one.items.push_back(analyze_element_t(types[k]));
                generic.items.push_back(analyze_element_t(build(_T("base_generic_arg"), one)));
            }

            generic.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_bracket, position)));
            named_unit.items.push_back(analyze_element_t(build(_T("base_generic_args"), generic)));
        }

        ast_node_t * unit_named = build(_T("base_name_unit"), named_unit);

        units.push_back(unit_named);

        __vector_elements_t general;
        for (size_t k = 0; k < units.size(); k++)
        {
            if (units[k] == nullptr)
                return nullptr;

            if (k > 0)
                general.items.push_back(analyze_element_t(maker.token(common_token_value_t::member_point, position)));

            general.items.push_back(analyze_element_t(units[k]));
        }

        ast_node_t * general_node = build(_T("base_general_type_name"), general);
        if (unit_system == nullptr || unit_named == nullptr || general_node == nullptr)
            return nullptr;

        auto * wrapper = maker.new_node<type_name_ast_node_t>();
        wrapper->set_child(type_name_ast_node_t::__underlying__, general_node);
        maker.at(wrapper, position != nullptr? position : general_node);
        wrapper->on_commit();
        return wrapper;
    }

    // An expression as a statement.
    ast_node_t * vb_lang_service_t::__expression_statement(ast_context_t & context, ast_node_t * expression)
    {
        common_node_maker_t maker(context);
        __vector_elements_t elements;
        elements.items.push_back(analyze_element_t(expression));
        elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, expression)));

        lang_ast_build_args_t statement_args(__super_t::get_node_value(
            context.compile_context.global_context, _T("base_expression_st"), analyze_node_type_t::branch
        ), elements);

        ast_node_t * statement = __super_t::build_ast(context, statement_args);
        return statement == nullptr? nullptr : __as_statement(context, statement);
    }

    // name = value; as a statement.
    ast_node_t * vb_lang_service_t::__assign_statement(ast_context_t & context, token_t * name_token, ast_node_t * value)
    {
        common_node_maker_t maker(context);
        __vector_elements_t elements;
        elements.items.push_back(analyze_element_t(maker.expression(maker.name_expression(maker.name_of(name_token), value), value)));
        elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, value)));
        elements.items.push_back(analyze_element_t(value));

        lang_ast_build_args_t expression_args(__super_t::get_node_value(
            context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch
        ), elements);

        ast_node_t * expression = __super_t::build_ast(context, expression_args);
        return expression == nullptr? nullptr : __expression_statement(context, expression);
    }

    // Makes a node a statement (the node of the public rule statement has it).
    ast_node_t * vb_lang_service_t::__as_statement(ast_context_t & context, ast_node_t * node)
    {
        __vector_elements_t one;
        one.items.push_back(analyze_element_t(node));

        lang_ast_build_args_t statement_args(__super_t::get_node_value(
            context.compile_context.global_context, _T("statement"), analyze_node_type_t::branch
        ), one);

        return __super_t::build_ast(context, statement_args);
    }

    bool vb_lang_service_t::find_marker(const char_t * code, size_t length, size_t start,
            const char_t * const * markers, size_t marker_count, size_t & position, size_t & marker_index)
    {
        size_t i = start;
        while (i < length)
        {
            size_t next = skip_non_code(code, length, i);
            if (next != i)
            {
                i = next;
                continue;
            }

            for (size_t k = 0; k < marker_count; k++)
            {
                const char_t * marker = markers[k];
                size_t n = std::char_traits<char_t>::length(marker);

                if (i + n <= length && std::equal(marker, marker + n, code + i))
                {
                    position = i, marker_index = k;
                    return true;
                }
            }

            i++;
        }

        return false;
    }

    // The comments, the strings and the XML literals are not code for the markers of the embedded languages.
    size_t vb_lang_service_t::skip_non_code(const char_t * code, size_t length, size_t i)
    {
        auto line_end = [&](size_t from) {
            while (from < length && code[from] != _T('\n'))
                from++;

            return from;
        };

        switch (code[i])
        {
            case _T('\''):
                return line_end(i);

            case _T('"'): {
                size_t j = i + 1;
                while (j < length && code[j] != _T('\n'))
                {
                    if (code[j] == _T('"'))
                    {
                        if (j + 1 < length && code[j + 1] == _T('"')) { j += 2; continue; }
                        return j + 1;
                    }

                    j++;
                }

                return j;
            }

            case _T('<'): {
                if (i + 1 >= length || !((code[i + 1] >= _T('A') && code[i + 1] <= _T('Z')) || (code[i + 1] >= _T('a') && code[i + 1] <= _T('z')) || code[i + 1] == _T('_')))
                    return i;

                // Where a value begins: after = ( , & + or one of the words Return Then Else.
                size_t b = i;
                while (b > 0 && (code[b - 1] == _T(' ') || code[b - 1] == _T('\t')))
                    b--;

                bool value_begins = b > 0 && std::char_traits<char_t>::find(_T("=(,&+"), 5, code[b - 1]) != nullptr;
                if (!value_begins)
                {
                    static const char_t * const words[] = { _T("return"), _T("then"), _T("else") };
                    for (const char_t * word : words)
                    {
                        size_t n = std::char_traits<char_t>::length(word);
                        if (b >= n)
                        {
                            bool same = true;
                            for (size_t k = 0; k < n && same; k++)
                                same = (char_t)(code[b - n + k] | 0x20) == word[k];

                            value_begins = value_begins || same;
                        }
                    }
                }

                if (!value_begins)
                    return i;

                // Up to the last > of the line (the one that ends the literal).
                size_t end = line_end(i), last = i;
                for (size_t k = i; k < end; k++)
                {
                    if (code[k] == _T('>'))
                        last = k + 1;
                }

                return last;
            }

            default:
                return i;
        }
    }

    namespace
    {
        // The elements that a builder reads, kept (the rule is read once: what is in it is looked at after the node is made).
        class __keeping_elements_t : public ast_build_elements_t
        {
        public:
            __keeping_elements_t(ast_build_elements_t & base) : __base(base) { }

            std::vector<analyze_element_t> items;

            virtual analyze_element_t * next() override
            {
                analyze_element_t * element = __base.next();
                if (element != nullptr)
                    items.push_back(*element);

                return element;
            }

        private:
            ast_build_elements_t & __base;
        };

        // The last block of statements (a group) of a node, not the groups that are in it.
        statement_group_st_ast_node_t * __last_group(ast_node_t * node)
        {
            if (node == nullptr)
                return nullptr;

            if (auto * group = dynamic_cast<statement_group_st_ast_node_t *>(node))
                return group;

            for (size_t k = node->child_count(); k-- > 0; )
                if (auto * found = __last_group(node->child_at(k)))
                    return found;

            return nullptr;
        }

        template<typename node_t>
        node_t * __first_of(ast_node_t * node)
        {
            if (node == nullptr)
                return nullptr;

            if (auto * found = dynamic_cast<node_t *>(node))
                return found;

            for (size_t k = 0, n = node->child_count(); k < n; k++)
                if (auto * found = __first_of<node_t>(node->child_at(k)))
                    return found;

            return nullptr;
        }

        bool __is_line_end(const analyze_element_t & element)
        {
            return element.type == analyze_element_type_t::token && element.token->value == (token_value_t)common_token_value_t::line_end;
        }

        // The words that end the construct (End If, End Sub, Next, Loop): the last ones of the elements of its rule.
        bool __closing_words(const std::vector<analyze_element_t> & items, code_unit_t & unit)
        {
            for (size_t k = items.size(); k-- > 0; )
            {
                if (items[k].type != analyze_element_type_t::token)
                    continue;

                string_t word = __lower_text(&items[k].token->code_unit);
                if (word != _T("end") && word != _T("next") && word != _T("loop") && word != _T("wend"))
                    continue;

                const code_unit_t & first = items[k].token->code_unit;
                const char_t * end = first.s + first.length;
                for (size_t j = k + 1; j < items.size() && items[j].type == analyze_element_type_t::token && !__is_line_end(items[j]); j++)
                    end = items[j].token->code_unit.s + items[j].token->code_unit.length;

                unit = code_unit_t(first.s, (int32_t)(end - first.s), first.file);
                return true;
            }

            return false;
        }

        // The header of a method, up to the end of its line: from its first word to the last thing before the end of the line.
        bool __header_of(const std::vector<analyze_element_t> & items, code_unit_t & unit)
        {
            const code_unit_t * first = nullptr;
            const char_t * end = nullptr;
            for (const analyze_element_t & element : items)
            {
                if (__is_line_end(element))
                    break;

                const code_unit_t * u = element.type == analyze_element_type_t::token? &element.token->code_unit
                                      : element.type == analyze_element_type_t::ast_node && element.ast_node != nullptr? element.ast_node->get_code_unit() : nullptr;
                if (u == nullptr || u->file == nullptr || u->s == nullptr)
                    continue;

                if (first == nullptr)
                {
                    if (element.type != analyze_element_type_t::token)
                        continue;

                    first = u;
                }

                if (u->s + u->length > end)
                    end = u->s + u->length;
            }

            if (first == nullptr)
                return false;

            // `Sub` / `Public` / the return type are nodes before the first loose token: they belong to the header
            // when they start on its line (attributes on lines above do not).
            const char_t * begin = first->s;
            for (const analyze_element_t & element : items)
            {
                if (__is_line_end(element) || element.type != analyze_element_type_t::ast_node || element.ast_node == nullptr)
                    continue;

                const code_unit_t * u = element.ast_node->get_code_unit();
                if (u == nullptr || u->file != first->file || u->s == nullptr || u->s >= begin)
                    continue;

                bool same_line = true;
                for (const char_t * p = u->s; p < first->s; p++)
                    if (*p == _T('\n') || *p == _T('\r'))
                    {
                        same_line = false;
                        break;
                    }

                if (same_line)
                    begin = u->s;
            }

            unit = code_unit_t(begin, (int32_t)(end - begin), first->file);
            return true;
        }
    }

    // Whether the rule of a node is a construct that the words End, Next, Loop end.
    bool vb_lang_service_t::__has_delimiters(ast_context_t & context, analyze_node_value_t value)
    {
        if (!__delimited_ready)
        {
            __delimited_ready = true;
            for (const char_t * name : { _T("base_if_st"), _T("base_while_st"), _T("base_try_st"), _T("base_lock_st"), _T("base_do_while_st"), _T("base_for_st"), _T("base_for_each_st"),
                                         _T("base_using_st") })
                __delimited_values.push_back(__super_t::get_node_value(context.compile_context.global_context, name, analyze_node_type_t::branch));

            for (vb_branch_t branch : { vb_branch_t::vb_for_each_st, vb_branch_t::vb_for_st, vb_branch_t::vb_do_st, vb_branch_t::vb_using_st, vb_branch_t::vb_with_st,
                                        vb_branch_t::vb_method, vb_branch_t::vb_operator, vb_branch_t::vb_conversion, vb_branch_t::vb_fake_method,
                                        vb_branch_t::vb_event_accessor, vb_branch_t::vb_lambda_block })
                __delimited_values.push_back((analyze_node_value_t)__branches.value(branch));
        }

        return std::find(__delimited_values.begin(), __delimited_values.end(), value) != __delimited_values.end();
    }

    // Builds ast node.
    ast_node_t * vb_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        // A rule that is built by the builder of the rule of cs that has the same parts.
        auto alias = __alias_target.find(args.node_value);
        if (alias != __alias_target.end())
        {
            lang_ast_build_args_t target_args(alias->second, args.elements);
            return build_ast(context, target_args);
        }

        if (!__has_delimiters(context, args.node_value))
            return __build_ast_core(context, args);

        __keeping_elements_t keeping(args.elements);
        lang_ast_build_args_t kept_args(args.node_value, keeping);
        ast_node_t * node = __build_ast_core(context, kept_args);
        if (node == nullptr)
            return node;

        // The places that the debugger stops at: the line of the header and the End of a method, the End of a block.
        code_unit_t closing(nullptr, 0, nullptr);
        bool has_closing = __closing_words(keeping.items, closing);

        method_body_ast_node_t * body = nullptr;
        for (size_t k = keeping.items.size(); k-- > 0 && body == nullptr; )
            if (keeping.items[k].type == analyze_element_type_t::ast_node)
                body = dynamic_cast<method_body_ast_node_t *>(keeping.items[k].ast_node);

        if (body != nullptr)
        {
            code_unit_t header(nullptr, 0, nullptr);
            if (__header_of(keeping.items, header))
                body->places.begin = header;

            if (has_closing)
                body->places.end = closing;
        }
        else if (has_closing)
        {
            for (size_t k = keeping.items.size(); k-- > 0; )
                if (keeping.items[k].type == analyze_element_type_t::ast_node)
                    if (auto * group = __last_group(keeping.items[k].ast_node))
                    {
                        group->places.end = closing;
                        break;
                    }
        }

        // For Each x As T In items: `x As T` is where the debugger stops for each item.
        if (args.node_value == (analyze_node_value_t)__branches.value(vb_branch_t::vb_for_each_st))
        {
            if (auto * each = __first_of<for_each_st_ast_node_t>(node))
            {
                const code_unit_t * name = nullptr;
                const char_t * end = nullptr;
                bool after_each = false;
                for (const analyze_element_t & element : keeping.items)
                {
                    if (element.type == analyze_element_type_t::token)
                    {
                        string_t word = __lower_text(&element.token->code_unit);
                        if (word == _T("in"))
                            break;

                        if (word == _T("each"))
                            after_each = true;
                        else if (after_each && name == nullptr)
                            name = &element.token->code_unit;

                        if (name != nullptr)
                            end = element.token->code_unit.s + element.token->code_unit.length;
                    }
                    else if (element.type == analyze_element_type_t::ast_node && name != nullptr && element.ast_node != nullptr && element.ast_node->get_code_unit() != nullptr)
                    {
                        const code_unit_t * u = element.ast_node->get_code_unit();
                        if (u->s + u->length > end)
                            end = u->s + u->length;
                    }
                }

                if (name != nullptr && end != nullptr)
                    each->item_unit = code_unit_t(name->s, (int32_t)(end - name->s), name->file);
            }
        }

        return node;
    }

    // Builds ast node.
    ast_node_t * vb_lang_service_t::__build_ast_core(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (!__branches.contains(args.node_value))
        {
            // An expression: a - or a + that begins it is the sign (the rule of vb that has it gives its elements to the node of the expression).
            if (__expression_value == 0)
                __expression_value = __super_t::get_node_value(context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch);

            if (args.node_value == __expression_value)
            {
                // The & of vb (the concatenation) has a value of its own (it is not the prefix + for the languages that read & as a prefix, `&x` of c): it is the + of cs here.
                __token_map_t concat_map(args.elements, context, false, { { common_token_value_t::ampersand, common_token_value_t::add } });
                concat_map.concat();
                __is_pattern_map_t is_map(concat_map, context);
                __token_map_t map(is_map, context, true, {
                    { common_token_value_t::sub, common_token_value_t::minus }, { common_token_value_t::add, common_token_value_t::positive }
                });

                lang_ast_build_args_t expression_args(args.node_value, map);
                return __super_t::build_ast(context, expression_args);
            }

            return __super_t::build_ast(context, args);
        }

        switch ((vb_branch_t)__branches.code(args.node_value))
        {
            // Module: the node of a class that has the members static. Class, Structure, Interface, Enum: the node of a type.
            case vb_branch_t::vb_type:
            case vb_branch_t::vb_module: {
                analyze_node_value_t type_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("base_type"), analyze_node_type_t::branch
                );

                __constraints_elements_t with_constraints(args.elements);
                __recorder_t recorder(with_constraints);
                lang_ast_build_args_t type_args(type_value, recorder);

                ast_node_t * node = __super_t::build_ast(context, type_args);
                if (node == nullptr || recorder.class_token() == nullptr)
                    return node;

                auto * type = (type_ast_node_t *)node;
                common_node_maker_t maker(context);
                token_t * token = recorder.class_token();
                // The word that tells what it is (the rules of Module and of Class have the same beginning: the word is the sure way to tell them).
                string_t word(token->code_unit.s, token->code_unit.length);
                bool is_module = word.length() == 6 && (word[0] | 0x20) == _T('m') && (word[1] | 0x20) == _T('o') && (word[2] | 0x20) == _T('d')
                                && (word[3] | 0x20) == _T('u') && (word[4] | 0x20) == _T('l') && (word[5] | 0x20) == _T('e');

                bool is_interface = word.length() == 9 && (word[0] | 0x20) == _T('i') && (word[1] | 0x20) == _T('n');

                if (is_module)
                    __make_static(maker, type, type_ast_node_t::__decorate__, token);

                bool statics_added = false;
                type->each_child_node<method_ast_node_t>(type_ast_node_t::__methods__, [&](method_ast_node_t * method) {
                    // Sub New: the constructor, it has the name of the type.
                    if (method->name.empty() && recorder.name_token() != nullptr)
                    {
                        method->set_name(maker.name_of(recorder.name_token()), recorder.name_token());
                        method->on_commit();
                    }

                    // A method that has End Sub and no statement has the body that is empty (the rule of the statements matches nothing and makes no node).
                    auto * decorate = (decorate_ast_node_t *)method->child_at(method_ast_node_t::__decorate__);
                    if (!is_interface && method->child_at(method_ast_node_t::__body__) == nullptr && (decorate == nullptr || (!decorate->is_abstract && !decorate->is_extern)))
                    {
                        auto * empty = maker.new_node<method_body_ast_node_t>();
                        maker.at(empty, method);
                        empty->on_commit();
                        method->set_child(method_ast_node_t::__body__, empty);
                        method->on_commit();
                    }

                    // The Static variables of the method: fields of the type (instance fields, but in a module or a Shared method).
                    auto statics = __method_static_fields.find(method);
                    if (statics != __method_static_fields.end())
                    {
                        auto * method_decorate = (decorate_ast_node_t *)method->child_at(method_ast_node_t::__decorate__);
                        bool shared = is_module || (method_decorate != nullptr && method_decorate->is_static);
                        for (ast_node_t * field : statics->second)
                        {
                            if (shared)
                                __make_static(maker, field, impl_fields_ast_node_t::__decorate__, token);

                            type->append_child(type_ast_node_t::__fields__, field);
                        }

                        __method_static_fields.erase(statics);
                        statics_added = true;
                    }

                    if (is_module)
                        __make_static(maker, method, method_ast_node_t::__decorate__, token);
                    else if (!is_interface)
                        __make_public(maker, method, method_ast_node_t::__decorate__, token);

                    return true;
                });

                // Handles of the methods: the constructors hook the events (src.Changed += OnChanged) before their own statements; a type that has none gets one.
                {
                    std::vector<std::pair<__handler_t, name_t>> hooks;
                    type->each_child_node<method_ast_node_t>(type_ast_node_t::__methods__, [&](method_ast_node_t * method) {
                        auto found = __method_handlers.find(method);
                        if (found != __method_handlers.end())
                        {
                            for (const __handler_t & handler : found->second)
                                hooks.push_back({ handler, method->name });

                            __method_handlers.erase(found);
                        }

                        return true;
                    });

                    if (!hooks.empty() && recorder.name_token() != nullptr)
                    {
                        name_t type_name = maker.name_of(recorder.name_token());
                        std::vector<method_ast_node_t *> constructors;
                        type->each_child_node<method_ast_node_t>(type_ast_node_t::__methods__, [&](method_ast_node_t * method) {
                            auto * method_decorate = (decorate_ast_node_t *)method->child_at(method_ast_node_t::__decorate__);
                            if (method->name == type_name && (method_decorate == nullptr || !method_decorate->is_static))
                                constructors.push_back(method);

                            return true;
                        });

                        if (constructors.empty())
                        {
                            __vector_elements_t constructor_elements;
                            token_t * name_token = recorder.name_token();
                            constructor_elements.items.push_back(analyze_element_t(name_token));
                            constructor_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_bracket, type)));
                            constructor_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_bracket, type)));
                            constructor_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, type)));
                            lang_ast_build_args_t constructor_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_method"), analyze_node_type_t::branch
                            ), constructor_elements);

                            if (auto * constructor = dynamic_cast<method_ast_node_t *>(__super_t::build_ast(context, constructor_args)))
                            {
                                auto * empty = maker.new_node<method_body_ast_node_t>();
                                maker.at(empty, constructor);
                                empty->on_commit();
                                constructor->set_child(method_ast_node_t::__body__, empty);
                                constructor->on_commit();
                                __make_public(maker, constructor, method_ast_node_t::__decorate__, token);
                                type->append_child(type_ast_node_t::__methods__, constructor);
                                constructors.push_back(constructor);
                                statics_added = true;
                            }
                        }

                        for (method_ast_node_t * constructor : constructors)
                        {
                            auto * body = (method_body_ast_node_t *)constructor->child_at(method_ast_node_t::__body__);
                            if (body == nullptr)
                                continue;

                            std::vector<ast_node_t *> hook_statements;
                            for (auto & hook : hooks)
                            {
                                const token_t * where = hook.first.where;
                                auto * place = maker.new_node<expression_ast_node_t>();
                                place->code_unit = context.compile_context.new_obj<code_unit_t>(where->code_unit);
                                place->on_commit();

                                ast_node_t * target = maker.expression(maker.member_expression(maker.to_name(hook.first.field), { hook.first.event.c_str() }, place), place);
                                ast_node_t * handler = maker.expression(maker.name_expression(hook.second, place), place);

                                __vector_elements_t expression_elements;
                                expression_elements.items.push_back(analyze_element_t(target));
                                expression_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::add_assign, place)));
                                expression_elements.items.push_back(analyze_element_t(handler));
                                lang_ast_build_args_t expression_args(__super_t::get_node_value(
                                    context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch
                                ), expression_elements);

                                __vector_elements_t statement_elements;
                                statement_elements.items.push_back(analyze_element_t(__super_t::build_ast(context, expression_args)));
                                statement_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, place)));
                                lang_ast_build_args_t statement_args(__super_t::get_node_value(
                                    context.compile_context.global_context, _T("base_expression_st"), analyze_node_type_t::branch
                                ), statement_elements);

                                if (ast_node_t * statement = __super_t::build_ast(context, statement_args))
                                    hook_statements.push_back(__as_statement(context, statement));
                            }

                            size_t added = hook_statements.size();
                            if (auto * list = dynamic_cast<multipy_ast_node_t *>(body->child_at(method_body_ast_node_t::__statements__)))
                            {
                                size_t count = list->child_count();
                                for (size_t k = 0; k < added; k++)
                                    list->append(hook_statements[k]);

                                for (size_t k = count + added; k-- > added; )
                                    list->set_child(k, list->child_at(k - added));

                                for (size_t k = 0; k < added; k++)
                                    list->set_child(k, hook_statements[k]);
                            }
                            else
                            {
                                for (ast_node_t * statement : hook_statements)
                                    body->append_child(method_body_ast_node_t::__statements__, statement);
                            }

                            body->statements.eobjects.clear();
                            body->on_commit();
                            constructor->on_commit();
                        }
                    }
                }

                if (statics_added)
                    type->on_commit();

                // The fields and the properties of a module are static too.
                if (is_module)
                {
                    type->each_child_node<ast_node_t>(type_ast_node_t::__fields__, [&](ast_node_t * field) {
                        if (auto * group = dynamic_cast<impl_fields_ast_node_t *>(field))
                            __make_static(maker, group, impl_fields_ast_node_t::__decorate__, token);
                        else if (auto * single = dynamic_cast<field_ast_node_t *>(field))
                            __make_static(maker, single, field_ast_node_t::__decorate__, token);

                        return true;
                    });

                    type->each_child_node<property_ast_node_t>(type_ast_node_t::__properties__, [&](property_ast_node_t * property) {
                        __make_static(maker, property, property_ast_node_t::__decorate__, token);
                        return true;
                    });
                }
                else if (!is_interface)
                {
                    type->each_child_node<property_ast_node_t>(type_ast_node_t::__properties__, [&](property_ast_node_t * property) {
                        __make_public(maker, property, property_ast_node_t::__decorate__, token);
                        return true;
                    });
                }

                return node;
            }

            // The item of a field: Count As Integer = 1 .
            case vb_branch_t::vb_static_item:
            case vb_branch_t::vb_fields_item: {
                __vector_elements_t all;
                analyze_element_t * element;
                bool bounded = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    all.items.push_back(*element);
                    if (element->type == analyze_element_type_t::token
                            && (common_token_value_t)element->token->value == common_token_value_t::left_bracket)
                        bounded = true;
                }

                // Public A(9) As Integer: the value is New Integer(9) {}, the type of the field is Integer().
                if (bounded)
                {
                    common_node_maker_t maker(context);
                    token_t * name_token = nullptr;
                    ast_node_t * lengths = nullptr, * type = nullptr;

                    for (analyze_element_t & item : all.items)
                    {
                        if (item.type == analyze_element_type_t::token)
                        {
                            if (name_token == nullptr)
                                name_token = item.token;
                        }
                        else if (item.type == analyze_element_type_t::ast_node)
                        {
                            if (lengths == nullptr)
                                lengths = item.ast_node;
                            else if (type == nullptr)
                                type = item.ast_node;
                        }
                    }

                    if (name_token == nullptr || lengths == nullptr || type == nullptr)
                        return nullptr;

                    __vector_elements_t array_elements;
                    auto add_token = [&](__vector_elements_t & elements, common_token_value_t value) {
                        elements.items.push_back(analyze_element_t(maker.token(value, type)));
                    };

                    add_token(array_elements, common_token_value_t::k_new);
                    array_elements.items.push_back(analyze_element_t(type));
                    add_token(array_elements, common_token_value_t::left_square);
                    array_elements.items.push_back(analyze_element_t(lengths));
                    add_token(array_elements, common_token_value_t::right_square);

                    lang_ast_build_args_t array_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_new_array"), analyze_node_type_t::branch
                    ), array_elements);

                    ast_node_t * array = __super_t::build_ast(context, array_args);
                    if (array == nullptr)
                        return nullptr;

                    // The type of the field: T[] (T[,] for two dimensions).
                    __vector_elements_t type_elements;
                    type_elements.items.push_back(analyze_element_t(type));
                    add_token(type_elements, common_token_value_t::left_square);
                    auto * lengths_node = dynamic_cast<array_lengths_ast_node_t *>(lengths);
                    size_t rank = lengths_node == nullptr? 1 : lengths_node->child_count(array_lengths_ast_node_t::__lengths__);
                    for (size_t k = 1; k < rank; k++)
                        add_token(type_elements, common_token_value_t::comma);
                    add_token(type_elements, common_token_value_t::right_square);

                    lang_ast_build_args_t type_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_array_type_name"), analyze_node_type_t::branch
                    ), type_elements);

                    ast_node_t * array_type = __super_t::build_ast(context, type_args);
                    if (array_type == nullptr)
                        return nullptr;

                    __vector_elements_t item_elements;
                    item_elements.items.push_back(analyze_element_t(name_token));
                    item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, type)));
                    item_elements.items.push_back(analyze_element_t(maker.expression(array, type)));

                    lang_ast_build_args_t bounded_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_impl_fields.__item"), analyze_node_type_t::branch
                    ), item_elements);

                    ast_node_t * bounded_node = __super_t::build_ast(context, bounded_args);
                    __field_type = array_type;
                    return bounded_node;
                }

                // As New T(args): the value is New T(args), and the type of the field is T.
                __dim_new_filter_t new_filter(all, context, __super_t::get_node_value(
                    context.compile_context.global_context, _T("base_new"), analyze_node_type_t::branch
                ), true);
                __type_filter_t filter(new_filter, __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                ));
                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_impl_fields.__item"), analyze_node_type_t::branch
                ), filter);

                ast_node_t * node = __super_t::build_ast(context, item_args);
                __field_type = filter.type();

                if (__field_type == nullptr && new_filter.new_node() != nullptr)
                    __field_type = new_filter.new_node()->child_at(new_ast_node_t::__type_name__);

                return node;
            }

            // The fields: the type that the item has read is theirs.
            // On Error Resume Next / GoTo label / GoTo 0: an empty statement, the method gives it its meaning (see vb_method).
            case vb_branch_t::vb_on_error_st: {
                common_node_maker_t maker(context);
                const token_t * label = nullptr, * first = nullptr;
                int kind = 0;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type != analyze_element_type_t::token)
                        continue;

                    if (first == nullptr)
                        first = element->token;

                    common_token_value_t value = (common_token_value_t)element->token->value;
                    if (value == common_token_value_t::name)
                        label = element->token, kind = 2;
                    else if (value == common_token_value_t::cvalue)
                        kind = 1;
                }

                if (first == nullptr)
                    return nullptr;

                auto * place = maker.new_node<expression_ast_node_t>();
                place->code_unit = context.compile_context.new_obj<code_unit_t>(first->code_unit);
                place->on_commit();

                __vector_elements_t empty;
                empty.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, place)));
                lang_ast_build_args_t empty_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_empty_st"), analyze_node_type_t::branch
                ), empty);

                ast_node_t * node = __super_t::build_ast(context, empty_args);
                node = node == nullptr? nullptr : __as_statement(context, node);
                if (node != nullptr)
                    __on_error_pending.push_back({ node, kind, label });

                return node;
            }

            // Static n As T = v: a field of the type (the type takes it when it is built, see vb_module), and a statement that does nothing.
            // An argument: it can be given to a ByRef param without a mark (the call tells nothing).
            case vb_branch_t::vb_argument: {
                lang_ast_build_args_t argument_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_argument"), analyze_node_type_t::branch
                ), args.elements);

                ast_node_t * node = __super_t::build_ast(context, argument_args);
                if (auto * argument = dynamic_cast<argument_ast_node_t *>(node))
                    argument->implicit_ref = true;

                return node;
            }

            case vb_branch_t::vb_static_st: {
                lang_ast_build_args_t fields_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_impl_fields"), analyze_node_type_t::branch
                ), args.elements);

                ast_node_t * field = __super_t::build_ast(context, fields_args);
                if (field == nullptr)
                    return nullptr;

                if (__field_type != nullptr)
                {
                    field->set_child(impl_fields_ast_node_t::__type_name__, __field_type);
                    field->on_commit();
                }

                __field_type = nullptr;
                __static_fields.push_back(field);

                common_node_maker_t maker(context);
                __vector_elements_t empty;
                empty.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, field)));
                lang_ast_build_args_t empty_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_empty_st"), analyze_node_type_t::branch
                ), empty);

                ast_node_t * node = __super_t::build_ast(context, empty_args);
                return node == nullptr? nullptr : __as_statement(context, node);
            }

            case vb_branch_t::vb_fields: {
                lang_ast_build_args_t fields_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_impl_fields"), analyze_node_type_t::branch
                ), args.elements);

                ast_node_t * node = __super_t::build_ast(context, fields_args);
                if (node != nullptr && __field_type != nullptr)
                {
                    node->set_child(impl_fields_ast_node_t::__type_name__, __field_type);
                    node->on_commit();
                }

                __field_type = nullptr;
                return node;
            }

            // An assignment: it is the expression of cs, with = that assigns.
            case vb_branch_t::vb_assign: {
                __first_node_scan_t scan(args.elements);
                __token_map_t map(scan, context, false, {
                    { common_token_value_t::equal, common_token_value_t::assign }, { common_token_value_t::ampersand, common_token_value_t::add }
                });
                map.concat();

                lang_ast_build_args_t expression_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch
                ), map);

                ast_node_t * assign = __super_t::build_ast(context, expression_args);

                // F = 7: it can be the result of the function F.
                if (scan.first != nullptr && scan.first->get_code_unit() != nullptr)
                    __assigned_texts.push_back(__lower_text(scan.first->get_code_unit()));

                return assign;
            }

            // The statements of a construct: a group, that is a statement.
            case vb_branch_t::vb_block:
                return __forward_as_statement(context, args, _T("base_statement_group_st"));

            // ElseIf: an if that is the else of the one before it.
            case vb_branch_t::vb_elseif:
                return __forward_as_statement(context, args, _T("base_if_st"));

            // Exit: a return (Sub, Function), a break (For, While, Do).
            case vb_branch_t::vb_exit_st: {
                __vector_elements_t elements;
                analyze_element_t * element;
                bool is_loop = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    elements.items.push_back(*element);
                    if (element->type == analyze_element_type_t::token)
                    {
                        common_token_value_t value = (common_token_value_t)element->token->value;
                        is_loop = is_loop || value == common_token_value_t::k_for || value == common_token_value_t::k_while
                                          || value == common_token_value_t::k_do;
                    }
                }

                lang_ast_build_args_t exit_args(__super_t::get_node_value(
                    context.compile_context.global_context, is_loop? _T("base_break_st") : _T("base_return_st"), analyze_node_type_t::branch
                ), elements);

                ast_node_t * exit_node = __super_t::build_ast(context, exit_args);

                // Exit Function returns the variable of the result (the method gives it the value when it is built).
                if (!is_loop && elements.items.size() > 1)
                {
                    const token_t * word = nullptr;
                    for (analyze_element_t & item : elements.items)
                    {
                        if (item.type == analyze_element_type_t::token && __lower_text(&item.token->code_unit) == _T("function"))
                            word = item.token;
                    }

                    if (word != nullptr)
                    {
                        if (auto * returns = dynamic_cast<return_st_ast_node_t *>(exit_node))
                            __exit_function_returns.push_back(returns);
                    }
                }

                return exit_node;
            }

            // The item of Dim: the type is read here and kept for the statement.
            case vb_branch_t::vb_dim_item: {
                __vector_elements_t all;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                    all.items.push_back(*element);

                // The arrays: Dim a(9) As Integer (the value is New Integer(9) {}: the length is the bound + 1), Dim a() As Integer = {1, 2},
                // Dim a(1)() As Integer (an array of arrays), Dim a As Integer() = {1, 2}.
                {
                    common_node_maker_t maker(context);
                    analyze_node_value_t type_value = __super_t::get_node_value(
                        context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                    );

                    int groups = 0;
                    bool in_parens = false, seen_value = false;
                    token_t * name_token = nullptr;
                    ast_node_t * lengths = nullptr, * type = nullptr, * brace = nullptr;
                    for (analyze_element_t & item : all.items)
                    {
                        if (item.type == analyze_element_type_t::token)
                        {
                            common_token_value_t value = (common_token_value_t)item.token->value;
                            if (name_token == nullptr)
                                name_token = item.token;

                            if (value == common_token_value_t::left_bracket) { groups++; in_parens = true; }
                            else if (value == common_token_value_t::right_bracket) in_parens = false;
                            else if (value == common_token_value_t::equal || value == common_token_value_t::assign) seen_value = true;
                        }
                        else if (item.type == analyze_element_type_t::ast_node)
                        {
                            if (in_parens)
                                lengths = item.ast_node;
                            else if (item.ast_node == __brace_initializer)
                                brace = item.ast_node;
                            else if (type == nullptr && item.ast_node->value() == (element_value_t)type_value)
                                type = item.ast_node;
                        }
                    }

                    __brace_initializer = nullptr;

                    // An array type that has the node of the type as its element.
                    auto wrap_array = [&](ast_node_t * element_type) -> ast_node_t * {
                        auto * array = maker.new_node<array_type_name_ast_node_t>();
                        maker.at(array, element_type);
                        array->set_child(array_type_name_ast_node_t::__element_type_name__, element_type);
                        array->append_child(array_type_name_ast_node_t::__dimensions__, nullptr);
                        array->on_commit();

                        auto * wrapper = maker.new_node<type_name_ast_node_t>();
                        maker.at(wrapper, element_type);
                        wrapper->set_child(type_name_ast_node_t::__underlying__, array);
                        wrapper->on_commit();
                        return wrapper;
                    };

                    if (type != nullptr && name_token != nullptr && (groups > 0 || brace != nullptr))
                    {
                        // The type that the item of the array has, and the value that makes the array.
                        ast_node_t * item_type = type;
                        __vector_elements_t array_elements;
                        auto add_token = [&](common_token_value_t value) { array_elements.items.push_back(analyze_element_t(maker.token(value, type))); };
                        auto add_empty = [&](int count) { for (int k = 0; k < count; k++) { add_token(common_token_value_t::left_square); add_token(common_token_value_t::right_square); } };
                        bool make_value = true;

                        if (lengths != nullptr)
                        {
                            add_token(common_token_value_t::k_new);
                            array_elements.items.push_back(analyze_element_t(type));
                            add_token(common_token_value_t::left_square);
                            array_elements.items.push_back(analyze_element_t(lengths));
                            add_token(common_token_value_t::right_square);
                            add_empty(groups - 1);
                        }
                        else if (brace != nullptr && groups > 0)
                        {
                            add_token(common_token_value_t::k_new);
                            array_elements.items.push_back(analyze_element_t(type));
                            add_empty(groups);
                            array_elements.items.push_back(analyze_element_t(brace));
                        }
                        else if (brace != nullptr)
                        {
                            // Dim a As Integer() = {1, 2}: the element of the array type is the one of the new array.
                            ast_node_t * element_type = nullptr;
                            if (auto * array_type = dynamic_cast<array_type_name_ast_node_t *>(type->child_at(type_name_ast_node_t::__underlying__)))
                                element_type = array_type->child_at(array_type_name_ast_node_t::__element_type_name__);

                            if (element_type == nullptr)
                                return nullptr;

                            add_token(common_token_value_t::k_new);
                            array_elements.items.push_back(analyze_element_t(element_type));
                            add_empty(1);
                            array_elements.items.push_back(analyze_element_t(brace));
                        }
                        else
                            make_value = false;

                        if (make_value)
                        {
                            lang_ast_build_args_t array_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_new_array"), analyze_node_type_t::branch
                            ), array_elements);

                            ast_node_t * array = __super_t::build_ast(context, array_args);
                            if (array == nullptr)
                                return nullptr;

                            __vector_elements_t item_elements;
                            item_elements.items.push_back(analyze_element_t(name_token));
                            item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, type)));
                            item_elements.items.push_back(analyze_element_t(maker.expression(array, type)));

                            lang_ast_build_args_t bounded_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                            ), item_elements);

                            ast_node_t * bounded_node = __super_t::build_ast(context, bounded_args);
                            __field_type = nullptr;
                            return bounded_node;
                        }

                        // Dim a() As Integer: the type is the array (there is no value).
                        for (int k = 0; k < groups; k++)
                            item_type = wrap_array(item_type);

                        __vector_elements_t rest;
                        for (analyze_element_t & item : all.items)
                        {
                            if (item.type == analyze_element_type_t::token
                                    && ((common_token_value_t)item.token->value == common_token_value_t::left_bracket
                                        || (common_token_value_t)item.token->value == common_token_value_t::right_bracket))
                                continue;

                            if (item.type == analyze_element_type_t::ast_node && item.ast_node == type)
                                rest.items.push_back(analyze_element_t(item_type));
                            else
                                rest.items.push_back(item);
                        }

                        all.items = rest.items;
                    }
                }

                // Dim x As Integer: the variable starts with the default value (= default).
                {
                    analyze_node_value_t type_value = __super_t::get_node_value(
                        context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                    );
                    analyze_node_value_t new_value = __super_t::get_node_value(
                        context.compile_context.global_context, _T("vb_dim_new"), analyze_node_type_t::branch
                    );

                    bool has_type = false, has_value = false;
                    const token_t * first_token = nullptr;
                    for (analyze_element_t & item : all.items)
                    {
                        if (item.type == analyze_element_type_t::ast_node)
                        {
                            has_type = has_type || item.ast_node->value() == (element_value_t)type_value;
                            has_value = has_value || item.ast_node->value() == (element_value_t)new_value;
                        }
                        else if (item.type == analyze_element_type_t::token)
                        {
                            if (first_token == nullptr)
                                first_token = item.token;

                            has_value = has_value || item.token->value == (token_value_t)common_token_value_t::equal
                                                  || item.token->value == (token_value_t)common_token_value_t::assign;
                        }
                    }

                    if (has_type && !has_value && first_token != nullptr)
                    {
                        common_node_maker_t maker(context);
                        static const char_t default_word[] = _T("default");
                        __vector_elements_t default_elements;
                        default_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                            (token_value_t)common_token_value_t::k_default, default_word, (int32_t)7, first_token->code_unit.file
                        )));
                        lang_ast_build_args_t default_args(__super_t::get_node_value(
                            context.compile_context.global_context, _T("base_default_value"), analyze_node_type_t::branch
                        ), default_elements);
                        ast_node_t * default_node = __super_t::build_ast(context, default_args);
                        if (default_node != nullptr)
                        {
                            all.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, default_node)));
                            all.items.push_back(analyze_element_t(maker.expression(default_node, default_node)));
                        }
                    }
                }

                __dim_new_filter_t new_filter(all, context, __super_t::get_node_value(
                    context.compile_context.global_context, _T("vb_dim_new"), analyze_node_type_t::branch
                ));
                __type_filter_t filter(new_filter, __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                ));

                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                ), filter);

                ast_node_t * node = __super_t::build_ast(context, item_args);
                __field_type = filter.type();
                return node;
            }

            case vb_branch_t::vb_dim: {
                lang_ast_build_args_t dim_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_defination_st"), analyze_node_type_t::branch
                ), args.elements);

                ast_node_t * node = __super_t::build_ast(context, dim_args);
                if (node != nullptr)
                {
                    common_node_maker_t maker(context);
                    node->set_child(defination_st_ast_node_t::__type_name__, __field_type != nullptr? __field_type : __var_type(maker, node));
                    node->on_commit();
                }

                __field_type = nullptr;
                return node;
            }

            // For Each: a for each (the name after Next is not the variable of the loop).
            case vb_branch_t::vb_for_each_st: {
                __vector_elements_t elements;
                analyze_element_t * element;
                bool after_next = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if (after_next)
                            continue;

                        if (__lower_text(element->token) == _T("next"))
                        {
                            after_next = true;
                            continue;
                        }
                    }

                    elements.items.push_back(*element);
                }

                lang_ast_build_args_t each_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_for_each_st"), analyze_node_type_t::branch
                ), elements);

                ast_node_t * node = __super_t::build_ast(context, each_args);
                if (node != nullptr && node->child_at(for_each_st_ast_node_t::__type_name__) == nullptr)
                {
                    common_node_maker_t maker(context);
                    node->set_child(for_each_st_ast_node_t::__type_name__, __var_type(maker, node));
                    node->on_commit();
                }

                return node;
            }

            // For i As Integer = a To b Step s: the for of cs, with the condition i <= b (i >= b when the step is a negative number) and the increase i += s.
            case vb_branch_t::vb_for_st: {
                analyze_element_t * element;
                token_t * variable = nullptr;
                ast_node_t * type = nullptr, * init = nullptr, * limit = nullptr, * step = nullptr, * body = nullptr;
                analyze_node_value_t type_value = __super_t::get_node_value(context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch);
                bool after_next = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if (__lower_text(element->token) == _T("next"))
                            after_next = true;
                        else if (!after_next && variable == nullptr && element->token->value == (token_value_t)common_token_value_t::name)
                            variable = element->token;

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    string_t flag = __flag_of(element);
                    if (flag == _T("ini"))
                        init = element->ast_node;
                    else if (flag == _T("lim"))
                        limit = element->ast_node;
                    else if (flag == _T("step"))
                        step = element->ast_node;
                    else if (element->ast_node->value() == (element_value_t)type_value)
                        type = element->ast_node;
                    else
                        body = element->ast_node;
                }

                if (variable == nullptr || init == nullptr || limit == nullptr || body == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);
                analyze_node_value_t global_definition = __super_t::get_node_value(context.compile_context.global_context, _T("base_defination_st"), analyze_node_type_t::branch);

                // The variable: var i = a (or the type that is written).
                __vector_elements_t item_elements;
                analyze_element_t name_element(variable);
                item_elements.items.push_back(name_element);
                item_elements.items.push_back(analyze_element_t(init));

                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                ), item_elements);

                ast_node_t * item = __super_t::build_ast(context, item_args);

                __vector_elements_t definition_elements;
                definition_elements.items.push_back(analyze_element_t(type != nullptr? type : __var_type(maker, init)));
                definition_elements.items.push_back(analyze_element_t(item));

                lang_ast_build_args_t definition_args(global_definition, definition_elements);
                ast_node_t * definition = __super_t::build_ast(context, definition_args);

                // The step is a number that begins with the sign -: the loop goes down.
                bool down = false;
                if (step != nullptr && step->code_unit != nullptr && step->code_unit->length > 0)
                    down = step->code_unit->s[0] == _T('-');

                ast_node_t * condition = __operation(maker, limit, variable, nullptr,
                                                     down? common_token_value_t::greater_equal : common_token_value_t::less_equal, limit);
                ast_node_t * increase = step == nullptr
                    ? __operation(maker, init, variable, nullptr, common_token_value_t::right_increment, nullptr)
                    : __operation(maker, step, variable, nullptr, common_token_value_t::add_assign, step);

                auto * node = maker.new_node<for_st_ast_node_t>();
                node->set_child(for_st_ast_node_t::__initialize__, definition);
                node->set_child(for_st_ast_node_t::__condition__, condition);
                node->set_child(for_st_ast_node_t::__increase__, increase);
                node->set_child(for_st_ast_node_t::__body__, body);
                maker.at(node, init);
                node->on_commit();
                return node;
            }

            // Do ... Loop: a while (the test is first) or a do ... while (the test is last), Until is While of the opposite.
            case vb_branch_t::vb_do_st: {
                analyze_element_t * element;
                ast_node_t * condition = nullptr, * body = nullptr;
                bool negate = false, after_loop = false, test_first = true;
                analyze_node_value_t expression_value = __super_t::get_node_value(context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch);

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        string_t text = __lower_text(element->token);
                        if (text == _T("loop"))
                            after_loop = true;
                        else if (text == _T("until"))
                            negate = true;

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    if (element->ast_node->value() == (element_value_t)expression_value)
                    {
                        condition = element->ast_node;
                        test_first = !after_loop;
                    }
                    else
                        body = element->ast_node;
                }

                if (condition == nullptr || body == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);
                if (negate)
                    condition = __operation(maker, condition, nullptr, nullptr, common_token_value_t::logic_not, condition);

                if (test_first)
                {
                    auto * node = maker.new_node<while_st_ast_node_t>();
                    node->set_child(while_st_ast_node_t::__condition__, condition);
                    node->set_child(while_st_ast_node_t::__body__, body);
                    maker.at(node, condition);
                    node->on_commit();
                    return node;
                }

                auto * node = maker.new_node<do_while_st_ast_node_t>();
                node->set_child(do_while_st_ast_node_t::__condition__, condition);
                node->set_child(do_while_st_ast_node_t::__body__, body);
                maker.at(node, condition);
                node->on_commit();
                return node;
            }

            // The statements of a case: a break is the last one, nothing falls through to the next case.
            case vb_branch_t::vb_statements: {
                __vector_elements_t elements;
                analyze_element_t * element;
                ast_node_t * position = nullptr;

                while ((element = args.elements.next()) != nullptr)
                {
                    elements.items.push_back(*element);
                    if (position == nullptr && element->type == analyze_element_type_t::ast_node)
                        position = element->ast_node;
                }

                common_node_maker_t maker(context);
                auto * stop = maker.new_node<break_st_ast_node_t>();
                maker.at(stop, position);
                stop->on_commit();
                elements.items.push_back(analyze_element_t(__as_statement(context, stop)));

                lang_ast_build_args_t statements_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_statements"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, statements_args);
            }

            // An array type: Integer() .
            case vb_branch_t::vb_array_type: {
                __token_map_t map(args.elements, context, false, { { common_token_value_t::right_bracket, common_token_value_t::right_square } });
                lang_ast_build_args_t array_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_array_type_name"), analyze_node_type_t::branch
                ), map);

                return __super_t::build_ast(context, array_args);
            }

            // New Integer() {1, 2}: the brackets of cs are the parentheses.
            case vb_branch_t::vb_new_array: {
                __token_map_t map(args.elements, context, false, {
                    { common_token_value_t::left_bracket, common_token_value_t::left_square }, { common_token_value_t::right_bracket, common_token_value_t::right_square }
                });
                lang_ast_build_args_t array_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_new_array"), analyze_node_type_t::branch
                ), map);

                return __super_t::build_ast(context, array_args);
            }

            // Operator +(a As V, b As V) As V: operator + of cs. Widening / Narrowing Operator CType: implicit / explicit operator.
            case vb_branch_t::vb_operator:
            case vb_branch_t::vb_conversion: {
                common_node_maker_t maker(context);
                __vector_elements_t elements;
                token_t * sign = nullptr, * operator_word = nullptr;
                ast_node_t * params = nullptr;
                bool after_operator = false;

                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                    {
                        if (params == nullptr && dynamic_cast<params_ast_node_t *>(element->ast_node) != nullptr)
                            params = element->ast_node;

                        elements.items.push_back(*element);
                        continue;
                    }

                    if (element->type != analyze_element_type_t::token)
                        continue;

                    string_t text = __lower_text(&element->token->code_unit);
                    if (text == _T("widening") || text == _T("narrowing"))
                    {
                        elements.items.push_back(analyze_element_t(maker.token(
                            text == _T("widening")? common_token_value_t::k_implicit : common_token_value_t::k_explicit, nullptr
                        )));
                    }
                    else if (text == _T("operator") && operator_word == nullptr)
                    {
                        operator_word = element->token;
                        after_operator = true;
                        elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_operator, nullptr)));
                    }
                    else if (after_operator && sign == nullptr && text != _T("ctype") && text != _T("(") && params == nullptr)
                        sign = element->token;
                }

                if (params == nullptr)
                    return nullptr;

                if (sign != nullptr)
                {
                    size_t count = 0;
                    std::function<void(ast_node_t *)> collect = [&](ast_node_t * node) {
                        if (node == nullptr)
                            return;

                        if (dynamic_cast<param_ast_node_t *>(node) != nullptr)
                        {
                            count++;
                            return;
                        }

                        for (size_t k = 0, n = node->child_count(); k < n; k++)
                            collect(node->child_at(k));
                    };

                    collect(params);

                    string_t text = __lower_text(&sign->code_unit);
                    common_token_value_t value = common_token_value_t::empty;
                    if (text == _T("+"))        value = count == 1? common_token_value_t::positive : common_token_value_t::add;
                    else if (text == _T("-"))   value = count == 1? common_token_value_t::minus : common_token_value_t::sub;
                    else if (text == _T("*"))   value = common_token_value_t::mul;
                    else if (text == _T("/"))   value = common_token_value_t::div;
                    else if (text == _T("mod")) value = common_token_value_t::mod;
                    else if (text == _T("and")) value = common_token_value_t::bit_and;
                    else if (text == _T("or"))  value = common_token_value_t::bit_or;
                    else if (text == _T("xor")) value = common_token_value_t::bit_xor;
                    else if (text == _T("not")) value = common_token_value_t::bit_not;
                    else if (text == _T("="))   value = common_token_value_t::equal;
                    else if (text == _T("<>"))  value = common_token_value_t::not_equal;
                    else if (text == _T("<"))   value = common_token_value_t::less;
                    else if (text == _T(">"))   value = common_token_value_t::greater;
                    else if (text == _T("<="))  value = common_token_value_t::less_equal;
                    else if (text == _T(">="))  value = common_token_value_t::greater_equal;
                    else if (text == _T("<<"))  value = common_token_value_t::left_shift;
                    else if (text == _T(">>"))  value = common_token_value_t::right_shift;

                    if (value == common_token_value_t::empty)
                        return nullptr;

                    __vector_elements_t sign_elements;
                    sign_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                        (token_value_t)value, sign->code_unit.s, (int32_t)sign->code_unit.length, sign->code_unit.file
                    )));

                    lang_ast_build_args_t sign_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_impl_operator"), analyze_node_type_t::branch
                    ), sign_elements);

                    ast_node_t * sign_node = __super_t::build_ast(context, sign_args);
                    if (sign_node == nullptr)
                        return nullptr;

                    elements.items.push_back(analyze_element_t(sign_node));
                }

                lang_ast_build_args_t method_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_method"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, method_args);
            }

            // NameOf(x): the name as a string.
            // #1/2/2020#: System.Compiler.Languages.VisualBasic.Conversions.ParseDate("1/2/2020").
            case vb_branch_t::vb_cvalue: {
                __vector_elements_t kept;
                token_t * date_token = nullptr;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    kept.items.push_back(*element);
                    if (element->type == analyze_element_type_t::token && date_token == nullptr
                            && element->token->code_unit.length >= 3 && element->token->code_unit.s[0] == _T('#'))
                        date_token = element->token;
                }

                // <a><b/></a>: System.Text.Xml.Linq.XmlLiteral.Of(template, holes) (a hole <%= a.b %> is a name or a chain of names).
                if (date_token == nullptr)
                {
                    for (analyze_element_t & item : kept.items)
                    {
                        if (item.type == analyze_element_type_t::token && item.token->code_unit.length >= 4 && item.token->code_unit.s[0] == _T('<')
                                && (common_token_value_t)item.token->value == common_token_value_t::cvalue)
                            date_token = item.token;
                    }

                    if (date_token != nullptr)
                    {
                        common_node_maker_t maker(context);
                        const code_unit_t & unit = date_token->code_unit;
                        string_t template_text;
                        std::vector<std::pair<string_t, bool>> holes;      // the text of the hole, and whether it is in a tag
                        bool in_tag = false;
                        for (size_t k = 0; k < (size_t)unit.length; k++)
                        {
                            char_t c = unit.s[k];
                            if (c == _T('<') && k + 2 < (size_t)unit.length && unit.s[k + 1] == _T('%') && unit.s[k + 2] == _T('='))
                            {
                                size_t end = k + 3;
                                while (end + 1 < (size_t)unit.length && !(unit.s[end] == _T('%') && unit.s[end + 1] == _T('>')))
                                    end++;

                                string_t text(unit.s + k + 3, end - (k + 3));
                                holes.push_back({ text, in_tag });
                                template_text.push_back(in_tag? (char_t)0xE001 : (char_t)0xE000);
                                k = end + 1;
                                continue;
                            }

                            if (c == _T('<'))
                                in_tag = true;
                            else if (c == _T('>'))
                                in_tag = false;

                            template_text.push_back(c);
                        }

                        auto make_string = [&](const string_t & text) {
                            // The value keeps the pointer: the text must live on.
                            static thread_local std::set<string_t> kept_texts;
                            const string_t & stable = *kept_texts.insert(text).first;
                            auto * value = maker.new_node<cvalue_ast_node_t>();
                            value->set_value(cvalue_t(stable.c_str(), stable.length()));
                            value->on_commit();
                            auto * exp = maker.new_node<expression_ast_node_t>();
                            exp->append_cvalue(value);
                            exp->code_unit = context.compile_context.new_obj<code_unit_t>(unit);
                            exp->on_commit();
                            return (ast_node_t *)exp;
                        };

                        ast_node_t * first = make_string(template_text);
                        std::vector<ast_node_t *> call_args = { first };
                        for (auto & hole : holes)
                        {
                            // a.b.c: the names of the hole.
                            std::vector<string_t> names;
                            string_t part;
                            for (char_t c : hole.first)
                            {
                                if (c == _T('.')) { names.push_back(part); part.clear(); }
                                else if (c != _T(' ') && c != _T('\t')) part.push_back(c);
                            }

                            names.push_back(part);
                            static thread_local std::list<string_t> kept_names;
                            std::vector<const char_t *> rest;
                            for (size_t k = 1; k < names.size(); k++)
                            {
                                kept_names.push_back(names[k]);
                                rest.push_back(kept_names.back().c_str());
                            }

                            call_args.push_back(maker.expression(maker.member_expression(maker.to_name(names[0]), rest, first), first));
                        }

                        ast_node_t * receiver = maker.member_expression(maker.to_name(_T("System")),
                            { _T("Text"), _T("Xml"), _T("Linq"), _T("XmlLiteral") }, first);
                        ast_node_t * call = maker.call(nullptr, receiver, _T("Of"), call_args, first);
                        return maker.expression(call, first);
                    }

                    lang_ast_build_args_t cvalue_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_cvalue"), analyze_node_type_t::branch
                    ), kept);

                    return __super_t::build_ast(context, cvalue_args);
                }

                common_node_maker_t maker(context);
                auto * text = maker.new_node<cvalue_ast_node_t>();
                text->set_value(cvalue_t(date_token->code_unit.s + 1, (size_t)date_token->code_unit.length - 2));
                text->on_commit();

                auto * arg = maker.new_node<expression_ast_node_t>();
                arg->append_cvalue(text);
                arg->code_unit = context.compile_context.new_obj<code_unit_t>(date_token->code_unit);
                arg->on_commit();

                ast_node_t * receiver = maker.member_expression(maker.to_name(_T("System")),
                    { _T("Compiler"), _T("Languages"), _T("VisualBasic"), _T("Conversions") }, arg);
                ast_node_t * call = maker.call(nullptr, receiver, _T("ParseDate"), { arg }, arg);
                return maker.expression(call, arg);
            }

            case vb_branch_t::vb_nameof: {
                ast_node_t * operand = nullptr;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        operand = element->ast_node;
                }

                const code_unit_t * unit = operand == nullptr? nullptr : operand->get_code_unit();
                if (unit == nullptr || unit->length == 0)
                    return nullptr;

                // The last name of a.b.c: the text after the last point (the text of the code is kept as it is).
                size_t end = (size_t)unit->length, begin = end;
                while (begin > 0 && unit->s[begin - 1] != _T('.') && unit->s[begin - 1] != _T(' '))
                    begin--;

                common_node_maker_t maker(context);
                auto * text = maker.new_node<cvalue_ast_node_t>();
                text->set_value(cvalue_t(unit->s + begin, end - begin));
                text->on_commit();

                auto * exp = maker.new_node<expression_ast_node_t>();
                exp->append_cvalue(text);
                maker.at(exp, operand);
                exp->on_commit();
                return exp;
            }

            // Erase a: a = default.
            case vb_branch_t::vb_erase_st: {
                common_node_maker_t maker(context);
                token_t * name_token = nullptr;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token && (common_token_value_t)element->token->value == common_token_value_t::name)
                        name_token = element->token;
                }

                if (name_token == nullptr)
                    return nullptr;

                __vector_elements_t default_elements;
                static const char_t default_word[] = _T("default");
                default_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                    (token_value_t)common_token_value_t::k_default, default_word, (int32_t)7, name_token->code_unit.file
                )));
                lang_ast_build_args_t default_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_default_value"), analyze_node_type_t::branch
                ), default_elements);
                ast_node_t * default_node = __super_t::build_ast(context, default_args);
                if (default_node == nullptr)
                    return nullptr;

                return __assign_statement(context, name_token, maker.expression(default_node, default_node));
            }

            // ReDim [Preserve] a(n): a = System.Compiler.Languages.VisualBasic.Conversions.RedimArray(a, n + 1, Preserve).
            case vb_branch_t::vb_redim_st: {
                common_node_maker_t maker(context);
                token_t * name_token = nullptr;
                ast_node_t * length = nullptr;
                bool preserve = false;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if ((common_token_value_t)element->token->value == common_token_value_t::name)
                            name_token = element->token;
                        else if (__lower_text(&element->token->code_unit) == _T("preserve"))
                            preserve = true;
                    }
                    else if (element->type == analyze_element_type_t::ast_node)
                        length = element->ast_node;
                }

                if (name_token == nullptr || length == nullptr)
                    return nullptr;

                auto * flag = maker.new_node<cvalue_ast_node_t>();
                flag->set_value(cvalue_t(preserve));
                flag->on_commit();
                auto * flag_exp = maker.new_node<expression_ast_node_t>();
                flag_exp->append_cvalue(flag);
                maker.at(flag_exp, length);
                flag_exp->on_commit();

                ast_node_t * receiver = maker.member_expression(maker.to_name(_T("System")),
                    { _T("Compiler"), _T("Languages"), _T("VisualBasic"), _T("Conversions") }, length);
                ast_node_t * array = maker.expression(maker.name_expression(maker.name_of(name_token), length), length);
                ast_node_t * call = maker.call(nullptr, receiver, _T("RedimArray"), { array, length, flag_exp }, length);

                return __assign_statement(context, name_token, maker.expression(call, length));
            }

            // End: System.Environment.Exit(0).
            case vb_branch_t::vb_end_st: {
                common_node_maker_t maker(context);
                analyze_element_t * first = args.elements.next();
                const code_unit_t * where = first != nullptr && first->type == analyze_element_type_t::token
                    ? context.compile_context.new_obj<code_unit_t>(first->token->code_unit) : nullptr;
                auto * zero = maker.new_node<cvalue_ast_node_t>();
                zero->set_value(cvalue_t(0));
                zero->on_commit();
                auto * zero_exp = maker.new_node<expression_ast_node_t>();
                zero_exp->append_cvalue(zero);
                zero_exp->code_unit = where;
                zero_exp->on_commit();

                ast_node_t * receiver = maker.member_expression(maker.to_name(_T("System")), { _T("Environment") }, zero_exp);
                ast_node_t * call = maker.call(nullptr, receiver, _T("Exit"), { zero_exp }, zero_exp);
                return __expression_statement(context, maker.expression(call, zero_exp));
            }

            // Using a As New T(), b As T = x ... End Using: using (var a = new T()) using (T b = x) { ... }
            case vb_branch_t::vb_using_st: {
                common_node_maker_t maker(context);
                analyze_node_value_t new_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("vb_dim_new"), analyze_node_type_t::branch
                );
                analyze_node_value_t type_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                );

                struct item_t { token_t * name = nullptr; ast_node_t * type = nullptr, * value = nullptr, * created = nullptr; };
                std::vector<item_t> items;
                ast_node_t * block = nullptr;

                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if ((common_token_value_t)element->token->value == common_token_value_t::name)
                        {
                            items.push_back(item_t());
                            items.back().name = element->token;
                        }

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node || items.empty())
                        continue;

                    item_t & item = items.back();
                    if (dynamic_cast<new_ast_node_t *>(element->ast_node) != nullptr)
                    {
                        item.value = maker.expression(element->ast_node, element->ast_node);
                        item.created = element->ast_node;
                    }
                    else if (item.type == nullptr && item.value == nullptr && element->ast_node->value() == (element_value_t)type_value)
                        item.type = element->ast_node;
                    else if (item.value == nullptr && item.type != nullptr)
                        item.value = element->ast_node;
                    else
                        block = element->ast_node;
                }

                if (block == nullptr)
                    return nullptr;

                ast_node_t * inner = block;
                for (size_t k = items.size(); k > 0; k--)
                {
                    item_t & item = items[k - 1];
                    if (item.name == nullptr || item.value == nullptr)
                        return nullptr;

                    __vector_elements_t elements;
                    elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_using, item.value)));
                    elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_bracket, item.value)));
                    ast_node_t * created_type = item.created == nullptr? nullptr : item.created->child_at(new_ast_node_t::__type_name__);
                    elements.items.push_back(analyze_element_t(item.type != nullptr? item.type : (created_type != nullptr? created_type : __var_type(maker, item.value))));
                    elements.items.push_back(analyze_element_t(item.name));
                    elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, item.value)));
                    elements.items.push_back(analyze_element_t(item.value));
                    elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_bracket, item.value)));
                    elements.items.push_back(analyze_element_t(inner));

                    lang_ast_build_args_t using_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_using_st"), analyze_node_type_t::branch
                    ), elements);

                    ast_node_t * node = __super_t::build_ast(context, using_args);
                    if (node == nullptr)
                        return nullptr;

                    inner = __as_statement(context, node);
                }

                return inner;
            }

            // Delegate Function Op(a As Integer) As Integer: typedef Op = System.Delegate<Int32, Int32>; Delegate Sub: System.Action<types>.
            case vb_branch_t::vb_delegate: {
                common_node_maker_t maker(context);
                __vector_elements_t elements;
                token_t * name_token = nullptr;
                ast_node_t * params = nullptr, * ret = nullptr;
                bool is_function = false;
                analyze_node_value_t type_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                );

                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if ((common_token_value_t)element->token->value == common_token_value_t::name && name_token == nullptr)
                            name_token = element->token;
                        else if (__lower_text(&element->token->code_unit) == _T("function"))
                            is_function = true;

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    if (element->ast_node->value() == (element_value_t)type_value)
                        ret = element->ast_node;
                    else if (dynamic_cast<params_ast_node_t *>(element->ast_node) != nullptr)
                        params = element->ast_node;
                    else
                        elements.items.push_back(*element);
                }

                if (name_token == nullptr)
                    return nullptr;

                std::vector<ast_node_t *> types = __param_types(params);
                if (is_function && ret != nullptr)
                    types.insert(types.begin(), ret);

                ast_node_t * type = __system_type(context, is_function && ret != nullptr? _T("Delegate") : _T("Action"), types, params, name_token->code_unit.file);
                if (type == nullptr)
                    return nullptr;

                elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_typedef, type)));
                elements.items.push_back(analyze_element_t(name_token));
                elements.items.push_back(analyze_element_t(type));

                lang_ast_build_args_t type_def_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_type_def"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, type_def_args);
            }

            // Declare Function F Lib "x" Alias "y" (params) As T: [DllImport("x", EntryPoint = "y")] public static extern T F(params).
            case vb_branch_t::vb_declare: {
                common_node_maker_t maker(context);
                token_t * name_token = nullptr;
                ast_node_t * params = nullptr, * ret = nullptr, * attributes = nullptr, * decorate_node = nullptr;
                std::vector<ast_node_t *> strings;
                analyze_element_t ret_element;
                analyze_node_value_t type_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                );

                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if ((common_token_value_t)element->token->value == common_token_value_t::name && name_token == nullptr)
                            name_token = element->token;

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    if (element->ast_node->value() == (element_value_t)type_value || (name_token == nullptr && strings.empty() && dynamic_cast<params_ast_node_t *>(element->ast_node) == nullptr && dynamic_cast<attributes_ast_node_t *>(element->ast_node) == nullptr && dynamic_cast<decorate_ast_node_t *>(element->ast_node) == nullptr))
                    {
                        ret = element->ast_node;
                        ret_element = *element;
                    }
                    else if (dynamic_cast<params_ast_node_t *>(element->ast_node) != nullptr)
                        params = element->ast_node;
                    else if (dynamic_cast<attributes_ast_node_t *>(element->ast_node) != nullptr)
                        attributes = element->ast_node;
                    else if (dynamic_cast<decorate_ast_node_t *>(element->ast_node) != nullptr)
                        decorate_node = element->ast_node;
                    else
                        strings.push_back(element->ast_node);
                }

                if (name_token == nullptr || strings.empty())
                    return nullptr;

                ast_node_t * position = strings[0];
                auto build = [&](const char_t * rule, __vector_elements_t & elements) {
                    lang_ast_build_args_t build_args(__super_t::get_node_value(
                        context.compile_context.global_context, rule, analyze_node_type_t::branch
                    ), elements);

                    return __super_t::build_ast(context, build_args);
                };

                // The arguments of the attribute: the library, and EntryPoint = alias.
                __vector_elements_t argument_elements;
                {
                    __vector_elements_t one;
                    one.items.push_back(analyze_element_t(strings[0]));
                    argument_elements.items.push_back(analyze_element_t(build(_T("base_argument"), one)));
                }

                if (strings.size() > 1)
                {
                    auto * named = maker.new_node<argument_ast_node_t>();
                    named->set_child(argument_ast_node_t::__expression__, strings[1]);
                    maker.at(named, strings[1]);
                    named->on_commit();
                    named->set_named_value(maker.to_name(_T("EntryPoint")), _M(expression_ast_t *, strings[1])->to_eobject());
                    argument_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::comma, position)));
                    argument_elements.items.push_back(analyze_element_t(named));
                }

                ast_node_t * arguments = build(_T("base_arguments"), argument_elements);
                ast_node_t * attribute_type = __system_type(context, _T("Runtime.InteropServices.DllImportAttribute"), { }, position, name_token->code_unit.file);
                if (arguments == nullptr || attribute_type == nullptr)
                    return nullptr;

                __vector_elements_t item_elements;
                item_elements.items.push_back(analyze_element_t(attribute_type));
                item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_bracket, position)));
                item_elements.items.push_back(analyze_element_t(arguments));
                item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_bracket, position)));
                ast_node_t * item = build(_T("base_impl_attribute_group.__item"), item_elements);

                __vector_elements_t group_elements;
                group_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_square, position)));
                group_elements.items.push_back(analyze_element_t(item));
                group_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_square, position)));
                ast_node_t * group = build(_T("base_impl_attribute_group"), group_elements);

                __vector_elements_t decorate_elements;
                decorate_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_public, position)));
                decorate_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_static, position)));
                decorate_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_extern, position)));
                ast_node_t * decorate = build(_T("base_decorate"), decorate_elements);

                if (item == nullptr || group == nullptr || decorate == nullptr)
                    return nullptr;

                __vector_elements_t attribute_elements;
                attribute_elements.items.push_back(analyze_element_t(group));
                ast_node_t * attribute_list = build(_T("base_attributes"), attribute_elements);

                __vector_elements_t method_elements;
                if (attribute_list != nullptr)
                    method_elements.items.push_back(analyze_element_t(attribute_list));

                method_elements.items.push_back(analyze_element_t(decorate));
                if (ret != nullptr)
                    method_elements.items.push_back(ret_element);
                method_elements.items.push_back(analyze_element_t(name_token));
                if (params != nullptr)
                    method_elements.items.push_back(analyze_element_t(params));

                method_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, position)));
                ast_node_t * method = build(_T("base_method"), method_elements);
                if (method == nullptr)
                    return nullptr;

                (void)attributes; (void)decorate_node;
                return method;
            }

            // Event X(a As T, b As U): event Action<T, U> X; Event E As Handler: event Handler E; Custom Event: the accessors are the ones that it has.
            case vb_branch_t::vb_event: {
                common_node_maker_t maker(context);
                __vector_elements_t kept;
                ast_node_t * params = nullptr, * ret = nullptr, * first = nullptr;
                token_t * name_token = nullptr;
                analyze_node_value_t type_value = __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                );

                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        common_token_value_t value = (common_token_value_t)element->token->value;
                        if (value == common_token_value_t::name && name_token == nullptr)
                            name_token = element->token;

                        // Custom, As, the brackets and the ends of the lines are words of vb: the builder of cs has the name and the types.
                        if (value == common_token_value_t::name || value == common_token_value_t::k_event)
                            kept.items.push_back(*element);

                        continue;
                    }

                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    if (first == nullptr)
                        first = element->ast_node;

                    if (element->ast_node->value() == (element_value_t)type_value)
                        ret = element->ast_node;
                    else if (dynamic_cast<params_ast_node_t *>(element->ast_node) != nullptr)
                        params = element->ast_node;
                    else
                        kept.items.push_back(*element);
                }

                if (name_token == nullptr)
                    return nullptr;

                // The type of the event: the one that is written, or Action of the types of the parameters.
                if (ret == nullptr)
                {
                    // The place of the type: the parameters, or the name of the event when it has none.
                    ast_node_t * place = params;
                    if (place == nullptr)
                    {
                        auto * name_place = maker.new_node<expression_ast_node_t>();
                        name_place->code_unit = context.compile_context.new_obj<code_unit_t>(name_token->code_unit);
                        name_place->on_commit();
                        place = name_place;
                    }

                    ret = __system_type(context, _T("Action"), __param_types(params), place, name_token->code_unit.file);
                }

                // attributes, the modifiers, event, the type, the name, the accessors (or the end).
                __vector_elements_t ordered;
                bool has_accessors = false;
                for (analyze_element_t & item : kept.items)
                {
                    if (item.type == analyze_element_type_t::ast_node && dynamic_cast<impl_fake_method_ast_node_t *>(item.ast_node) != nullptr)
                        has_accessors = true;
                }

                for (analyze_element_t & item : kept.items)
                {
                    if (item.type == analyze_element_type_t::ast_node && dynamic_cast<impl_fake_method_ast_node_t *>(item.ast_node) == nullptr)
                        ordered.items.push_back(item);
                }

                ordered.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_event, ret)));
                ordered.items.push_back(analyze_element_t(name_token));
                for (analyze_element_t & item : kept.items)
                {
                    if (item.type == analyze_element_type_t::ast_node && dynamic_cast<impl_fake_method_ast_node_t *>(item.ast_node) != nullptr)
                        ordered.items.push_back(item);
                }

                if (!has_accessors)
                    ordered.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, ret)));

                lang_ast_build_args_t event_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_event"), analyze_node_type_t::branch
                ), ordered);

                ast_node_t * event_node = __super_t::build_ast(context, event_args);
                if (event_node == nullptr)
                    return nullptr;

                // The type is told by the label of the rule (ret), which the types that are made here have not: it is set here.
                event_node->set_child(event_ast_node_t::__type_name__, ret);
                event_node->on_commit();
                return event_node;
            }

            // RaiseEvent X(args): X?.Invoke(args).
            case vb_branch_t::vb_raise_st: {
                common_node_maker_t maker(context);
                token_t * name_token = nullptr;
                ast_node_t * arguments = nullptr;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token && name_token == nullptr
                            && (common_token_value_t)element->token->value == common_token_value_t::name)
                        name_token = element->token;
                    else if (element->type == analyze_element_type_t::ast_node)
                        arguments = element->ast_node;
                }

                if (name_token == nullptr)
                    return nullptr;

                if (arguments == nullptr)
                {
                    arguments = maker.new_node<arguments_ast_node_t>();
                    arguments->code_unit = context.compile_context.new_obj<code_unit_t>(name_token->code_unit);
                    arguments->on_commit();
                }

                auto * invoke_name = maker.new_node<impl_function_name_expression_ast_node_t>();
                invoke_name->append_name(maker.to_name(_T("Invoke")), name_token);
                invoke_name->on_commit();

                auto * function = maker.new_node<function_ast_node_t>();
                function->set_child(function_ast_node_t::__namex__, invoke_name);
                function->set_child(function_ast_node_t::__arguments__, arguments);
                function->on_commit();

                auto * single = maker.new_node<common_single_node_t>();
                single->append_name(maker.name_of(name_token), name_token);
                single->append_token(maker.token(common_token_value_t::null_conditional, arguments));
                single->append_expression(function);
                single->on_commit();

                __vector_elements_t statement_elements;
                statement_elements.items.push_back(analyze_element_t(maker.expression(single, arguments)));
                statement_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, arguments)));

                lang_ast_build_args_t statement_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_expression_st"), analyze_node_type_t::branch
                ), statement_elements);

                ast_node_t * statement = __super_t::build_ast(context, statement_args);
                return statement == nullptr? nullptr : __as_statement(context, statement);
            }

            // AddHandler c.E, handler: c.E += handler. RemoveHandler: -=.
            case vb_branch_t::vb_handler_st: {
                common_node_maker_t maker(context);
                bool removing = false;
                std::vector<ast_node_t *> nodes;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                        removing = removing || (common_token_value_t)element->token->value == common_token_value_t::k_remove;
                    else if (element->type == analyze_element_type_t::ast_node)
                        nodes.push_back(element->ast_node);
                }

                if (nodes.size() != 2)
                    return nullptr;

                __vector_elements_t expression_elements;
                expression_elements.items.push_back(analyze_element_t(nodes[0]));
                expression_elements.items.push_back(analyze_element_t(maker.token(
                    removing? common_token_value_t::sub_assign : common_token_value_t::add_assign, nodes[0]
                )));
                expression_elements.items.push_back(analyze_element_t(nodes[1]));

                lang_ast_build_args_t expression_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch
                ), expression_elements);

                __vector_elements_t statement_elements;
                statement_elements.items.push_back(analyze_element_t(__super_t::build_ast(context, expression_args)));
                statement_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, nodes[0])));

                lang_ast_build_args_t statement_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_expression_st"), analyze_node_type_t::branch
                ), statement_elements);

                ast_node_t * statement = __super_t::build_ast(context, statement_args);
                return statement == nullptr? nullptr : __as_statement(context, statement);
            }

            // {1, 2} after the = of a declaration of an array.
            case vb_branch_t::vb_dim_brace: {
                analyze_element_t * element = args.elements.next();
                if (element == nullptr || element->type != analyze_element_type_t::ast_node)
                    return nullptr;

                __brace_initializer = element->ast_node;
                return element->ast_node;
            }

            // Select Case True: the value of the Select is remembered for the labels.
            case vb_branch_t::vb_select_value: {
                analyze_element_t * element = args.elements.next();
                if (element == nullptr || element->type != analyze_element_type_t::ast_node)
                    return nullptr;

                const code_unit_t * unit = element->ast_node->get_code_unit();
                __select_true.push_back(unit != nullptr && __lower_text(unit) == _T("true"));
                return element->ast_node;
            }

            // A label: a condition when the value is True (it is compared with True), a value otherwise.
            case vb_branch_t::vb_case_expression: {
                analyze_element_t * element = args.elements.next();
                if (element == nullptr || element->type != analyze_element_type_t::ast_node)
                    return nullptr;

                if (__select_true.empty() || !__select_true.back())
                    return element->ast_node;

                common_node_maker_t maker(context);
                static int condition_counter = 0;
                auto * node = maker.new_node<__case_node_t>();
                auto * pattern = context.compile_context.new_obj<__case_pattern_t>(maker.to_name(_F(_T("__cond_%1%"), ++condition_counter)));
                node->expression = pattern;
                pattern->op = operator_t::equal;
                pattern->low = _M(expression_ast_t *, element->ast_node)->to_eobject();
                node->append_expression(element->ast_node);
                maker.at(node, element->ast_node);
                return node;
            }

            case vb_branch_t::vb_switch_st: {
                if (!__select_true.empty())
                    __select_true.pop_back();

                return __forward_as_statement(context, args, _T("base_switch_st"));
            }

            // Case 1 To 5, Case Is > 5.
            case vb_branch_t::vb_case_range:
            case vb_branch_t::vb_case_relation: {
                common_node_maker_t maker(context);
                static int counter = 0;

                auto * node = maker.new_node<__case_node_t>();
                auto * pattern = context.compile_context.new_obj<__case_pattern_t>(maker.to_name(_F(_T("__case_%1%"), ++counter)));
                node->expression = pattern;

                std::vector<ast_node_t *> nodes;
                token_t * last = nullptr;       // The sign of the comparison is the last token (the one before it is Is).
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        nodes.push_back(element->ast_node);
                    else if (element->type == analyze_element_type_t::token)
                        last = element->token;
                }

                if (nodes.size() == 1 && last != nullptr)
                {
                    switch ((__cs_token_t)last->value)
                    {
                        case __cs_token_t::equal:           pattern->op = operator_t::equal; break;
                        case __cs_token_t::not_equal:       pattern->op = operator_t::not_equal; break;
                        case __cs_token_t::greater:
                        case __cs_token_t::right_angle:     pattern->op = operator_t::greater; break;
                        case __cs_token_t::greater_equal:   pattern->op = operator_t::greater_equal; break;
                        case __cs_token_t::less:
                        case __cs_token_t::left_angle:      pattern->op = operator_t::less; break;
                        case __cs_token_t::less_equal:      pattern->op = operator_t::less_equal; break;
                        default: break;
                    }
                }

                if (nodes.empty() || (pattern->op == operator_t::__unknown__ && nodes.size() < 2))
                    return nullptr;

                pattern->low = _M(expression_ast_t *, nodes[0])->to_eobject();
                node->append_expression(nodes[0]);

                if (nodes.size() > 1)
                {
                    pattern->high = _M(expression_ast_t *, nodes[1])->to_eobject();
                    node->append_expression(nodes[1]);
                }

                maker.at(node, nodes[0]);
                return node;
            }

            // New Integer(9) {}: the lengths are the bounds + 1, and there is no initializer.
            case vb_branch_t::vb_new_sized_array: {
                __token_map_t map(args.elements, context, false, {
                    { common_token_value_t::left_bracket, common_token_value_t::left_square }, { common_token_value_t::right_bracket, common_token_value_t::right_square }
                });

                // The braces `{ }` are not the ones of an initializer: the elements stop before them.
                __vector_elements_t kept;
                analyze_element_t * element;
                while ((element = map.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token
                            && (element->token->value == (token_value_t)common_token_value_t::left_brace
                                || element->token->value == (token_value_t)common_token_value_t::right_brace))
                        continue;

                    kept.items.push_back(*element);
                }

                lang_ast_build_args_t array_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_new_array"), analyze_node_type_t::branch
                ), kept);

                return __super_t::build_ast(context, array_args);
            }

            // The upper bound of a dimension: the length is bound + 1.
            case vb_branch_t::vb_array_bound: {
                analyze_element_t * element = args.elements.next();
                if (element == nullptr || element->type != analyze_element_type_t::ast_node)
                    return nullptr;

                common_node_maker_t maker(context);
                auto * one = maker.new_node<cvalue_ast_node_t>();
                one->set_value(cvalue_t(1));
                one->on_commit();

                auto * one_exp = maker.new_node<expression_ast_node_t>();
                one_exp->append_cvalue(one);
                maker.at(one_exp, element->ast_node);
                one_exp->on_commit();

                return __operation(maker, element->ast_node, nullptr, element->ast_node, common_token_value_t::add, one_exp);
            }

            case vb_branch_t::vb_array_lengths:
            case vb_branch_t::vb_array_lengths_empty: {
                lang_ast_build_args_t lengths_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_array_lengths"), analyze_node_type_t::branch
                ), args.elements);

                return __super_t::build_ast(context, lengths_args);
            }

            // The expressions of the casts, the tests of the type, If(a, b, c), AddressOf: an expression of the operands and the tokens of cs.
            case vb_branch_t::vb_try_cast:
            case vb_branch_t::vb_typeof_is:
            case vb_branch_t::vb_if_expression:
            case vb_branch_t::vb_address_of: {
                vb_branch_t kind = (vb_branch_t)__branches.code(args.node_value);
                std::vector<ast_node_t *> nodes;
                bool is_not = false;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        nodes.push_back(element->ast_node);
                    else if (element->type == analyze_element_type_t::token && __lower_text(element->token) == _T("isnot"))
                        is_not = true;
                }

                if (nodes.empty())
                    return nullptr;

                common_node_maker_t maker(context);
                ast_node_t * position = nodes[0];
                __vector_elements_t elements;
                auto add_token = [&](common_token_value_t value) { elements.items.push_back(analyze_element_t(maker.token(value, position))); };
                auto add_node = [&](ast_node_t * node) { elements.items.push_back(analyze_element_t(node)); };
                analyze_node_value_t expression_value = __super_t::get_node_value(context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch);

                // The type of a test: the node that cs makes of a type name.
                auto type_test = [&](ast_node_t * type_name) -> ast_node_t * {
                    __vector_elements_t one;
                    one.items.push_back(analyze_element_t(type_name));
                    lang_ast_build_args_t test_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_type_name_exp"), analyze_node_type_t::branch
                    ), one);
                    return __super_t::build_ast(context, test_args);
                };

                switch (kind)
                {
                    case vb_branch_t::vb_try_cast:
                        if (nodes.size() < 2)
                            return nullptr;

                        add_node(nodes[0]);
                        add_token(common_token_value_t::k_as);
                        add_node(type_test(nodes[1]));
                        break;

                    case vb_branch_t::vb_typeof_is: {
                        if (nodes.size() < 2)
                            return nullptr;

                        __vector_elements_t test;
                        test.items.push_back(analyze_element_t(nodes[0]));
                        test.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_is, position)));
                        test.items.push_back(analyze_element_t(type_test(nodes[1])));

                        lang_ast_build_args_t test_args(expression_value, test);
                        ast_node_t * test_node = __super_t::build_ast(context, test_args);
                        if (!is_not)
                            return test_node;

                        add_token(common_token_value_t::logic_not);
                        add_node(test_node);
                    }   break;

                    case vb_branch_t::vb_if_expression:
                        if (nodes.size() == 3)
                        {
                            add_node(nodes[0]);
                            add_token(common_token_value_t::question_mark);
                            add_node(nodes[1]);
                            add_token(common_token_value_t::question_colon);
                            add_node(nodes[2]);
                        }
                        else if (nodes.size() == 2)
                        {
                            add_node(nodes[0]);
                            add_token(common_token_value_t::null_coalescing);
                            add_node(nodes[1]);
                        }
                        else
                            return nullptr;
                        break;

                    default:        // AddressOf f: f.
                        add_node(nodes[0]);
                        break;
                }

                lang_ast_build_args_t expression_args(expression_value, elements);
                return __super_t::build_ast(context, expression_args);
            }

            // A type in a pattern: the node that cs makes of a type name.
            case vb_branch_t::vb_type_pattern: {
                lang_ast_build_args_t test_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_type_name_exp"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, test_args);
            }

            // Is and a pattern (the patterns of the language patterns): the node keeps them for the expression.
            case vb_branch_t::vb_is_pattern: {
                auto * node = context.compile_context.new_obj<__is_pattern_node_t>(context, (ast_value_t)args.node_value);
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token && node->is == nullptr)
                        node->is = element->token;
                    else if (element->type == analyze_element_type_t::ast_node)
                        node->pattern = element->ast_node;
                }

                return node->is == nullptr || node->pattern == nullptr? nullptr : node;
            }

            // Imports: the using of april.
            // A parameter: ParamArray rest() As Integer is `params Integer[] rest` (the brackets after the name make the type an array).
            case vb_branch_t::vb_param: {
                __vector_elements_t all;
                analyze_element_t * element;
                bool is_array = false;
                token_t * left = nullptr, * right = nullptr;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        common_token_value_t value = (common_token_value_t)element->token->value;
                        if (value == common_token_value_t::left_bracket || value == common_token_value_t::right_bracket)
                        {
                            is_array = true;
                            (value == common_token_value_t::left_bracket? left : right) = element->token;
                            continue;
                        }
                    }

                    all.items.push_back(*element);
                }

                if (is_array)
                {
                    analyze_node_value_t type_value = __super_t::get_node_value(
                        context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                    );

                    common_node_maker_t maker(context);
                    for (analyze_element_t & item : all.items)
                    {
                        if (item.type != analyze_element_type_t::ast_node || item.ast_node->value() != (element_value_t)type_value)
                            continue;

                        // The array of the type (one dimension), wrapped as the type name of the public rule: the builder of cs wants that node. The
                        // element keeps its tag and the node it matched.
                        auto * array = maker.new_node<array_type_name_ast_node_t>();
                        maker.at(array, item.ast_node);
                        array->set_child(array_type_name_ast_node_t::__element_type_name__, item.ast_node);
                        array->append_child(array_type_name_ast_node_t::__dimensions__, nullptr);
                        array->on_commit();

                        auto * wrapper = maker.new_node<type_name_ast_node_t>();
                        maker.at(wrapper, item.ast_node);
                        wrapper->set_child(type_name_ast_node_t::__underlying__, array);
                        wrapper->on_commit();

                        item.ast_node = wrapper;
                        break;
                    }
                }

                lang_ast_build_args_t param_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_param"), analyze_node_type_t::branch
                ), all);

                return __super_t::build_ast(context, param_args);
            }

            case vb_branch_t::vb_imports: {
                lang_ast_build_args_t using_args((analyze_node_value_t)common_branch_value_t::using_, args.elements);
                return lang_april::build_april_ast(context, using_args);
            }

            // A property: ReadOnly is the one that has no Set (the readonly of cs is the one of a field).
            // Get / Set accessors: Set(v As Integer) names the value that cs calls `value` (var v = value; is the first statement).
            case vb_branch_t::vb_event_accessor:
            case vb_branch_t::vb_fake_method: {
                __vector_elements_t kept;
                token_t * value_name = nullptr;
                bool in_parens = false, raise = false;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        common_token_value_t value = (common_token_value_t)element->token->value;
                        raise = raise || value == common_token_value_t::k_raise;
                        if (value == common_token_value_t::left_bracket && !raise) { in_parens = true; continue; }
                        if (value == common_token_value_t::right_bracket && !raise) { in_parens = false; continue; }
                        if (in_parens)
                        {
                            if (value == common_token_value_t::name)
                                value_name = element->token;

                            continue;
                        }
                    }
                    else if (in_parens)
                        continue;

                    kept.items.push_back(*element);
                }

                if (value_name != nullptr && __lower_text(&value_name->code_unit) != _T("value"))
                {
                    for (analyze_element_t & item : kept.items)
                    {
                        auto * body = item.type == analyze_element_type_t::ast_node? dynamic_cast<method_body_ast_node_t *>(item.ast_node) : nullptr;
                        auto * list = body == nullptr? nullptr : dynamic_cast<multipy_ast_node_t *>(body->child_at(method_body_ast_node_t::__statements__));
                        if (list == nullptr)
                            continue;

                        common_node_maker_t maker(context);
                        __vector_elements_t item_elements;
                        item_elements.items.push_back(analyze_element_t(value_name));
                        item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, body)));
                        item_elements.items.push_back(analyze_element_t(maker.expression(
                            maker.name_expression(maker.to_name(_T("value")), body), body
                        )));

                        lang_ast_build_args_t item_args(__super_t::get_node_value(
                            context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                        ), item_elements);
                        ast_node_t * define_item = __super_t::build_ast(context, item_args);

                        __vector_elements_t define_elements;
                        define_elements.items.push_back(analyze_element_t(define_item));
                        lang_ast_build_args_t define_args(__super_t::get_node_value(
                            context.compile_context.global_context, _T("base_defination_st"), analyze_node_type_t::branch
                        ), define_elements);
                        ast_node_t * define = __super_t::build_ast(context, define_args);
                        if (define_item == nullptr || define == nullptr)
                            break;

                        define->set_child(defination_st_ast_node_t::__type_name__, __var_type(maker, body));
                        define->on_commit();

                        size_t count = list->child_count();
                        ast_node_t * first = __as_statement(context, define);
                        if (count == 0)
                            list->append(first);
                        else
                        {
                            list->append(list->child_at(count - 1));
                            for (size_t k = count; k >= 1; k--)
                                list->set_child(k, list->child_at(k - 1));

                            list->set_child(0, first);
                        }

                        body->statements.eobjects.clear();
                        body->on_commit();
                        break;
                    }
                }

                lang_ast_build_args_t method_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_impl_fake_method"), analyze_node_type_t::branch
                ), kept);

                return __super_t::build_ast(context, method_args);
            }

            case vb_branch_t::vb_property: {
                // A property that has parameters is the indexer of the type: Item(i As Integer) is this[int i].
                __vector_elements_t property_elements;
                bool indexer = false, is_default = false, has_set = false;
                {
                    analyze_element_t * element;
                    while ((element = args.elements.next()) != nullptr)
                    {
                        if (element->type == analyze_element_type_t::token && __lower_text(&element->token->code_unit) == _T("default"))
                        {
                            is_default = true;
                            continue;
                        }

                        if (auto * fake = element->type == analyze_element_type_t::ast_node? dynamic_cast<impl_fake_method_ast_node_t *>(element->ast_node) : nullptr)
                            has_set = has_set || fake->token_value == common_token_value_t::k_set;

                        property_elements.items.push_back(*element);
                        indexer = indexer || (element->type == analyze_element_type_t::token
                                              && element->token->value == (token_value_t)common_token_value_t::left_bracket);
                    }
                }

                // A property that has parameters and is not Default, and has only Get: the method that has its name (a.Twice(3)).
                if (indexer && !is_default && !has_set)
                {
                    common_node_maker_t maker(context);
                    __vector_elements_t method_elements;
                    ast_node_t * body = nullptr, * place = nullptr;
                    bool name_seen = false;

                    for (analyze_element_t & item : property_elements.items)
                    {
                        if (item.type == analyze_element_type_t::token)
                        {
                            if (!name_seen && item.token->value == (token_value_t)common_token_value_t::name)
                            {
                                name_seen = true;
                                method_elements.items.push_back(item);
                            }

                            continue;
                        }

                        if (item.type != analyze_element_type_t::ast_node)
                            continue;

                        if (auto * fake = dynamic_cast<impl_fake_method_ast_node_t *>(item.ast_node))
                        {
                            body = fake->child_at(method_ast_node_t::__body__);
                            continue;
                        }

                        if (place == nullptr)
                            place = item.ast_node;

                        method_elements.items.push_back(item);
                    }

                    if (name_seen && body != nullptr)
                    {
                        method_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, place)));
                        lang_ast_build_args_t method_args(__super_t::get_node_value(
                            context.compile_context.global_context, _T("base_method"), analyze_node_type_t::branch
                        ), method_elements);

                        if (auto * method = dynamic_cast<method_ast_node_t *>(__super_t::build_ast(context, method_args)))
                        {
                            auto * method_decorate = dynamic_cast<decorate_ast_node_t *>(method->child_at(method_ast_node_t::__decorate__));
                            if (method_decorate != nullptr && method_decorate->is_readonly)
                                method_decorate->is_readonly = false, method_decorate->on_commit();

                            method->set_child(method_ast_node_t::__body__, body);
                            method->on_commit();
                            return method;
                        }
                    }
                }

                __token_map_t indexer_map(property_elements, context, false, {
                    { common_token_value_t::name, common_token_value_t::k_this },
                    { common_token_value_t::left_bracket, common_token_value_t::left_square },
                    { common_token_value_t::right_bracket, common_token_value_t::right_square }
                });
                __token_map_t no_map(property_elements, context, false, { });

                lang_ast_build_args_t property_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_property"), analyze_node_type_t::branch
                ), indexer? (ast_build_elements_t &)indexer_map : (ast_build_elements_t &)no_map);

                ast_node_t * node = __super_t::build_ast(context, property_args);
                if (node != nullptr)
                {
                    auto * decorate = dynamic_cast<decorate_ast_node_t *>(node->child_at(property_ast_node_t::__decorate__));
                    if (decorate != nullptr && decorate->is_readonly)
                    {
                        decorate->is_readonly = false;
                        decorate->on_commit();
                        node->on_commit();
                    }
                }

                return node;
            }

            // With x ... End With: { var __with = x; the statements } (the members that begin with a dot are the ones of __with).
            case vb_branch_t::vb_with_st: {
                ast_node_t * value = nullptr, * block = nullptr;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type != analyze_element_type_t::ast_node)
                        continue;

                    if (value == nullptr)
                        value = element->ast_node;
                    else if (block == nullptr)
                        block = element->ast_node;
                }

                if (value == nullptr || block == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);

                // var __with = x; (the item and the statement are built by the builders of cs: a token has the name that the item declares)
                static const char_t with_name[] = _T("__with");
                __vector_elements_t item_elements;
                item_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                    (token_value_t)common_token_value_t::name, with_name, (int32_t)6,
                    value->get_code_unit() == nullptr? (const code_file_t *)nullptr : value->get_code_unit()->file
                )));
                item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, value)));
                item_elements.items.push_back(analyze_element_t(value));

                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                ), item_elements);
                ast_node_t * item = __super_t::build_ast(context, item_args);
                if (item == nullptr)
                    return nullptr;

                __vector_elements_t define_elements;
                define_elements.items.push_back(analyze_element_t(item));

                lang_ast_build_args_t define_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_defination_st"), analyze_node_type_t::branch
                ), define_elements);
                ast_node_t * define = __super_t::build_ast(context, define_args);
                if (define == nullptr)
                    return nullptr;

                define->set_child(defination_st_ast_node_t::__type_name__, __var_type(maker, value));
                define->on_commit();

                __vector_elements_t statements;
                statements.items.push_back(analyze_element_t(__as_statement(context, define)));
                statements.items.push_back(analyze_element_t(block));

                lang_ast_build_args_t group_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_statement_group_st"), analyze_node_type_t::branch
                ), statements);

                ast_node_t * group = __super_t::build_ast(context, group_args);
                return group == nullptr? nullptr : __as_statement(context, group);
            }

            // .Name inside With: __with.Name (the tokens of a chain: the name of the variable that With declares, the dot, the name).
            case vb_branch_t::vb_with_dot: {
                static const char_t with_name[] = _T("__with");
                __vector_elements_t chain;
                analyze_element_t * element;
                bool first = true;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (first && element->type == analyze_element_type_t::token)
                    {
                        const token_t * dot = element->token;
                        chain.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                            (token_value_t)common_token_value_t::name, with_name, (int32_t)6, dot->code_unit.file
                        )));
                        first = false;
                    }

                    chain.items.push_back(*element);
                }

                lang_ast_build_args_t chain_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_impl_single_expression"), analyze_node_type_t::branch
                ), chain);

                return __super_t::build_ast(context, chain_args);
            }

            // A generic parameter: Of T As IComparable . The parameter is the one of cs, the constraint is the one that where makes (kept for the declaration).
            case vb_branch_t::vb_generic_param: {
                __vector_elements_t name_only, constraint;
                analyze_element_t * element;
                bool name_seen = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        common_token_value_t value = (common_token_value_t)element->token->value;
                        if (!name_seen && value == common_token_value_t::name)
                        {
                            name_only.items.push_back(*element);
                            constraint.items.push_back(*element);
                            name_seen = true;
                        }
                        else if (!name_seen && (value == common_token_value_t::k_in || value == common_token_value_t::k_out))
                            name_only.items.push_back(*element);
                        else if (value == common_token_value_t::k_class || value == common_token_value_t::k_struct || value == common_token_value_t::k_new)
                            constraint.items.push_back(*element);

                        continue;
                    }

                    constraint.items.push_back(*element);
                }

                lang_ast_build_args_t param_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_generic_param"), analyze_node_type_t::branch
                ), name_only);
                ast_node_t * param = __super_t::build_ast(context, param_args);

                if (param != nullptr && constraint.items.size() > 1)
                {
                    lang_ast_build_args_t constraint_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_generic_constraint"), analyze_node_type_t::branch
                    ), constraint);

                    ast_node_t * node = __super_t::build_ast(context, constraint_args);
                    if (node != nullptr)
                        __set_constraints(param, node);
                }

                return param;
            }

            // The generic parameters: the constraints of the parameters are one node (the constraints of a declaration).
            case vb_branch_t::vb_generic_params: {
                __vector_elements_t forwarded, constraints;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    forwarded.items.push_back(*element);

                    if (element->type == analyze_element_type_t::ast_node)
                    {
                        if (ast_node_t * constraint = __take_constraints(element->ast_node))
                            constraints.items.push_back(analyze_element_t(constraint));
                    }
                }

                lang_ast_build_args_t params_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_generic_params"), analyze_node_type_t::branch
                ), forwarded);
                ast_node_t * params = __super_t::build_ast(context, params_args);

                if (params != nullptr && !constraints.items.empty())
                {
                    lang_ast_build_args_t all_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_generic_constraints"), analyze_node_type_t::branch
                    ), constraints);

                    if (ast_node_t * all = __super_t::build_ast(context, all_args))
                        __set_constraints(params, all);
                }

                return params;
            }

            // A method: the node of cs, it has the constraints of its generic parameters.
            case vb_branch_t::vb_method: {
                __constraints_elements_t with_constraints(args.elements);
                __method_scan_t scan(with_constraints);
                lang_ast_build_args_t method_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_method"), analyze_node_type_t::branch
                ), scan);

                std::vector<ast_node_t *> statics;
                statics.swap(__static_fields);
                ast_node_t * node = __super_t::build_ast(context, method_args);
                if (node != nullptr && !__static_fields.empty())
                {
                    statics.insert(statics.end(), __static_fields.begin(), __static_fields.end());
                    __static_fields.clear();
                }

                if (node != nullptr && !statics.empty())
                    __method_static_fields[node] = statics;

                if (node != nullptr && !scan.handles.empty())
                {
                    for (auto & pair : scan.handles)
                    {
                        __method_handlers[node].push_back({
                            string_t(pair.first->code_unit.s, pair.first->code_unit.length),
                            string_t(pair.second->code_unit.s, pair.second->code_unit.length), pair.first
                        });
                    }
                }

                // <Extension()>: the first parameter is the one that the method extends (this String text of cs).
                if (auto * extension_method = dynamic_cast<method_ast_node_t *>(node))
                {
                    ast_node_t * attributes = extension_method->child_at(method_ast_node_t::__attributes__);
                    ast_node_t * params = extension_method->child_at(method_ast_node_t::__params__);
                    if (attributes != nullptr && params != nullptr && params->child_count() > 0 && attributes->get_code_unit() != nullptr)
                    {
                        string_t text = __lower_text(attributes->get_code_unit());
                        param_ast_node_t * first = nullptr;
                        for (ast_node_t * cursor = params; cursor != nullptr && first == nullptr && cursor->child_count() > 0; )
                        {
                            cursor = cursor->child_at(0);
                            first = dynamic_cast<param_ast_node_t *>(cursor);
                        }
                        if (first != nullptr && text.find(_T("extension")) != string_t::npos)
                            first->is_this = true;
                    }
                }

                // On Error: the statements that it reaches are put in try statements.
                {
                    std::vector<__on_error_t> marks;
                    marks.swap(__on_error_pending);
                    auto * on_error_method = dynamic_cast<method_ast_node_t *>(node);
                    ast_node_t * on_error_body = on_error_method == nullptr? nullptr : on_error_method->child_at(method_ast_node_t::__body__);
                    auto * list = on_error_body == nullptr? nullptr : dynamic_cast<multipy_ast_node_t *>(on_error_body->child_at(method_body_ast_node_t::__statements__));

                    if (!marks.empty() && list != nullptr)
                    {
                        common_node_maker_t maker(context);
                        size_t count = list->child_count();
                        std::vector<ast_node_t *> items(count), changed;
                        for (size_t k = 0; k < count; k++)
                            items[k] = list->child_at(k);

                        changed = items;

                        auto text_of = [&](ast_node_t * statement) { return statement == nullptr? string_t() : __lower_text(statement->get_code_unit()); };
                        auto starts_with = [](const string_t & text, const string_t & word) { return text.compare(0, word.length(), word) == 0; };
                        auto build_one = [&](const char_t * rule, __vector_elements_t & elements) {
                            lang_ast_build_args_t build_args(__super_t::get_node_value(
                                context.compile_context.global_context, rule, analyze_node_type_t::branch
                            ), elements);

                            return __super_t::build_ast(context, build_args);
                        };

                        auto empty_statement = [&](ast_node_t * place) {
                            __vector_elements_t elements;
                            elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, place)));
                            return __as_statement(context, build_one(_T("base_empty_st"), elements));
                        };

                        auto group = [&](const std::vector<ast_node_t *> & statements, ast_node_t * place) {
                            __vector_elements_t elements;
                            elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_brace, place)));
                            for (ast_node_t * statement : statements)
                                elements.items.push_back(analyze_element_t(statement));

                            elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_brace, place)));
                            return __as_statement(context, build_one(_T("base_statement_group_st"), elements));
                        };

                        // try { body } catch { handler }
                        auto make_try = [&](ast_node_t * body, ast_node_t * handler, ast_node_t * place) {
                            auto * try_node = maker.new_node<try_st_ast_node_t>();
                            try_node->set_child(try_st_ast_node_t::__try__, body);
                            auto * catch_node = maker.new_node<catch_ast_node_t>();
                            catch_node->set_child(catch_ast_node_t::__body__, handler);
                            maker.at(catch_node, place);
                            catch_node->on_commit();
                            try_node->append_child(try_st_ast_node_t::__catches__, catch_node);
                            maker.at(try_node, place);
                            try_node->on_commit();
                            return __as_statement(context, try_node);
                        };

                        int mode = 0;
                        for (size_t k = 0; k < count; k++)
                        {
                            auto mark = std::find_if(marks.begin(), marks.end(), [&](const __on_error_t & m) {
                                return m.node == items[k] || (items[k] != nullptr && items[k]->child_count() > 0 && items[k]->child_at(0) == m.node);
                            });
                            if (mark != marks.end())
                            {
                                mode = mark->kind == 0? 1 : 0;
                                if (mark->kind != 2)
                                    continue;

                                // GoTo label: the statements up to the label are in the try.
                                string_t label = __lower_text(&mark->label->code_unit);
                                size_t end = count;
                                for (size_t j = k + 1; j < count; j++)
                                {
                                    string_t text = text_of(items[j]);
                                    if (starts_with(text, label) && text.length() > label.length()
                                            && (text[label.length()] == _T(':') || text[label.length()] == _T(' ') || text[label.length()] == _T('\t')))
                                    {
                                        end = j;
                                        break;
                                    }
                                }

                                if (end > k + 1)
                                {
                                    std::vector<ast_node_t *> region(items.begin() + k + 1, items.begin() + end);
                                    __vector_elements_t goto_elements;
                                    goto_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::k_goto, items[k])));
                                    goto_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                                        (token_value_t)common_token_value_t::name, mark->label->code_unit.s, (int32_t)mark->label->code_unit.length,
                                        mark->label->code_unit.file
                                    )));
                                    goto_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::semicolon, items[k])));
                                    ast_node_t * jump = __as_statement(context, build_one(_T("base_goto_st"), goto_elements));

                                    changed[k + 1] = make_try(group(region, items[k]), group({ jump }, items[k]), items[k]);
                                    for (size_t j = k + 2; j < end; j++)
                                        changed[j] = empty_statement(items[j]);

                                    k = end - 1;
                                }

                                continue;
                            }

                            if (mode == 1)
                            {
                                string_t text = text_of(items[k]);
                                bool is_definition = starts_with(text, _T("dim ")) || starts_with(text, _T("const ")) || starts_with(text, _T("static "));
                                size_t colon = text.find(_T(':'));
                                bool is_label = colon != string_t::npos && text.find_first_of(_T(" \t(\"")) > colon;
                                if (!is_definition && !is_label && items[k] != nullptr)
                                    changed[k] = make_try(group({ items[k] }, items[k]), group({ }, items[k]), items[k]);
                            }
                        }

                        for (size_t k = 0; k < count; k++)
                        {
                            if (changed[k] != items[k])
                                list->set_child(k, changed[k]);
                        }

                        ((method_body_ast_node_t *)on_error_body)->statements.eobjects.clear();
                        on_error_body->on_commit();
                        on_error_method->on_commit();
                    }
                }

                // What the body said about the result of a function (the lists are of this method only).
                std::vector<string_t> assigned;
                std::vector<return_st_ast_node_t *> exits;
                assigned.swap(__assigned_texts);
                exits.swap(__exit_function_returns);

                if (scan.is_function && scan.name_token != nullptr && dynamic_cast<method_ast_node_t *>(node) != nullptr)
                {
                    string_t name = __lower_text(&scan.name_token->code_unit);
                    if (!exits.empty() || std::find(assigned.begin(), assigned.end(), name) != assigned.end())
                    {
                        method_ast_node_t * method = (method_ast_node_t *)node;
                        ast_node_t * type_node = method->child_at(method_ast_node_t::__type_name__);
                        ast_node_t * body = method->child_at(method_ast_node_t::__body__);
                        ast_node_t * old_statements = body == nullptr? nullptr : body->child_at(method_body_ast_node_t::__statements__);
                        common_node_maker_t maker(context);

                        auto name_of = [&] (const token_t * token) {
                            return analyze_element_t(context.compile_context.new_obj<token_t>(
                                (token_value_t)common_token_value_t::name, token->code_unit.s, (int32_t)token->code_unit.length, token->code_unit.file
                            ));
                        };

                        if (type_node != nullptr && old_statements != nullptr)
                        {
                            // T F;
                            __vector_elements_t item_elements;
                            item_elements.items.push_back(name_of(scan.name_token));

                            // = default (the locals of vb start with the default value)
                            static const char_t default_word[] = _T("default");
                            __vector_elements_t default_elements;
                            default_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                                (token_value_t)common_token_value_t::k_default, default_word, (int32_t)7, scan.name_token->code_unit.file
                            )));
                            lang_ast_build_args_t default_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_default_value"), analyze_node_type_t::branch
                            ), default_elements);
                            ast_node_t * default_node = __super_t::build_ast(context, default_args);
                            item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, type_node)));
                            item_elements.items.push_back(analyze_element_t(maker.expression(default_node, type_node)));

                            lang_ast_build_args_t item_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_defination_st.__item"), analyze_node_type_t::branch
                            ), item_elements);
                            ast_node_t * item = __super_t::build_ast(context, item_args);

                            __vector_elements_t define_elements;
                            define_elements.items.push_back(analyze_element_t(item));
                            lang_ast_build_args_t define_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_defination_st"), analyze_node_type_t::branch
                            ), define_elements);
                            ast_node_t * define = __super_t::build_ast(context, define_args);
                            define->set_child(defination_st_ast_node_t::__type_name__, type_node);
                            define->on_commit();

                            // return F; (the value of the Exit Function is the same)
                            auto make_value = [&] () {
                                return maker.expression(maker.name_expression(maker.to_name(string_t(scan.name_token->code_unit.s, scan.name_token->code_unit.length)), type_node), type_node);
                            };

                            __vector_elements_t return_elements;
                            static const char_t return_word[] = _T("return");
                            return_elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                                (token_value_t)common_token_value_t::k_return, return_word, (int32_t)6, scan.name_token->code_unit.file
                            )));
                            lang_ast_build_args_t return_args(__super_t::get_node_value(
                                context.compile_context.global_context, _T("base_return_st"), analyze_node_type_t::branch
                            ), return_elements);
                            ast_node_t * last = __super_t::build_ast(context, return_args);
                            if (auto * last_return = dynamic_cast<return_st_ast_node_t *>(last))
                            {
                                last_return->set_child(return_st_ast_node_t::__expression__, make_value());
                                last_return->on_commit();
                            }

                            for (return_st_ast_node_t * exit_return : exits)
                            {
                                exit_return->set_child(return_st_ast_node_t::__expression__, make_value());
                                exit_return->on_commit();
                            }

                            // The statements of the body become: T F; <the statements> return F;
                            if (auto * list = dynamic_cast<multipy_ast_node_t *>(old_statements))
                            {
                                size_t count = list->child_count();
                                list->append(__as_statement(context, last));
                                list->append(__as_statement(context, last));
                                for (size_t k = count + 1; k >= 1; k--)
                                    list->set_child(k, list->child_at(k - 1));

                                list->set_child(0, __as_statement(context, define));
                                ((method_body_ast_node_t *)body)->statements.eobjects.clear();
                                body->on_commit();
                            }
                        }
                    }
                }

                // Implements IShape.Area: the method is bound to the one of the interface.
                auto * method = dynamic_cast<method_ast_node_t *>(node);
                if (method != nullptr && !with_constraints.implements.empty())
                {
                    method->clear_implements_names();
                    for (auto & item : with_constraints.implements)
                    {
                        method->append_child(method_ast_node_t::__implements_type_name__, item.first);
                        method->add_implements_name(item.second);
                    }

                    method->on_commit();
                }

                return node;
            }

            // An auto property: the property of cs that has the accessors without bodies ({ get; set; }, with ReadOnly only the get).
            case vb_branch_t::vb_auto_property: {
                lang_ast_build_args_t property_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_property"), analyze_node_type_t::branch
                ), args.elements);

                auto * node = dynamic_cast<property_ast_node_t *>(__super_t::build_ast(context, property_args));
                if (node == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);
                auto accessor = [&](common_token_value_t value, const char_t * name) {
                    auto * method = maker.new_node<impl_fake_method_ast_node_t>();
                    method->token_value = value;
                    method->set_name(maker.to_name(name), nullptr);
                    common_node_maker_t::at(method, node);
                    method->on_commit();
                    return method;
                };

                node->set_child(property_ast_node_t::__get_method__, accessor(common_token_value_t::k_get, _T("get")));

                auto * decorate = dynamic_cast<decorate_ast_node_t *>(node->child_at(property_ast_node_t::__decorate__));
                if (decorate != nullptr && decorate->is_readonly)
                {
                    decorate->is_readonly = false;
                    decorate->on_commit();
                }
                else
                    node->set_child(property_ast_node_t::__set_method__, accessor(common_token_value_t::k_set, _T("set")));

                node->on_commit();
                return node;
            }

            // A name that has generic arguments: the unit of a name.
            case vb_branch_t::vb_generic_name: {
                lang_ast_build_args_t unit_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_name_unit"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, unit_args);
            }

            // A lambda that has statements: the end of the line after the params and End Function are not part of the lambda of cs.
            case vb_branch_t::vb_lambda_block: {
                __vector_elements_t elements;
                analyze_element_t * element;
                bool after_body = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::token)
                    {
                        if (after_body || (common_token_value_t)element->token->value == common_token_value_t::line_end)
                            continue;
                    }
                    else if (element->type == analyze_element_type_t::ast_node)
                        after_body = true;

                    elements.items.push_back(*element);
                }

                lang_ast_build_args_t lambda_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_lambda"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, lambda_args);
            }

            // Implements IShape.Area of a method: the clause has no node (the method implements the one of the interface that has its name and params).
            case vb_branch_t::vb_implements: {
                std::vector<ast_node_t *> items;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        items.push_back(element->ast_node);
                }

                if (items.empty())
                    return nullptr;

                __join_implements(items);
                return items[0];
            }

            // One item of the clause: IShape.Area.
            case vb_branch_t::vb_implements_item: {
                ast_node_t * type_name = nullptr;
                token_t * name_token = nullptr;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        type_name = element->ast_node;
                    else if (element->type == analyze_element_type_t::token
                                && (common_token_value_t)element->token->value == common_token_value_t::name)
                        name_token = element->token;
                }

                if (type_name == nullptr || name_token == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);
                __set_implements(type_name, maker.name_of(name_token));
                return type_name;
            }

            // a ^ b ^ c: System.Math.Pow(System.Math.Pow(a, b), c).
            // a(0)(1): the index of the result of a(0).
            case vb_branch_t::vb_chain_call: {
                common_node_maker_t maker(context);
                std::vector<ast_node_t *> nodes;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        nodes.push_back(element->ast_node);
                }

                if (nodes.empty())
                    return nullptr;

                ast_node_t * result = nodes[0];
                for (size_t k = 1; k < nodes.size(); k++)
                {
                    __vector_elements_t index_elements;
                    index_elements.items.push_back(analyze_element_t(maker.expression(result, nodes[0])));
                    index_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::left_square, nodes[0])));
                    index_elements.items.push_back(analyze_element_t(nodes[k]));
                    index_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::right_square, nodes[0])));
                    lang_ast_build_args_t index_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("base_index"), analyze_node_type_t::branch
                    ), index_elements);

                    result = __super_t::build_ast(context, index_args);
                    if (result == nullptr)
                        return nullptr;
                }

                return result;
            }

            // a Like p: Strings.Like(a, p).
            case vb_branch_t::vb_like: {
                std::vector<ast_node_t *> operands;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        operands.push_back(element->ast_node);
                }

                if (operands.empty())
                    return nullptr;

                if (operands.size() == 1)
                    return operands[0];

                common_node_maker_t maker(context);
                ast_node_t * receiver = maker.member_expression(maker.to_name(_T("System")),
                    { _T("Compiler"), _T("Languages"), _T("VisualBasic"), _T("Strings") }, operands[0]);
                ast_node_t * call = maker.call(nullptr, receiver, _T("Like"), { operands[0], operands[1] }, operands[0]);
                return maker.expression(call, operands[0]);
            }

            case vb_branch_t::vb_pow: {
                std::vector<ast_node_t *> operands;
                analyze_element_t * element;
                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        operands.push_back(element->ast_node);
                }

                if (operands.empty())
                    return nullptr;

                if (operands.size() == 1)
                    return operands[0];

                common_node_maker_t maker(context);
                ast_node_t * result = operands[0];
                for (size_t index = 1; index < operands.size(); index++)
                {
                    ast_node_t * math = maker.member(nullptr, maker.name_expression(maker.to_name(_T("System")), operands[0]), _T("Math"), operands[0]);
                    result = maker.call(nullptr, math, _T("Pow"), { result, operands[index] }, operands[0]);
                }

                return maker.expression(result, operands[0]);
            }

            // As New T(args) of a Dim: the New of cs.
            case vb_branch_t::vb_dim_new: {
                lang_ast_build_args_t new_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_new"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, new_args);
            }

            // The type of New X(): a name, never an array type (New X() is a call).
            case vb_branch_t::vb_new_type: {
                lang_ast_build_args_t type_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_type_name"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, type_args);
            }

            // The statement of a one-line If: the statement of cs, that has the end of its line (the If has the one of vb).
            case vb_branch_t::vb_inline_st: {
                __vector_elements_t elements;
                analyze_element_t * element;
                token_t * first_token = nullptr;
                ast_node_t * first_node = nullptr;
                string_t word;
                bool is_loop = false;

                while ((element = args.elements.next()) != nullptr)
                {
                    elements.items.push_back(*element);

                    if (element->type == analyze_element_type_t::token)
                    {
                        if (first_token == nullptr && first_node == nullptr)
                        {
                            first_token = element->token;
                            word = __lower_text(element->token);
                        }

                        common_token_value_t value = (common_token_value_t)element->token->value;
                        is_loop = is_loop || value == common_token_value_t::k_for || value == common_token_value_t::k_while
                                          || value == common_token_value_t::k_do;
                    }
                    else if (element->type == analyze_element_type_t::ast_node && first_token == nullptr && first_node == nullptr)
                        first_node = element->ast_node;
                }

                if (first_token == nullptr && first_node == nullptr)
                    return nullptr;

                const char_t * rule = _T("base_expression_st");
                if (first_token != nullptr)
                {
                    if (word == _T("return"))           rule = _T("base_return_st");
                    else if (word == _T("throw"))       rule = _T("base_throw_st");
                    else if (word == _T("continue"))    rule = _T("base_continue_st");
                    else if (word == _T("exit"))        rule = is_loop? _T("base_break_st") : _T("base_return_st");
                }

                // The end of the line, that the statement of cs wants.
                if (first_token != nullptr)
                    elements.items.push_back(analyze_element_t(context.compile_context.new_obj<token_t>(
                        (token_value_t)common_token_value_t::line_end, &first_token->code_unit)));
                else
                {
                    common_node_maker_t maker(context);
                    elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::line_end, first_node)));
                }

                lang_ast_build_args_t inline_args(args.node_value, elements);
                return __forward_as_statement(context, inline_args, rule);
            }

            // Sub: the type void.
            case vb_branch_t::vb_void: {
                lang_ast_build_args_t type_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("base_general_type_name"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, type_args);
            }

            default:
                return __super_t::build_ast(context, args);
        }
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

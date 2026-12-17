#include "vb_service.h"
#include <mutex>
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

                switch (entry.action)
                {
                    case __action_t::constant: {
                        // The constants are read by the reader of the common vocabulary, from the text of C# that is the same value: it makes the value (the
                        // number, the string) and the errors.
                        token_t * read = __read_common(context, __csharp_text(entry.name, begin, length));
                        if (read != nullptr && read->value == (token_value_t)__cs_token_t::cvalue)
                            return cc.new_obj<token_t>(read->value, begin, length, read->data, file);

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

                if (kind == _T("hex"))
                    return string_t(_T("0x")) + text.substr(2);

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
                            entry.value = (token_value_t)__cs_token_t::name;
                        else if (name == _T("line_end"))
                            entry.value = (token_value_t)__cs_token_t::line_end;
                        else if (name == _T("integer") || name == _T("real") || name == _T("hex") || name == _T("string"))
                            entry.action = __action_t::constant, entry.value = (token_value_t)__cs_token_t::cvalue;
                        else
                            entry.value = __range.value((int)k + 1);

                        continue;
                    }

                    // The words are tokens of vb, or the tokens of cs when they mean what a word of cs means (the builders of cs know them).
                    if (__is_word_literal(name))
                    {
                        int cs_token = vb_cs_token_of(name);
                        entry.value = cs_token >= 0? (token_value_t)cs_token : __range.value((int)k + 1);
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
                    return (token_value_t)__cs_token_t::less;

                if (text == _T(">"))
                    return (token_value_t)__cs_token_t::greater;

                string_t csharp = text;
                if (text == _T("<>"))
                    csharp = _T("!=");

                int cs_token = vb_cs_token_of(text);
                if (cs_token >= 0)
                    return (token_value_t)cs_token;

                if (text == _T("^") || text == _T("^="))
                    return __range.value(kind + 1);

                token_t * read = __read_common(context, csharp);
                return read != nullptr && read->value != unknown_token_value? read->value : __range.value(kind + 1);
            }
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

    // Returns token reader.
    token_reader_t * vb_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        static std::shared_ptr<lexicon_t> lexicon = __lexicon();

        auto * maker = context.new_obj<__token_maker_t>(*lexicon, __range);
        return new_lexicon_token_reader(context, *lexicon, __range, true, maker);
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
                    return (analyze_node_value_t)cs_token;

                // The words, and the signs that cs has not as vb has them (^ is the power, not the xor of cs): the tokens of vb.
                if (__is_word_literal(own) || own == _T("^") || own == _T("^="))
                    return (analyze_node_value_t)__range.value(kind + 1);
            }

            // In vb `<` and `>` are the comparison (and the brackets of an attribute): the generic arguments are written (Of T).
            if (own == _T("<"))
                return (analyze_node_value_t)common_token_value_t::less;

            if (own == _T(">"))
                return (analyze_node_value_t)common_token_value_t::greater;
        }

        if (mine && (node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref))
        {
            vb_branch_t branch = find_vb_branch(own);
            if (branch != vb_branch_t::__unknown__)
                return (analyze_node_value_t)__branches.value(branch);

            // A rule vb_x is the rule cs_x of cs (its builder makes the node); the imports are the usings of april.
            if (own.compare(0, 3, _T("vb_")) == 0)
                return __super_t::get_node_value(context, _T("cs_") + own.substr(3), node_type);
        }

        return __super_t::get_node_value(context, own, node_type);
    }

    // Returns string description of branch.
    const string_t vb_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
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

            virtual analyze_element_t * next() override
            {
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

    // Builds ast node.
    ast_node_t * vb_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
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
                    context.compile_context.global_context, _T("cs_type"), analyze_node_type_t::branch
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

                type->each_child_node<method_ast_node_t>(type_ast_node_t::__methods__, [&](method_ast_node_t * method) {
                    // Sub New: the constructor, it has the name of the type.
                    if (method->name.empty() && recorder.name_token() != nullptr)
                    {
                        method->set_name(maker.name_of(recorder.name_token()), recorder.name_token());
                        method->on_commit();
                    }

                    // A method that has End Sub and no statement has the body that is empty (the rule of the statements matches nothing and makes no node).
                    auto * decorate = (decorate_ast_node_t *)method->child_at(method_ast_node_t::__decorate__);
                    if (!is_interface && method->child_at(method_ast_node_t::__body__) == nullptr && (decorate == nullptr || !decorate->is_abstract))
                    {
                        auto * empty = maker.new_node<method_body_ast_node_t>();
                        maker.at(empty, method);
                        empty->on_commit();
                        method->set_child(method_ast_node_t::__body__, empty);
                        method->on_commit();
                    }

                    if (is_module)
                        __make_static(maker, method, method_ast_node_t::__decorate__, token);
                    else if (!is_interface)
                        __make_public(maker, method, method_ast_node_t::__decorate__, token);

                    return true;
                });

                // The fields and the properties of a module are static too.
                if (is_module)
                {
                    type->each_child_node<ast_node_t>(type_ast_node_t::__fields__, [&](ast_node_t * field) {
                        if (auto * group = dynamic_cast<_fields_ast_node_t *>(field))
                            __make_static(maker, group, _fields_ast_node_t::__decorate__, token);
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
                        context.compile_context.global_context, _T("cs_new_array"), analyze_node_type_t::branch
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
                        context.compile_context.global_context, _T("cs_array_type_name"), analyze_node_type_t::branch
                    ), type_elements);

                    ast_node_t * array_type = __super_t::build_ast(context, type_args);
                    if (array_type == nullptr)
                        return nullptr;

                    __vector_elements_t item_elements;
                    item_elements.items.push_back(analyze_element_t(name_token));
                    item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, type)));
                    item_elements.items.push_back(analyze_element_t(maker.expression(array, type)));

                    lang_ast_build_args_t bounded_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("cs_fields.__item"), analyze_node_type_t::branch
                    ), item_elements);

                    ast_node_t * bounded_node = __super_t::build_ast(context, bounded_args);
                    __field_type = array_type;
                    return bounded_node;
                }

                // As New T(args): the value is New T(args), and the type of the field is T.
                __dim_new_filter_t new_filter(all, context, __super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_new"), analyze_node_type_t::branch
                ), true);
                __type_filter_t filter(new_filter, __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                ));
                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_fields.__item"), analyze_node_type_t::branch
                ), filter);

                ast_node_t * node = __super_t::build_ast(context, item_args);
                __field_type = filter.type();

                if (__field_type == nullptr && new_filter.new_node() != nullptr)
                    __field_type = new_filter.new_node()->child_at(new_ast_node_t::__type_name__);

                return node;
            }

            // The fields: the type that the item has read is theirs.
            case vb_branch_t::vb_fields: {
                lang_ast_build_args_t fields_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_fields"), analyze_node_type_t::branch
                ), args.elements);

                ast_node_t * node = __super_t::build_ast(context, fields_args);
                if (node != nullptr && __field_type != nullptr)
                {
                    node->set_child(_fields_ast_node_t::__type_name__, __field_type);
                    node->on_commit();
                }

                __field_type = nullptr;
                return node;
            }

            // An assignment: it is the expression of cs, with = that assigns.
            case vb_branch_t::vb_assign: {
                __token_map_t map(args.elements, context, false, {
                    { common_token_value_t::equal, common_token_value_t::assign }, { common_token_value_t::ampersand, common_token_value_t::add }
                });

                lang_ast_build_args_t expression_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("expression"), analyze_node_type_t::branch
                ), map);

                return __super_t::build_ast(context, expression_args);
            }

            // The statements of a construct: a group, that is a statement.
            case vb_branch_t::vb_block:
                return __forward_as_statement(context, args, _T("cs_statement_group_st"));

            // ElseIf: an if that is the else of the one before it.
            case vb_branch_t::vb_elseif:
                return __forward_as_statement(context, args, _T("cs_if_st"));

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
                    context.compile_context.global_context, is_loop? _T("cs_break_st") : _T("cs_return_st"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, exit_args);
            }

            // The item of Dim: the type is read here and kept for the statement.
            case vb_branch_t::vb_dim_item: {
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

                // Dim a(9) As Integer: the value is New Integer(9) {} (the length is the bound + 1), the type of the variable is the one of the value.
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
                    auto add_token = [&](common_token_value_t value) { array_elements.items.push_back(analyze_element_t(maker.token(value, type))); };
                    add_token(common_token_value_t::k_new);
                    array_elements.items.push_back(analyze_element_t(type));
                    add_token(common_token_value_t::left_square);
                    array_elements.items.push_back(analyze_element_t(lengths));
                    add_token(common_token_value_t::right_square);

                    lang_ast_build_args_t array_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("cs_new_array"), analyze_node_type_t::branch
                    ), array_elements);

                    ast_node_t * array = __super_t::build_ast(context, array_args);
                    if (array == nullptr)
                        return nullptr;

                    __vector_elements_t item_elements;
                    item_elements.items.push_back(analyze_element_t(name_token));
                    item_elements.items.push_back(analyze_element_t(maker.token(common_token_value_t::assign, type)));
                    item_elements.items.push_back(analyze_element_t(maker.expression(array, type)));

                    lang_ast_build_args_t bounded_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("cs_defination_st.__item"), analyze_node_type_t::branch
                    ), item_elements);

                    ast_node_t * bounded_node = __super_t::build_ast(context, bounded_args);
                    __field_type = nullptr;
                    return bounded_node;
                }

                __dim_new_filter_t new_filter(all, context, __super_t::get_node_value(
                    context.compile_context.global_context, _T("vb_dim_new"), analyze_node_type_t::branch
                ));
                __type_filter_t filter(new_filter, __super_t::get_node_value(
                    context.compile_context.global_context, _T("type_name"), analyze_node_type_t::branch
                ));

                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_defination_st.__item"), analyze_node_type_t::branch
                ), filter);

                ast_node_t * node = __super_t::build_ast(context, item_args);
                __field_type = filter.type();
                return node;
            }

            case vb_branch_t::vb_dim: {
                lang_ast_build_args_t dim_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_defination_st"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_for_each_st"), analyze_node_type_t::branch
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
                analyze_node_value_t global_definition = __super_t::get_node_value(context.compile_context.global_context, _T("cs_defination_st"), analyze_node_type_t::branch);

                // The variable: var i = a (or the type that is written).
                __vector_elements_t item_elements;
                analyze_element_t name_element(variable);
                item_elements.items.push_back(name_element);
                item_elements.items.push_back(analyze_element_t(init));

                lang_ast_build_args_t item_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_defination_st.__item"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_statements"), analyze_node_type_t::branch
                ), elements);

                return __super_t::build_ast(context, statements_args);
            }

            // An array type: Integer() .
            case vb_branch_t::vb_array_type: {
                __token_map_t map(args.elements, context, false, { { common_token_value_t::right_bracket, common_token_value_t::right_square } });
                lang_ast_build_args_t array_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_array_type_name"), analyze_node_type_t::branch
                ), map);

                return __super_t::build_ast(context, array_args);
            }

            // New Integer() {1, 2}: the brackets of cs are the parentheses.
            case vb_branch_t::vb_new_array: {
                __token_map_t map(args.elements, context, false, {
                    { common_token_value_t::left_bracket, common_token_value_t::left_square }, { common_token_value_t::right_bracket, common_token_value_t::right_square }
                });
                lang_ast_build_args_t array_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_new_array"), analyze_node_type_t::branch
                ), map);

                return __super_t::build_ast(context, array_args);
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
                    context.compile_context.global_context, _T("cs_new_array"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_array_lengths"), analyze_node_type_t::branch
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
                        context.compile_context.global_context, _T("cs_type_name_exp"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_type_name_exp"), analyze_node_type_t::branch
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
            case vb_branch_t::vb_imports: {
                lang_ast_build_args_t using_args((analyze_node_value_t)common_branch_value_t::using_, args.elements);
                return lang_april::build_april_ast(context, using_args);
            }

            // A property: ReadOnly is the one that has no Set (the readonly of cs is the one of a field).
            case vb_branch_t::vb_property: {
                lang_ast_build_args_t property_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_property"), analyze_node_type_t::branch
                ), args.elements);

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
                    context.compile_context.global_context, _T("cs_defination_st.__item"), analyze_node_type_t::branch
                ), item_elements);
                ast_node_t * item = __super_t::build_ast(context, item_args);
                if (item == nullptr)
                    return nullptr;

                __vector_elements_t define_elements;
                define_elements.items.push_back(analyze_element_t(item));

                lang_ast_build_args_t define_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_defination_st"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_statement_group_st"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_single_expression"), analyze_node_type_t::branch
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
                        else if (value == common_token_value_t::k_class || value == common_token_value_t::k_struct || value == common_token_value_t::k_new)
                            constraint.items.push_back(*element);

                        continue;
                    }

                    constraint.items.push_back(*element);
                }

                lang_ast_build_args_t param_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_generic_param"), analyze_node_type_t::branch
                ), name_only);
                ast_node_t * param = __super_t::build_ast(context, param_args);

                if (param != nullptr && constraint.items.size() > 1)
                {
                    lang_ast_build_args_t constraint_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("cs_generic_constraint"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_generic_params"), analyze_node_type_t::branch
                ), forwarded);
                ast_node_t * params = __super_t::build_ast(context, params_args);

                if (params != nullptr && !constraints.items.empty())
                {
                    lang_ast_build_args_t all_args(__super_t::get_node_value(
                        context.compile_context.global_context, _T("cs_generic_constraints"), analyze_node_type_t::branch
                    ), constraints);

                    if (ast_node_t * all = __super_t::build_ast(context, all_args))
                        __set_constraints(params, all);
                }

                return params;
            }

            // A method: the node of cs, it has the constraints of its generic parameters.
            case vb_branch_t::vb_method: {
                __constraints_elements_t with_constraints(args.elements);
                lang_ast_build_args_t method_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_method"), analyze_node_type_t::branch
                ), with_constraints);

                ast_node_t * node = __super_t::build_ast(context, method_args);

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
                    context.compile_context.global_context, _T("cs_property"), analyze_node_type_t::branch
                ), args.elements);

                auto * node = dynamic_cast<property_ast_node_t *>(__super_t::build_ast(context, property_args));
                if (node == nullptr)
                    return nullptr;

                common_node_maker_t maker(context);
                auto accessor = [&](common_token_value_t value, const char_t * name) {
                    auto * method = maker.new_node<_fake_method_ast_node_t>();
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
                    context.compile_context.global_context, _T("cs_name_unit"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_lambda"), analyze_node_type_t::branch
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
                    context.compile_context.global_context, _T("cs_new"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, new_args);
            }

            // The type of New X(): a name, never an array type (New X() is a call).
            case vb_branch_t::vb_new_type: {
                lang_ast_build_args_t type_args(__super_t::get_node_value(
                    context.compile_context.global_context, _T("cs_type_name"), analyze_node_type_t::branch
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

                const char_t * rule = _T("cs_expression_st");
                if (first_token != nullptr)
                {
                    if (word == _T("return"))           rule = _T("cs_return_st");
                    else if (word == _T("throw"))       rule = _T("cs_throw_st");
                    else if (word == _T("continue"))    rule = _T("cs_continue_st");
                    else if (word == _T("exit"))        rule = is_loop? _T("cs_break_st") : _T("cs_return_st");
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
                    context.compile_context.global_context, _T("cs_general_type_name"), analyze_node_type_t::branch
                ), args.elements);
                return __super_t::build_ast(context, type_args);
            }

            default:
                return __super_t::build_ast(context, args);
        }
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

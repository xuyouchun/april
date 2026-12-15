#include "apl_service.h"
#include <modules/common_ast.h>
#include <unordered_map>
#include <deque>

namespace X_ROOT_NS::modules::lang_apl {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The offset of a place in the code (the line and the column from 1).
        size_t __offset_of(const char_t * code, size_t length, int line, int column)
        {
            size_t p = 0;
            int current = 1;

            while (p < length && current < line)
            {
                if (code[p++] == _T('\n'))
                    current++;
            }

            return std::min(length, p + (size_t)std::max(column - 1, 0));
        }

        // The tokens of a code that is read with a lexicon: the lexer reads all of them at once, the errors become tokens at the end.
        class __token_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __token_enumerator_t(token_reader_context_t & context, const lexicon_t & lexicon,
                    const lang_token_range_t & range, const char_t * code, size_t length,
                    const code_file_t * file, bool ignore_case)
                : __context(context), __range(range), __code(code), __file(file)
                , __error_value(range.value(lexicon.kinds().size() + 1))
            {
                lexicon_error_t error;
                if (!lexicon.tokenize(code, length, __tokens, error, ignore_case))
                {
                    __has_error = true;
                    __error_begin = __offset_of(code, length, error.line, error.column);
                    __error_length = error.unclosed? length - __error_begin : (__error_begin < length? 1 : 0);
                    __error_message = error.message;
                    __unclosed = error.unclosed;
                }
            }

            // Reads the next token.
            virtual token_t * next() override
            {
                compile_context_t & cc = __context.compile_context;

                if (__index < __tokens.size())
                {
                    const lexicon_token_t & t = __tokens[__index++];
                    return cc.new_obj<token_t>(__range.value(t.kind + 1), __code + t.begin,
                                            (int32_t)t.length, (token_data_t *)nullptr, __file);
                }

                // What the lexer cannot read: a token that nothing wants, the syntax tells where it is.
                if (__has_error && !__error_read)
                {
                    __error_read = true;

                    char_t * message = __strings.acquire(__error_message.length() + 1);
                    std::char_traits<char_t>::copy(message, __error_message.c_str(), __error_message.length() + 1);

                    token_data_t * data = __datas.new_obj();
                    data->error = __errors.new_obj(
                        __unclosed? token_error_code_t::comment_end_missing : token_error_code_t::unknown_token, message
                    );

                    return cc.new_obj<token_t>(__error_value, __code + __error_begin,
                                                        (int32_t)__error_length, data, __file);
                }

                return nullptr;
            }

            X_TO_STRING_IMPL(_T("apl_token_enumerator_t"))

        private:
            token_reader_context_t &    __context;
            lang_token_range_t          __range;
            const char_t *              __code;
            const code_file_t *         __file;

            std::vector<lexicon_token_t>    __tokens;
            size_t                          __index = 0;
            token_value_t                   __error_value;      // The value of the token of what cannot be read: no pattern has it.

            bool        __has_error = false, __error_read = false, __unclosed = false;
            size_t      __error_begin = 0, __error_length = 0;
            string_t    __error_message;

            al::heap_t<char_t[]>        __strings;
            al::heap_t<token_error_t>   __errors;
            al::heap_t<token_data_t>    __datas;
        };

        // The probe of a language that has a lexicon: it reads at a place, with the state that the token before left (the one that the lexicon asks for
        // its conditions). The comments are not given as candidates yet (docs/common-lexer.md, L4): they are read as spaces.
        class __token_probe_t : public token_probe_t, public object_t
        {
        public:
            __token_probe_t(token_reader_context_t & context, const lexicon_t & lexicon, const lang_token_range_t & range,
                            const char_t * code, size_t length, const code_file_t * file, bool ignore_case)
                : __context(context), __range(range), __code(code), __length(length), __file(file)
                , __reader(lexicon.reader(code, length, ignore_case)), __error_value(range.value(lexicon.kinds().size() + 1))
            { }

            virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override
            {
                if (place < __code || place >= __code + __length)
                    return;

                lexicon_state_t empty;
                const lexicon_state_t * state = &empty;

                if (left != nullptr)
                {
                    auto it = __states.find(left);
                    if (it != __states.end())
                        state = &it->second;
                }

                compile_context_t & cc = __context.compile_context;
                size_t position = (size_t)(place - __code);

                lexicon_read_t read;
                lexicon_state_t current = *state;

                while (__reader->read_at(position, current, read))
                {
                    // A comment is read as spaces, unless the place has another reading (a rule that is maybe): then both are given.
                    if (read.comment && read.others.empty())
                    {
                        position = read.begin + read.length;
                        continue;
                    }

                    // A character that no rule fits: the language does not read here (the merged reader makes the token of the error, when no
                    // other language reads the place).
                    if (read.unreadable)
                        return;

                    __append(read, false, candidates);

                    for (const lexicon_read_t & other : read.others)
                    {
                        if (!other.unreadable)
                            __append(other, true, candidates);
                    }

                    return;
                }
            }

            // A lexicon stops at its first error (as `tokenize` does).
            virtual bool stops_at_unreadable() override { return true; }

            X_TO_STRING_IMPL(_T("apl_token_probe_t"))

        private:
            // Appends a candidate of what was read.
            void __append(const lexicon_read_t & read, bool alternative, token_candidates_t & candidates)
            {
                compile_context_t & cc = __context.compile_context;

                token_candidate_t candidate;
                candidate.begin = __code + read.begin;
                candidate.length = (uint32_t)read.length;
                candidate.alternative = alternative;

                if (read.comment)
                {
                    // A comment that is a reading of the place: it has no token, the grammar does not see it.
                    candidate.trivia = true;
                }
                else if (read.unclosed)
                {
                    token_data_t * data = __datas.new_obj();
                    data->error = __errors.new_obj(token_error_code_t::comment_end_missing, (const char_t *)nullptr);

                    candidate.unknown = true;
                    candidate.ends_code = true;
                    candidate.tokens.push_back(cc.new_obj<token_t>(__error_value, candidate.begin, (int32_t)read.length, data, __file));
                }
                else
                {
                    token_t * token = cc.new_obj<token_t>(__range.value(read.kind + 1), candidate.begin,
                                                          (int32_t)read.length, (token_data_t *)nullptr, __file);

                    __states[token] = read.state;
                    candidate.tokens.push_back(token);
                }

                candidates.push_back(std::move(candidate));
            }

            token_reader_context_t &    __context;
            lang_token_range_t          __range;
            const char_t *              __code;
            size_t                      __length;
            const code_file_t *         __file;

            std::unique_ptr<lexicon_reader_t>                       __reader;
            token_value_t                                           __error_value;
            std::unordered_map<const token_t *, lexicon_state_t>    __states;   // The state after each token that was read.

            al::heap_t<char_t[]>        __strings;
            al::heap_t<token_error_t>   __errors;
            al::heap_t<token_data_t>    __datas;
        };

        // The token reader of a language that has a lexicon.
        class __token_reader_t : public token_reader_t, public object_t
        {
        public:
            __token_reader_t(token_reader_context_t & context, const lexicon_t & lexicon,
                                                            const lang_token_range_t & range, bool ignore_case)
                : __context(context), __lexicon(lexicon), __range(range), __ignore_case(ignore_case)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length,
                                                        const code_file_t * file) override
            {
                // A lexicon that has rules that are maybe reads the code at a place, the readings that disagree are forks (docs/common-lexer.md).
                if (__lexicon.has_maybe())
                    return new_probe_enumerator(__context, probe(code, length, file), code, length, file);

                return __context.new_obj<__token_enumerator_t>(__context, __lexicon, __range,
                                                                            code, length, file, __ignore_case);
            }

            virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
            {
                return __context.new_obj<__token_probe_t>(__context, __lexicon, __range, code, length, file, __ignore_case);
            }

            X_TO_STRING_IMPL(_T("apl_token_reader_t"))

        private:
            token_reader_context_t &    __context;
            const lexicon_t &           __lexicon;
            lang_token_range_t          __range;
            bool                        __ignore_case;
        };

        // The token reader of a language that has the lexer of C# and words: the code is read by the reader of C# and the names that are words are marked
        // (a block of the language), or the code is read at a place (a file that has the language): the probe gives the words.
        class __word_reader_t : public token_reader_t, public object_t
        {
        public:
            __word_reader_t(token_reader_context_t & context, token_reader_t * base, const contextual_keywords_t & keywords)
                : __context(context), __base(base), __keywords(keywords)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
            {
                return new_contextual_keyword_enumerator(__context, __base->read(code, length, file), __keywords);
            }

            virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
            {
                return new_contextual_keyword_probe(__context, __keywords, code, length, file);
            }

            X_TO_STRING_IMPL(_T("apl_word_reader_t"))

        private:
            token_reader_context_t &        __context;
            token_reader_t *                __base;
            const contextual_keywords_t &   __keywords;
        };

        // The tokens of the lexicon are seen like the keywords.
        const token_property_t __token_property = { false, false, false };

        //-------- ---------- ---------- ---------- ----------

        // The node of cs that takes the place of the code of a statement of a language, in the first reading of a file: a group of statements that has none.
        class __empty_statement_t : public statement_group_st_ast_node_t
        {
            typedef statement_group_st_ast_node_t __super_t;

        public:
            using __super_t::__super_t;

            virtual ast_value_t value() const override
            {
                return (ast_value_t)common_branch_value_t::statement;
            }
        };

        // The node of cs that takes the place of the name of a type of a language: System.Object.
        ast_node_t * __object_type_name(ast_context_t & context, const code_unit_t * cu)
        {
            auto & spool = context.compile_context.global_context.xpool.spool;
            auto name_unit = [&](const char_t * text) {
                auto * unit = context.compile_context.new_obj<name_unit_ast_node_t>(context);
                unit->set_name(name_t(spool.to_sid(string_t(text))), nullptr);
                unit->code_unit = cu;
                unit->on_commit();

                return unit;
            };

            auto * general = context.compile_context.new_obj<general_type_name_ast_node_t>(context);
            general->append_child(general_type_name_ast_node_t::__units__, name_unit(_T("System")));
            general->append_child(general_type_name_ast_node_t::__units__, name_unit(_T("Object")));
            general->set_global_type(global_type_t::global);
            general->code_unit = cu;
            general->on_commit();

            auto * type_name = context.compile_context.new_obj<type_name_ast_node_t>(context);
            type_name->set_child(type_name_ast_node_t::__underlying__, general);
            type_name->code_unit = cu;
            type_name->on_commit();

            return type_name;
        }

        //-------- ---------- ---------- ---------- ----------

        // Builds the node of a branch: it keeps what the branch matched.
        class __node_builder_t : public tast_builder_t<apl_ast_node_t>
        {
            typedef tast_builder_t<apl_ast_node_t> __super_t;

        public:
            __node_builder_t(ast_context_t & context, lang_ast_build_args_t & args, const string_t & rule)
                : __super_t(context, args), __rule(rule)
            { }

            virtual ast_node_t * create() override
            {
                return __node = __new_obj<apl_ast_node_t>(__context, (ast_value_t)__args.node_value, __rule);
            }

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                apl_ast_node_t::element_t element;
                element.token = token;
                __node->elements.push_back(element);
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                apl_ast_node_t::element_t element;
                element.node = node;
                __node->elements.push_back(element);
            }

            virtual void completed(__completed_args_t & args) override { }

        private:
            string_t __rule;
        };

        //-------- ---------- ---------- ---------- ----------

        // Writes the tree (lang_tree.h) of the code of a block from the nodes.
        class __tree_maker_t
        {
        public:
            __tree_maker_t(lang_tree_builder_t & builder, const code_unit_t & block,
                           std::function<string_t (token_t *)> kind_of, std::function<string_t (ast_node_t *)> rule_of)
                : __builder(builder), __block(block), __kind_of(kind_of), __rule_of(rule_of)
            {
                __line_starts.push_back(0);
                for (int32_t k = 0; k < block.length; k++)
                {
                    if (block.s[k] == _T('\n'))
                        __line_starts.push_back((size_t)k + 1);
                }
            }

            // The message of what cannot be made, empty when all was.
            string_t error;

            // Makes the node: its children first.
            lang_tree_ref_t make(apl_ast_node_t * node)
            {
                std::vector<lang_tree_ref_t> children;

                for (const apl_ast_node_t::element_t & element : node->elements)
                {
                    if (element.token != nullptr)
                    {
                        // The tokens that start and end the code are not a part of it.
                        if (element.token->value == code_end_token_value || element.token->value == flag_start_token_value)
                            continue;

                        children.push_back(__token(element.token));
                    }
                    else if (auto * child = dynamic_cast<apl_ast_node_t *>(element.node))
                    {
                        children.push_back(make(child));
                    }
                    else if (element.node != nullptr)
                    {
                        children.push_back(__opaque(element.node));
                    }
                }

                const code_unit_t * cup = node->code_unit;
                code_unit_t cu = cup != nullptr? *cup : code_unit_t(nullptr, 0, nullptr);
                bool has_code = cu.s != nullptr && cu.length > 0 && cu.s >= __block.s && cu.s <= __block.s + __block.length;

                int32_t offset = has_code? (int32_t)(cu.s - __block.s) : 0;
                int32_t line, column;
                __place(offset, line, column);

                // A node that has no elements but its code (an operand of an operator, the code of cs): the code is its one token.
                if (children.empty() && has_code)
                    children.push_back(__builder.add_token(_T("code"), cu.s, (size_t)cu.length, line, column, offset));

                return __builder.add_node(node->rule, children, has_code? line : 0, has_code? column : 0, offset,
                                                                        has_code? cu.length : 0);
            }

        private:
            lang_tree_builder_t &   __builder;
            const code_unit_t &     __block;
            std::function<string_t (token_t *)> __kind_of;
            std::function<string_t (ast_node_t *)> __rule_of;
            std::vector<size_t>     __line_starts;

            // A node of cs (the code that a public rule matched: an expression, a block): the language gets its place and its text, not its tree.
            lang_tree_ref_t __opaque(ast_node_t * node)
            {
                const code_unit_t * cu = node->code_unit;
                bool has_code = cu != nullptr && cu->s != nullptr && cu->length > 0 && cu->s >= __block.s && cu->s <= __block.s + __block.length;

                int32_t offset = has_code? (int32_t)(cu->s - __block.s) : 0;
                int32_t line, column;
                __place(offset, line, column);

                // The code is the one token of the node (its text is the text of the node).
                std::vector<lang_tree_ref_t> children;
                if (has_code)
                    children.push_back(__builder.add_token(_T("code"), cu->s, (size_t)cu->length, line, column, offset));

                return __builder.add_node(__rule_of(node), children, has_code? line : 0, has_code? column : 0, offset,
                                                                        has_code? cu->length : 0);
            }

            // The line and the column (from 1) of the offset in the block.
            void __place(int32_t offset, int32_t & line, int32_t & column)
            {
                size_t k = std::upper_bound(__line_starts.begin(), __line_starts.end(), (size_t)offset) - __line_starts.begin();
                line = (int32_t)k;
                column = offset - (int32_t)__line_starts[k - 1] + 1;
            }

            lang_tree_ref_t __token(token_t * token)
            {
                const code_unit_t & cu = token->code_unit;

                // A token that the compiler inserted to go on after an error (a missing number) is not in the code: it has no text, and its place is the end of the code.
                bool inside = cu.s != nullptr && cu.length >= 0 && cu.s >= __block.s && cu.s + cu.length <= __block.s + __block.length;
                int32_t offset = inside? (int32_t)(cu.s - __block.s) : (int32_t)__block.length;

                int32_t line, column;
                __place(offset, line, column);

                return __builder.add_token(__kind_of(token), inside? cu.s : _T(""), inside? (size_t)cu.length : 0, line, column, offset);
            }
        };

        // Makes the public tree (lang_apl.h) of a node: the same elements, with the texts and the places.
        std::shared_ptr<apl_syntax_t> __make_syntax(apl_ast_node_t * node, const code_unit_t & block,
                    const std::function<string_t (token_t *)> & kind_of, const std::function<string_t (ast_node_t *)> & rule_of, string_t & error)
        {
            auto syntax = std::make_shared<apl_syntax_t>();
            syntax->rule = node->rule;

            const code_unit_t * cu = node->code_unit;
            if (cu != nullptr && cu->s != nullptr && cu->length > 0 && cu->s >= block.s && cu->s <= block.s + block.length)
            {
                syntax->offset = (size_t)(cu->s - block.s);
                syntax->length = (size_t)cu->length;
            }

            if (node->elements.empty() && syntax->length > 0)
            {
                // A node that has no elements but its code (an operand of an operator, the code of cs): the code is its one token.
                apl_syntax_t::element_t code;
                code.token = true;
                code.kind = _T("code");
                code.text = string_t(cu->s, syntax->length);
                code.offset = syntax->offset;
                code.length = syntax->length;
                syntax->elements.push_back(code);
            }

            for (const apl_ast_node_t::element_t & element : node->elements)
            {
                apl_syntax_t::element_t out;

                if (element.token != nullptr)
                {
                    // The tokens that start and end the code are not a part of it.
                    if (element.token->value == code_end_token_value || element.token->value == flag_start_token_value)
                        continue;

                    const code_unit_t & tcu = element.token->code_unit;
                    out.token = true;
                    out.kind = kind_of(element.token);

                    // A token that the compiler inserted to go on after an error (a missing number) is not in the code: it has no text and no place of its own.
                    bool inside = tcu.s != nullptr && tcu.length >= 0 && tcu.s >= block.s && tcu.s + tcu.length <= block.s + block.length;

                    out.text = inside? string_t(tcu.s, (size_t)tcu.length) : string_t();
                    out.offset = inside? (size_t)(tcu.s - block.s) : (size_t)block.length;
                    out.length = inside? (size_t)tcu.length : 0;
                }
                else if (auto * child = dynamic_cast<apl_ast_node_t *>(element.node))
                {
                    out.node = __make_syntax(child, block, kind_of, rule_of, error);
                }
                else if (element.node != nullptr)
                {
                    // A node of cs: the place and the text of it.
                    out.node = std::make_shared<apl_syntax_t>();
                    out.node->rule = rule_of(element.node);

                    const code_unit_t * ccu = element.node->code_unit;
                    if (ccu != nullptr && ccu->s != nullptr && ccu->length > 0 && ccu->s >= block.s && ccu->s <= block.s + block.length)
                    {
                        out.node->offset = (size_t)(ccu->s - block.s);
                        out.node->length = (size_t)ccu->length;

                        apl_syntax_t::element_t code;
                        code.token = true;
                        code.kind = _T("code");
                        code.text = string_t(ccu->s, (size_t)ccu->length);
                        code.offset = out.node->offset;
                        code.length = out.node->length;
                        out.node->elements.push_back(code);
                    }
                }
                else
                {
                    continue;
                }

                syntax->elements.push_back(out);
            }

            return syntax;
        }
    }

    ////////// ////////// ////////// ////////// //////////

    // The operator of C# that an operator of a lexicon is like: the same text, and the same count of operands. Null when C# has none.
    const operator_property_t * apl_operator_like(const string_t & arity, const string_t & like)
    {
        size_t operands = arity == _T("binary")? 2 : 1, adhere = arity == _T("prefix")? 0 : 1;

        for (int op = 0; op < (int)operator_t::__inner_end__; op++)
        {
            const operator_property_t * property = get_system_operator_property((operator_t)op);
            if (property != nullptr && like == get_system_operator_string((operator_t)op) && (size_t)property->arity == operands && (size_t)property->adhere == adhere)
                return property;
        }

        return nullptr;
    }

    // Constructor.
    apl_lang_service_t::apl_lang_service_t(lang_service_base_t * base_service, lang_id_t lang_id,
                                                            const apl_language_data_t * data)
        : __super_t(base_service), __data(data), __range(lang_id), __branches(lang_id)
        , __keywords((token_value_t)common_token_value_t::name)
    {
        // The words of a base lexicon: the values are the codes of the range after the kinds of the lexicon (none for a base lexicon), from 1.
        const std::vector<string_t> & words = __data->lexicon->words();
        for (size_t k = 0; k < words.size(); k++)
            __keywords.add(words[k].c_str(), __range.value((int)k + 1));

        // The case of the words: the one that the parameters have by default (a file or a block that gives others is told by apply_params).
        lang_params_t defaults;
        for (const lang_param_decl_t & decl : __data->params)
            defaults[decl.key] = decl.default_value;

        __ignore_case = __data->lexicon->ignore_case(defaults);
        __keywords.set_ignore_case(__ignore_case);

        // The operators: a token of the lexicon that has the priority and the direction of an operator of C# (`binary "*"`).
        // An operator is the same as another (`=`, the default), tighter (`>`) or looser (`<`); the other is an operator of C# ("*") or one of the lexicon
        // (pow). The priority of C# has room between two levels: a step of a relation is 16 of 256. The direction is the one of the operator that it is like,
        // or the one that the rule says (left, right).
        const std::vector<string_t> & kinds = __data->lexicon->kinds();
        std::vector<const operator_property_t *> resolved(kinds.size(), nullptr);
        std::vector<bool> resolving(kinds.size(), false);

        std::function<const operator_property_t * (size_t)> resolve = [&](size_t k) -> const operator_property_t * {
            if (resolved[k] != nullptr)
                return resolved[k];

            string_t arity, like, assoc;
            char_t relation = _T('=');
            bool like_is_rule = false;

            if (__data->lexicon->is_literal((int)k) || !__data->lexicon->operator_of((int)k, arity, like)
                    || !__data->lexicon->operator_style_of((int)k, relation, like_is_rule, assoc) || resolving[k])
                return nullptr;

            resolving[k] = true;

            // The operator that it is like (apl_languages_t::add has told the one that is not).
            const operator_property_t * base = nullptr;
            if (like_is_rule)
            {
                int other = __data->lexicon->kind_of(like);
                base = other < 0? nullptr : resolve((size_t)other);
            }
            else
            {
                base = apl_operator_like(arity, like);
            }

            resolving[k] = false;

            if (base == nullptr)
                return nullptr;

            if (relation == _T('=') && assoc.empty())
                return resolved[k] = base;

            __owned_operators.push_back(*base);
            operator_property_t & own = __owned_operators.back();

            if (relation == _T('>'))
                own.priority -= 16;
            else if (relation == _T('<'))
                own.priority += 16;

            if (assoc == _T("left"))
                own.direct = operator_direct_t::left_to_right;
            else if (assoc == _T("right"))
                own.direct = operator_direct_t::right_to_left;

            return resolved[k] = &own;
        };

        for (size_t k = 0; k < kinds.size(); k++)
        {
            string_t arity, like;
            if (__data->lexicon->is_literal((int)k) || !__data->lexicon->operator_of((int)k, arity, like))
                continue;

            const operator_property_t * found = resolve(k);
            if (found == nullptr)
                continue;

            if (__operators.size() <= k)
                __operators.resize(k + 1);

            __operators[k].property = found;
            __operators[k].arity = arity;
        }
    }

    // The operator of a value of the range, or null.
    const apl_lang_service_t::__operator_t * apl_lang_service_t::__operator_of(token_value_t value) const
    {
        if (__operators.empty() || !__range.contains(value))
            return nullptr;

        size_t kind = (size_t)__range.code(value) - 1;
        return kind < __operators.size() && __operators[kind].property != nullptr? &__operators[kind] : nullptr;
    }

    // Returns operator property: the operators of the lexicon are like those of C#.
    const operator_property_t * apl_lang_service_t::get_operator_property(token_value_t value)
    {
        if (const __operator_t * op = __operator_of(value))
            return op->property;

        return __super_t::get_operator_property(value);
    }

    // The code of an operator of the language in a file (docs/merged-languages-phase5.md): the node that the language gets has the operator and its operands,
    // in the order of the code (`a ** b`, `!! a`, `a ??`); each operand is the code of cs.
    ast_node_t * apl_lang_service_t::build_operator_entry(ast_context_t & context, const analyze_operator_site_t & site, lang_id_t & lang, string_t & kind)
    {
        const __operator_t * op = site.token == nullptr? nullptr : __operator_of(site.token->value);
        if (op == nullptr)
            return __super_t::build_operator_entry(context, site, lang, kind);

        const code_file_t * file = site.token->code_unit.file;
        size_t expected = op->arity == _T("binary")? 2 : 1;
        if (site.operand_count != expected)
            return nullptr;

        auto * root = context.compile_context.new_obj<apl_ast_node_t>(context, (ast_value_t)0, string_t(_T("@entry")));
        root->code_unit = context.compile_context.new_obj<code_unit_t>(site.begin, (int32_t)(site.end - site.begin), file);

        auto add_operand = [&](size_t k) {
            auto * operand = context.compile_context.new_obj<apl_ast_node_t>(context, (ast_value_t)0, string_t(_T("operand")));
            operand->code_unit = context.compile_context.new_obj<code_unit_t>(site.operand_begin[k], (int32_t)(site.operand_end[k] - site.operand_begin[k]), file);

            apl_ast_node_t::element_t element;
            element.node = operand;
            root->elements.push_back(element);
        };

        auto add_operator = [&]() {
            apl_ast_node_t::element_t element;
            element.token = site.token;
            root->elements.push_back(element);
        };

        if (op->arity == _T("prefix"))
        {
            add_operator();
            add_operand(0);
        }
        else if (op->arity == _T("postfix"))
        {
            add_operand(0);
            add_operator();
        }
        else
        {
            add_operand(0);
            add_operator();
            add_operand(1);
        }

        lang = __lang_id;
        kind = op->arity + _T("_operator");

        return root;
    }

    // The value of a word of the language, or -1.
    analyze_node_value_t apl_lang_service_t::__word_value(const string_t & text) const
    {
        const std::vector<string_t> & words = __data->lexicon->words();
        for (size_t k = 0; k < words.size(); k++)
        {
            if (words[k] == text)
                return (analyze_node_value_t)__range.value((int)k + 1);
        }

        return (analyze_node_value_t)-1;
    }

    // Whether the language has a lexer of its own.
    bool apl_lang_service_t::has_own_lexer()
    {
        // A language that has words reads them (a probe of its own): the words are not tokens of cs.
        return !__data->lexicon->is_base() || !__data->lexicon->words().empty();
    }

    // The service of the language over the services of the languages before it in a file.
    lang_service_base_t * apl_lang_service_t::create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
    {
        auto * service = context.new_obj<apl_lang_service_t>(base, lang_id, __data);
        service->__merged = true;
        service->__lang_id = lang_id;

        return service;
    }

    // Adds the rules of the language to the pattern of a file: a segment of its own (its rules are private to it, `$+name` adds alternatives to the public
    // rules of cs), not its root: the root of the file is the one of cs.
    void apl_lang_service_t::merge_analyze_pattern(global_context_t & context, string_t & pattern)
    {
        merge_analyze_pattern_with_params(context, pattern, lang_params_t());
    }

    // The parameters of the language (`using language x(key: value);`).
    void apl_lang_service_t::declare_params(std::vector<lang_param_decl_t> & decls)
    {
        decls.insert(decls.end(), __data->params.begin(), __data->params.end());
    }

    // The same, with the pattern of the values of the parameters.
    void apl_lang_service_t::merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params)
    {
        pattern += _T("\n%language ") + __data->def.name + _T("\n") + apl_pattern_without_root(__data->pattern_for(params)) + _T("\n");
    }

    // Returns token reader: the lexer of the lexicon, or the one of cs.
    token_reader_t * apl_lang_service_t::create_token_reader(token_reader_context_t & context)
    {
        token_reader_t * own = create_member_token_reader(context);

        // A block of a language that has a lexicon of its own and names the public rules of cs has the code of cs in it: it is read at the same places by the
        // reader of cs and by the one of the language (as a file that has the language), when both can.
        if (!__data->lexicon->is_base() && __data->info.public_rules && !__merged)
        {
            std::vector<merged_token_member_t> members = { merged_token_member_t { __super_t::create_token_reader(context) }, merged_token_member_t { own } };

            if (merged_token_reader_t::can_read_all(members))
            {
                return context.new_obj<merged_token_reader_t>(context, std::move(members), [this](token_value_t value) {
                    return this->get_token_string(value);
                });
            }
        }

        return own;
    }

    // The words are read with the case that the parameters say (`nocase when case == insensitive`).
    void apl_lang_service_t::apply_params(const lang_params_t & params)
    {
        __ignore_case = __data->lexicon->ignore_case(params);
        __keywords.set_ignore_case(__ignore_case);
    }

    // The reader of the language as a member of a file or a block that has parameters: the case of its words is the one that they say.
    token_reader_t * apl_lang_service_t::create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
    {
        bool ignore_case = __data->lexicon->ignore_case(params);

        if (__data->lexicon->is_base())
        {
            token_reader_t * base = __super_t::create_token_reader(context);
            const std::vector<string_t> & words = __data->lexicon->words();
            if (words.empty())
                return base;

            // The words with the case that the parameters say (the service is one for all the files: the words of the reader are its own).
            auto * holder = context.new_obj<owned_keywords_t>((token_value_t)common_token_value_t::name);
            for (size_t k = 0; k < words.size(); k++)
                holder->keywords.add(words[k].c_str(), __range.value((int)k + 1));

            holder->keywords.set_ignore_case(ignore_case);
            return context.new_obj<__word_reader_t>(context, base, holder->keywords);
        }

        return context.new_obj<__token_reader_t>(context, *__data->lexicon, __range, ignore_case);
    }

    // The reader of the language as a member of a file: the lexer of its lexicon, or the one of cs with the words.
    token_reader_t * apl_lang_service_t::create_member_token_reader(token_reader_context_t & context)
    {
        if (__data->lexicon->is_base())
        {
            token_reader_t * base = __super_t::create_token_reader(context);
            if (__data->lexicon->words().empty())
                return base;

            return context.new_obj<__word_reader_t>(context, base, __keywords);
        }

        return context.new_obj<__token_reader_t>(context, *__data->lexicon, __range, __ignore_case);
    }

    // Returns token property.
    const token_property_t * apl_lang_service_t::get_token_property(token_value_t value)
    {
        // The operators of the language (the expression analyzer combines them with their operands).
        if (__operator_of(value) != nullptr)
        {
            static const token_property_t operator_property = { true, false, false };
            return &operator_property;
        }

        if (__range.contains(value) && (!__data->lexicon->is_base() || __is_word_code(__range.code(value))))
            return &__token_property;

        return __super_t::get_token_property(value);
    }

    // Returns string description of a token.
    const string_t apl_lang_service_t::get_token_string(token_value_t value)
    {
        if (__data->lexicon->is_base())
        {
            // A word: its text.
            if (__range.contains(value) && __is_word_code(__range.code(value)))
                return __data->lexicon->words()[(size_t)__range.code(value) - 1];
        }
        else if (__range.contains(value))
        {
            const std::vector<string_t> & kinds = __data->lexicon->kinds();
            size_t kind = (size_t)__range.code(value) - 1;

            if (kind < kinds.size())
                return kinds[kind];

            if (kind == kinds.size())
                return _T("unknown");
        }

        return __super_t::get_token_string(value);
    }

    // Returns string description of branch.
    const string_t apl_lang_service_t::get_branch_string(analyze_node_value_t value)
    {
        if (__branches.contains(value))
        {
            size_t code = (size_t)__branches.code(value) - 1;
            if (code < __branch_names.size())
                return __branch_names[code];
        }

        return __super_t::get_branch_string(value);
    }

    // Returns the name of the branch of the value.
    string_t apl_lang_service_t::__branch_name_of(ast_value_t value)
    {
        if (__branches.contains(value))
        {
            size_t code = (size_t)__branches.code(value) - 1;
            if (code < __branch_names.size())
                return __branch_names[code];
        }

        return string_t();
    }

    // Returns analyze pattern.
    const string_t apl_lang_service_t::get_analyze_pattern(global_context_t & context)
    {
        // The pattern of the language with the defaults of its parameters.
        const string_t own_pattern = __data->pattern_for(lang_params_t());

        // A language that names the public rules of the file ($expression) is read with the rules of cs: the pattern is the one that a file with the
        // language alone has (its root is the root).
        if (__data->info.public_rules && __data->lexicon->is_base())
            return apl_pattern_without_root(__super_t::get_analyze_pattern(context)) + _T("\n%language ") + __data->def.name + _T("\n") + own_pattern;

        // The same for a language that has a lexicon of its own (its tokens are read with those of cs, create_token_reader). The entries of the language
        // (`$+primary: ...`) are where it starts in a file: a block has no use of them.
        if (__data->info.public_rules)
        {
            return apl_pattern_without_root(__super_t::get_analyze_pattern(context)) + _T("\n%language ") + __data->def.name + _T("\n")
                        + apl_pattern_without_extensions(own_pattern);
        }

        return own_pattern;
    }

    // Gets node value: the tokens of a lexicon and the branches of the pattern are the values of the language.
    analyze_node_value_t apl_lang_service_t::get_node_value(global_context_t & context,
                                        const string_t & name, analyze_node_type_t node_type)
    {
        // The tokens of a lexicon. In a file (the service is made over others) the tokens of a segment of the language have its name before them (owner::name),
        // and the names that have no owner are those of the languages before it.
        if (node_type == analyze_node_type_t::token && !__data->lexicon->is_base())
        {
            string_t prefix = __data->def.name + _T("::");
            bool owned = name.compare(0, prefix.length(), prefix) == 0;

            // In a file, and in a block of a language that names the public rules of cs (the pattern has a segment of its own), the tokens of the language have its
            // name before them, and the names that have no owner are cs's.
            bool scoped = __merged || __data->info.public_rules;

            if (!scoped || owned)
            {
                int kind = __data->lexicon->kind_of(owned? name.substr(prefix.length()) : name);
                if (kind >= 0)
                    return (analyze_node_value_t)__range.value(kind + 1);

                if (!scoped)
                    return (analyze_node_value_t)-1;

                return __super_t::get_node_value(context, owned? name.substr(prefix.length()) : name, node_type);
            }
        }
        else if (node_type == analyze_node_type_t::token)
        {
            string_t prefix = __data->def.name + _T("::");
            bool owned = name.compare(0, prefix.length(), prefix) == 0;

            // A base lexicon has no tokens, but the words of the language (a block has no owner before the name): the tokens that cs knows are cs's, the
            // others are words when the language says so (a name that nobody knows is an error still).
            if (owned || (!__merged && !__data->lexicon->words().empty()))
            {
                string_t own = owned? name.substr(prefix.length()) : name;
                analyze_node_value_t value = __super_t::get_node_value(context, own, node_type);

                if (value == (analyze_node_value_t)-1)
                    return __word_value(own);

                return value;
            }
        }

        // The branches of the pattern, and their groups that have a name (the name has the one of the branch before the dot). The name of a rule
        // that is private in a file has its owner before it (owner::name).
        string_t own = name;
        string_t prefix = __data->def.name + _T("::");
        if (own.compare(0, prefix.length(), prefix) == 0)
            own = own.substr(prefix.length());

        if ((node_type == analyze_node_type_t::branch || node_type == analyze_node_type_t::branch_ref)
                && __data->info.branches.count(own) > 0)
        {
            auto it = __branch_codes.find(own);
            if (it == __branch_codes.end())
            {
                if (__branch_names.size() + 1 >= (size_t)lang_value_range_t::size)
                {
                    throw _E(compile::compile_error_code_t::unknown_lang,
                        sprintf(_T("language \"%1%\" has too many branches"), __data->def.name)
                    );
                }

                __branch_names.push_back(own);
                it = __branch_codes.insert({ own, (int)__branch_names.size() }).first;
            }

            return (analyze_node_value_t)__branches.value(it->second);
        }

        return __super_t::get_node_value(context, name, node_type);
    }

    // Builds ast node: a branch of the pattern keeps what it matched.
    ast_node_t * apl_lang_service_t::build_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        if (__branches.contains(args.node_value))
        {
            string_t rule = __branch_name_of((ast_value_t)args.node_value);
            if (__merged && __data->info.entries.count(rule) > 0)
                return __build_entry(context, args, rule);

            return __node_builder_t(context, args, rule).build();
        }

        return __super_t::build_ast(context, args);
    }

    // Builds an entry: the node of the language is made as ever, the node of cs that is returned is a placeholder (a constant 0): the code of the file is
    // read once with the rules of the languages, and a second time with what they translate to (phase 5).
    ast_node_t * apl_lang_service_t::__build_entry(ast_context_t & context, lang_ast_build_args_t & args, const string_t & rule)
    {
        ast_node_t * node = __node_builder_t(context, args, rule).build();

        if (const char * dump = std::getenv("APRIL_DUMP_LANG"))
        {
            if (std::string(dump) == "records")
            {
                auto * apl_node = dynamic_cast<apl_ast_node_t *>(node);
                const code_unit_t * cu = apl_node != nullptr? apl_node->code_unit : nullptr;

                std::cout << string_convert<char_t, char>(__data->def.name) << " " << string_convert<char_t, char>(__data->info.entries.at(rule))
                          << " " << string_convert<char_t, char>(rule) << " '"
                          << (cu != nullptr? string_convert<char_t, char>(string_t(cu->s, (size_t)cu->length)) : std::string()) << "'" << std::endl;
            }
        }

        // The code is kept for the translation: the file is read again with what the languages make of it.
        if (context.entries != nullptr)
        {
            auto * apl_node = dynamic_cast<apl_ast_node_t *>(node);
            const code_unit_t * cu = apl_node != nullptr? apl_node->code_unit : nullptr;

            if (cu != nullptr && cu->s != nullptr && cu->length > 0)
            {
                analyze_entry_record_t record;
                record.s = cu->s;
                record.length = (size_t)cu->length;
                record.lang = __lang_id;
                record.kind = __data->info.entries.at(rule);

                // The tree that the language gets has the entry as its root node.
                auto * root = context.compile_context.new_obj<apl_ast_node_t>(context, (ast_value_t)0, string_t(_T("@entry")));
                apl_ast_node_t::element_t element;
                element.node = node;
                root->elements.push_back(element);
                root->code_unit = cu;

                record.node = root;

                context.entries->push_back(record);
            }
        }

        // What takes the place of the code in the first reading: a node that the code around it takes (docs/merged-languages-phase5.md 4.3). A member or an
        // item of a file is not taken by anything: the constant is not used.
        const string_t & kind = __data->info.entries.at(rule);
        const code_unit_t * position = node->code_unit;

        if (kind == _T("statement"))
        {
            auto * group = context.compile_context.new_obj<__empty_statement_t>(context);
            group->code_unit = position;
            group->on_commit();

            return group;
        }

        if (kind == _T("type_name"))
            return __object_type_name(context, position);

        auto * placeholder = context.compile_context.new_obj<cvalue_ast_node_t>(context);
        placeholder->set_value(cvalue_t((int32_t)0));

        return placeholder;
    }

    // Builds the root: the elements of the code of the block.
    ast_node_t * apl_lang_service_t::build_root(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return __node_builder_t(context, args, string_t()).build();
    }

    // What the language is told about the block: the file, the place of the code in it, and how it is written.
    static apl_translate_info_t __make_info(const code_unit_t & block, const lang_translate_info_t & info)
    {
        apl_translate_info_t result;
        result.form = info.form;
        result.name = info.name;
        result.assembly = info.assembly;
        result.text = string_t(block.s, (size_t)block.length);

        // The place of the first character of the code in its file: it is found by counting the lines from the start of the source.
        result.begin_line = result.begin_column = 1;
        if (block.file != nullptr)
        {
            result.file_path = block.file->get_file_path();
            result.file_name = block.file->get_file_name();

            const char_t * source = block.file->get_source_code();
            if (source != nullptr && block.s >= source)
            {
                const char_t * end = source;
                while (*end != 0 && end < block.s)
                    end++;

                // The block must be in the source (a block that was made by a translation is not).
                if (end == block.s)
                {
                    for (const char_t * p = source; p < block.s; p++)
                    {
                        if (*p == _T('\n'))
                        {
                            result.begin_line++;
                            result.begin_column = 1;
                        }
                        else
                        {
                            result.begin_column++;
                        }
                    }
                }
            }
        }

        // The place that follows the code.
        result.end_line = result.begin_line;
        result.end_column = result.begin_column;
        for (int32_t k = 0; k < block.length; k++)
        {
            if (block.s[k] == _T('\n'))
            {
                result.end_line++;
                result.end_column = 1;
            }
            else
            {
                result.end_column++;
            }
        }

        return result;
    }

    // Translates the code of a block: the tree is given to the language, it gives the text of an expression.
    bool apl_lang_service_t::translate(ast_node_t * root, const code_unit_t & block, const lang_translate_info_t & info, string_t & text,
                                                                    lang_translate_error_t & error)
    {
        auto * node = dynamic_cast<apl_ast_node_t *>(root);
        bool native = (bool)__data->def.native_translate;

        if (node == nullptr || (!native && (__data->host == nullptr || __data->def.host_index < 0)))
        {
            error.message = sprintf(_T("the code of language \"%1%\" cannot be translated: the language is not ready"), __data->def.name);
            return false;
        }

        // The kind of a token: the rule of the lexicon (the text, for a literal), or what cs says.
        auto kind_of = [this](token_t * token) -> string_t {
            if (!__data->lexicon->is_base() && __range.contains(token->value))
            {
                const std::vector<string_t> & kinds = __data->lexicon->kinds();
                size_t kind = (size_t)__range.code(token->value) - 1;

                if (kind < kinds.size())
                    return __data->lexicon->is_literal((int)kind)? string_t(*token) : kinds[kind];

                // What the lexicon cannot read (the code that follows an error): the kind that is after the last one.
                if (kind == kinds.size())
                    return _T("unknown");
            }

            // A word of the language: its text.
            if (__data->lexicon->is_base() && __range.contains(token->value))
                return this->get_token_string(token->value);

            return __super_t::get_token_string(token->value);
        };

        // The rule of a node that cs built: the name of the public rule.
        auto rule_of = [this](ast_node_t * node) -> string_t {
            return __super_t::get_branch_string((analyze_node_value_t)node->value());
        };

        // APRIL_DUMP_LANG=tokens (`april lang tokens`): the tokens that the pattern took are written, and the block is the number 0.
        if (const char * dump = std::getenv("APRIL_DUMP_LANG"))
        {
            if (std::string(dump) == "tokens")
            {
                string_t problem;
                std::shared_ptr<apl_syntax_t> syntax = __make_syntax(node, block, kind_of, rule_of, problem);

                if (!problem.empty())
                {
                    error.message = problem;
                    return false;
                }

                std::function<void (const apl_syntax_t &)> write = [&](const apl_syntax_t & item) {
                    for (const apl_syntax_t::element_t & element : item.elements)
                    {
                        if (element.node != nullptr)
                        {
                            write(*element.node);
                        }
                        else if (element.token)
                        {
                            // The positions are in the code: the space that tells the language from its code is not part of it.
                            size_t origin = (block.length > 0 && block.s[0] == _T(' '))? 1 : 0;
                            int line = 1;
                            size_t column_start = origin;
                            for (size_t k = origin; k < element.offset && k < (size_t)block.length; k++)
                            {
                                if (block.s[k] == _T('\n'))
                                {
                                    line++;
                                    column_start = k + 1;
                                }
                            }

                            std::cout << string_convert<char_t, char>(element.kind) << " '" << string_convert<char_t, char>(element.text) << "' "
                                      << line << ":" << (element.offset - column_start + 1) << "\n";
                        }
                    }
                };

                write(*syntax);
                std::cout.flush();

                text = _T("0");
                return true;
            }
        }

        // A language that is written in C++ reads the tree itself.
        if (native)
        {
            string_t problem;
            std::shared_ptr<apl_syntax_t> syntax = __make_syntax(node, block, kind_of, rule_of, problem);

            if (!problem.empty())
            {
                error.message = problem;
                return false;
            }

            return __data->def.native_translate(*syntax, string_t(block.s, (size_t)block.length), __make_info(block, info), text, error);
        }

        lang_tree_builder_t builder;
        __tree_maker_t maker(builder, block, kind_of, rule_of);

        lang_tree_ref_t ref = maker.make(node);
        if (!maker.error.empty())
        {
            error.message = maker.error;
            return false;
        }

        std::vector<uint8_t> tree = builder.build(ref);

        apl_error_t host_error;
        bool done = __data->host->translate(__data->def.host_index, tree.data(), tree.size(), __make_info(block, info), text, host_error);

        // The messages that are not the error: the warnings, the informations and the other errors.
        for (const apl_message_t & message : host_error.others)
        {
            lang_translate_error_t item;
            item.message = message.message;
            item.line = message.line;
            item.column = message.column;
            item.level = message.level;
            error.others.push_back(item);
        }

        if (!done)
        {
            error.message = host_error.message;
            error.line = host_error.line;
            error.column = host_error.column;
            return false;
        }

        return true;
    }

    // Finds the markers: the lexer of the lexicon knows what is a comment or a string.
    bool apl_lang_service_t::find_marker(const char_t * code, size_t length, size_t start,
            const char_t * const * markers, size_t marker_count,
            size_t & position, size_t & marker_index)
    {
        if (__data->lexicon->is_base())
        {
            return __super_t::find_marker(code, length, start, markers, marker_count,
                                                                position, marker_index);
        }

        return __data->lexicon->find_marker(code, length, start, markers, marker_count,
                                                                position, marker_index);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

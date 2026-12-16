
#include "lm_tree.h"
#include <modules/common_ast_maker.h>

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    typedef compile::compile_error_code_t __e_t;
    typedef common_token_value_t     __cs_token_t;
    typedef common_single_node_t     __single_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The ast node of a part of a construct (a stage of a query, a range): the tokens and the nodes that were read are
        // kept, the construct makes the nodes of the language of the code from them.
        class __part_node_t : public single_ast_node_t
        {
        public:
            __part_node_t(ast_context_t & context) { }

            __part_node_t(ast_context_t & context, ast_value_t value)
                : __value(value)
            { }

            virtual ast_value_t value() const override { return __value; }

            token_t *                 keyword = nullptr;    // The first token: map, sort, ...
            std::vector<ast_node_t *> nodes;                // The expressions.
            bool                      has_by = false;       // sort by (k), group by (k).
            bool                      descending = false;   // sort ... desc.

            virtual const string_t to_string() const override { return _T("[lm part ast]"); }

        private:
            ast_value_t __value = 0;           // The value of the branch (it is in the range of lm).
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a part.
        class __part_builder_t : public tast_builder_t<__part_node_t>
        {
            typedef tast_builder_t<__part_node_t> __super_t;

        public:
            __part_builder_t(ast_context_t & context, lang_ast_build_args_t & args)
                : __super_t(context, args), __range(lang_branch_range_t::owner_of((element_value_t)args.node_value))
            { }

            // Creates the node.
            virtual ast_node_t * create() override
            {
                return __node = __new_obj<__part_node_t>(__context, (ast_value_t)__args.node_value);
            }

            // Applies token.
            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if (token->value == __range.value(lm_token_t::k_desc))
                    __node->descending = true;

                // sort by (key), group by (key): the keyword that goes first is not the by.
                if (token->value == __range.value(lm_token_t::k_by) && __node->keyword != nullptr)
                    __node->has_by = true;

                if (__node->keyword == nullptr)
                    __node->keyword = token;
            }

            // Applies ast node.
            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __node->nodes.push_back(node);
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override { }

        private:
            lang_token_range_t  __range;        // The range of the values of the tokens of lm.
        };

        //-------- ---------- ---------- ---------- ----------

        // Makes the nodes of the language of the code (cs) for a construct of Loom: the calls of the methods of
        // System.Threading.Loom.Par and of the queries (LoomQuery<T>). The nodes take the position of the first node of
        // the construct.
        class __translator_t : public common_node_maker_t
        {
        public:
            __translator_t(ast_context_t & context, lang_id_t lang_id)
                : common_node_maker_t(context), __range(lang_id), __branches(lang_id)
            { }

            // Fills the node with the calls of the methods for the construct.
            void translate(__single_t * result, lm_branch_t branch, const std::vector<token_t *> & names,
                                                        const std::vector<ast_node_t *> & nodes)
            {
                ast_node_t * position = nodes.empty()? nullptr : nodes[0];

                switch (branch)
                {
                    case lm_branch_t::lm_query:
                        __query(result, nodes, position);
                        break;

                    case lm_branch_t::lm_for:
                        __for(result, names, nodes, position);
                        break;

                    case lm_branch_t::lm_do:
                        __do(result, nodes, position);
                        break;

                    case lm_branch_t::lm_spawn:
                        __spawn(result, nodes, position);
                        break;

                    case lm_branch_t::lm_join:
                        __call_par(result, _T("Join"), { __first(nodes) }, position);
                        break;

                    default:
                        __fail(_T("unexpected construct of Loom"));
                }
            }

        private:
            lang_token_range_t  __range;        // The range of the values of the tokens of lm.
            lang_branch_range_t __branches;     // The range of the values of the branches of lm.

            // Fails.
            void __fail(const string_t & message)
            {
                throw _E(__e_t::format_error, message);
            }

            // Returns the first node.
            ast_node_t * __first(const std::vector<ast_node_t *> & nodes)
            {
                if (nodes.empty())
                    __fail(_T("an expression is expected"));

                return nodes[0];
            }

            // Returns whether the node is a part (a range, a stage) of the branch.
            bool __is_part(ast_node_t * node, lm_branch_t branch)
            {
                return node != nullptr && node->value() == (ast_value_t)__branches.value(branch);
            }

            // Returns whether the node is the block of a method (the body of a lambda).
            static bool __is_block(ast_node_t * node)
            {
                return node != nullptr
                    && node->value() == (ast_value_t)xbranch_value_t::method_body;
            }

            // Par.method(arguments): the call takes the place of the code.
            void __call_par(__single_t * result, const char_t * method, const std::vector<ast_node_t *> & arguments,
                                                                                    ast_node_t * position)
            {
                call(result, name_expression(to_name(_T("Par")), position), method, arguments, position);
            }

            //-------- ---------- ---------- ---------- ----------
            // par xs | stage | stage ...

            void __query(__single_t * result, const std::vector<ast_node_t *> & nodes, ast_node_t * position)
            {
                size_t count = nodes.size();
                if (count == 0)
                    __fail(_T("a query needs a source"));

                // Par.From(source): the query of the items.
                ast_node_t * query = nullptr;
                if (count == 1)
                {
                    __call_par(result, _T("From"), { nodes[0] }, position);
                    return;
                }

                query = static_call(_T("Par"), _T("From"), { nodes[0] }, position);

                for (size_t index = 1; index < count; index++)
                {
                    if (!__is_part(nodes[index], lm_branch_t::lm_stage))
                        __fail(_T("a stage of a query is expected"));

                    bool last = index + 1 == count;
                    query = __stage(last? result : nullptr, query, (__part_node_t *)nodes[index], position);
                }
            }

            // The argument of a stage.
            ast_node_t * __argument(__part_node_t * stage, size_t index)
            {
                if (index >= stage->nodes.size())
                    __fail(_T("the argument of a stage is missing"));

                return stage->nodes[index];
            }

            // A stage: a method of the query that takes the lambda, or has no argument.
            ast_node_t * __stage(__single_t * single, ast_node_t * query, __part_node_t * stage, ast_node_t * position)
            {
                if (stage->keyword == nullptr)
                    __fail(_T("a stage of a query is expected"));

                token_value_t value = stage->keyword->value;

                if (!__range.contains(value))
                    __fail(_T("unexpected stage of a query"));

                switch ((lm_token_t)__range.code(value))
                {
                    case lm_token_t::k_foreach:   return call(single, query, _T("ForEach"), { __argument(stage, 0) }, position);
                    case lm_token_t::k_map:       return call(single, query, _T("Map"),      { __argument(stage, 0) }, position);
                    case lm_token_t::k_filter:    return call(single, query, _T("Filter"),   { __argument(stage, 0) }, position);
                    case lm_token_t::k_flat:      return call(single, query, _T("Flat"),     { __argument(stage, 0) }, position);
                    case lm_token_t::k_take:      return call(single, query, _T("Take"),     { __argument(stage, 0) }, position);
                    case lm_token_t::k_skip:      return call(single, query, _T("Skip"),     { __argument(stage, 0) }, position);
                    case lm_token_t::k_any:       return call(single, query, _T("Any"),      { __argument(stage, 0) }, position);
                    case lm_token_t::k_all:       return call(single, query, _T("All"),      { __argument(stage, 0) }, position);
                    case lm_token_t::k_group:     return call(single, query, _T("GroupBy"),  { __argument(stage, 0) }, position);

                    case lm_token_t::k_scan:      return call(single, query, _T("Scan"),
                                                            { __argument(stage, 0), __argument(stage, 1) }, position);

                    case lm_token_t::k_reduce:    return call(single, query, _T("Reduce"),
                                                            { __argument(stage, 0), __argument(stage, 1) }, position);

                    case lm_token_t::k_sort:      return __sort(single, query, stage, position);

                    case lm_token_t::k_distinct:  return call(single, query, _T("Distinct"), { }, position);
                    case lm_token_t::k_sum:       return call(single, query, _T("Sum"),      { }, position);
                    case lm_token_t::k_min:       return call(single, query, _T("Min"),      { }, position);
                    case lm_token_t::k_max:       return call(single, query, _T("Max"),      { }, position);
                    case lm_token_t::k_avg:       return call(single, query, _T("Average"),  { }, position);
                    case lm_token_t::k_collect:   return call(single, query, _T("Collect"),  { }, position);

                    // The count is a property.
                    case lm_token_t::k_count:     return member(single, query, _T("Count"), position);

                    default:
                        __fail(_T("unexpected stage of a query"));
                        return nullptr;
                }
            }

            // sort by (key) desc: the items in the order of the keys; sort alone: the items are the keys.
            ast_node_t * __sort(__single_t * single, ast_node_t * query, __part_node_t * stage, ast_node_t * position)
            {
                ast_node_t * key;

                if (stage->has_by)
                {
                    key = __argument(stage, 0);
                }
                else
                {
                    name_t item = to_name(_T("__item"));
                    key = lambda({ item }, name_expression(item, position), position);
                }

                return call(single, query, stage->descending? _T("SortByDescending") : _T("SortBy"), { key }, position);
            }

            //-------- ---------- ---------- ---------- ----------
            // for i in a .. b par { ... }

            void __for(__single_t * result, const std::vector<token_t *> & names, const std::vector<ast_node_t *> & nodes,
                                                                                            ast_node_t * position)
            {
                if (nodes.size() < 2 || !__is_block(nodes.back()))
                    __fail(_T("a parallel for needs a block"));

                ast_node_t * body = nodes.back();

                std::vector<name_t> variables;
                for (token_t * token : names)
                    variables.push_back(name_of(token));

                size_t heads = nodes.size() - 1;

                // for i in a .. b par: Par.For(a, b, i => { ... }) , with step: Par.For(a, b, step, i => { ... }).
                if (variables.size() == 1 && heads == 1 && __is_part(nodes[0], lm_branch_t::lm_range))
                {
                    __part_node_t * range = (__part_node_t *)nodes[0];
                    if (range->nodes.size() < 2)
                        __fail(_T("a range needs its bounds"));

                    std::vector<ast_node_t *> arguments = { range->nodes[0], range->nodes[1] };
                    if (range->nodes.size() > 2)
                        arguments.push_back(range->nodes[2]);

                    arguments.push_back(block_lambda(variables, body, position));
                    __call_par(result, _T("For"), arguments, position);
                    return;
                }

                // for x in xs par: Par.ForEach(xs, x => { ... }).
                if (variables.size() == 1 && heads == 1)
                {
                    __call_par(result, _T("ForEach"), { nodes[0], block_lambda(variables, body, position) }, position);
                    return;
                }

                // for (i, j) in a .. b by c .. d par: Par.For2D(a, b, c, d, (i, j) => { ... }).
                if (variables.size() == 2 && heads == 2 && __is_part(nodes[0], lm_branch_t::lm_range)
                                                        && __is_part(nodes[1], lm_branch_t::lm_range))
                {
                    __part_node_t * rows = (__part_node_t *)nodes[0], * columns = (__part_node_t *)nodes[1];
                    if (rows->nodes.size() != 2 || columns->nodes.size() != 2)
                        __fail(_T("the ranges of a two dimensional loop have no step"));

                    __call_par(result, _T("For2D"), {
                        rows->nodes[0], rows->nodes[1], columns->nodes[0], columns->nodes[1],
                        block_lambda(variables, body, position)
                    }, position);
                    return;
                }

                __fail(_T("a parallel for is for i in a .. b, for x in xs, or for (i, j) in a .. b by c .. d"));
            }

            //-------- ---------- ---------- ---------- ----------
            // par { a; b; c }

            void __do(__single_t * result, const std::vector<ast_node_t *> & nodes, ast_node_t * position)
            {
                if (nodes.size() < 2 || nodes.size() > 4)
                    __fail(_T("par { } has two to four branches (a block is one: put more in a par { } of its own)"));

                // Each statement is a lambda: () => { statement }.
                std::vector<ast_node_t *> branches;
                for (ast_node_t * statement : nodes)
                    branches.push_back(block_lambda({ }, block_of({ statement }, statement), statement));

                __call_par(result, _T("Do"), branches, position);
            }

            //-------- ---------- ---------- ---------- ----------
            // spawn expression, spawn { ... }

            void __spawn(__single_t * result, const std::vector<ast_node_t *> & nodes, ast_node_t * position)
            {
                ast_node_t * work = __first(nodes);

                // A block gives no value: Par.Start(() => { ... }), the task is a Task. An expression: Par.Spawn(() => e), a Task<T>.
                if (__is_block(work))
                    __call_par(result, _T("Start"), { block_lambda({ }, work, position) }, position);
                else
                    __call_par(result, _T("Spawn"), { lambda({ }, work, position) }, position);
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a construct: the result is the expression of the calls of the methods.
        class __construct_builder_t : public tast_builder_t<__single_t>
        {
            typedef tast_builder_t<__single_t> __super_t;

        public:
            __construct_builder_t(ast_context_t & context, lang_ast_build_args_t & args)
                : __super_t(context, args)
                , __branch((lm_branch_t)lang_branch_range_t(lang_branch_range_t::owner_of((element_value_t)args.node_value)).code(args.node_value))
            { }

            // Applies token.
            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                // The names are those of the variables of a loop.
                if (token->value == (token_value_t)__cs_token_t::name)
                    __names.push_back(token);
            }

            // Applies ast node.
            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __nodes.push_back(node);
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override
            {
                __translator_t(__context, lang_branch_range_t::owner_of((element_value_t)__args.node_value)).translate(__node, __branch, __names, __nodes);
            }

        private:
            lm_branch_t               __branch;
            std::vector<token_t *>    __names;
            std::vector<ast_node_t *> __nodes;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of lm.
    ast_node_t * build_lm_ast(ast_context_t & context, lang_ast_build_args_t & args, bool in_file)
    {
        // The language is the one that the branch is of (a file that has more languages has a language of its own).
        lang_id_t lang_id = lang_branch_range_t::owner_of((element_value_t)args.node_value);

        switch ((lm_branch_t)lang_branch_range_t(lang_id).code(args.node_value))
        {
            case lm_branch_t::lm_stage:
            case lm_branch_t::lm_range:
                return __part_builder_t(context, args).build();

            // The statements of a body that the host ends with a word (`Next`, `End Par`): the block of a method, as the braces make it.
            case lm_branch_t::lm_block: {
                std::vector<ast_node_t *> statements;
                analyze_element_t * element;

                while ((element = args.elements.next()) != nullptr)
                {
                    if (element->type == analyze_element_type_t::ast_node)
                        statements.push_back(element->ast_node);
                }

                if (statements.empty())
                    throw _E(__e_t::format_error, _T("the body of a parallel loop has no statement"));

                common_node_maker_t maker(context);
                return maker.block_of(statements, statements[0]);
            }

            case lm_branch_t::lm_for:
            case lm_branch_t::lm_do: {

                ast_node_t * node = __construct_builder_t(context, args).build();
                if (!in_file)
                    return node;

                // A statement of the file: the expression is an expression statement.
                common_node_maker_t maker(context);

                auto * statement = maker.new_node<expression_st_ast_node_t>();
                statement->set_child(expression_st_ast_node_t::__expression__, maker.expression(node, node));
                common_node_maker_t::at(statement, node);
                statement->on_commit();

                return statement;
            }

            default:
                return __construct_builder_t(context, args).build();
        }
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

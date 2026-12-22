
#include "lq_tree.h"
#include <modules/common_ast_maker.h>

namespace X_ROOT_NS::modules::lang_lq {

    using namespace core;
    using namespace compile;

    typedef compile::compile_error_code_t __e_t;
    typedef common_token_value_t     __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The ast node of a clause of a query: the tokens and the nodes that were read are kept, the
        // query makes the nodes of the language of the code from them.
        class __clause_node_t : public single_ast_node_t
        {
        public:
            __clause_node_t(ast_context_t & context) { }

            __clause_node_t(ast_context_t & context, ast_value_t value)
                : __value(value)
            { }

            virtual ast_value_t value() const override { return __value; }

            token_t *                 keyword = nullptr;    // The first token: from, where, ...
            std::vector<token_t *>    names;                // The names: x of from x in xs.
            ast_node_t *              type_name = nullptr;  // The type of a range variable.
            std::vector<ast_node_t *> nodes;                // The expressions, the clauses.
            bool                      descending = false;

            virtual const string_t to_string() const override { return _T("[lq clause ast]"); }

        private:
            ast_value_t __value = 0;           // The value of the branch (it is in the range of lq).
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a clause.
        class __clause_builder_t : public tast_builder_t<__clause_node_t>
        {
            typedef tast_builder_t<__clause_node_t> __super_t;

        public:
            __clause_builder_t(ast_context_t & context, lang_ast_build_args_t & args)
                : __super_t(context, args), __range(lang_branch_range_t::owner_of((element_value_t)args.node_value))
            { }

            // Creates the node.
            virtual ast_node_t * create() override
            {
                return __node = __new_obj<__clause_node_t>(__context, (ast_value_t)__args.node_value);
            }

            // Applies token.
            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if (token->value == (token_value_t)__cs_token_t::name)
                {
                    __node->names.push_back(token);
                    return;
                }

                if (token->value == __range.value(lq_token_t::k_descending))
                    __node->descending = true;

                if (__node->keyword == nullptr)
                    __node->keyword = token;
            }

            // Applies ast node.
            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                if (node->value() == (ast_value_t)common_branch_value_t::type_name)
                    __node->type_name = node;
                else
                    __node->nodes.push_back(node);
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override { }

        private:
            lang_token_range_t  __range;        // The range of the values of the tokens of lq.
        };

        //-------- ---------- ---------- ---------- ----------

        typedef common_single_node_t __single_t;

        // Makes the nodes of the language of the code (cs) for a query: the calls of the methods of
        // System.Linq. The nodes take the positions of the clauses of the query.
        //
        // The range variable is the param of the lambdas while there is only one. With more than
        // one (from x in xs from y in ys) the items of the source are pairs, TransparentIdentifier
        // of the item before and the new variable: the lambdas of the clauses that follow have the
        // pair as their param, and give its parts to TransparentIdentifier.Bind with the params that
        // have the names of the variables: __t => Bind((x, y) => body, __t.Item1, __t.Item2), with
        // any count of variables.
        class __translator_t : public common_node_maker_t
        {
        public:
            __translator_t(ast_context_t & context, lang_id_t lang_id)
                : common_node_maker_t(context), __branches(lang_id) { extension_namespace = _T("System.Linq"); }

            // Fills the node with the calls of the methods for the clauses.
            void translate(__single_t * result, const std::vector<ast_node_t *> & parts)
            {
                __clause_node_t * from = __clause(parts.empty()? nullptr : parts[0],
                                                  lq_branch_t::lq_from);

                if (from->names.empty() || from->nodes.empty())
                    __fail(from, _T("a from clause is expected"));

                __vars.clear();
                __vars.push_back(name_of(from->names[0]));

                ast_node_t * source = from->nodes[0];
                if (from->type_name != nullptr)
                    source = __cast(source, from->type_name, __vars[0], from);

                __run(result, parts, 1, source);
            }

        private:
            lang_branch_range_t __branches;     // The range of the values of the branches of lq.
            std::vector<name_t> __vars;         // The range variables.
            int                 __counter = 0;

            // Fails.
            void __fail(ast_node_t * node, const string_t & message)
            {
                throw _E(__e_t::format_error, message);
            }

            // Returns the clause.
            __clause_node_t * __clause(ast_node_t * node, lq_branch_t branch)
            {
                if (node == nullptr || node->value() != (ast_value_t)__branches.value(branch))
                    throw _E(__e_t::format_error, _T("a from clause is expected"));

                return (__clause_node_t *)node;
            }

            //-------- ---------- ---------- ---------- ----------
            // The clauses.

            // Runs the clauses from the index: the last one fills the result.
            void __run(__single_t * result, const std::vector<ast_node_t *> & parts, size_t index,
                                                                         ast_node_t * source)
            {
                for (size_t k = index; k < parts.size(); k++)
                {
                    __clause_node_t * clause = (__clause_node_t *)parts[k];
                    bool last = k + 1 == parts.size();

                    switch ((lq_branch_t)__branches.code(clause->value()))
                    {
                        case lq_branch_t::lq_where:
                            source = call(nullptr, source, _T("Where"),
                                { __element_lambda(clause, [&]() { return clause->nodes[0]; }) },
                                clause);
                            break;

                        case lq_branch_t::lq_let:
                            source = __let(clause, source);
                            break;

                        case lq_branch_t::lq_from:
                            source = __more_from(clause, source);
                            break;

                        case lq_branch_t::lq_join:
                            source = __join(clause, source);
                            break;

                        case lq_branch_t::lq_orderby:
                            source = __orderby(clause, source);
                            break;

                        case lq_branch_t::lq_select:
                            source = call(last? result : nullptr, source, _T("Select"),
                                { __element_lambda(clause, [&]() { return clause->nodes[0]; }) },
                                clause);

                            __continue(result, parts, k, source);
                            return;

                        case lq_branch_t::lq_group:
                            if (clause->nodes.size() < 2)
                                __fail(clause, _T("group needs an element and a key"));

                            source = call(last? result : nullptr, source, _T("GroupBy"), {
                                __element_lambda(clause, [&]() { return clause->nodes[1]; }),
                                __element_lambda(clause, [&]() { return clause->nodes[0]; })
                            }, clause);

                            __continue(result, parts, k, source);
                            return;

                        default:
                            __fail(clause, _T("unexpected clause of a query"));
                    }
                }

                __fail(nullptr, _T("a query must end with select or group"));
            }

            // The query goes on with "into name" after select or group: the result is the source of
            // the clauses that follow.
            void __continue(__single_t * result, const std::vector<ast_node_t *> & parts,
                                                    size_t index, ast_node_t * source)
            {
                if (index + 1 == parts.size())
                    return;

                if (index + 2 != parts.size()
                        || parts[index + 1]->value() != (ast_value_t)__branches.value(lq_branch_t::lq_into))
                    __fail(parts[index + 1], _T("nothing can follow select or group but into"));

                __clause_node_t * into = (__clause_node_t *)parts[index + 1];
                if (into->names.empty())
                    __fail(into, _T("the name of a range variable is expected"));

                __vars.clear();
                __vars.push_back(name_of(into->names[0]));

                __run(result, into->nodes, 0, source);
            }

            // let name = expression: the new variable is the second of a pair.
            ast_node_t * __let(__clause_node_t * clause, ast_node_t * source)
            {
                if (clause->names.empty() || clause->nodes.empty())
                    __fail(clause, _T("let needs a name and a value"));

                name_t name = name_of(clause->names[0]);

                ast_node_t * lambda = __element_lambda(clause, [&]() {
                    return expression(__create(__rebuild_item(clause), clause->nodes[0], clause),
                                        clause);
                });

                source = call(nullptr, source, _T("Select"), { lambda }, clause);
                __vars.push_back(name);

                return source;
            }

            // from y in ys: SelectMany(item => ys, (item, y) => TransparentIdentifier.Create(item, y)).
            ast_node_t * __more_from(__clause_node_t * clause, ast_node_t * source)
            {
                if (clause->names.empty() || clause->nodes.empty())
                    __fail(clause, _T("a from clause needs a name and a collection"));

                name_t name = name_of(clause->names[0]);

                ast_node_t * collection = clause->nodes[0];
                if (clause->type_name != nullptr)
                    collection = __cast(collection, clause->type_name, name, clause);

                // The collection may use the range variables before.
                ast_node_t * selector = __element_lambda(clause, [&]() { return collection; });

                source = call(nullptr, source, _T("SelectMany"),
                                { selector, __pair_lambda(clause, name, name) }, clause);

                __vars.push_back(name);
                return source;
            }

            // join y in ys on a equals b, with "into g" the result of GroupJoin has the group.
            ast_node_t * __join(__clause_node_t * clause, ast_node_t * source)
            {
                if (clause->names.empty() || clause->nodes.size() < 3)
                    __fail(clause, _T("join needs a name, a collection and the keys"));

                name_t name = name_of(clause->names[0]);
                bool grouped = clause->names.size() > 1;
                name_t result_name = grouped? name_of(clause->names[1]) : name;

                ast_node_t * inner = clause->nodes[0];
                if (clause->type_name != nullptr)
                    inner = __cast(inner, clause->type_name, name, clause);

                ast_node_t * outer_key = __element_lambda(clause, [&]() { return clause->nodes[1]; });
                ast_node_t * inner_key = lambda({ name }, clause->nodes[2], clause);

                source = call(nullptr, source, grouped? _T("GroupJoin") : _T("Join"), {
                    inner, outer_key, inner_key, __pair_lambda(clause, result_name, result_name)
                }, clause);

                __vars.push_back(result_name);
                return source;
            }

            // orderby a, b descending: OrderBy(..).ThenByDescending(..).
            ast_node_t * __orderby(__clause_node_t * clause, ast_node_t * source)
            {
                bool first = true;

                for (ast_node_t * node : clause->nodes)
                {
                    __clause_node_t * ordering = (__clause_node_t *)node;
                    if (ordering->nodes.empty())
                        __fail(ordering, _T("an expression is expected"));

                    const char_t * method = first?
                        (ordering->descending? _T("OrderByDescending") : _T("OrderBy"))
                      : (ordering->descending? _T("ThenByDescending") : _T("ThenBy"));

                    source = call(nullptr, source, method, {
                        __element_lambda(ordering, [&]() { return ordering->nodes[0]; })
                    }, ordering);

                    first = false;
                }

                if (first)
                    __fail(clause, _T("orderby needs an expression"));

                return source;
            }

            //-------- ---------- ---------- ---------- ----------
            // The nodes.

            // The items of the collection are converted to the type: ys.Select((Type y) => y).
            ast_node_t * __cast(ast_node_t * source, ast_node_t * type_name, name_t name,
                                                                        ast_node_t * position)
            {
                return call(nullptr, source, _T("Select"),
                              { typed_lambda(type_name, name, position) }, position);
            }

            // The name of the param of the lambdas that have the item of the source.
            name_t __item_param()
            {
                return __vars.size() == 1? __vars[0] : to_name(_F(_T("__t%1%"), ++__counter));
            }

            // A lambda of the item of the source, its body is made by the function: the range
            // variables are its param, or the params of the function that has the pair.
            template<typename body_t>
            ast_node_t * __element_lambda(ast_node_t * position, body_t body_function)
            {
                if (__vars.size() == 1)
                    return lambda({ __vars[0] }, body_function(), position);

                name_t item = __item_param();

                // The paths of the variables in the pair: ((a, b), c) is a = Item1.Item1.
                std::vector<ast_node_t *> arguments;
                size_t count = __vars.size();

                for (size_t index = 0; index < count; index++)
                {
                    std::vector<const char_t *> path;

                    size_t depth = index == 0? count - 1 : count - 1 - index;
                    for (size_t k = 0; k < depth; k++)
                        path.push_back(_T("Item1"));

                    if (index > 0)
                        path.push_back(_T("Item2"));

                    arguments.push_back(expression(
                        member_expression(item, path, position), position));
                }

                // The function is the first argument, the values follow it.
                arguments.insert(arguments.begin(), lambda(__vars, body_function(), position));

                ast_node_t * bind = call(nullptr, __transparent(position), _T("Bind"), arguments, position);

                return lambda({ item }, expression(bind, position), position);
            }

            // The pair of the item and the new variable, for the result of SelectMany or Join:
            // (item, y) => TransparentIdentifier.Create(item, y).
            ast_node_t * __pair_lambda(ast_node_t * position, name_t second_param, name_t second_name)
            {
                name_t item = __item_param();

                ast_node_t * first_value = name_expression(item, position);
                ast_node_t * second_value = name_expression(second_name, position);

                return lambda({ item, second_param },
                    expression(__create(first_value, second_value, position), position), position);
            }

            // The item of the source made again from the variables: the pair of the pair.
            ast_node_t * __rebuild_item(ast_node_t * position)
            {
                ast_node_t * item = name_expression(__vars[0], position);

                for (size_t index = 1; index < __vars.size(); index++)
                {
                    item = __create(item, name_expression(__vars[index], position), position);
                }

                return item;
            }

            // System.Linq.TransparentIdentifier: it is written with its namespace, the file needs no `using System.Linq;`.
            ast_node_t * __transparent(ast_node_t * position)
            {
                return member_expression(to_name(_T("System")), { _T("Linq"), _T("TransparentIdentifier") }, position);
            }

            // TransparentIdentifier.Create(first, second).
            ast_node_t * __create(ast_node_t * first, ast_node_t * second, ast_node_t * position)
            {
                return call(nullptr, __transparent(position), _T("Create"),
                    { expression(first, position), expression(second, position) }, position);
            }
        };

        //-------- ---------- ---------- ---------- ----------

        // Builder of a query: the result is the expression of the calls of the methods.
        class __query_builder_t : public tast_builder_t<__single_t>
        {
            typedef tast_builder_t<__single_t> __super_t;

        public:
            using __super_t::__super_t;

            // Applies token.
            virtual void apply_token(token_t * token, __apply_token_args_t & args) override { }

            // Applies ast node.
            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                __parts.push_back(node);
            }

            // Build completed.
            virtual void completed(__completed_args_t & args) override
            {
                __translator_t(__context, lang_branch_range_t::owner_of((element_value_t)__args.node_value)).translate(__node, __parts);
            }

        private:
            std::vector<ast_node_t *> __parts;
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of lq.
    ast_node_t * build_lq_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        // The language is the one that the branch is of (a file that has more languages has a language of its own).
        lang_id_t lang_id = lang_branch_range_t::owner_of((element_value_t)args.node_value);

        if (args.node_value == lang_branch_range_t(lang_id).value(lq_branch_t::lq_query))
            return __query_builder_t(context, args).build();

        return __clause_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lq

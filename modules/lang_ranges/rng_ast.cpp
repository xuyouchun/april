#include "rng_tree.h"
#include <modules/common_ast_maker.h>

namespace X_ROOT_NS::modules::lang_ranges {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t       __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        //-------- ---------- ---------- ---------- ----------

        // Builds an index counted from the end (^1), or a range (1..3, ..2, 1.., ^3..^1): the node is the one of cs that was made for them (index_range): its
        // eobject is the call of System.RangeHelper.FromEnd(1), or System.RangeHelper.Of(1, false, 3, false).
        //
        // The tokens are `^` (before the expression that it is for), `..`, and the nodes of the expressions of the ends: the first one is the start, the one
        // after `..` is the end.
        class __range_builder_t : public tast_builder_t<index_range_ast_node_t>
        {
            typedef tast_builder_t<index_range_ast_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                switch ((__cs_token_t)token->value)
                {
                    case __cs_token_t::bit_xor:
                        __hat = true;
                        break;

                    case __cs_token_t::dot_dot:
                        __dots = true;
                        __node->dots = true;
                        break;

                    default:
                        // The symbols of the language (rng_dots, rng_hat) are read where the host has none (vb): the text tells.
                        if (token->code_unit.length == 2 && token->code_unit.s[0] == _T('.') && token->code_unit.s[1] == _T('.'))
                        {
                            __dots = true;
                            __node->dots = true;
                        }
                        else if (token->code_unit.length == 1 && token->code_unit.s[0] == _T('^'))
                            __hat = true;

                        break;
                }
            }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                // (A cast of the pointer is wrong: the node has more bases.)
                if (dynamic_cast<expression_ast_t *>(node) == nullptr)
                    return;

                if (!__dots)
                {
                    __node->set_child(index_range_ast_node_t::__from__, node);
                    __node->from_hat = __hat;
                }
                else
                {
                    __node->set_child(index_range_ast_node_t::__to__, node);
                    __node->to_hat = __hat;
                }

                __hat = false;
            }

            virtual void completed(__completed_args_t & args) override
            {
                __node->on_commit();
            }

        private:
            bool __hat = false;         // ^ is written before the next expression.
            bool __dots = false;        // .. is written.
        };

        //-------- ---------- ---------- ---------- ----------

        // The argument of an index or of a call that is a range (a[1..3], a(1..3)): the argument has an expression, and the expression has the range.
        class __argument_builder_t : public tast_builder_t<argument_ast_node_t>
        {
            typedef tast_builder_t<argument_ast_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override { }

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                if (dynamic_cast<index_range_ast_node_t *>(node) == nullptr)
                    return;

                common_node_maker_t maker(__context);
                __node->set_child(argument_ast_node_t::__expression__, maker.expression(node, node));
                maker.at(__node, node);
            }

            virtual void completed(__completed_args_t & args) override
            {
                __node->on_commit();
            }
        };

        //-------- ---------- ---------- ---------- ----------
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_ranges_ast(ast_context_t & context, lang_ast_build_args_t & args, ranges_branch_t branch)
    {
        if (branch == ranges_branch_t::rng_arg)
            return __argument_builder_t(context, args).build();

        return __range_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_ranges

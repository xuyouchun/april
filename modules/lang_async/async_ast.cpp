#include "async_tree.h"
#include <modules/common_ast_maker.h>

namespace X_ROOT_NS::modules::lang_async {

    using namespace core;
    using namespace compile;

    typedef common_token_value_t       __cs_token_t;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        //-------- ---------- ---------- ---------- ----------

        // Builds an await expression: await x. The node is the one that cs made for it (await_exp): its eobject is x.GetAwaiter().GetResult() in a method that
        // is not a state machine, and the awaiter of the state machine in the one that is. The token `await` is not kept, the node is the one of the operand.
        class __await_builder_t : public tast_builder_t<await_exp_ast_node_t>
        {
            typedef tast_builder_t<await_exp_ast_node_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
            {
                // (A cast of the pointer is wrong: the node has more bases.)
                if (dynamic_cast<expression_ast_t *>(node) == nullptr)
                    return;

                __node->set_child(await_exp_ast_node_t::__expression__, node);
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
    ast_node_t * build_async_ast(ast_context_t & context, lang_ast_build_args_t & args, async_branch_t branch)
    {
        return __await_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_async

#include "dyn_tree.h"
#include <modules/lang_cs/ast_maker.h>

// The builder of the ast node of the type `dynamic` (see include/modules/lang_dynamic.h): the name of the type System.Dynamic.Dyn, written as a global name
// (global::System.Dynamic.Dyn), so that no name of the user hides it.

namespace X_ROOT_NS::modules::lang_dynamic {

    using namespace core;
    using namespace compile;

    typedef lang_cs::cs_token_value_t   __t;
    typedef lang_cs::cs_branch_type_t   __b;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        class __dynamic_builder_t : public x_ast_builder_base_t<type_name_ast_node_t, __dynamic_builder_t>
        {
            typedef x_ast_builder_base_t<type_name_ast_node_t, __dynamic_builder_t> __super_t;

        public:
            using __super_t::__super_t;

            virtual void apply_token(token_t * token, __apply_token_args_t & args) override
            {
                if (__keyword == nullptr)
                    __keyword = token;
            }

            virtual void on_completed(__completed_args_t & args) override
            {
                if (__keyword == nullptr)
                    return;

                lang_cs::cs_node_maker_t maker(this->__context);
                __m = &maker;
                __unit = &__keyword->code_unit;
                this->__node->code_unit = __unit;

                auto * general = __new<general_type_name_ast_node_t>();

                for (const char_t * text : { _T("System"), _T("Dynamic"), _T("Dyn") })
                {
                    auto * unit = __new<name_unit_ast_node_t>();
                    unit->name = this->__to_name(string_t(text));
                    unit->on_commit();
                    general->append_child(general_type_name_ast_node_t::__units__, unit);
                }

                general->set_global_type(global_type_t::global);
                general->on_commit();

                this->__node->set_child(type_name_ast_node_t::__underlying__, general);

                __m = nullptr;
            }

        private:
            lang_cs::cs_node_maker_t *      __m = nullptr;
            const code_unit_t *             __unit = nullptr;
            token_t *                       __keyword = nullptr;

            template<typename node_t>
            node_t * __new()
            {
                node_t * node = __m->new_node<node_t>();
                ((ast_node_t *)node)->code_unit = __unit;
                return node;
            }
        };
    }

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of the language.
    ast_node_t * build_dynamic_ast(ast_context_t & context, lang_ast_build_args_t & args)
    {
        return __dynamic_builder_t(context, args).build();
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dynamic

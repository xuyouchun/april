
#include "compile.h"

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    typedef ast_build_error_code_t e_t;
    typedef token_tag_t __tag_t;
    typedef lang_ast_build_elements_t __elements_t;

    ////////// ////////// ////////// ////////// //////////

    // Root ast node.
    class __root_ast_node_t : public document_ast_node_t
    {
        typedef document_ast_node_t __super_t;

    public:
        using __super_t::__super_t;
        __root_ast_node_t(ast_context_t & context) : __context(context) { }

    private:
        ast_context_t & __context;
    };

    //-------- ---------- ---------- ---------- ----------

    // Root ast builder.
    class __root_ast_builder_t : public tast_builder_t<__root_ast_node_t>
    {
        typedef tast_builder_t<__root_ast_node_t> __super_t;

    public:
        using __super_t::__super_t;

        // Applies token.
        virtual void apply_token(token_t * token, __apply_token_args_t & args) override { }

        // Applies ast node.
        virtual void apply_ast(ast_node_t * node, __apply_ast_args_t & args) override
        {
            // The members that follow namespace A.B; belong to it.
            if (__file_namespace != nullptr && __file_namespace->append_member(node))
                return;

            (*this)->append(node);

            if (node->value() == (ast_value_t)__xcvalue_t::namespace_)
            {
                auto * ns = (namespace_ast_node_t *)node;
                if (ns->is_file_scoped() && __file_namespace == nullptr)
                    __file_namespace = ns;
            }
        }

        // Completed.
        virtual void completed(__completed_args_t & args) override
        {
            // The namespace was committed with no member.
            if (__file_namespace != nullptr)
                __file_namespace->on_commit();

            (*this)->on_commit();
        }

    private:
        namespace_ast_node_t * __file_namespace = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    // When branch matched.
    void ast_factory_t::match(const analyze_matched_items_t & items)
    {
        for (const analyze_matched_item_t & item : items)
        {
            __elements_t elements(__reader, item.begin_tag, item.end_tag);
            lang_ast_build_args_t args(item.value, elements);

            ast_node_t * ast_node = __build_ast(args);

            if (ast_node != nullptr)
                __reader.append_ast(item.begin_tag, item.end_tag, ast_node, item.node);
        }
    }

    // Builds ast nodes.
    ast_node_t * ast_factory_t::__build_ast(lang_ast_build_args_t & args)
    {
        if ((__node_value_t)args.node_value == __root_node_value)
        {
            // A language that translates its code builds its own root: it needs the tokens that the root has.
            if (auto * translate = dynamic_cast<lang_translate_service_t *>(__build_service))
                return translate->build_root(__ast_context, args);

            return __root_ast_builder_t(__ast_context, args).build();
        }

        return __build_service->build_ast(__ast_context, args);
    }

    // Returns the analyze result.
    ast_node_t * ast_factory_t::get_result()
    {
        return __reader.get_root_ast();
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns node flag.
    static const char_t * __get_node_flag(analyze_element_t & element)
    {
        const analyze_node_t * node = element.matched_node;

        if (node == nullptr)
            return _T("");

        return node->flag.c_str();
    }

    // Builds ast node.
    ast_node_t * ast_builder_t::build()
    {
        ast_node_t * node = this->create();
        if (node == nullptr)
            return nullptr;

        analyze_element_t * element;
        const code_unit_t * first = nullptr, * last = nullptr;

        while ((element = __args.elements.next()) != nullptr)
        {
            if (first == nullptr)
                first = last = element->code_unit();
            else
                last = element->code_unit();

            switch (element->type)
            {
                case analyze_element_type_t::token: {
                    ast_builder_apply_token_args_t args;
                    this->apply_token(element->token, args);
                }   break;

                case analyze_element_type_t::ast_node: {
                    ast_builder_apply_ast_args_t args { __get_node_flag(*element) };
                    this->apply_ast(element->ast_node, args);
                } break;

                default:
                    break;
            }
        }

        ast_builder_completed_args_t args { nullptr };
        this->completed(args);

        node->code_unit = combine_code_unit(__context.get_memory(), first, last);
        return node;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile



#include <lang_cs.h>
#include <modules/lang_package.h>
#include <modules/lang_cs/cs_analyze_tree.h>
#include <modules/lang_cs/services.h>
#include <modules/lang_cs/ast_builder.h>

namespace X_ROOT_NS::modules::lang_cs {

    using namespace core;
    using namespace compile;

    typedef analyze_node_key_t __node_key_t;
    typedef compile::analyze_stack_element_t __stack_element_t;

    ////////// ////////// ////////// ////////// //////////

    // Cs log codes.
    X_ENUM_INFO(cs_log_code_t)

        // Unexpected.
        X_D(unexpected,     _T("unexpected \"%1%\""))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

    // Constructor.
    cs_lang_t::cs_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("csharp"), __default_name__)
    {
        set_service(new_obj<cs_lang_service_t>(this));
    }

    const char_t * const cs_lang_t::__default_name__ = _T("cs");

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The builder of a simple expression of cs, that lets a language see the tokens first.
        class __hooked_single_builder_t : public _single_expression_ast_builder_t, public cfamily_expression_sink_t
        {
            typedef _single_expression_ast_builder_t __super_t;

        public:
            __hooked_single_builder_t(ast_context_t & context, lang_ast_build_args_t & args, cfamily_token_hook_t * hook)
                : __super_t(context, args), __hook(hook)
            { }

            virtual void apply_token(token_t * token, ast_builder_apply_token_args_t & args) override
            {
                if (__hook == nullptr || !__hook->apply_token(token, *this))
                    __super_t::apply_token(token, args);
            }

            virtual void append_token(token_value_t value, const token_t * place) override
            {
                (*this)->append_token(__new_token(value, place));
            }

            virtual void append_name(const string_t & name, token_value_t value, const token_t * place) override
            {
                (*this)->append_name(this->__to_name(name), __new_token(value, place));
            }

        private:
            cfamily_token_hook_t * __hook;

            token_t * __new_token(token_value_t value, const token_t * place)
            {
                const code_unit_t & cu = place->code_unit;
                return this->__context.compile_context.template new_obj<token_t>(value, cu.s, (int32_t)cu.length, cu.file);
            }
        };

        // The base of the C family that cs gives to the languages that are built over it (they do not link this library).
        class __cfamily_base_t : public cfamily_base_t
        {
        public:
            virtual lang_service_base_t * create_service(memory_t * memory, const lang_create_args_t & args) override
            {
                auto * lang = memory_t::new_obj<cs_lang_t>(memory, args);
                return memory_t::new_obj<cs_lang_service_t>(memory, lang);
            }

            virtual ast_node_t * build_single_expression(ast_context_t & context, lang_ast_build_args_t & args, cfamily_token_hook_t * hook) override
            {
                return __hooked_single_builder_t(context, args, hook).build();
            }

            virtual const string_t embedded_analyze_pattern(const char_t * patterns) override
            {
                return get_embedded_analyze_pattern(patterns);
            }

            virtual const string_t embedded_extension_pattern(const char_t * owner, const char_t * patterns) override
            {
                return get_embedded_extension_pattern(owner, patterns);
            }
        };

        __cfamily_base_t __cfamily_base;
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

////////// ////////// ////////// ////////// //////////

// The package `cs`: C#, a language as the others. The program loads it first (the languages that are built over it follow, and the ids of the
// languages follow the order of the loading). Its names in `using language`: cs, csharp, and the full name (the one that a package of languages names it by).
X_LANG_PACKAGE(cs)
{
    using namespace X_ROOT_NS::modules;

    compile::set_cfamily_base(&lang_cs::__cfamily_base);

    auto id = factory->register_lang_t<lang_cs::cs_lang_t>();
    factory->add_lang_alias(id, _T("csharp"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("CSharp"));
}


#include <lang_literals.h>
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_literals {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The service of the language: the services of the language that it is over, with nothing changed. The language is a member of a file,
        // what it gives is in the reader of the family.
        class literals_lang_service_t : public lang_service_extension_t
        {
            typedef lang_service_extension_t __super_t;

        public:
            using __super_t::__super_t;

            // The service over the services of the languages before it in a file.
            virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id) override
            {
                return context.new_obj<literals_lang_service_t>(base);
            }

            X_TO_STRING_IMPL(_T("literals_lang_service_t"))
        };
    }

    // Constructor: the services of cs. Its names are lit and literals (the factory knows both, see add_lang_alias).
    literals_lang_t::literals_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("literals"), __default_name__)
    {
        set_service(new_obj<literals_lang_service_t>(new_cfamily_service(args)));
    }

    const char_t * const literals_lang_t::__default_name__ = _T("lit");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_literals

////////// ////////// ////////// ////////// //////////

// The package: the language literals (using language literals;, <%lit ... %> is not a block language).
X_LANG_PACKAGE(literals)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_literals::literals_lang_t>();
    factory->add_lang_alias(id, _T("literals"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Literals"));
}

#include "pat_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_patterns {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns of the language. Its names are pat and patterns (the factory knows both,
    // see add_lang_alias).
    patterns_lang_t::patterns_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("patterns"), __default_name__)
    {
        set_service(new_obj<patterns_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const patterns_lang_t::__default_name__ = _T("pat");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns

////////// ////////// ////////// ////////// //////////

// The package: the language patterns (<%pat ... %>, <%patterns ... %>, <%System.Compiler.Languages.Patterns ... %>).
X_LANG_PACKAGE(patterns)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_patterns::patterns_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("patterns"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Patterns"));
}

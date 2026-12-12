#include "lm_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the tokens of its own. Its names are
    // lm and loom (the factory knows both, see add_lang_alias).
    lm_lang_t::lm_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("loom"), __default_name__)
    {
        set_service(new_obj<lm_lang_service_t>(new_cfamily_service(args), args.lang_id));
    }

    const char_t * const lm_lang_t::__default_name__ = _T("lm");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

////////// ////////// ////////// ////////// //////////

// The package: the language lm (<%lm ... %>, <%loom ... %>, <%System.Compiler.Languages.Loom ... %>).
X_LANG_PACKAGE(lm)
{
    using namespace X_ROOT_NS::modules;

    auto lm_id = factory->register_lang_t<lang_lm::lm_lang_t>();
    factory->add_lang_alias(lm_id, _T("loom"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, lm_id, _T("Loom"));
}

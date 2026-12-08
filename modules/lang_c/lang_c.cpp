#include "c_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_c {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the tokens of its own.
    c_lang_t::c_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("c"), __default_name__)
    {
        auto * cs_lang = new_obj<lang_cs::cs_lang_t>(args);
        set_service(new_obj<c_lang_service_t>(new_obj<lang_cs::cs_lang_service_t>(cs_lang), args.lang_id));
    }

    const char_t * const c_lang_t::__default_name__ = _T("c");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c

////////// ////////// ////////// ////////// //////////

// The package: the language c (<%c ... %>, <%System.Compiler.Languages.C ... %>).
X_LANG_PACKAGE(c)
{
    using namespace X_ROOT_NS::modules;

    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, factory->register_lang_t<lang_c::c_lang_t>(), _T("C"));
}


#include "lq_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_lq {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the tokens of its own.
    lq_lang_t::lq_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("linq"), __default_name__)
    {
        auto * cs_lang = new_obj<lang_cs::cs_lang_t>(args);
        set_service(new_obj<lq_lang_service_t>(new_obj<lang_cs::cs_lang_service_t>(cs_lang), args.lang_id));
    }

    const char_t * const lq_lang_t::__default_name__ = _T("lq");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lq

////////// ////////// ////////// ////////// //////////

// The package: the language lq, with the names that the code of another language uses (<%lq ... %>, <%linq ... %>,
// <%System.Compiler.Languages.Linq ... %>).
X_LANG_PACKAGE(lq)
{
    using namespace X_ROOT_NS::modules;

    auto lq_id = factory->register_lang_t<lang_lq::lq_lang_t>();
    factory->add_lang_alias(lq_id, _T("linq"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, lq_id, _T("Linq"));
}

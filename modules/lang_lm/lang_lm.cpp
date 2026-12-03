#include "lm_service.h"

namespace X_ROOT_NS::modules::lang_lm {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the tokens of its own. Its names are
    // lm and loom (the factory knows both, see add_lang_alias).
    lm_lang_t::lm_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("loom"), __default_name__)
    {
        auto * cs_lang = new_obj<lang_cs::cs_lang_t>(args);
        set_service(new_obj<lm_lang_service_t>(new_obj<lang_cs::cs_lang_service_t>(cs_lang), args.lang_id));
    }

    const char_t * const lm_lang_t::__default_name__ = _T("lm");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

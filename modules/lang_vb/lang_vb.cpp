#include "vb_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_vb {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of vb over the common services.
    vb_lang_t::vb_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("vb"), __default_name__)
    {
        set_service(new_obj<vb_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const vb_lang_t::__default_name__ = _T("vb");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

////////// ////////// ////////// ////////// //////////

// The package: the language vb (the files .vb, <%vb ... %>, <%System.Compiler.Languages.VB ... %>).
X_LANG_PACKAGE(vb)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_vb::vb_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("VB"));
}

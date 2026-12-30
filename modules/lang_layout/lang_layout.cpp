#include "layout_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_layout {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the keyword of its own. Its names are layout and lay (the factory knows both, see
    // add_lang_alias).
    layout_lang_t::layout_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("layout"), __default_name__)
    {
        set_service(new_obj<layout_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const layout_lang_t::__default_name__ = _T("lay");

    const char_t * const layout_full_name = _T("System.Compiler.Languages.Layout");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_layout

////////// ////////// ////////// ////////// //////////

// The package: the language layout (<%lay ... %>, <%layout ... %>, <%System.Compiler.Languages.Layout ... %>).
X_LANG_PACKAGE(layout)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_layout::layout_lang_t>();
    factory->add_lang_alias(id, _T("layout"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Layout"));
}

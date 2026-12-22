#include "dyn_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_dynamic {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the keyword of its own. Its names are dyn and dynamic (the factory knows both, see
    // add_lang_alias).
    dynamic_lang_t::dynamic_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("dynamic"), __default_name__)
    {
        set_service(new_obj<dynamic_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const dynamic_lang_t::__default_name__ = _T("dyn");

    const char_t * const dynamic_full_name = _T("System.Compiler.Languages.Dynamic");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dynamic

////////// ////////// ////////// ////////// //////////

// The package: the language dynamic (<%dyn ... %>, <%dynamic ... %>, <%System.Compiler.Languages.Dynamic ... %>).
X_LANG_PACKAGE(dynamic)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_dynamic::dynamic_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("dynamic"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Dynamic"));
}

#include "col_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_collections {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the collections of the language. Its names are col and collections (the factory knows both,
    // see add_lang_alias).
    collections_lang_t::collections_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("collections"), __default_name__)
    {
        set_service(new_obj<collections_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const collections_lang_t::__default_name__ = _T("col");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections

////////// ////////// ////////// ////////// //////////

// The package: the language collections (<%col ... %>, <%collections ... %>, <%System.Compiler.Languages.Collections ... %>).
X_LANG_PACKAGE(collections)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_collections::collections_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("collections"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Collections"));
}

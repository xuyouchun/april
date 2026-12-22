#include "async_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_async {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns of the language. Its names are asy and async (the factory knows both,
    // see add_lang_alias).
    async_lang_t::async_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("async"), __default_name__)
    {
        set_service(new_obj<async_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const async_lang_t::__default_name__ = _T("asy");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_async

////////// ////////// ////////// ////////// //////////

// The package: the language async (<%asy ... %>, <%async ... %>, <%System.Compiler.Languages.Async ... %>).
X_LANG_PACKAGE(async)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_async::async_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("async"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Async"));
}

#include "ext_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_extensions {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the keyword of its own. Its names are ext and extensions (the factory knows both, see
    // add_lang_alias).
    extensions_lang_t::extensions_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("extensions"), __default_name__)
    {
        set_service(new_obj<extensions_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const extensions_lang_t::__default_name__ = _T("ext");

    const char_t * const extensions_full_name = _T("System.Compiler.Languages.Extensions");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_extensions

////////// ////////// ////////// ////////// //////////

// The package: the language extensions (<%ext ... %>, <%extensions ... %>, <%System.Compiler.Languages.Extensions ... %>).
X_LANG_PACKAGE(extensions)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_extensions::extensions_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("extensions"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Extensions"));
}

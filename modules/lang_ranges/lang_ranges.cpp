#include "rng_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_ranges {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns of the language. Its names are rng and ranges (the factory knows both,
    // see add_lang_alias).
    ranges_lang_t::ranges_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("ranges"), __default_name__)
    {
        set_service(new_obj<ranges_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const ranges_lang_t::__default_name__ = _T("rng");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_ranges

////////// ////////// ////////// ////////// //////////

// The package: the language ranges (<%rng ... %>, <%ranges ... %>, <%System.Compiler.Languages.Ranges ... %>).
X_LANG_PACKAGE(ranges)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_ranges::ranges_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("ranges"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Ranges"));
}

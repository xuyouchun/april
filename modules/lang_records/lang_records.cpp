#include "rec_service.h"
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_records {

    using namespace core;
    using namespace compile;

    ////////// ////////// ////////// ////////// //////////

    // Constructor: the services of cs, with the patterns, the nodes and the keyword of its own. Its names are rec and records (the factory knows both, see
    // add_lang_alias).
    records_lang_t::records_lang_t(const lang_create_args_t & args)
        : lang_base_t(args.lang_id, _T("records"), __default_name__)
    {
        set_service(new_obj<records_lang_service_t>(new_common_service(), args.lang_id));
    }

    const char_t * const records_lang_t::__default_name__ = _T("rec");

    const char_t * const records_full_name = _T("System.Compiler.Languages.Records");

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records

////////// ////////// ////////// ////////// //////////

// The package: the language records (<%rec ... %>, <%records ... %>, <%System.Compiler.Languages.Records ... %>).
X_LANG_PACKAGE(records)
{
    using namespace X_ROOT_NS::modules;

    auto id = factory->register_lang_t<lang_records::records_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("records"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("Records"));
}

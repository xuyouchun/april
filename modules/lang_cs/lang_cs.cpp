
#include <modules/lang_cs.h>
#include <modules/lang_cs/services.h>
#include <modules/lang_package.h>

namespace X_ROOT_NS::modules::lang_cs {

    const char_t * const cs_lang_t::__default_name__ = _T("cs");

}   // X_ROOT_NS::modules::lang_cs

////////// ////////// ////////// ////////// //////////

// The package `cs`: C#, a language as the others. The program loads it first (the languages that are built over it follow, and the ids of the
// languages follow the order of the loading). Its names in `using language`: cs, csharp, and the full name (the one that a package of languages names it by).
// It gives the compiler the service that the languages of April are made over.
X_LANG_PACKAGE(cs)
{
    using namespace X_ROOT_NS::modules;

    compile::set_base_service_creator(&lang_cs::create_cs_service);

    auto id = factory->register_lang_t<lang_cs::cs_lang_t>();
    factory->set_lang_block(id, false);     // It adds to the words of cs (or it is a main language): it is not a block.
    factory->add_lang_alias(id, _T("csharp"));
    X_ROOT_NS::modules::compile::add_lang_full_names(*factory, id, _T("CSharp"));
}


#include <modules/lang_dialect.h>
#include <modules/lang_package.h>

// The package `apl`: the engine of the languages that are written in April (lang_apl) with the language that the compiler has of its own, the
// dialect (lang_dialect). The program does not link this library: it loads it as the packages of the other languages, and takes the engine from the
// factory (lang_apl::apl_engine_t, `simple_lang_factory_t::get_extension("apl")`).

namespace X_ROOT_NS::modules::lang_dialect {

    namespace
    {
        using namespace core;
        using namespace compile;
        using namespace lang_apl;
    }

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        // The engine of a compiler: it owns what the classes of the languages gave (apl_languages_t).
        class __apl_engine_t : public apl_engine_t
        {
        public:
            virtual lang_id_t add(simple_lang_factory_t & factory, const apl_language_def_t & def, apl_language_host_t * host) override
            {
                return __languages.add(factory, def, host);
            }

            virtual void add_builtin(simple_lang_factory_t & factory) override
            {
                // The language of the .dialect files: the text of a language that is written in April (docs/dialect.md).
                __languages.add(factory, dialect_language_def(), nullptr);
            }

            virtual void scan_pattern(const string_t & pattern, apl_pattern_info_t & info) override
            {
                scan_apl_pattern(pattern, info);
            }

        private:
            apl_languages_t __languages;
        };
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dialect

////////// ////////// ////////// ////////// //////////

// The package: the engine. (It registers no language: the dialect is added by add_builtin, after the packages of the other languages.)
X_LANG_PACKAGE(apl)
{
    using namespace X_ROOT_NS::modules;

    // The pointer that the program takes is a pointer to the interface.
    std::shared_ptr<lang_apl::apl_engine_t> engine = std::make_shared<lang_dialect::__apl_engine_t>();
    factory->set_extension(lang_apl::apl_engine_t::extension_name(), std::static_pointer_cast<void>(engine));
}

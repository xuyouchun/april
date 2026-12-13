#ifndef __LANG_PACKAGE_H__
#define __LANG_PACKAGE_H__

#include <compile.h>
#include <os_platform.h>

// A language package: the library (april_lang_<name>) that brings the languages: cs, lq, lm, c. The
// program loads the packages when it starts (modules/april/lang_packages.cpp), and each of them registers its languages in the
// factory with the function that it exports:
//
//      X_LANG_PACKAGE(lq)
//      {
//          lang_id_t id = factory->register_lang_t<lang_lq::lq_lang_t>();
//          factory->add_lang_alias(id, _T("linq"));
//      }
//
// A package is built only over the public headers of the compiler (the common vocabulary: include/modules/common_*.h), not over those of another language.

namespace X_ROOT_NS::modules::compile {

    // The function that a package exports (april_language_package_<name>): registers its languages.
    typedef void (*lang_package_entry_t)(simple_lang_factory_t * factory);

    // The prefix of the names of the functions of the packages and of their libraries.
    #define X_LANG_PACKAGE_ENTRY_PREFIX     "april_language_package_"
    #define X_LANG_PACKAGE_LIBRARY_PREFIX   "april_lang_"

    // Gives a language the full names that the languages that are written in April have: the namespace and the name
    // of the class (<%System.Compiler.Languages.Linq ... %>, without System. too).
    inline void add_lang_full_names(simple_lang_factory_t & factory, lang_id_t lang_id, const char_t * name)
    {
        factory.add_lang_alias(lang_id, (string_t(_T("System.Compiler.Languages.")) + name).c_str(), true);
        factory.add_lang_alias(lang_id, (string_t(_T("Compiler.Languages.")) + name).c_str(), true);
    }

}   // namespace X_ROOT_NS::modules::compile

// Defines the function of the package <name>. The code inside has `factory` (a pointer to the factory).
#define X_LANG_PACKAGE(_name)                                                       \
    extern "C" X_OS_DLL_EXPORT void april_language_package_##_name(                 \
        ::X_ROOT_NS::modules::compile::simple_lang_factory_t * factory)

#endif  // __LANG_PACKAGE_H__

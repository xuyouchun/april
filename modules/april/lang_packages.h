#ifndef __APRIL_LANG_PACKAGES_H__
#define __APRIL_LANG_PACKAGES_H__

#include <april.h>
#include <string>
#include <vector>

namespace X_ROOT_NS::modules::april {

    ////////// ////////// ////////// ////////// /////////

    // The packages cs and apl: the base of the others, loaded first, and the compiler does not work without them.
    std::vector<std::string> mandatory_language_packages();

    // The language packages (include/modules/lang_package.h) that the program loads when it starts, in the order of the ids of their
    // languages: those of the environment variable APRIL_LANG_PACKAGES (the names, separated by , or ;), else the default ones.
    // `explicit_list` tells that the list is the one of the variable (a package of it that cannot be loaded is told to the user).
    std::vector<std::string> language_packages_to_load(bool & explicit_list);

    // Loads a package (the library april_lang_<name> in the directory languages of the program, or of ../lib) and registers its languages in the factory.
    // False when it cannot, and `error` tells why. A library is loaded once for the process, and stays loaded.
    bool load_language_package(compile::simple_lang_factory_t & factory, const std::string & name, std::string & error);

    ////////// ////////// ////////// ////////// /////////

}   // X_ROOT_NS::modules::april

#endif  // __APRIL_LANG_PACKAGES_H__

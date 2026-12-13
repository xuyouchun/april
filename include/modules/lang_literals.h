#ifndef __LANG_LITERALS_H__
#define __LANG_LITERALS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_literals {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // Language literals (lit): the forms of literals that the other languages of the family do not read by themselves: the strings that have holes,
    // the verbatim and the raw strings, here documents, the suffixes of the strings and of the numbers. A file has them when it says
    // `using language literals;` (or its project says <language>literals</language>): see docs/literals.md.
    //
    // The language has no syntax of its own: the forms are tokens of the reader of the family (lang_cfamily), that reads them when the file has
    // this language (code_file_t::has_literal_forms), and the nodes that they make are those of the other languages.
    class literals_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        literals_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("literals_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_literals

#endif  // __LANG_LITERALS_H__

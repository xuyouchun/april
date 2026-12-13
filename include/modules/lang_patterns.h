#ifndef __LANG_PATTERNS_H__
#define __LANG_PATTERNS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_patterns {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class patterns_lang_service_t;

    // Language patterns (pat): the patterns that follow `is`: x is null, x is not null, x is > 5 and < 10, x is (A or B) and not null.
    // It is used inside the code of cs (`using language patterns;`): its code is the one of cs, and the patterns are made to
    // the expressions of the system (see pat_ast.cpp).
    class patterns_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        patterns_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("patterns_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_patterns

#endif  // __LANG_PATTERNS_H__

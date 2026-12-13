#ifndef __LANG_RANGES_H__
#define __LANG_RANGES_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_ranges {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class ranges_lang_service_t;

    // Language ranges (rng): the index counted from the end (^1) and the range (1..3, ..2, 1..) as the operands of an expression. It is used inside the
    // code of cs (`using language ranges;`): its code is the one of cs, and the forms are made to the nodes of cs (see rng_ast.cpp). The compiler
    // tells what a[^1], a[1..3], a[i] mean by the types (System.Index, System.Range).
    class ranges_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        ranges_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("ranges_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_ranges

#endif  // __LANG_RANGES_H__

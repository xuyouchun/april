#ifndef __LANG_COLLECTIONS_H__
#define __LANG_COLLECTIONS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_collections {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class collections_lang_service_t;

    // Language collections (col): the forms of the initializers of an object (new D { ["a"] = 1 }, new Q { Inner = { X = 2 } }) and the expressions
    // of a collection ([1, 2, ..a]). It is used inside the code of cs (`using language collections;`): its code is the one of cs, and the forms are
    // made to the nodes of cs (see col_ast.cpp).
    class collections_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        collections_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("collections_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_collections

#endif  // __LANG_COLLECTIONS_H__

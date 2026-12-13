#ifndef __LANG_ASYNC_H__
#define __LANG_ASYNC_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_async {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class async_lang_service_t;

    // Language async (asy): the await expression (`await task`) as an operand of an expression. It is used inside the code of cs (`using language async;`):
    // its code is the one of cs, and the form is made to the node of cs (await_exp, see async_ast.cpp). What the node does is told by the type of the
    // method that has it (docs/async.md).
    class async_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        async_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("async_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_async

#endif  // __LANG_ASYNC_H__

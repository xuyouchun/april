#ifndef __LANG_BASE_H__
#define __LANG_BASE_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// The base language: the builders of the nodes of the common contract (common.src), the branch values of them and the service that every merged language is
// made on (include/modules/lang_base/). It is part of the compiler: no language, cs too, is its owner. The reader of the tokens and the token values are the
// common ones of the compiler (modules/common_token.h): every language reads its code with them.

namespace X_ROOT_NS::modules::lang_base {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The log codes of the builders of the base service.
    X_ENUM_(base_log_code_t, sizeof(common_log_code_t))

        // informations
        __info__    = 10000,

        // warnings
        __warning__ = 14000,

        // errors
        __error__   = 17000,

        // Unexpected.
        unexpected  = 17100,

        // the end
        __the_end__ = 20000,

    X_ENUM_END

    #undef __LogCode

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_base

#endif  // __LANG_BASE_H__

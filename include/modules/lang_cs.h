#ifndef __LANG_CS_H__
#define __LANG_CS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// C#: the grammar, the service and the ast nodes of it (include/modules/lang_cs/). The reader of the tokens and the token values are the common ones
// of the compiler (modules/common_token.h): every language reads its code with them.

namespace X_ROOT_NS::modules::lang_cs {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The log codes of cs.
    X_ENUM_(cs_log_code_t, sizeof(common_log_code_t))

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

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_H__

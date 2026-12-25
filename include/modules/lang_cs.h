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


    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_H__

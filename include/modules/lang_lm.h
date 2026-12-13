#ifndef __LANG_LM_H__
#define __LANG_LM_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_lm {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class lm_lang_service_t;

    // Language lm (Loom): the parallel constructs, they are embedded in the code of another language
    // (<%lm par xs | map (x => x * 2) | sum %>, <%loom ... %>). Its code is that of cs, with the constructs
    // of Loom: each of them is made to the calls of System.Threading.Loom.Par.
    class lm_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        lm_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("lm_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_lm

#endif  // __LANG_LM_H__

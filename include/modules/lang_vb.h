#ifndef __LANG_VB_H__
#define __LANG_VB_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

namespace X_ROOT_NS::modules::lang_vb {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class vb_lang_service_t;

    // Language vb: a main language, as cs is (docs/lang-vb.md). A file `.vb` is written in it. It takes no parameters, it gives the environment of the small languages
    // that are written in it (the words are not sensitive to the case, a block ends with `End`, the phrases of a clause are split: `Order By`).
    class vb_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        vb_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("vb_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_vb

#endif  // __LANG_VB_H__

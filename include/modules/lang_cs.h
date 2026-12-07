
#ifndef __LANG_CS_H__
#define __LANG_CS_H__

#include <compile.h>
#include <deque>
#include <modules/lang_cfamily.h>
#include <modules/lang_cs/__cs_token_type.h>

namespace X_ROOT_NS::modules::lang_cs {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // CS language.
    class cs_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        cs_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("cs_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // Cs log code.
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

    // The tokens of C# are the tokens of the C family (the reader is in lang_cfamily): the grammar of C# names them.
    typedef lang_cfamily::cfamily_token_value_t cs_token_value_t;

    // The token reader of cs: the reader of the C family with no options (C# is what the family reads).
    class cs_token_reader_t : public lang_cfamily::cfamily_token_reader_t
    {
        typedef lang_cfamily::cfamily_token_reader_t __super_t;

    public:
        cs_token_reader_t(token_reader_context_t & context, lang_t * lang) : __super_t(context, lang) { }
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_H__

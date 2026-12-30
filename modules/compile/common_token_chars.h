#ifndef __LANG_CFAMILY_CHARS_H__
#define __LANG_CFAMILY_CHARS_H__

#include <modules/common_token.h>
#include <algorithm.h>

namespace X_ROOT_NS::modules::compile {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // The classes of the characters that the readers use.
    enum class __code_char_flag_t
    {
        name_prefix = (1 << 0),

        numeric_prefix = (1 << 1),
    };

    //-------- ---------- ---------- ---------- ----------

    struct __code_char_property_t
        : public al::flag_property_t<__code_char_property_t, char, __code_char_flag_t>
    {
        static void init(enumerator_t & e);
    };

    //-------- ---------- ---------- ---------- ----------

    typedef __code_char_property_t::properties_t<> __code_char_properties_t;
            
    extern const __code_char_properties_t __code_char_properties;

    //-------- ---------- ---------- ---------- ----------

    X_INLINE bool __char_has_flag(char_t c, __code_char_flag_t flag, bool default_value=false)
    {
        return (size_t)c >= __code_char_properties_t::size? default_value
                : __code_char_properties[(char)c].has_flag(flag);
    }

    X_INLINE bool is_name_prefix(char_t c)
    {
        return (size_t)c < 128? __char_has_flag(c, __code_char_flag_t::name_prefix) : al::is_unicode_ident_start(c);
    }

    X_INLINE bool is_numeric_prefix(char_t c)
    {
        return __char_has_flag(c, __code_char_flag_t::numeric_prefix);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

#endif  // __LANG_CFAMILY_CHARS_H__

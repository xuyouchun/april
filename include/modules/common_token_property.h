
#ifndef __COMMON_TOKEN_PROPERTY_H__
#define __COMMON_TOKEN_PROPERTY_H__

#include <modules/common_token.h>
#include <algorithm.h>

namespace X_ROOT_NS::modules::compile {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////


    ////////// ////////// ////////// ////////// //////////

    enum class common_token_flag_t
    {
        is_keyword  = (1 << 0),

        is_name     = (1 << 1),

        is_value    = (1 << 2),

        is_bracket  = (1 << 3),
    };

    //-------- ---------- ---------- ---------- ----------

    struct common_token_property_t
        : public al::flag_property_t<common_token_property_t, common_token_value_t, 
                                                common_token_flag_t>
        , token_property_t
        , operator_property_t
        , expression_box_property_t
    {
        static void init(enumerator_t & e);
    };

    //-------- ---------- ---------- ---------- ----------

    typedef common_token_property_t::properties_t<> common_token_properties_t;

    extern const common_token_properties_t common_token_properties;

    ////////// ////////// ////////// ////////// //////////

    // The properties of the tokens of the common vocabulary: what is an operator, its priority and arity, the brackets of an expression box.
    X_INLINE const common_token_property_t * get_common_token_property(common_token_value_t value)
    {
        return &common_token_properties[value];
    }

    X_INLINE bool common_token_has_flag(common_token_value_t value, common_token_flag_t flag)
    {
        return common_token_properties[value].has_flag(flag);
    }

    X_INLINE bool common_is_operator(common_token_value_t value)
    {
        return common_token_properties[value].is_operator;
    }

    const operator_property_t * get_common_operator_property(common_token_value_t value);

    const string_t get_common_token_string(common_token_value_t value);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

#endif  //__COMMON_TOKEN_PROPERTY_H__

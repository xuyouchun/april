
#ifndef __COMMON_OPERATOR_TYPE_H__
#define __COMMON_OPERATOR_TYPE_H__

namespace X_ROOT_NS::modules::compile {

    ////////// ////////// ////////// ////////// //////////


    ////////// ////////// ////////// ////////// //////////

    // The operators of the common vocabulary that the system operators (core::operator_t) do not have.
    X_ENUM_(common_operator_t, sizeof(int16_t))

        // ?
        question_mark = (int)core::operator_t::__user_defined__,

        // :
        question_colon,

        // ,
        comma,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

#endif  // __COMMON_OPERATOR_TYPE_H__

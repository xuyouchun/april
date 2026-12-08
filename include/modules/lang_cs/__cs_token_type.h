
#ifndef __LANG_CS_WORD_TYPE_H__
#define __LANG_CS_WORD_TYPE_H__

namespace X_ROOT_NS::modules::lang_cs {

    ////////// ////////// ////////// ////////// //////////


    ////////// ////////// ////////// ////////// //////////

    // Cs operators.
    X_ENUM_(cs_operator_t, sizeof(int16_t))

        // ?
        question_mark = (int)core::operator_t::__user_defined__,

        // :
        question_colon,

        // ,
        comma,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_WORD_TYPE_H__


#include <modules/common_token.h>

namespace X_ROOT_NS::modules::compile {

    #define __K(name)        X_C(k_##name, _S(name))
    #define __C(name, desc)  X_C(name, desc)


    ////////// ////////// ////////// ////////// //////////

    // The operators of the common vocabulary.
    X_ENUM_INFO(common_operator_t)

        // ?
        X_C(question_mark,  _T("question_mark"),    _T("QuestionMark"))

        // :
        X_C(question_colon, _T("question_colon"),   _T("QuestionColon"))

        // ,
        X_C(comma,          _T("comma"),            _T("Comma"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile


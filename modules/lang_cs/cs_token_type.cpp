
#include <lang_cs.h>

namespace X_ROOT_NS::modules::lang_cs {

    #define __K(name)        X_C(k_##name, _S(name))
    #define __C(name, desc)  X_C(name, desc)


    ////////// ////////// ////////// ////////// //////////

    // Cs Operators.
    X_ENUM_INFO(cs_operator_t)

        // ?
        X_C(question_mark,  _T("question_mark"),    _T("QuestionMark"))

        // :
        X_C(question_colon, _T("question_colon"),   _T("QuestionColon"))

        // ,
        X_C(comma,          _T("comma"),            _T("Comma"))

    X_ENUM_INFO_END

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_cs


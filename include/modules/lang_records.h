#ifndef __LANG_RECORDS_H__
#define __LANG_RECORDS_H__

#include <compile.h>
#include <modules/common_token.h>
#include <modules/common_token_property.h>

// The language `records` (rec): the records of C#, written as a member of a file (`using language records;`, or `using language modern;`, the package that has the
// languages for the forms that the newer C# has):
//
//      record Point(Int32 X, Int32 Y);                                 a class that has the properties X and Y (get; init;), a constructor, Deconstruct, Equals,
//      record struct Pair(Int32 A, Int32 B);                           GetHashCode, ToString and the operators == and !=
//      record Person(String Name) : Base(Name) { members }             the members of the body are those of the class
//
// The language makes the ast nodes of the class (modules/lang_records/rec_ast.cpp): it does not write C# text. The types, the values of the parameters, the arguments
// of the base, the attributes, the modifiers, the constraints and the members are the nodes that the public rules give, so the language does not need the grammar
// of cs (a language must give `$type_name`: csharp, or another). It is a package: the library april_lang_records.

namespace X_ROOT_NS::modules::lang_records {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    class records_lang_service_t;

    class records_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        records_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("records_lang_t"))
    };

    // The full name of the language (the member of the package `modern`).
    extern const char_t * const records_full_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records

#endif  // __LANG_RECORDS_H__

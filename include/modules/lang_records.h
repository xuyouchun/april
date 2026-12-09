#ifndef __LANG_RECORDS_H__
#define __LANG_RECORDS_H__

#include <modules/lang_apl.h>

// The language `records` (rec): the records of C#, written as a member of a file (`using language records;`, or `using language modern;`):
//
//      record Point(Int32 X, Int32 Y);                                 a class that has the properties X and Y (get; init;), a constructor, Deconstruct, Equals,
//      record struct Pair(Int32 A, Int32 B);                           GetHashCode, ToString and the operators == and !=
//      record Person(String Name) : Base(Name) { members }             the members of the body are those of the class
//
// The language does not make ast nodes: it gives the C# text of the class, that the compiler reads again with cs (docs/merged-languages-phase5.md, the
// translation of an entry of the kind namespace_item). It is a language that is written in C++ (as `dialect`), so its definition is added by the compiler.

namespace X_ROOT_NS::modules::lang_records {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace lang_apl;
    }

    // The definition of the language `records`: its names, its pattern, its lexicon (`record` is a contextual word) and its translation.
    apl_language_def_t records_language_def();

    // The full name of the language (the member of the package `modern`).
    extern const char_t * const records_full_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_records

#endif  // __LANG_RECORDS_H__

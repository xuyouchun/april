#ifndef __LANG_CS_ANALYZE_TREE_H__
#define __LANG_CS_ANALYZE_TREE_H__

#include <modules/lang_cs.h>
#include <compile.h>

namespace X_ROOT_NS::modules::lang_cs {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // The patterns of cs alone (a file that has only cs): the common patterns, the rules of cs and those of april.
    const char_t * get_analyze_tree_pattern();

    // Returns the rules of cs as a segment of the patterns of a file that has many languages (the directive %language csharp, then the rules, no root): the
    // rules of cs are private to it, as those of the other languages.
    const string_t get_cs_segment_pattern();

    // The name of cs in the patterns of a file that has many languages (the owner of its rules).
    extern const char_t * const cs_owner_name;

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_ANALYZE_TREE_H__

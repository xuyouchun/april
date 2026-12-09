#ifndef __LANG_APRIL_H__
#define __LANG_APRIL_H__

#include <compile.h>

// april: the language that every file has. It is not said (`using language` does not name it) and it is not a member of the languages of the file: its rules are
// the first segment of the patterns (`%language april`, modules/lang_april/text.src), before those of the languages of the file. It reads the structure of a
// file: the imports and the usings (`using language x;` is one of them), so a file that has no grammar of cs has them too.
//
// The nodes of the rules of april are built here (april_ast.cpp). The branch values that they have are the common ones (import, using_, mname). The service of
// the lowest language of a file (cs) gives them the patterns and the builders: april has no service of its own, it is always there.

namespace X_ROOT_NS::modules::lang_april {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // The name that the segment has in the patterns of a file (the rules of the segment are private to it: april::name).
    extern const char_t * const april_owner_name;

    // The patterns of april (text.src): the rules, without a segment (the flat patterns of cs, and of the languages that are embedded in a block, have them
    // as they are, rank 0).
    const char_t * get_april_pattern();

    // The patterns of april as the first segment of the patterns of a file that has many languages.
    const string_t get_april_segment_pattern();

    // Whether the branch value is one of the nodes that april builds.
    bool is_april_branch(analyze_node_value_t value);

    // Builds the node of a branch of april.
    ast_node_t * build_april_ast(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::lang_april

#endif  // __LANG_APRIL_H__

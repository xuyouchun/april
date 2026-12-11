
#ifndef __LANG_C_TREE_H__
#define __LANG_C_TREE_H__

#include <lang_c.h>

namespace X_ROOT_NS::modules::lang_c {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Returns the patterns of the language: those of cs, with the patterns of c.
    const string_t get_c_analyze_pattern();

    // The name of c in the patterns of a file that has many languages (the owner of its rules).
    extern const char_t * const c_owner_name;

    // Adds the patterns of c to the patterns of a file that has more languages: the rules of cs that c changes are changed, and the rules of c are
    // added (not its root).
    void merge_c_analyze_pattern(string_t & pattern);

    // The token -> of c: p->x is p.Value.x. Its code is 1: the value of the token is its code in the range of the language
    // (lang_token_range_t), it is not one of the tokens of cs.
    const int c_ptr_member_token_code = 1;

    ////////// ////////// ////////// ////////// //////////

    // The branches of the grammar of c. The codes are numbered by c alone (1, 2, ...): the value of a branch is its code in
    // the range of the language (lang_branch_range_t).
    X_ENUM_(c_branch_t, sizeof(int16_t))

        c_stmt,

        c_deref,

        c_address,

        c_pointer_type_name,

        c_sizeof,

        c_stackalloc,

        c_arch_type_name,

    X_ENUM_END

    // Returns the branch of c of the name, or c_branch_t::__unknown__ when the name is not one of c.
    c_branch_t find_c_branch(const string_t & name);

    ////////// ////////// ////////// ////////// //////////

    // Builds the ast node of a branch of c.
    ast_node_t * build_c_ast(ast_context_t & context, lang_ast_build_args_t & args);

    // Builds the ast node of a simple expression of cs (it has the token ->).
    ast_node_t * build_c_single_expression(ast_context_t & context, lang_ast_build_args_t & args);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_c

#endif  // __LANG_C_TREE_H__


#ifndef __LANG_TREE_H__
#define __LANG_TREE_H__

#include <core.h>
#include <vector>
#include <map>
#include <string>
#include "lang_tree_layout.h"

// The tree that the compiler gives to a language that is written in April.
//
// The analyzer of the patterns of a language reduces the code from the leaves to the root: the builders of the nodes make the nodes of the
// children first. This class takes those nodes (a rule and its children: the tokens and the nodes that were made before), and writes the tree that
// a root has as one block of memory (lang_tree_layout.h, core_lib/System/Compiler/Languages/ParseTree.cs): no pointers, the arrays of nodes, tokens,
// children and names, and the text (UTF-16). The nodes that the root does not reach (the ones of a reduction that was not used) are left out.

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
    }

    // A child of a node, or the root of the tree: a node or a token that was added to the builder.
    struct lang_tree_ref_t
    {
        lang_tree_ref_t() = default;
        lang_tree_ref_t(bool is_token, int32_t index) : is_token(is_token), index(index) { }

        bool    is_token = false;
        int32_t index = -1;

        static lang_tree_ref_t node(int32_t index)  { return lang_tree_ref_t(false, index); }
        static lang_tree_ref_t token(int32_t index) { return lang_tree_ref_t(true, index); }
    };

    // Builds the block of memory of a tree.
    class lang_tree_builder_t
    {
    public:

        // Adds a token: its kind (the name of the kind of the token: name, number, or the text of a keyword or a punctuator), its text, and the
        // place in the source of the block: line and column from 1, the offset in UTF-16 units. Returns it as a child.
        lang_tree_ref_t add_token(const string_t & kind, const char_t * text, size_t length,
                                  int32_t line, int32_t column, int32_t offset);

        // Adds a node of a rule: its children, in order, and its place in the source (the length 0 and the line 0 when it has no code).
        lang_tree_ref_t add_node(const string_t & rule, const std::vector<lang_tree_ref_t> & children,
                                 int32_t line, int32_t column, int32_t offset, int32_t length);

        // Writes the block of the tree that the root has: the nodes and the tokens that it reaches, in the order of the walk of the
        // tree (a node, then its children), so the children of a node are next to each other.
        std::vector<uint8_t> build(lang_tree_ref_t root) const;

        // Number of nodes and tokens that were added.
        size_t node_count() const { return __nodes.size(); }
        size_t token_count() const { return __tokens.size(); }

    private:

        struct __token_t
        {
            string_t        kind;
            std::u16string  text;
            int32_t         line, column, offset;
        };

        struct __node_t
        {
            string_t                        rule;
            std::vector<lang_tree_ref_t>    children;
            int32_t                         line, column, offset, length;
        };

        std::vector<__token_t>  __tokens;
        std::vector<__node_t>   __nodes;
    };

    // Returns the sample tree that the tests read (the code "x = [1, 2 + y];" of a language, an unused node, a token out of the BMP):
    // the one that a test of April reads to check the layout and the reader.
    std::vector<uint8_t> make_lang_tree_sample();

}   // namespace X_ROOT_NS::modules::compile

#endif  // __LANG_TREE_H__


#include <lang_tree.h>
#include <cstring>
#include <functional>
#include <stdexcept>

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        // Converts the characters of the compiler to UTF-16 units.
        std::u16string __to_utf16(const char_t * s, size_t length)
        {
            std::u16string result;
            result.reserve(length);

            for (size_t k = 0; k < length; k++)
            {
                uint32_t c = (uint32_t)s[k];
                if (sizeof(char_t) >= 4 && c >= 0x10000)
                {
                    c -= 0x10000;
                    result.push_back((char16_t)(0xD800 + (c >> 10)));
                    result.push_back((char16_t)(0xDC00 + (c & 0x3FF)));
                }
                else
                {
                    result.push_back((char16_t)c);
                }
            }

            return result;
        }

        // Writes a value at the offset of the block.
        template<typename t>
        void __put(std::vector<uint8_t> & block, size_t offset, const t & value)
        {
            std::memcpy(block.data() + offset, &value, sizeof(t));
        }
    }

    // Adds a token.
    lang_tree_ref_t lang_tree_builder_t::add_token(const string_t & kind, const char_t * text,
                            size_t length, int32_t line, int32_t column, int32_t offset)
    {
        __tokens.push_back(__token_t { kind, __to_utf16(text, length), line, column, offset });
        return lang_tree_ref_t::token((int32_t)__tokens.size() - 1);
    }

    // Adds a node.
    lang_tree_ref_t lang_tree_builder_t::add_node(const string_t & rule,
                            const std::vector<lang_tree_ref_t> & children,
                            int32_t line, int32_t column, int32_t offset, int32_t length)
    {
        __nodes.push_back(__node_t { rule, children, line, column, offset, length });
        return lang_tree_ref_t::node((int32_t)__nodes.size() - 1);
    }

    // Writes the block.
    std::vector<uint8_t> lang_tree_builder_t::build(lang_tree_ref_t root) const
    {
        if (root.is_token || root.index < 0 || (size_t)root.index >= __nodes.size())
            throw std::logic_error("the root of a tree is a node that was added");

        // The nodes and the tokens that the root reaches, numbered as they are walked; the children of a node take the places that
        // follow each other, they are reserved when the node is walked.
        std::vector<lang_tree_node_t>   nodes;
        std::vector<lang_tree_token_t>  tokens;
        std::vector<lang_tree_child_t>  children;
        std::vector<lang_tree_name_t>   names;
        std::u16string                  text;
        std::map<string_t, int32_t>     name_index;

        auto name_of = [&](const string_t & name) -> int32_t {
            auto it = name_index.find(name);
            if (it != name_index.end())
                return it->second;

            std::u16string name_text = __to_utf16(name.c_str(), name.length());
            names.push_back(lang_tree_name_t { (int32_t)text.length(), (int32_t)name_text.length() });
            text += name_text;

            return name_index[name] = (int32_t)names.size() - 1;
        };

        std::vector<bool> node_seen(__nodes.size(), false), token_seen(__tokens.size(), false);

        std::function<int32_t (int32_t)> walk_node;

        auto walk_token = [&](int32_t index) -> int32_t {
            if (index < 0 || (size_t)index >= __tokens.size() || token_seen[index])
                throw std::logic_error("a token of a tree is used once");

            token_seen[index] = true;
            const __token_t & t = __tokens[index];

            tokens.push_back(lang_tree_token_t {
                name_of(t.kind), (int32_t)text.length(), (int32_t)t.text.length(), t.line, t.column, t.offset
            });

            text += t.text;
            return (int32_t)tokens.size() - 1;
        };

        walk_node = [&](int32_t index) -> int32_t {
            if (index < 0 || (size_t)index >= __nodes.size() || node_seen[index])
                throw std::logic_error("a node of a tree is used once");

            node_seen[index] = true;
            const __node_t & n = __nodes[index];

            int32_t new_index = (int32_t)nodes.size();
            nodes.push_back(lang_tree_node_t {
                name_of(n.rule), (int32_t)children.size(), (int32_t)n.children.size(),
                n.line, n.column, n.offset, n.length
            });

            size_t first = children.size();
            children.resize(first + n.children.size());

            for (size_t k = 0; k < n.children.size(); k++)
            {
                const lang_tree_ref_t & child = n.children[k];
                int32_t child_index = child.is_token? walk_token(child.index) : walk_node(child.index);
                children[first + k] = lang_tree_child_t { child.is_token? 1 : 0, child_index };
            }

            return new_index;
        };

        int32_t root_index = walk_node(root.index);

        // The block: the header, the nodes, the tokens, the children, the names and the text.
        auto align4 = [](size_t n) { return (n + 3) & ~(size_t)3; };

        size_t nodes_offset    = sizeof(lang_tree_header_t);
        size_t tokens_offset   = nodes_offset + nodes.size() * sizeof(lang_tree_node_t);
        size_t children_offset = tokens_offset + tokens.size() * sizeof(lang_tree_token_t);
        size_t names_offset    = children_offset + children.size() * sizeof(lang_tree_child_t);
        size_t text_offset     = names_offset + names.size() * sizeof(lang_tree_name_t);
        size_t total_size      = align4(text_offset + text.length() * sizeof(char16_t));

        std::vector<uint8_t> block(total_size, 0);

        lang_tree_header_t header {
            lang_tree_magic, lang_tree_version, root_index,
            (int32_t)nodes.size(), (int32_t)tokens.size(), (int32_t)children.size(), (int32_t)names.size(),
            (int32_t)text.length(),
            (int32_t)nodes_offset, (int32_t)tokens_offset, (int32_t)children_offset, (int32_t)names_offset,
            (int32_t)text_offset, (int32_t)total_size
        };

        __put(block, 0, header);

        auto put_array = [&](size_t offset, const auto & items) {
            if (!items.empty())
                std::memcpy(block.data() + offset, items.data(), items.size() * sizeof(items[0]));
        };

        put_array(nodes_offset, nodes);
        put_array(tokens_offset, tokens);
        put_array(children_offset, children);
        put_array(names_offset, names);

        if (!text.empty())
            std::memcpy(block.data() + text_offset, text.data(), text.length() * sizeof(char16_t));

        return block;
    }

    ////////// ////////// ////////// ////////// //////////

    // The sample of the tests.
    std::vector<uint8_t> make_lang_tree_sample()
    {
        lang_tree_builder_t b;

        auto token = [&](const char * kind, const char16_t * text, int32_t line, int32_t column, int32_t offset) {
            std::basic_string<char_t> s;
            for (const char16_t * p = text; *p != 0; p++)
                s.push_back((char_t)*p);

            return b.add_token(string_t(kind, kind + std::strlen(kind)), s.c_str(), s.length(), line, column, offset);
        };

        // A node that is not used: the reduction of a rule that was left (it is not in the block).
        lang_tree_ref_t unused_token = token("name", u"unused", 9, 9, 99);
        b.add_node(_T("unused"), { unused_token }, 9, 9, 99, 6);

        // x = [1, 2 + y] ;
        lang_tree_ref_t x     = token("name",   u"x",    1, 1,  0);
        lang_tree_ref_t eq    = token("=",      u"=",    1, 3,  2);
        lang_tree_ref_t lb    = token("[",      u"[",    1, 5,  4);
        lang_tree_ref_t one   = token("number", u"1",    1, 6,  5);
        lang_tree_ref_t comma = token(",",      u",",    1, 7,  6);
        lang_tree_ref_t two   = token("number", u"2",    1, 9,  8);
        lang_tree_ref_t plus  = token("+",      u"+",    1, 11, 10);
        lang_tree_ref_t y     = token("name",   u"y",    1, 13, 12);
        lang_tree_ref_t rb    = token("]",      u"]",    1, 14, 13);
        lang_tree_ref_t semi  = token(";",      u";",    1, 15, 14);

        lang_tree_ref_t e_one  = b.add_node(_T("primary"), { one }, 1, 6, 5, 1);
        lang_tree_ref_t e_two  = b.add_node(_T("primary"), { two }, 1, 9, 8, 1);
        lang_tree_ref_t e_y    = b.add_node(_T("primary"), { y }, 1, 13, 12, 1);
        lang_tree_ref_t e_sum  = b.add_node(_T("binary"), { e_two, plus, e_y }, 1, 9, 8, 5);
        lang_tree_ref_t matrix = b.add_node(_T("matrix"), { lb, e_one, comma, e_sum, rb }, 1, 5, 4, 10);

        // An empty node (the optional part that did not match), and a name that is out of the BMP: U+1F600 and a letter e with an accent.
        lang_tree_ref_t empty  = b.add_node(_T("empty"), { }, 0, 0, 0, 0);
        lang_tree_ref_t wide   = token("string", u"\U0001F600é", 2, 1, 16);

        lang_tree_ref_t assign = b.add_node(_T("assign"), { x, eq, matrix, empty, semi }, 1, 1, 0, 15);
        lang_tree_ref_t root   = b.add_node(_T("root"), { assign, wide }, 1, 1, 0, 19);

        return b.build(root);
    }

}   // namespace X_ROOT_NS::modules::compile

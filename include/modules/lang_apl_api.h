#ifndef __LANG_APL_API_H__
#define __LANG_APL_API_H__

#include <compile.h>
#include <lang_host.h>
#include <set>
#include <map>
#include <functional>
#include <memory>

// What the program knows of the engine of the languages that are written in April (the library april_lang_apl, a language package that the program
// loads, see modules/april/lang_packages.cpp): the data that it gives to the engine, and the interface of the engine. The program does not link the
// library: it takes the engine from the factory of the languages (simple_lang_factory_t::get_extension("apl")), where the package puts it.

namespace X_ROOT_NS::modules::lang_apl {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace compile;
        using namespace core;
    }

    ////////// ////////// ////////// ////////// //////////

    // The syntax tree of the code of a block, as the pattern of the language matched it: a language that is written in C++ (the dialect) reads it
    // to make its translation. The offsets are in the code of the block.
    struct apl_syntax_t
    {
        struct element_t
        {
            bool                            token = false;
            string_t                        kind;       // A token: the rule of the lexicon (the text of a literal).
            string_t                        text;       // A token: its text.
            size_t                          offset = 0;
            size_t                          length = 0;
            std::shared_ptr<apl_syntax_t>   node;       // A node.
        };

        string_t                    rule;               // The name of the branch of the pattern (empty: the root).
        size_t                      offset = 0;
        size_t                      length = 0;
        std::vector<element_t>      elements;
    };

    // The translation of a language that is written in C++: the code of the block and its tree give the C# text; false when there are errors.
    typedef std::function<bool (const apl_syntax_t & root, const string_t & code, const apl_translate_info_t & info, string_t & text, lang_translate_error_t & error)> apl_native_translate_t;

    // A language that was found: its names, and the texts that it gives.
    struct apl_language_def_t
    {
        string_t                    full_name;      // The namespace and the name of the class: System.ScientificComputing.Scientific.
        string_t                    name;           // One word of lowercase letters.
        std::vector<string_t>       aliases;        // The abbreviations.
        string_t                    info;           // The details (XML).
        string_t                    pattern;        // The grammar.
        string_t                    lexicon;        // The lexicon (lang_lexicon.h), or `base csharp`.
        string_t                    params;         // The parameters: a line for each key, `key=value1|value2` (the first value is the default); empty: none.
        bool                        block = true;   // It can be written as a block of its own (<%x ... %>).
        int                         host_index = -1;    // The number in the host (lang_host.h), for the translation.
        apl_native_translate_t      native_translate;   // The translation when the language is written in C++ (it has no host).
    };

    //-------- ---------- ---------- ---------- ----------

    // What the pattern of a language has, the names that its lexicon needs.
    // A name of a pattern (a rule that is used, defined or extended), or a problem of its text, with the place in the text.
    struct apl_pattern_note_t
    {
        string_t    text;
        size_t      offset = 0;
        string_t    owner;      // The language of the segment (%language) that has it.
    };

    struct apl_pattern_info_t
    {
        std::vector<apl_pattern_note_t> references;     // The rules that the pattern uses ($name), without the groups that have a name.
        std::vector<apl_pattern_note_t> definitions;    // The rules that the pattern defines ($name: ... ;), the root has the name "".
        std::vector<apl_pattern_note_t> extensions;     // The public rules that the pattern adds to ($+name: ... ;).
        bool                    has_owners = false;     // The pattern has the directive %language: the rules are private to the owner, the builder looks for them.
        bool                    has_public_end = false; // The pattern has the directive %public_end: the rules before it are its own public rules (a pattern that is complete).
        size_t                  own_public_count = 0;   // How many of the definitions are before it.
        std::vector<apl_pattern_note_t> problems;      // What is wrong in the text: a bracket that is not closed, a rule that has no end.

        std::vector<string_t>   literals;       // The tokens that are not branches: the rules and the punctuators and the keywords.
        std::set<string_t>      branches;       // The branches that the pattern has, and the groups that have a name (branch.group).
        bool                    public_rules = false;   // The pattern names the public rules of the file ($expression ...) or adds to them ($+primary): it is read with the rules of cs.
        std::map<string_t, string_t> entries;   // The rules that a `$+public: $rule` names, with the public rule: where the language starts in a file.
    };

    //-------- ---------- ---------- ---------- ----------

    // The engine of the languages that are written in April.
    class apl_engine_t
    {
    public:
        virtual ~apl_engine_t() = default;

        // Registers a language in the factory with its name, its aliases and its full name (and the full name without System.: the names that the code of
        // April has are those of the namespaces). The error is thrown when the lexicon is wrong, or a name is used by another language.
        virtual lang_id_t add(simple_lang_factory_t & factory, const apl_language_def_t & def, apl_language_host_t * host = nullptr) = 0;

        // Registers the languages that the compiler has of its own and that are written with the engine (the dialect).
        virtual void add_builtin(simple_lang_factory_t & factory) = 0;

        // Reads the names of a pattern (the syntax is that of analyze_tree.cpp).
        virtual void scan_pattern(const string_t & pattern, apl_pattern_info_t & info) = 0;

        // The name that the package has in the extensions of the factory.
        static const char_t * extension_name() { return _T("apl"); }
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

#endif  // __LANG_APL_API_H__

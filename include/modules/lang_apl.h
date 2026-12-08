#ifndef __LANG_APL_H__
#define __LANG_APL_H__

#include <compile.h>
#include <lang_lexicon.h>
#include <lang_host.h>
#include <modules/lang_cs.h>
#include <set>
#include <functional>
#include <memory>

// The languages that are written in April (classes of System.Compiler.Languages, see docs/languages-in-april.md) as the compiler sees
// them: one language of the factory for each class. The language that was found has a name, aliases, a full name, a pattern (the grammar of its
// code, the text of the patterns of the other languages) and a lexicon (lang_lexicon.h): the code of a block is read with the lexicon, and
// analyzed with the pattern, as the code of the other languages that are embedded (<%lq ... %>).
//
// A language that has `base csharp` as its lexicon reads the code with the lexer of C# and uses the tokens and the branches of C# (the
// expressions, the type names): it has the pattern of its own branches only. A language that has rules reads its tokens with them: the names
// that the pattern has are the names of its rules and its literals (the punctuators + - ; and the keywords).
//
// The languages are numbered by the factory with the others: there are 29 at most together (see lang_value_range_t); the tokens that one has are
// 1023 at most (the rules and the literals).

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

    // Reads the names of a pattern (the syntax is that of analyze_tree.cpp): `code_end` and `flag_start` are not tokens of the lexicon: the end of the code, and the start of the code of a flag (core.h).
    void scan_apl_pattern(const string_t & pattern, apl_pattern_info_t & info);

    // Tells what is wrong in the pattern of a language (after `scan_apl_pattern`): the text, a rule that is defined twice, a public rule that is extended
    // and is not one, a rule that is used and nobody has. `public_names` are the public rules of the common patterns. The result is the first problem
    // (in the order of the text) and its place in `offset`, or empty.
    string_t apl_pattern_problem(const apl_pattern_info_t & info, const std::set<string_t> & public_names, size_t & offset);

    // The names of the public rules of the common patterns.
    std::set<string_t> apl_public_rule_names();

    // The pattern of a language as the segment of a file that has more languages: the same rules but its root (the root of the file is the one of cs).
    string_t apl_pattern_without_root(const string_t & pattern);

    // Takes the extensions of the public rules (`$+name: ... ;`) out of a pattern.
    string_t apl_pattern_without_extensions(const string_t & pattern);

    //-------- ---------- ---------- ---------- ----------

    // What a language of April is for the compiler: the definition, the lexicon that was read, the names of the pattern.
    struct apl_language_data_t
    {
        apl_language_def_t              def;
        std::shared_ptr<lexicon_t>      lexicon;
        apl_pattern_info_t              info;
        apl_language_host_t *           host = nullptr;
    };

    // The languages of April of a compiler: it owns what their classes gave.
    class apl_languages_t
    {
    public:
        apl_languages_t() = default;
        apl_languages_t(const apl_languages_t &) = delete;
        apl_languages_t & operator = (const apl_languages_t &) = delete;
        ~apl_languages_t();

        // Registers a language in the factory with its name, its aliases and its full name (and the full name without System.: the
        // names that the code of April has are those of the namespaces). The error is thrown when the lexicon is wrong, or a name is used
        // by another language.
        lang_id_t add(simple_lang_factory_t & factory, const apl_language_def_t & def,
                                                                apl_language_host_t * host = nullptr);

        // The number of the languages that were added.
        size_t size() const { return __items.size(); }

        // The data of the language that has the id, or null.
        const apl_language_data_t * find(lang_id_t lang_id) const;

    private:
        struct __item_t;
        std::vector<__item_t *> __items;
    };

    ////////// ////////// ////////// ////////// //////////

    // A language of April: the services of cs, with the tokens, the branches and the pattern of the language.
    class apl_lang_t : public lang_base_t
    {
    public:
        apl_lang_t(const lang_create_args_t & args, const apl_language_data_t * data);

        const apl_language_data_t * data() const { return __data; }

        X_TO_STRING_IMPL(_T("apl_lang_t"))

    private:
        const apl_language_data_t * __data;
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_apl

#endif  // __LANG_APL_H__

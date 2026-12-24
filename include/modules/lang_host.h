
#ifndef __LANG_HOST_H__
#define __LANG_HOST_H__

#include <core.h>
#include <vector>
#include <string>

// The compiler (C++) uses the languages that are written in April through this interface. It is the only thing that the compiler knows of
// the code of April that runs: the interpreter implements it (exec::create_language_host), so the compiler module does not depend on it.
//
// The languages are found in the assemblies that the host has loaded (the classes that have LanguageAttribute, see
// core_lib/System/Compiler/Languages): they are numbered in the order they are found. The pattern and the lexicon of a language are
// asked once (the compiler keeps them); a tree (lang_tree.h) is given to Translate, that returns the C# text of the block.

namespace X_ROOT_NS::modules::core {

    // A language that was found.
    struct apl_language_t
    {
        int         index = -1;     // The number that the calls use.
        string_t    class_name;     // The full name of its class (the namespace and the name: case sensitive).
        string_t    name;           // The name: one word of lowercase letters.
        string_t    aliases;        // The abbreviations, as they were written (separated by a comma or a space).
        string_t    info;           // The details, as XML.
        string_t    assembly;       // The name of the assembly that has it.
        string_t    support;        // The class that tells the IDE of the language (LanguageAttribute.Support), or empty.
        string_t    doc;            // The documents: "en=Name.en.md;zh=Name.zh.md" (the resources that have the text), or empty.
    };

    // A message of the language about a block: an error of a call, or a message that comes with it (a warning, an information).
    struct apl_message_t
    {
        int         level = 0;      // 0 an error, 1 a warning, 2 an information.
        string_t    message;
        int         line = 0;       // The place in the code of the block (0 when it is not known).
        int         column = 0;
    };

    // The error of a call: the message, and the place in the code of the block (0 when it is not known). `others` are the messages of a translation that
    // are not the error: the warnings and informations that the language told, and its errors after the first (also when the call is done).
    struct apl_error_t
    {
        string_t                    message;
        int                         line = 0;
        int                         column = 0;
        std::vector<apl_message_t>  others;
    };

    // What the compiler tells to the language about the block that it translates (LanguageContext in April).
    struct apl_translate_info_t
    {
        string_t    file_path;
        string_t    file_name;
        string_t    assembly;
        int         form = 0;           // 0: <%name code %>, 1: ``name code, 2: the code of a whole file.
        string_t    name;               // The word that tells the language in the host code.
        int         begin_line = 1;     // The place of the code of the block in the file (from 1): the first character, and the one after the last.
        int         begin_column = 1;
        int         end_line = 1;
        int         end_column = 1;
        string_t    text;               // The code of the block.
    };

    // The host of the languages of April.
    class apl_language_host_t
    {
    public:
        virtual ~apl_language_host_t() = default;

        // Finds the languages of the assemblies that are loaded and that were not looked at yet; appends them to the list. False: a language is wrong
        // (its names are not right, it cannot be made ...), see the error.
        virtual bool discover(std::vector<apl_language_t> & languages, apl_error_t & error) = 0;

        // The text of a document of a language: the entry of its `doc` (from 0), read from the resource of the assembly. False: no such entry or resource.
        virtual bool get_document(int index, int entry, string_t & text, apl_error_t & error) = 0;

        // The pattern and the lexicon of a language.
        virtual bool get_pattern(int index, string_t & text, apl_error_t & error) = 0;
        virtual bool get_lexicon(int index, string_t & text, apl_error_t & error) = 0;

        // The parameters of a language (a line for each key: `key=value1|value2`, the first value is the default; empty when it has none), and its pattern for a
        // combination of the values (the number of the combination: the first key changes first, the value is its position in its line).
        virtual bool get_params(int index, string_t & text, apl_error_t & error) { text.clear(); return true; }
        virtual bool get_pattern_variant(int index, int ordinal, string_t & text, apl_error_t & error) { return get_pattern(index, text, error); }

        // What an editor can write at a place of the code of the language: `items` (a line each: `token` or `rule`, a tab, the text) is given to the language, that can add
        // or take away. The default (a host that does not have it) gives them as they are.
        virtual bool adjust_completion(int index, const string_t & items, string_t & result, apl_error_t & error) { result = items; return true; }

        // Translates a tree (lang_tree.h) to the C# text that takes the place of the block. The messages that are not its error are in error.others.
        virtual bool translate(int index, const uint8_t * tree, size_t size, const apl_translate_info_t & info, string_t & text, apl_error_t & error) = 0;
    };

}   // namespace X_ROOT_NS::modules::core

#endif  // __LANG_HOST_H__

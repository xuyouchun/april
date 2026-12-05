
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
        string_t    doc;            // The documents: "en=Name.en.md;zh=Name.zh.md" (the resources that have the text), or empty.
    };

    // The error of a call: the message, and the place in the code of the block (0 when it is not known).
    struct apl_error_t
    {
        string_t    message;
        int         line = 0;
        int         column = 0;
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

        // Translates a tree (lang_tree.h) to the C# text that takes the place of the block.
        virtual bool translate(int index, const uint8_t * tree, size_t size, string_t & text, apl_error_t & error) = 0;
    };

}   // namespace X_ROOT_NS::modules::core

#endif  // __LANG_HOST_H__

#ifndef __APRIL_LANG_NEW_H__
#define __APRIL_LANG_NEW_H__

#include <map>
#include <string>

// The command `april lang new` (docs/lang-command.md): the files of a new language that is written as a dialect (docs/dialect.md), or as a class of April that derives
// from Language (kind csharp): the source, the project, the documents with the standard sections (English and Chinese), and a program that tests it. The text is UTF-8.

namespace X_ROOT_NS::modules::april {

    // What the command was asked.
    struct lang_new_request_t
    {
        std::string full_name;          // Namespace.Class, or Class.
        std::string word;               // The name of the language (1-16 lowercase letters); empty: the class in lowercase.
        std::string directory;          // Where the directory of the project is made; empty: the current directory.
        bool        force = false;      // Files that are there are written again.
        std::string kind;               // The kind of the language: "dialect" (the default, empty) or "csharp" (a class of Language, written in April).
    };

    // The parts of a full name; false (and the reason) when the name is not one.
    bool april_lang_split_name(const std::string & full_name, std::string & space, std::string & name, std::string & error);

    // The name of the language that a class has when none is told: its letters in lowercase, 16 at most; empty when it has none.
    std::string april_lang_default_word(const std::string & class_name);

    // The files that the command makes: the path (from the directory of the project) and the text.
    bool april_lang_new_files(const lang_new_request_t & request, std::map<std::string, std::string> & files, std::string & project, std::string & error);

    // Makes the files; false (the message is written to the error stream) when it fails.
    bool april_lang_new(const lang_new_request_t & request);

}   // namespace X_ROOT_NS::modules::april

#endif  // __APRIL_LANG_NEW_H__

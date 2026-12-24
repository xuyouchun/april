#ifndef __APRIL_LANG_CLI_H__
#define __APRIL_LANG_CLI_H__

#include <functional>
#include <string>
#include <vector>

// The command `april lang` (docs/lang-command.md): what it shows of the languages (the names, the details, the documents), and how it chooses a document. The languages
// are found by the compiler (compiler.cpp: the host of the languages of April, and the ones that are written in C++); here is only what is done with them. The text
// is UTF-8 (std::string).

namespace X_ROOT_NS::modules::april {

    // A language that the command shows.
    struct lang_entry_t
    {
        std::string                 name;           // One word of lowercase letters (it can be empty).
        std::vector<std::string>    aliases;
        std::string                 class_name;     // The full name: System.ScientificComputing.Scientific.
        std::string                 source;         // The assembly that has it, or "built-in".
        std::string                 info;           // The details, as XML: <info><author>...</author></info>.
        std::string                 support;        // The class that tells the IDE of the language (LanguageAttribute.Support).
        std::string                 path;           // The file of the assembly that has it (empty: built-in).
        std::string                 doc;            // The documents: "en=Sci.en.md;zh=Sci.zh.md" (see LanguageAttribute.Doc).
        int                         host_index = -1;    // The number in the host of the languages (the documents are read through it).
    };

    // What the command was asked.
    struct lang_request_t
    {
        std::string action;         // list, info or document.
        std::string name;           // info, document: a name, an alias or the full name.
        std::string culture;        // document: the language that is wanted (en, zh, zh-CN); empty: the one of the system.
        std::string section;        // document: only this section (its id, or its title).
        std::string format = "md";  // md or json (list, info and document).
        bool        list = false;   // document: the languages and the sections that it has, not the text.
        bool        html = false;   // document: the text as a web page (to the standard output, or to `output`).
        bool        open = false;   // document: the web page is shown in the default browser.
        std::string output;         // document: the file of the web page.
    };

    // Reads the text of the document `entry` (from 0) of a language of the host, or (a language of the compiler: the host index is -1) the resource of that name
    // of System.apl: false (and the error) when it cannot.
    typedef std::function<bool (int host_index, int entry, const std::string & resource, std::string & text, std::string & error)> lang_document_reader_t;

    // The language of a name, an alias or the full name (null: there is none).
    const lang_entry_t * april_lang_find(const std::vector<lang_entry_t> & languages, const std::string & name);

    // Like april_lang_find, and when there is none the message is written to the error stream (and null is returned).
    const lang_entry_t * april_lang_pick(const std::vector<lang_entry_t> & languages, const std::string & name);

    // The word that tells the language in a block, <%word ... %>: its name, else its first alias, else its full name.
    std::string april_lang_word(const lang_entry_t & language);

    // The text of the compiler as UTF-8.
    std::string april_to_utf8(const string_t & text);

    // The languages that are written in C++ (they are in every compiler).
    std::vector<lang_entry_t> april_builtin_languages();

    // Does the request; false (the message is written to the error stream) when it fails.
    bool april_lang_run(const lang_request_t & request, const std::vector<lang_entry_t> & languages, const lang_document_reader_t & reader);

    //-------- ---------- ---------- ---------- ----------
    // The parts that the tests of the unit use (no output).

    // The first paragraph of a document: the lines of its first text that is not a title, a comment or a block of code, in one line.
    std::string april_doc_summary(const std::string & text);

    // The entries of the `doc` of a language: the culture (empty: none) and the name of the resource.
    std::vector<std::pair<std::string, std::string>> april_doc_entries(const std::string & doc);

    // The entry that is chosen for the languages that are wanted (in the order of the wish): its index, or -1 when there is none. `exact` tells whether it is one of them.
    int april_doc_choose(const std::vector<std::pair<std::string, std::string>> & entries, const std::vector<std::string> & wanted, bool & exact);

}   // namespace X_ROOT_NS::modules::april

#endif  // __APRIL_LANG_CLI_H__

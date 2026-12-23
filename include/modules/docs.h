#ifndef __DOCS_H__
#define __DOCS_H__

#include <common.h>
#include <map>
#include <string>
#include <vector>
#include <os_platform.h>

namespace X_ROOT_NS::modules::docs {

    #ifdef APRIL_DOCS_BUILD
        #define X_DOCS_API      X_OS_DLL_EXPORT
    #else
        #define X_DOCS_API      X_OS_DLL_IMPORT
    #endif

    ////////// ////////// ////////// ////////// //////////
    // The documents of an assembly (the library april_docs): the comments `/// <summary>...</summary>` that are written on the types and on the members, their
    // storage (an XML text in UTF-8: a resource of the assembly, or a file next to it), and the reading of them (the text that an editor shows).
    //
    // The library knows only text: the compiler finds the comments in the source and the id of each member (compile/doc_support.cpp), and gives them here.
    //
    //   - the languages: a comment is written in the default language (no tag of language). A part of it can be said in another one with the attribute lang:
    //         /// <summary>Writes a text.</summary>
    //         /// <summary lang="zh">写出文本。</summary>
    //     A document that has the parts of the other languages is a resource of its own: `System.xmldoc` has the default language, `System.xmldoc.zh` the parts that are
    //     said in zh.
    //   - the reading: a language tag (zh-CN) is looked for as it is, without its region (zh), and the default language, in this order, for each part.

    // The name of the resource of the documents of an assembly: `<assembly>.xmldoc` for the default language, `<assembly>.xmldoc.<lang>` for another one.
    X_DOCS_API string_t doc_resource_name(const string_t & assembly, const string_t & lang = string_t());

    // Whether the name is the name of a resource of documents; the language of it ("" for the default one).
    X_DOCS_API bool is_doc_resource_name(const string_t & name, string_t * lang = nullptr);

    // The text of the comment that is written before a declaration: the lines `///` that end where the line of the declaration starts (the lines of the attributes
    // between them are skipped), without the `///`. `begin` is the start of the source text, `declaration` a place of the first line of the declaration. Empty when
    // there is no comment.
    X_DOCS_API string_t extract_doc_comment(const char_t * begin, const char_t * declaration);

    // What the documents say of a type or a member, as text (the tags are taken away: `<see cref="X"/>` is X, paragraphs are lines).
    struct doc_entry_t
    {
        string_t summary;
        string_t remarks;
        string_t returns;
        string_t value;
        string_t example;
        std::vector<std::pair<string_t, string_t>> params;          // The name of the param and what it is.
        std::vector<std::pair<string_t, string_t>> typeparams;
        std::vector<std::pair<string_t, string_t>> exceptions;      // The type (cref) and when it is thrown.

        bool empty() const
        {
            return summary.empty() && remarks.empty() && returns.empty() && value.empty() && example.empty()
                && params.empty() && typeparams.empty() && exceptions.empty();
        }
    };

    // The text of the content of an element of the documents as plain text (the tags are taken away).
    X_DOCS_API string_t doc_plain_text(const string_t & xml);

    // The documents: for each id (see compile/doc_support.cpp) the parts that are written, in the languages.
    class X_DOCS_API doc_set_t
    {
    public:

        // Adds the text of a comment of the id (the content of the lines `///`): its parts are the elements at the top (summary, param ...). Text that is not an
        // element is the summary. A part has the language of its attribute lang, or `lang` when it has none.
        void add(const string_t & id, const string_t & comment, const string_t & lang = string_t());

        // Adds what another set has (what the other has of an id replaces what this has for the same part and language).
        void merge(const doc_set_t & other);

        // Whether nothing is in the set.
        bool empty() const { return __members.empty(); }
        size_t size() const { return __members.size(); }

        // The languages that the parts are in (the default one is "").
        std::vector<string_t> languages() const;

        // The text of the set for a language (the parts that are in it): the XML file of the documents of the assembly.
        string_t to_xml(const string_t & assembly, const string_t & lang = string_t()) const;

        // Adds the parts of a text that was made by to_xml. `lang` is the language of the parts that have no attribute lang. False when the text is not documents.
        bool add_xml(const string_t & xml, const string_t & lang = string_t());

        // What the set says of the id, in the language (the chain of the tag, see above). False when it says nothing.
        bool find(const string_t & id, const string_t & lang, doc_entry_t & entry) const;

        // The ids.
        std::vector<string_t> ids() const;

        // The text as UTF-8 bytes, and back.
        static std::string to_utf8(const string_t & text);
        static string_t from_utf8(const char * bytes, size_t length);

    private:

        struct __part_t
        {
            string_t name;          // summary, param, returns ...
            string_t attribute;     // The name of a param, the cref of an exception.
            string_t xml;           // The content, as it was written.
        };

        // lang -> the parts
        typedef std::map<string_t, std::vector<__part_t>> __langs_t;
        std::map<string_t, __langs_t> __members;
    };

}   // namespace X_ROOT_NS::modules::docs

#endif  // __DOCS_H__

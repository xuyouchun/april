#ifndef __COMPILE_DOCS_H__
#define __COMPILE_DOCS_H__

#include <core.h>
#include <docs.h>

// The documents (`/// <summary>`) in the compiler: the comments of the types and of the members are collected while the code is walked, the compiler writes them in
// the assembly (a resource) or in a file next to it, and the editors ask what a member says (the symbol query). The text of the documents is the work of the library
// april_docs (docs.h); here are the ids of the types and of the members, which are the compiler's.
namespace X_ROOT_NS::modules::compile {

    // Where the documents of a build go: nowhere (the default), in the assembly as a resource, in an XML file next to it.
    enum class doc_mode_t { none, embed, xml };

    void doc_set_mode(doc_mode_t mode);
    doc_mode_t doc_mode();

    // The language that the documents are read in (a tag: zh-CN); empty is the default language. The environment APRIL_DOC_LANG gives it when it is not set.
    void doc_set_language(const string_t & lang);
    string_t doc_language();

    // Whether the comments are collected: when the build writes them, or when the symbol query is on.
    bool doc_collecting();

    // Keeps the comment that is written before a declaration (the code unit of the declaration).
    void doc_note_type(core::general_type_t * type, const core::code_unit_t * cu);
    void doc_note_member(core::member_t * member, const core::code_unit_t * cu);

    // The ids: `T:` a type, `F:` a field, `P:` a property, `E:` an event, `M:` a method, with the full name of the type and the types of the params.
    string_t doc_id_of_type(core::type_t * type);
    string_t doc_id_of_member(core::member_t * member);

    // What the documents say of a type or of a member: the ones of the code that is compiled, and then the ones of the assembly that has it. False when nothing.
    bool doc_find(core::type_t * type, docs::doc_entry_t & entry);
    bool doc_find(core::member_t * member, docs::doc_entry_t & entry);

    // The documents of the code that was compiled (what the comments said); the notes are made documents when this is asked for the first time.
    const docs::doc_set_t & doc_project_set();

    // Puts the documents of the project in the assembly as resources (the mode embed), before it is written. Does nothing without comments.
    void doc_embed(core::assembly_t * assembly);

    // Writes the documents of the project in files next to the assembly (the mode xml), when the assembly is written to `assembly_path`.
    void doc_write_files(core::assembly_t * assembly, const string_t & assembly_path);

    // The mode and the translations of the project that is compiled (its file says them): the mode of the command line wins when it was given. Call it after
    // doc_clear.
    void doc_begin_project(const string_t & mode, const std::vector<std::pair<string_t, string_t>> & files);

    // The path of the file that a loaded assembly was read from: the documents next to it (`<name>.xml`, `<name>.<lang>.xml`) are read too, with the ones that it
    // has inside (a resource).
    void doc_set_assembly_path(const core::assembly_t * assembly, const string_t & path);

    // What went wrong with the translations of the project (true: a translated document for a declaration that does not exist, false: a file that cannot
    // be read), with the id or the path. Taken once.
    std::vector<std::pair<bool, string_t>> doc_take_problems();

    // The documents as JSON ({"summary":..,"params":[[name,text]],..}; what is empty is not told), for the symbol query.
    string_t symbol_query_doc_json(const docs::doc_entry_t & doc);

    // The documents of the types that the next `types` line tells, in the order of its items (an empty text: none). Told before symbol_query_types.
    void symbol_query_type_docs(const core::code_unit_t * cu, const std::vector<string_t> & docs);

    // Forgets all (a new compilation).
    void doc_clear();

}   // namespace X_ROOT_NS::modules::compile

#endif  // __COMPILE_DOCS_H__

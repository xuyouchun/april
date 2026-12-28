
#ifndef __COMPILE_H__
#define __COMPILE_H__

#include <functional>
#include <core.h>
#include <algorithm.h>
#include <lib.h>


namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
        using namespace std::placeholders;
    }

    typedef uint32_t lang_id_t;
    const lang_id_t unknown_lang_id = 0;

    class code_t;
    class code_origin_t;
    class analyze_node_t;

    ////////// ////////// ////////// ////////// //////////

    typedef int32_t token_index_t;

    // Tokens tag.
    // Identity a token position.
    struct token_tag_t : compare_operators_t<token_tag_t, token_index_t>
    {
        // Constructors.
        token_tag_t(const token_tag_t & tag) : index(tag.index) { }
        explicit token_tag_t(int32_t index) : index(index) { }

        token_index_t index;

        // Returns difference of two tags.
        token_index_t operator - (const token_tag_t & tag) const
        {
            return index - tag.index;
        }

        // Converts to token_index_t.
        operator token_index_t() const { return index; }

        // Converts to a string.
        operator string_t() const { return sprintf(_T("%1%"), index); }
    };

    // Writes a token tag to a string.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const token_tag_t & tag)
    {
        return stream << tag.index;
    }

    ////////// ////////// ////////// ////////// //////////

    // Compile error codes.
    X_ENUM(compile_error_code_t)

        // Unknown language.
        unknown_lang,

        // Empty languange.
        empty_lang,

        // Format error.
        format_error,

        // Service not supported.
        service_not_supported,

        // Assembly circular referenced.
        assembly_circular_reference,

        // Assembly not found.
        assembly_not_found,

        // An error occured while compiling.
        compile_failed,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // Log info types.
    X_ENUM(log_info_type_t)

        message,

        flag,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // Compile optimize codes.
    X_ENUM(compile_optimize_code_t)

        // Remove unreached codes.
        remove_unreached_codes,

        // Converts switch to if statement when case lables is too little.
        convert_switch_to_if_statement,

        // Auto determine constant variables, even thought it is not marked as const.
        auto_determine_constant_variables,

        // Compute constant values while compiling.
        compute_constant_values,

        // Optimize basic algorithm.
        optimize_basic_algorighm,

        // Remove unnecessary expressions.
        remove_unnecessary_expressions,

        // The passes over the xils of a method (modules/core/xil_tools.cpp). Its value is core::xil_optimize_code.
        optimize_xils,

    X_ENUM_END

    static_assert((int)compile_optimize_code_t::optimize_xils == 7, "core::xil_optimize_code");

    // Returns whether it can be optimized.
    template<typename _ctx_t> bool is_optimize(_ctx_t & ctx, compile_optimize_code_t code)
    {
        return ((method_compile_context_t &)ctx).controller->optimize((int)code);
    }

    ////////// ////////// ////////// ////////// //////////

    // Interface for token enumerator.
    X_INTERFACE token_enumerator_t
    {
        // Reads next token.
        virtual token_t * next() = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // The tokens of a candidate (a chain): none, one (it almost always is), or more. It is a pointer: null when there are none, the token when
    // there is one (the lowest bit is 0), the storage of the tokens when there are more (the lowest bit is 1). The storage is made in a memory that
    // is not freed (the heap of the reader context) and is not changed after (a chain that grows has a new one), so a chain is copied as a pointer.
    class token_chain_t
    {
    public:
        token_chain_t() : __bits(0) { }

        // Returns the count of the tokens.
        size_t size() const { return __bits == 0? 0 : (__bits & 1)? __many()->count : 1; }

        // Returns whether there is no token.
        bool empty() const { return __bits == 0; }

        // The tokens.
        token_t * const * begin() const { return __bits == 0? nullptr : (__bits & 1)? __many()->items : &__one; }
        token_t * const * end() const { return begin() + size(); }

        token_t * operator [] (size_t index) const { return begin()[index]; }
        token_t * front() const { return begin()[0]; }
        token_t * back() const { return begin()[size() - 1]; }

        // Appends a token. The memory is needed when there is a token already.
        void push_back(token_t * token, memory_t * memory = nullptr)
        {
            _A((((uintptr_t)token) & 1) == 0);

            if (__bits == 0)
            {
                __one = token;
                return;
            }

            _A(memory != nullptr);

            size_t count = size();
            __many_t * many = (__many_t *)memory->alloc(sizeof(__many_t) + count * sizeof(token_t *));   // (the items start after the count and its padding: size_t is 4 bytes here)
            _A((((uintptr_t)many) & 1) == 0);

            many->count = count + 1;
            std::copy(begin(), end(), many->items);
            many->items[count] = token;

            __bits = ((uintptr_t)many) | 1;
        }

    private:
        struct __many_t
        {
            size_t      count;
            token_t *   items[1];
        };

        __many_t * __many() const { return (__many_t *)(__bits & ~(uintptr_t)1); }

        union
        {
            uintptr_t   __bits;
            token_t *   __one;
        };
    };

    // What a language reads at a place of the code (docs/common-lexer.md): a chain of tokens (almost always one) that has an extent. The chain
    // of an interpolated string, and the pair of `>>`, have more than one.
    struct token_candidate_t
    {
        const char_t *          begin = nullptr;    // The first character of the first token (after the spaces).
        token_chain_t           tokens;             // The chain, in the order that the analyzer takes it.

        // The length of what the chain read (27 bits: 134 million characters) and five flags are one 32-bit word.
        uint32_t                length : 27 = 0;        // From `begin` to the end of the last character that the chain read.
        uint32_t                trivia : 1 = false;     // A comment: the grammar does not see it.
        uint32_t                unknown : 1 = false;    // A reading that is an error of the language (a comment that is not closed): a candidate that another one wins over.
                                                        // A character that the language cannot read is no candidate: nothing is appended (the merged reader makes the token).
        uint32_t                ends_code : 1 = false;  // The language reads nothing after it (a lexicon stops at its first error): when it is the only language of the code, the code ends.
        uint32_t                alternative : 1 = false;// Another reading of the same place, that goes with the first one of the language (it is given after it): the code is read both ways (a fork).
        uint32_t                extends : 1 = false;    // It reads the characters that another reading of the place has, and more (a suffix after a string: "abc"u8): the shorter readings that start at the same place are dropped.

        // A reserved word of a language (`sizeof` of c, `not` after `is` in patterns): the other readings of the same characters are dropped, the word is not a name
        // there (docs/lang-vb.md).
        bool                    replaces = false;

        // After the last character that the chain read.
        const char_t * end() const { return begin + length; }
    };

    typedef std::vector<token_candidate_t> token_candidates_t;

    // Reads the tokens of a code at any place, not one after the other: what the language reads at the place depends on `left` only (the last token
    // that it read before, on the path of the analyzer: null when there is none), not on what the reader read before.
    X_INTERFACE token_probe_t
    {
        // Appends what the language reads at the place (the spaces before it are skipped). Nothing is appended at the end of the code, or when no rule fits:
        // that is "the language does not read here", the same for a character that it cannot read. When no language reads a place that is not spaces, the
        // merged reader makes the token of the unknown character (an error), the languages do not.
        virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) = 0;

        // Whether the code is not read after a character that the language cannot read, when it is the only language of the code (a lexicon stops at its first error).
        virtual bool stops_at_unreadable() { return false; }

        // The last token of the path, whichever language read it (`left` of read_at is the last one of this language). The merged reader sets it before read_at.
        const token_t * previous = nullptr;

        // The end of a line is a token of a language of the code (the `line_end` of vb): the probes of the words do not skip it as spaces, the language reads it at the
        // place that it is. The merged reader sets it.
        bool newlines_are_tokens = false;

        // The base of the range of the values of the language that reads (lang_token_range_t), -1 when it reads the plain values. The reader of a language that is
        // a member of a code sets it: the merged reader gives the structure that the languages share (the end of a line, the forms of the literals) to all of them.
        int range_base = -1;

        // The probe is the one of the reader that reads the forms of the language literals. The merged reader sets it.
        bool reads_forms = false;

        // Another language of the code reads the forms of the language literals (the strings with a suffix, @"" $"" """, here documents, the numbers 2i 123n):
        // the reader of the family does not read them. The merged reader says it to the probes of the other languages.
        virtual void literal_forms_elsewhere() { }
    };

    // Interface for token reader.
    X_INTERFACE token_reader_t
    {
        // Returns a token enumerator.
        virtual token_enumerator_t * read(const char_t * code, size_t length,
                                          const code_file_t * file) = 0;

        // Returns the probe of a code: null when the language cannot read at a place (it is read one token after the other only).
        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file)
        {
            return nullptr;
        }

        // Whether the reader reads the forms of the language literals (see literal_forms_elsewhere of the probe).
        virtual bool reads_literal_forms() { return false; }

        // Whether the end of a line is a token of the language (a lexicon that has the kind `line_end`), not spaces.
        virtual bool reads_newlines() { return false; }
    };

    ////////// ////////// ////////// ////////// //////////

    // Code object metadata keys.
    X_ENUM(code_object_metadata_key_t)

        path,       // Path

        title,      // Title.

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    class global_context_t;
    class compile_context_t;

    // Code object.
    class code_object_t : public object_t
    {
    public:

        // Constructor.
        code_object_t(global_context_t & global_context)
            : global_context(global_context)
        { }

        typedef code_object_metadata_key_t mtkey_t;
        metadata_t<code_object_metadata_key_t, object_t *> metadata;

        // Global context.
        global_context_t & global_context;

        X_TO_STRING_IMPL(_T("code_object_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // Code object with name.
    class named_code_object_t : public code_object_t
    {
    public
    :
        // Constructor.
        template<typename name_t>
        named_code_object_t(global_context_t & global_context, name_t && name)
            : code_object_t(global_context), name(name)
        { }

        string_t name;      // Name

        // Converts to a string.
        X_TO_STRING_IMPL_
        {
            return name;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Code section.
    class code_section_t : public code_object_t
    {
    public:

        // Constructor
        code_section_t(global_context_t & global_context,
            const char_t * source_code, size_t length, lang_id_t lang, int depth, code_t * code)
            : code_object_t(global_context), code(code)
            , source_code(source_code), length(length), lang(lang), depth(depth)
        { }

        const char_t * const source_code;   // Source code
        const size_t length;                // Length
        const lang_id_t lang;               // Language.
        const int depth;                    // Depth.

        // The code of an embedded language that has no end flag: it ends where its analyzer
        // tells, and the code of the language that has it goes on after it.
        bool open_ended = false;

        // The code of a flag, for a language that has flag_start in its grammar: the reader starts it with that token.
        bool flag_start = false;

        code_t * code;                      // Code

        // Returns code file.
        const code_file_t * file() const;

        X_TO_STRING_IMPL(_T("code_section_t"))
    };

    // Writes a code section to a stream.
    X_INLINE ostream_t & operator << (ostream_t & stream, const code_section_t & section)
    {
        if (section.source_code != nullptr)
            stream.write(section.source_code, section.length);

        return stream;
    }

    ////////// ////////// ////////// ////////// //////////

    // An error found when the code is cut to sections: the code of an embedded language.
    struct code_section_error_t
    {
        const char_t * s;           // Where it is: the marker.
        size_t         length;
        int            code;        // The log code, compile_log_code_t.
        string_t       argument;    // The name of the language.
    };

    // Code
    class code_t : public code_object_t
    {
        typedef std::vector<code_section_t *> __sections_t;
        typedef typename __sections_t::iterator __itor_t;

    public:

        // Constructors.
        template<typename _scode_t>
        code_t(global_context_t & global_context, _scode_t code, lang_id_t lang,
                const code_file_t * file)
            : code_object_t(global_context), code(code), lang(lang), file(file)
        { }

        const string_t      code;       // Code
        const lang_id_t     lang;       // Language
        const code_file_t * file;       // Code file.

        // Returns code sections.
        range_t<__itor_t> sections();

        // Returns code section count.
        size_t section_count() const { return __sections.size(); }

        // Returns the errors found when the code was cut to sections.
        const std::vector<code_section_error_t> & section_errors() { sections(); return __section_errors; }

        // Build ast tree.
        ast_node_t * build_ast(compile_context_t & context);

        // Returns source code.
        const char_t * source_code() const { return code.c_str(); }

        X_TO_STRING_IMPL(_T("code_t"))

    private:
        __sections_t        __sections;
        std::vector<code_section_error_t> __section_errors;
        pool_t              __pool;
    };

    ////////// ////////// ////////// ////////// //////////

    // File
    class file_t : public named_code_object_t
                 , public code_file_t
    {
    public:

        // Constructor.
        template<typename name_t>
        file_t(global_context_t & global_context, const string_t & path, name_t name)
            : named_code_object_t(global_context, std::forward<name_t>(name))
            , path(path)
        { }

        code_t * code;      // Code
        string_t path;      // Path

        // The namespaces that the project says that all its files use (<usings> of the project).
        std::vector<string_t> default_usings;

        virtual const std::vector<string_t> * get_default_usings() const override
        {
            return default_usings.empty()? nullptr : &default_usings;
        }

        // The file has the language literals (see code_file_t::has_literal_forms).
        bool literal_forms = true;

        virtual bool has_literal_forms() const override { return literal_forms; }

        // Some language of the file compares its names without the case: the nodes of each language say it themselves (ast_node_t::case_mode).
        bool no_case = false;

        virtual bool ignore_case() const override { return no_case; }

        // The text of a file that has parts made by languages (docs/merged-languages-phase5.md, step 6): the code is the made text, the origin tells where
        // its parts are in the text that the user wrote. nullptr for a file that the user wrote as it is.
        code_origin_t * origin = nullptr;

        // The place of a code unit as the user wrote it.
        virtual code_unit_t resolve(const code_unit_t & cu) const override;

        // Loads file from specified path.
        // `languages` are the names of the languages that the project of the file says (`using language` of the project): the languages of the file
        // are those, and the ones that the head of the file says. A file that has more than cs has the language that is merged of them.
        // `preloaded` is the text of the file when it was read already (the files are read by many threads): it is moved from.
        static file_t * load(global_context_t & global_context,
                memory_t * memory, const lib::path_t & path,
                const char_t * lang = nullptr, const char_t * name = nullptr,
                const std::vector<string_t> & languages = std::vector<string_t>(),
                string_t * preloaded = nullptr,
                const std::vector<string_t> & usings = std::vector<string_t>());

        // Returns source code.
        const char_t * source_code() const;

        // Source code.
        virtual const char_t * get_source_code() const override
        {
            return code? code->source_code() : nullptr;
        }

        // Name.
        virtual const string_t & get_file_name() const override { return name; }

        // Path.
        virtual const string_t & get_file_path() const override { return path; }

        X_TO_STRING_IMPL(_T("file_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // A part of the text of a file that has parts made by languages: the text that the user wrote is copied, a part that a language made is told at the
    // code that it is made of (or at the place of a mark in it).
    struct code_origin_span_t
    {
        size_t generated;           // Offset in the made text.
        size_t length;              // Length in the made text.
        size_t original;            // Offset in the text that the user wrote.
        size_t original_length;     // Length of the code that the part is made of (the same as `length` for the text that is copied).
        bool   copied;              // The text of the user, as it is: the offsets go one to one.
        bool   marked;              // A part that has a mark (/*@line:column*/): it is told at `original`; else at the whole code that it is made of.
    };

    // The text that the user wrote, and where the parts of the text that is made are in it. It is the file of the code units that are resolved: its source
    // code is the text of the user.
    class code_origin_t : public object_t, public code_file_t
    {
    public:

        // Constructor.
        code_origin_t(const file_t * file, const string_t & original, const code_t * generated)
            : file(file), original(original), generated(generated)
        { }

        const file_t *      file;               // The file.
        const string_t &    original;           // The text that the user wrote.
        const code_t *      generated;          // The made text.

        std::vector<code_origin_span_t> spans;  // The parts, in order of their offsets in the made text.

        // Source code.
        virtual const char_t * get_source_code() const override { return original.c_str(); }

        // Name.
        virtual const string_t & get_file_name() const override { return file->get_file_name(); }

        // Path.
        virtual const string_t & get_file_path() const override { return file->get_file_path(); }

        // The place of a code unit of the made text in the text of the user.
        virtual code_unit_t resolve(const code_unit_t & cu) const override;

        X_TO_STRING_IMPL(_T("code_origin_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // Project
    class project_t : public named_code_object_t
    {
    public:
        using named_code_object_t::named_code_object_t;

        // Append a file.
        void append_file(file_t * file);

        // Gets file by path.
        file_t * get_file(const string_t & path) const;

        // Returns all files.
        auto files() { return _range(__files); }

        // Returns files count.
        size_t file_count() const { return __files.size(); }

        // Returns file at specified index.
        file_t * operator[](size_t index) const { return at(index); }

        // Returns file at specified index.
        file_t * at(size_t index) const;

        // Returns whether a path is exists.
        bool exists(const string_t & path) const;

        // Returns whether file collection is empty.
        bool empty() const { return __files.empty(); }

        assembly_t * assembly = nullptr;
        string_t     assembly_path;

        // A file that is embedded in the assembly of the project: its name is the one that Resource.GetBytes takes.
        struct resource_t
        {
            string_t name;
            string_t path;
        };

        // The resources: the files are read when the assembly is written.
        std::vector<resource_t> resources;

        // The documents: what is written (none, embed, xml; empty is the default none, the option --doc of the command line replaces it), and the files of the
        // translations (the language, the path).
        string_t doc_mode;
        std::vector<std::pair<string_t, string_t>> doc_files;

        // The debug information: none, embed (a resource of the assembly) or file (next to it); empty is none.
        string_t debug_mode;

        X_TO_STRING_IMPL(_T("project_t"))

    private:
        std::map<string_t, file_t *> __file_map;
        std::vector<file_t *> __files;
    };

    ////////// ////////// ////////// ////////// //////////

    // A ref of assembly.
    class ref_assembly_t : public named_code_object_t, public xistream_t
    {
        typedef named_code_object_t __super_t;

    public:

        // Constructor.
        template<typename _name_t, typename _package_t>
        ref_assembly_t(global_context_t & global_context, _name_t && name, _package_t && package)
            : __super_t(global_context, std::forward<_name_t>(name))
            , package(package)
        { }

        const string_t package;

        // The file that the assembly is read from (empty when it is not a file).
        virtual string_t file_path() const { return string_t(); }

        // virtual size_t read(byte_t * buffer, size_t size) override;

        // Convert to string.
        X_TO_STRING
    };

    //-------- ---------- ---------- ---------- ----------

    // Refs of assemblies.
    class ref_assemblies_t : public object_t
    {
        typedef object_t __super_t;

    public:

        // Append ref of assembly.
        void append_ref_assembly(ref_assembly_t * ref_assembly);

        // Returns assembly ref of specified package and name.
        ref_assembly_t * get_ref_assembly(const string_t & package, const string_t & name);

        // Returns all assembly refs.
        auto ref_assemblies() { return _range(__ref_assemblies); }

        // Returns count of assembly refs.
        size_t ref_assembly_count() const { return __ref_assemblies.size(); }

        X_TO_STRING_IMPL(_T("ref_assemblies_t"))

    private:
        typedef std::tuple<string_t, string_t> __ref_assembly_key_t;
        std::map<__ref_assembly_key_t, ref_assembly_t *> __ref_assemblies;
    };

    //-------- ---------- ---------- ---------- ----------

    // Assembly ref of file.
    class file_ref_assembly_t : public ref_assembly_t
    {
        typedef ref_assembly_t __super_t;

    public:

        // Constructor.
        template<typename _name_t, typename _package_t>
        file_ref_assembly_t(global_context_t & global_context, _name_t && name,
                _package_t && package, const lib::path_t & path)
            : __super_t(global_context, std::forward<_name_t>(name),
                                        std::forward<_package_t>(package))
            , __path(path)
        { }

        // Read bytes of assembly.
        virtual size_t read(byte_t * buffer, size_t size) override;

        // Completed notify.
        virtual void completed() override;

        virtual string_t file_path() const override { return lib::to_str(__path); }

        X_TO_STRING_IMPL(_T("file_ref_assembly_t"))

    private:
        const lib::path_t __path;
        bool __opened = false;
        file_xistream_t __file_stream;

        // Ensure it's opened.
        void __ensure_open();
    };

    ////////// ////////// ////////// ////////// //////////

    // Solution.
    class solution_t : public named_code_object_t
    {
    public:
        using named_code_object_t::named_code_object_t;

        // Appends a project.
        void append_project(project_t * project);

        // Returns a project of a name.
        project_t * get_project(const string_t & name) const;

        // Returns a project at specified index.
        project_t * operator[](size_t index) const { return at(index); }

        // Returns a project at specified index.
        project_t * at(size_t index) const;

        // Returns all projects.
        auto projects() { return _range(__projects); }

        // Returns project count.
        size_t project_count() const { return __projects.size(); }

        // Returns whether the project collection is empty.
        bool empty() const { return project_count() == 0; }

        // Returns whether the project with speicified name exists.
        bool exists(const string_t & name) const { return get_project(name) != nullptr; }

        // Ref of assemblies.
        ref_assemblies_t ref_assemblies;

        X_TO_STRING_IMPL(_T("solution_t"))

    private:
        std::map<string_t, project_t *> __project_map;
        std::vector<project_t *> __projects;
    };

    ////////// ////////// ////////// ////////// //////////

    // Analyze node types.
    X_ENUM(analyze_node_type_t)

        // Empty node.
        empty,
        
        // Token node.
        token,
        
        // Branch node.
        branch,
        
        // Branch ref node.
        branch_ref,
        
        // End node.
        end,

    X_ENUM_END

    typedef element_value_t analyze_node_value_t;

    //-------- ---------- ---------- ---------- ----------

    typedef uint_type_t<sizeof(analyze_node_value_t) + sizeof(analyze_node_type_t)>
                                        __analyze_node_key_underlying_t;

    // Analyze node key.
    struct analyze_node_key_t
        : public compare_operators_t<analyze_node_key_t, __analyze_node_key_underlying_t>
    {
        typedef __analyze_node_key_underlying_t __underlying_t;
        typedef analyze_node_type_t             __node_type_t;
        typedef analyze_node_value_t            __node_value_t;

        // Constructor.
        analyze_node_key_t() = default;

        // Constructor.
        constexpr analyze_node_key_t(__node_type_t type, __node_value_t value = (__node_value_t)0)
            : value(value), type(type), __reserved(0) { }

        __node_value_t   value  : sizeof(__node_value_t) * 8;
        __node_type_t    type   : sizeof(__node_type_t)  * 8;

        #define __RESERVED_INT_SIZE                                                     \
            (sizeof(__underlying_t) - sizeof(__node_value_t) - sizeof(__node_type_t))

        __underlying_t __reserved  : __RESERVED_INT_SIZE * 8;

        #undef __RESERVED_INT_SIZE

        // Returns underlying value.
        operator __underlying_t() const _NE { return *(__underlying_t *)this; }

        // Converts to a string.
        explicit operator string_t() const
        {
            return sprintf(_T("%1%:%2%"), _title(type), value);
        }
    };

    // Writes a key to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const analyze_node_key_t & key)
    {
        return stream << ((string_t)key).c_str();
    }

    constexpr analyze_node_key_t analyze_empty_node_key(analyze_node_type_t::empty);
    constexpr analyze_node_key_t analyze_end_node_key(analyze_node_type_t::end);
    constexpr analyze_node_key_t analyze_empty_token(analyze_node_type_t::token, empty_token_value);

    ////////// ////////// ////////// ////////// //////////

    // Analyze element types.
    X_ENUM(analyze_element_type_t)

        empty = __default__,

        // A token
        token,

        // A ast node.
        ast_node,

        // Readings that disagree (docs/common-lexer.md, L2): the lanes follow it as elements.
        fork,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    struct analyze_fork_t;

    // Analyzer element.
    struct analyze_element_t
    {
        // Constructor.
        analyze_element_t() : type(analyze_element_type_t::empty), tag(0), token(nullptr) { }

        // Constructor.
        analyze_element_t(const analyze_element_t &) = default;

        // Constructor with type and index.
        analyze_element_t(analyze_element_type_t type, token_index_t index = 0)
            : type(type), tag(index)
        { }

        // Constructor with token and index.
        analyze_element_t(token_t * token, token_index_t index = 0)
            : type(analyze_element_type_t::token)
            , token(token), tag(index)
        { }

        // Constructor with ast node and index.
        analyze_element_t(ast_node_t * ast_node, token_index_t index = 0)
            : type(analyze_element_type_t::ast_node)
            , ast_node(ast_node), tag(index)
        { }

        analyze_element_type_t type;                    // Element type.
        token_tag_t tag;                                // Element tag.
        const analyze_node_t * matched_node = nullptr;  // Matched node.

        union
        {
            token_t * token;
            ast_node_t * ast_node;
            analyze_fork_t * fork;
        };

        // Returns whether two elements are equals.
        bool operator == (const analyze_element_t & other) const;

        // Returns whether two elements are node equals.
        bool operator != (const analyze_element_t & other) const;

        // Returns whether it is empty.
        bool is_empty() const { return type == analyze_element_type_t::empty; }

        // Returns code unit.
        const code_unit_t * code_unit() const;

        // Returns code element.
        code_element_t * code_element() const;

        // Converts to a string.
        operator string_t() const;

        // Converts to code_unit_t *.
        operator const code_unit_t * () const { return code_unit(); }

        // Converts to code_element_t *.
        operator code_element_t * () const { return code_element(); }

        static const analyze_element_t empty;
    };

    ////////// ////////// ////////// ////////// //////////

    // Language service types.
    X_ENUM(lang_service_type_t)

        // A service for read tokens.
        token_read,

        // A service for getting token properties.
        token_property,

        // A service for operator properties.
        operator_property,

        // A service for building expression.
        expression_build,

        // A service for analyzing statement.
        statement_analyze,

        // A service for building ast.
        ast_build,

        // A service for analyze tree.
        analyze,

        // A service for finding the markers of the code of another language that is embedded in the
        // code of the language: <%lq from x in xs select x %> .
        marker,

        // A service for translating the code of the language to the tokens of the language that has it (a language that is written
        // in April gives C# text).
        translate,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // Interfaces for language service.
    X_INTERFACE lang_service_t
    {
        // Returns service type.
        virtual lang_service_type_t get_service_type() = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for language service with service type.
    template<lang_service_type_t _service_type>
    X_INTERFACE tlang_service_t : public lang_service_t
    {
        virtual lang_service_type_t get_service_type() override
        {
            return _service_type;
        }

        static const lang_service_type_t service_type;
    };

    template<lang_service_type_t _service_type>
    const lang_service_type_t tlang_service_t<_service_type>::service_type = _service_type;

    ////////// ////////// ////////// ////////// //////////

    // Context for reading token.
    class token_reader_context_t
    {
    public:

        // Constructor.
        token_reader_context_t(compile_context_t & context)
            : compile_context(context), __heap(_T("token_reader_context"))
        { }

        // Compile context.
        compile_context_t & compile_context;

        // Creates a new object.
        template<typename t, typename ... args_t>
        t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(&__heap, std::forward<args_t>(args) ...);
        }

        // The memory of the objects (it is freed with the context).
        memory_t * memory() { return &__heap; }

    private:
        al::xheap_t __heap;
    };

    // The tokens of a code that a probe reads at a place, one after the other. The readings of a place that disagree (the alternatives that the
    // probe gives) are a fork token (docs/common-lexer.md, L2).
    token_enumerator_t * new_probe_enumerator(token_reader_context_t & context, token_probe_t * probe,
                                              const char_t * code, size_t length, const code_file_t * file);

    //-------- ---------- ---------- ---------- ----------

    // Interface for read token service.
    X_INTERFACE lang_token_read_service_t
        : public tlang_service_t<lang_service_type_t::token_read>
    {
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface for the service that finds the markers of the code that is embedded in the code of
    // a language (<%lq ... %>): the language knows what is not code (comments, strings, ...).
    X_INTERFACE lang_marker_service_t : public tlang_service_t<lang_service_type_t::marker>
    {
        // Finds the first marker of the markers that is in the code of the language, from the
        // start. Returns false if there is no one.
        virtual bool find_marker(const char_t * code, size_t length, size_t start,
                const char_t * const * markers, size_t marker_count,
                size_t & position, size_t & marker_index) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface for read token property.
    X_INTERFACE lang_token_property_service_t
        : public tlang_service_t<lang_service_type_t::token_property>
    {
        virtual const token_property_t * get_token_property(token_value_t value) = 0;

        virtual const string_t get_token_string(token_value_t value) = 0;

        // Whether the token is a kind of words (a name, a constant), not a word that is written as it is (a keyword, a sign).
        virtual bool is_token_kind(token_value_t value) { return false; }

        virtual const string_t get_branch_string(analyze_node_value_t value) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Where an operator is in the code: the whole expression of the operator and its operands, when the analyzer of the expressions is asked for them
    // (the entries of a file, docs/merged-languages-phase5.md).
    struct analyze_operator_site_t
    {
        token_t *       token = nullptr;                    // The token of the operator.
        const char_t *  begin = nullptr;                    // The code of the expression: from the first token to the end of the last one.
        const char_t *  end = nullptr;
        size_t          operand_count = 0;                  // The operands, in the order of the code: one or two.
        const char_t *  operand_begin[2] = { nullptr, nullptr };
        const char_t *  operand_end[2] = { nullptr, nullptr };
    };

    // Interface for read operator property.
    X_INTERFACE lang_operator_property_service_t
        : public tlang_service_t<lang_service_type_t::operator_property>
    {
        virtual const operator_property_t * get_operator_property(token_value_t token_value) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    class analyzer_element_reader_t;
    class ast_context_t;

    typedef svector_t<analyze_node_key_t> analyze_node_keys_t;

    // The result of detect missing elements.
    struct detect_missing_element_result
    {
        detect_missing_element_result(analyze_element_t element, const string_t & title)
            : missing_element(element), title(title)
        { }

        detect_missing_element_result(ast_node_t * node, const string_t & title)
            : missing_element(node), title(title)
        { }

        detect_missing_element_result(token_t * token, const string_t & title)
            : missing_element(token), title(title)
        { }

        analyze_element_t   missing_element;
        string_t            title;

        bool is_empty() const { return missing_element.is_empty(); }

        static const detect_missing_element_result empty;
    };

    // Interface for analyze tree.
    X_INTERFACE lang_analyze_service_t
        : public tlang_service_t<lang_service_type_t::analyze>
    {
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Arguments for building expression.
    class lang_expression_build_args_t
    {
    public:

        // Constructor.
        lang_expression_build_args_t(token_t * token, const operator_property_t * property,
            expression_t ** expressions, size_t count)
            : token(token), expressions(expressions), count(count), property(property)
        { }

        // Expressions
        expression_t ** expressions;

        // Expression count.
        size_t count;

        // Operator property.
        const operator_property_t * property;

        // Tokens.
        token_t * token;
    };

    //-------- ---------- ---------- ---------- ----------

    template<typename _expression_t> class system_expression_t;

    // Context for building an expression.
    class lang_expression_build_context_t
    {
    public:

        // Constructor.
        lang_expression_build_context_t(memory_t * memory)
            : memory(memory)
        { }

        memory_t * const memory;

        // Creates an expression.
        template<typename exp_t, typename ... args_t>
        exp_t * create_expression(args_t ... args)
        {
            return memory_t::new_obj<exp_t>(memory, std::forward<args_t>(args) ...);
        }

        // Creates an system expression.
        template<typename exp_t, typename ... args_t>
        exp_t * create_system_expression(args_t ... args)
        {
            typedef system_expression_t<exp_t> sys_exp_t;
            return create_expression<sys_exp_t>(std::forward<args_t>(args) ...);
        }

        // Creates a default expression.
        virtual expression_t * create_default_expression(
                                        const lang_expression_build_args_t & args) = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // A pattern that a language wrote (what follows `is`, or the label of a `case`): x is not null, x is > 5 and < 10, case { Size: > 3 }:. It is not
    // compiled: the expression that is the test of a pattern about a value is made of the expressions of the system (lower), and they take its place.
    class pattern_expression_t : public expressions_t
    {
        typedef expressions_t __super_t;

    public:
        using __super_t::__super_t;

        // Makes the expression of `object is <this pattern>`: the test of the pattern about the object. `token` is the token that has the pattern
        // (`is`, `case`).
        virtual expression_t * lower(lang_expression_build_context_t & ctx, expression_t * object, token_t * token) = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // An expression that a language writes before the type of a value is known: what it does depends on the type (`(a, b)` of a positional
    // pattern is `value.Item1`, `value.Item2` for a tuple, and `value.Deconstruct(out a, out b)` for a type that has the method). Its first
    // expression is the value. The walker walks it, then asks `resolve` for the expression that is made for its type, appends it (it is the last
    // expression: the value and the type of this one are those of it) and walks it. Only the last one is compiled.
    class late_expression_t : public expressions_t
    {
        typedef expressions_t __super_t;

    public:
        using __super_t::__super_t;

        // Makes the expression for the type of the value, or null when the type is not accepted (an error is told).
        virtual expression_t * resolve(lang_expression_build_context_t & ctx, type_t * value_type) = 0;

        // Whether it was resolved.
        bool resolved = false;

        // `resolve` returns null and sets it when the type is a tuple of this count of items, and the expression wants another count.
        int wrong_count = -1;
        int wanted_count = 0;

        // Compiles the last expression.
        virtual void compile(expression_compile_context_t & ctx, xil_pool_t & pool,
                                            const expression_compile_environment_t & env) override;

        virtual cvalue_t execute() override { return cvalue_t::nan; }
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for building expression.
    X_INTERFACE lang_expression_build_service_t
        : public tlang_service_t<lang_service_type_t::expression_build>
    {
        virtual const expression_box_property_t * get_expression_box_property(
                                                                token_value_t value) = 0;

        virtual expression_t * build_expression(lang_expression_build_context_t & ctx,
                                            const lang_expression_build_args_t & args) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface for statement analyze service.
    X_INTERFACE lang_statement_analyze_service_t
        : public tlang_service_t<lang_service_type_t::statement_analyze>
    {
        // Returns analyze pattern.
        virtual const string_t get_analyze_pattern(global_context_t & context) = 0;

        // Returns node value of specified name.
        virtual analyze_node_value_t get_node_value(global_context_t & context,
                         const string_t & name, analyze_node_type_t node_type) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    struct analyze_element_t;

    X_INTERFACE ast_build_elements_t
    {
        // Read next element.
        virtual analyze_element_t * next() = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Arguments for building ast.
    class lang_ast_build_args_t
    {
        typedef ast_build_elements_t __elements_t;

    public:

        // Constructor.
        lang_ast_build_args_t(analyze_node_value_t node_value, __elements_t & elements)
            : node_value(node_value), elements(elements)
        { }

        const analyze_node_value_t node_value;      // Node value
        __elements_t & elements;                    // Elements.
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for build ast.
    X_INTERFACE lang_ast_build_service_t
        : public tlang_service_t<lang_service_type_t::ast_build>
    {
        // Builds ast with specified arguments.
        virtual ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args) = 0;

        // How the names of the nodes that a language made are compared: 0 when the node says nothing (it takes it from the node that has it: the nodes of
        // the common rules), 1 with the case, 2 without it. `rank` is the order of the language in the patterns (analyze_node_t::language_rank).
        virtual int get_case_mode_of_rank(uint8_t rank) { return 0; }

        // Whether the names of some language of the code are compared without the case.
        virtual bool has_languages_without_case() { return false; }
    };

    //-------- ---------- ---------- ---------- ----------

    // The error of a translation: the message, and the place in the code of the block (the line and the column from 1, 0 when it is not known).
    struct lang_translate_error_t
    {
        string_t    message;
        int         line = 0;
        int         column = 0;

        // 0 an error, 1 a warning, 2 an information (only the items of `others` have the other levels).
        int         level = 0;

        // The other messages that were told with it: the other errors (a translation of a whole file tells all its errors), the warnings and the
        // informations. They are there also when the translation is done.
        std::vector<lang_translate_error_t> others;
    };

    // What the analyzer tells about the block that is translated: how it is written in the host code (0: <%name code %>, 1: ``name code,
    // 2: the code of a whole file), the word that tells the language there, and the name of the assembly (empty when it is not known).
    struct lang_translate_info_t
    {
        int         form = 0;
        string_t    name;
        string_t    assembly;
    };

    // Interface for the service of a language that does not make ast nodes of the language that has its code, it gives text (the
    // language that is written in April: its code is translated to C# text). The text is read with the lexer of the language of the code that
    // has the block, and its tokens take the place of the block.
    X_INTERFACE lang_translate_service_t
        : public tlang_service_t<lang_service_type_t::translate>
    {
        // Builds the ast node of the root of the code of the block (all that the pattern has is its elements).
        virtual ast_node_t * build_root(ast_context_t & context, lang_ast_build_args_t & args) = 0;

        // Translates the ast node that the analyzer built from the code of the block to the text of an expression: false when it cannot (the
        // error tells).
        virtual bool translate(ast_node_t * root, const code_unit_t & block, const lang_translate_info_t & info, string_t & text,
                                                        lang_translate_error_t & error) = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Where a language puts what one of its tokens means in a simple expression (docs/language-independence.md, step 6): the tokens of the common vocabulary
    // that replace the token (the -> of c is `.Value.`).
    class common_expression_sink_t
    {
    public:
        // Adds a token of the common vocabulary (its value is one of the tokens of common_token_value_t) that has the text and the place of `place`.
        virtual void append_token(token_value_t value, const token_t * place) = 0;

        // Adds a name, with a token of the common vocabulary (`name`) that has the text and the place of `place`.
        virtual void append_name(const string_t & name, token_value_t value, const token_t * place) = 0;
    };

    // The parameters of a language in a file: `using language x(key: value, ...);`. The keys and the values are words that the languages agree on (the
    // vocabulary of the parameters is not of a language: a language knows its keys, not the languages that give the values by default).
    typedef std::map<string_t, string_t> lang_params_t;

    // A parameter that a language accepts: its key, the values that it can have, and the value that it has when nobody says it.
    struct lang_param_decl_t
    {
        string_t                key;
        std::vector<string_t>   values;
        string_t                default_value;
    };

    // The text of a pattern that has parameters (docs/lang-params.md): `${key}` is the value of the parameter, and the lines `%if key == value`,
    // `%if key != value`, `%else` and `%end` keep the lines of one branch (the lines of the others are blank, so the lines of the errors are the lines
    // of the text). The result has no directives: it is the final text. False when the text is not right (the message is in `error`). A language that
    // wants another way to write its text does not use it.
    bool expand_pattern_text(const string_t & text, const lang_params_t & params, string_t & result, string_t & error);

    // Reads the parameters that a language is given where it is used (`using language x(key: value, ...)`, `<%x(key: value) ... %>`, `x(key: value)):
    // `text` starts at the `(` (the parameters are against the name: a space before it makes it other code). The result is the count of the chars
    // that were read (up to the `)`), 0 when the text does not start with `(`, and -1 when the parameters are not right (the message is in `error`).
    // A value is a word, or a text in quotes.
    int parse_lang_params(const char_t * text, size_t length, lang_params_t & params, string_t & error);

    // The base of the services of a language: all the service interfaces, and the parts that do not depend on
    // the language. A language says what it has: the reading of tokens, the properties, the patterns, the ast.
    class lang_service_base_t
        : public object_t
        , public lang_token_property_service_t
        , public lang_operator_property_service_t
        , public lang_expression_build_service_t
        , public lang_token_read_service_t
        , public lang_statement_analyze_service_t
        , public lang_ast_build_service_t
        , public lang_analyze_service_t
        , public lang_marker_service_t
    {
    public:

        // Detects missing element when compile format error: nothing by default.
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) override
        {
            return detect_missing_element_result::empty;
        }

        // Finds the first marker that is in the code of the language: what the language says is not
        // code (skip_non_code) is skipped.
        virtual bool find_marker(const char_t * code, size_t length, size_t start,
                const char_t * const * markers, size_t marker_count,
                size_t & position, size_t & marker_index) override;

        // Merging: a file can say `using language x;` for many languages, their patterns are the patterns of the file and the code has the
        // syntax of all of them. Makes the service of the language over `base` (the service of the languages that are before it in the file,
        // the first is cs), `lang_id` is the id of the language: nullptr when the language cannot be merged.
        virtual lang_service_base_t * create_merged_service(global_context_t & context, lang_service_base_t * base, lang_id_t lang_id)
        {
            return nullptr;
        }

        // Merging: whether the language reads the tokens in a way of its own (cs, c, a language of April that has a lexicon): its reader is one
        // of those that read the code of a file (docs/common-lexer.md). A language that is `base csharp` has no one: its tokens are those of cs.
        virtual bool has_own_lexer() { return false; }

        // Merging: the value of a token of the common vocabulary (the name, the punctuation: a kind of common_token_value_t) as the reader of the language
        // reads it. A language that reads through the reader of the languages before it (the contextual words of lq, the symbols of ranges) names the tokens
        // that the reader gives as the reader gives them: cs reads them as the kinds, a language that reads them in its range (vb) gives its values.
        virtual token_value_t read_common_token(token_value_t kind) { return kind; }

        // Merging: what the language tells about a token of it that the grammar took, where the characters could be read as the token `other` of another language
        // too (the `=` of vb, a comparison, where cs reads an assignment): a text that is a warning at the token, empty when there is nothing to say. Only the
        // language that has the chosen token is asked.
        virtual string_t get_ambiguous_token_note(token_value_t chosen, token_value_t other) { return string_t(); }

        // Merging: the reader of the language as a member of a file (the readers of the members read the code at the same places): the default is the reader
        // of the language, as it is in a block.
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context) { return create_token_reader(context); }

        // The same, for a member of a file (or a block) that has parameters (the final ones, each key that the language declares has a value): the service
        // of the language is one for all the files, the reader is the one that depends on the parameters (the case of the words).
        virtual token_reader_t * create_member_token_reader(token_reader_context_t & context, const lang_params_t & params)
        {
            return create_member_token_reader(context);
        }

        // Merging: adds the patterns of the language to the patterns of the file (those of the languages that are before it).
        virtual void merge_analyze_pattern(global_context_t & context, string_t & pattern) { }

        // Merging: the parameters that the language accepts (`using language x(key: value);`): the others are an error in the file.
        virtual void declare_params(std::vector<lang_param_decl_t> & decls) { }

        // Merging: whether the language is a main language (cs, vb): the language that a file is written in (its extension says it), that has the
        // classes and the methods. A main language takes no parameters: it gives the values that the languages written in it have by default.
        virtual bool is_main_language() { return false; }

        // Merging: the namespaces that the files of the language use without writing them (the functions of vb: Len, Mid ...), as `using static` names.
        virtual void publish_default_usings(std::vector<string_t> & usings) { }

        // Merging: whether a file of the language says the languages it uses as `Imports Language x` (else, as `using language x;`).
        virtual bool says_languages_with_imports() { return false; }

        // Merging: whether the names of the language are compared without the case, with the final value of its parameters. A language that has the
        // parameter `case` says it with it; a language that has no case (vb) says it itself.
        virtual bool ignores_case(const lang_params_t & params)
        {
            std::vector<lang_param_decl_t> decls;
            declare_params(decls);

            for (const lang_param_decl_t & decl : decls)
            {
                if (decl.key == _T("case"))
                {
                    auto it = params.find(decl.key);
                    return it != params.end() && it->second == _T("insensitive");
                }
            }

            return false;
        }

        // Merging: the values that a main language gives to the parameters of the languages that are written in it (the environment of the code: a key
        // that a small language declares and nobody tells takes the value from here). Only a main language says them.
        virtual void publish_default_params(lang_params_t & defaults) { }

        // Merging: the language that was made for a file (or a block) is given the final value of its parameters (each key that it declares has one).
        // A language whose reading depends on them (the case of its words) keeps what it needs.
        virtual void apply_params(const lang_params_t & params) { }

        // Merging: adds the patterns of the language with its parameters (all the keys that it declares have a value). The text that it adds is final.
        // The default is the one without parameters.
        virtual void merge_analyze_pattern_with_params(global_context_t & context, string_t & pattern, const lang_params_t & params)
        {
            merge_analyze_pattern(context, pattern);
        }

        // Block: adds the patterns of the language as the language of a block (<%x ... %>, `x): its rules in a segment of its own, and its root (the
        // root of the block is the root of the patterns). The other languages of the block are the ones of the code that has it, after this one. True
        // when the language has such a form; false (the default) when it has not: the block is then read with the patterns that get_analyze_pattern gives.
        virtual bool merge_block_analyze_pattern(global_context_t & context, string_t & pattern) { return false; }

        // Block: whether the language reads its code in a block in two forms, as a statement (`<%x ... %>`, form 0) and as an expression (`` `x ... ``, form 1):
        // the two blocks are two languages, each one with the root of its form.
        virtual bool block_has_forms() { return false; }

        // Block: the same as merge_block_analyze_pattern, for a form (the default is the one that has no forms).
        virtual bool merge_block_analyze_pattern_for_form(global_context_t & context, string_t & pattern, int form)
        {
            return merge_block_analyze_pattern(context, pattern);
        }

        // Merging: adds the patterns that every file has, april's (the first segment, before the languages of the file). The lowest service of the file (cs)
        // gives them: the services over it pass the call down.
        virtual void merge_head_pattern(global_context_t & context, string_t & pattern) { }

        // The semantic of the public rule $accessor: a language that adds a mark to the links of a chain (c: ->) says what the mark means in the simple
        // expression, by the tokens that it puts in the sink in place of it. True when the token is a mark of the language (and was taken).
        virtual bool expand_accessor(ast_context_t & context, token_t * token, common_expression_sink_t & sink)
        {
            return false;
        }

        // Merging: the code of an operator that the language has (`name binary "*" = "**" ;` in its lexicon) is an entry of the language in the file: the
        // node that it gets (the tree of the code: the operator and its operands), with the language and the kind of the entry. Null when the operator is
        // not one of the language.
        virtual ast_node_t * build_operator_entry(ast_context_t & context, const analyze_operator_site_t & site, lang_id_t & lang, string_t & kind)
        {
            return nullptr;
        }

    protected:

        // Returns the position after the comment, the string, ... that starts at the position of the
        // code, the position itself if there is no one: nothing is skipped by default.
        virtual size_t skip_non_code(const char_t * code, size_t length, size_t position)
        {
            return position;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // The services of a language that is made of another one: all that it does not say itself is what the
    // services of the other language do (lq and c are cs with other patterns, nodes and tokens).
    class lang_service_extension_t : public lang_service_base_t
    {
    public:
        lang_service_extension_t(lang_service_base_t * base) : __base(base) { _A(base != nullptr); }

        // Merging: the entry of an operator of one of the languages.
        virtual ast_node_t * build_operator_entry(ast_context_t & context, const analyze_operator_site_t & site, lang_id_t & lang, string_t & kind) override
        {
            return __base->build_operator_entry(context, site, lang, kind);
        }

        // Merging: the patterns that every file has.
        virtual void merge_head_pattern(global_context_t & context, string_t & pattern) override
        {
            __base->merge_head_pattern(context, pattern);
        }

        // The marks of the accessors of the languages.
        virtual bool expand_accessor(ast_context_t & context, token_t * token, common_expression_sink_t & sink) override
        {
            return __base->expand_accessor(context, token, sink);
        }

        // lang_token_read_service_t
        virtual token_reader_t * create_token_reader(token_reader_context_t & context) override
        {
            return __base->create_token_reader(context);
        }

        virtual token_value_t read_common_token(token_value_t kind) override
        {
            return __base->read_common_token(kind);
        }

        virtual string_t get_ambiguous_token_note(token_value_t chosen, token_value_t other) override
        {
            return __base->get_ambiguous_token_note(chosen, other);
        }

        // lang_token_property_service_t
        virtual const token_property_t * get_token_property(token_value_t value) override
        {
            return __base->get_token_property(value);
        }

        virtual const string_t get_token_string(token_value_t value) override
        {
            return __base->get_token_string(value);
        }

        virtual bool is_token_kind(token_value_t value) override
        {
            return __base->is_token_kind(value);
        }

        virtual const string_t get_branch_string(analyze_node_value_t value) override
        {
            return __base->get_branch_string(value);
        }

        // lang_operator_property_service_t
        virtual const operator_property_t * get_operator_property(token_value_t value) override
        {
            return __base->get_operator_property(value);
        }

        // lang_expression_build_service_t
        virtual const expression_box_property_t * get_expression_box_property(
                                                            token_value_t value) override
        {
            return __base->get_expression_box_property(value);
        }

        virtual expression_t * build_expression(lang_expression_build_context_t & ctx,
                                    const lang_expression_build_args_t & args) override
        {
            return __base->build_expression(ctx, args);
        }

        // lang_statement_analyze_service_t
        virtual const string_t get_analyze_pattern(global_context_t & context) override
        {
            return __base->get_analyze_pattern(context);
        }

        virtual analyze_node_value_t get_node_value(global_context_t & context,
                        const string_t & name, analyze_node_type_t node_type) override
        {
            return __base->get_node_value(context, name, node_type);
        }

        // lang_ast_build_service_t
        virtual ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args) override
        {
            return __base->build_ast(context, args);
        }

        virtual int get_case_mode_of_rank(uint8_t rank) override { return __base->get_case_mode_of_rank(rank); }

        virtual bool has_languages_without_case() override { return __base->has_languages_without_case(); }

        // lang_analyze_service_t
        virtual detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu) override
        {
            return __base->detect_missing_element(ast_context, reader, possible_keys, cu);
        }

        // lang_marker_service_t
        virtual bool find_marker(const char_t * code, size_t length, size_t start,
                const char_t * const * markers, size_t marker_count,
                size_t & position, size_t & marker_index) override
        {
            return __base->find_marker(code, length, start, markers, marker_count, position, marker_index);
        }

    private:
        lang_service_base_t * __base;
    };

    ////////// ////////// ////////// ////////// //////////

    // Language information.
    struct lang_info_t
    {
        string_t    name;
        string_t    simple_name;
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for language.
    X_INTERFACE lang_t
    {
        // Returns specified service.
        virtual lang_service_t * get_service(lang_service_type_t service_type) = 0;

        // Returns language id.
        virtual lang_id_t get_id() = 0;

        // Returns language information.
        virtual const lang_info_t * get_info() = 0;

        // Returns whether a number or a pointer is a condition (if (n), while (p), n ? a : b): the language c says yes, the others want a Boolean.
        virtual bool integer_conditions() { return false; }

        // Returns whether the statements of a case of a switch go on in the next case when they do not end it (the fall through of c).
        virtual bool switch_fall_through() { return false; }
    };

    ////////// ////////// ////////// ////////// //////////

    struct lang_create_args_t;

    // The base of a language: its id, its information, and the service that it gives for each type of service (one
    // object that has all of them).
    class lang_base_t : public object_t, public lang_t
    {
    public:
        lang_base_t(lang_id_t lang_id, const char_t * name, const char_t * simple_name)
            : __lang_id(lang_id), __lang_info({ name, simple_name })
        { }

        // Returns specified service.
        virtual lang_service_t * get_service(lang_service_type_t service_type) override;

        // Returns language id.
        virtual lang_id_t get_id() override { return __lang_id; }

        // Returns language information.
        virtual const lang_info_t * get_info() override { return &__lang_info; }

        // Returns the service of the language (the one object that has all the services).
        lang_service_base_t * get_base_service() const { return __service; }

    protected:

        // Sets the service of the language.
        void set_service(lang_service_base_t * service) { __service = service; }

        // Creates an object that lives as long as the language.
        template<typename t, typename ... args_t>
        t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(&__pool, std::forward<args_t>(args) ...);
        }

        // Creates the service of the common vocabulary (common_service.h): the one that a language of its own tokens and rules is made over.
        lang_service_base_t * new_common_service();

        // Creates the service of the base language (cs) that a language of April wraps; it lives as long as the language.
        lang_service_base_t * new_base_service(const lang_create_args_t & args);

    private:
        lang_id_t               __lang_id;
        lang_info_t             __lang_info;
        pool_t                  __pool;
        lang_service_base_t *   __service = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    struct lang_create_args_t;

    // What the factory tells of a language that is registered (the editors list them).
    struct lang_catalog_item_t
    {
        lang_id_t               id = unknown_lang_id;
        string_t                name;           // The name that it was registered with.
        std::vector<string_t>   aliases;        // The other names that are not full names.
        std::vector<string_t>   full_names;     // The full names (the namespace and the name of the class, with and without System.).
        bool                    from_assembly = false;      // A language that a library gives (written in April).
        bool                    mergeable = true;           // It can be a member of the languages of a file (a library language that has no entries is a block of its own only).
    };

    // Interface for language factory.
    X_INTERFACE lang_factory_t
    {
        // The languages that are registered, and the names of the packages of languages.
        virtual std::vector<lang_catalog_item_t> get_lang_catalog() { return std::vector<lang_catalog_item_t>(); }
        virtual std::vector<string_t> get_lang_package_names() { return std::vector<string_t>(); }

        // Returns language id of specified name.
        virtual lang_id_t get_lang_id(const string_t & name) = 0;

        // Returns language name of specified id.
        virtual const string_t get_lang_name(lang_id_t lang_id) = 0;

        // Returns the names of a language that are not its full name (the name, the aliases): `using lang xx = Full.Name;` takes them
        // from the file.
        virtual std::vector<string_t> get_lang_short_names(lang_id_t lang_id) { return std::vector<string_t>(); }

        // Creates a language with specified arguments.
        virtual lang_t * create_lang(memory_t * memory, const lang_create_args_t & args) = 0;

        // Gives an id and a name to the language of a file that has many languages (`using language`): it is made by the global context
        // (merged_lang_t), the factory does not create it. unknown_lang_id when the factory has no such languages.
        virtual lang_id_t register_merged_lang(const string_t & name) { return unknown_lang_id; }

        // The members of a package of languages: a name that `using language` takes for the languages of its members (`using language modern;`).
        // A member is the full name of a language, or the name of another package. Null when the name is not a package.
        virtual const std::vector<string_t> * get_lang_package(const string_t & name) { return nullptr; }
    };

    ////////// ////////// ////////// ////////// //////////

    // Lanaguage cache.
    template<typename _key_t, typename _value_t, int _global_cache_key>
    class lang_cache_t : public object_t, public no_copy_ctor_t
                       , public kv_object_t<_key_t, _value_t>
    {
    public:
        typedef _key_t      key_t;
        typedef _value_t    value_t;

        lang_cache_t() = default;

        // Gets value by specified key, auto creates it with specified creator.
        value_t get(const key_t & key, std::function<value_t ()> load_func)
        {
            return al::map_get(__cache, key, load_func);    // TODO: thread safe
        }

        // Returns value by specified key.
        virtual value_t get(const key_t & key) override
        {
            auto it = __cache.find(key);
            if (it != __cache.end())
                return it->second;

            return _D(value_t);
        }

        // Sets value with specified key and value.
        virtual void set(const key_t & key, value_t & value) override
        {
            __cache[key] = value;
        }

        static const int __cache_key__ = _global_cache_key;

        X_TO_STRING_IMPL(_T("lang_cache_t"))

    private:
        std::map<_key_t, _value_t> __cache;
    };

    ////////// ////////// ////////// ////////// //////////

    // Global cache keys.
    enum __global_cache_key_t
    {
        __global_cache_key_mname,
        __global_cache_key_generic_type,
        __global_cache_key_array_type,
        __global_cache_key_generic_method,
        __global_cache_key_assembly_reference,
    };

    // Global generic type cache.
    typedef lang_cache_t<sid_t, const mname_t *, __global_cache_key_mname> mname_cache_t;
    typedef lang_cache_t<
        generic_type_cache_key_t, generic_type_t *, __global_cache_key_generic_type
    > generic_type_cache_t;

    // Global array type cache.
    typedef lang_cache_t<
        array_type_cache_key_t, array_type_t *, __global_cache_key_array_type
    > array_type_cache_t;

    // Global generic method cache.
    typedef lang_cache_t<
        generic_method_cache_key_t, generic_method_t *, __global_cache_key_generic_method
    > generic_method_cache_t;

    // Global assembly reference cache.
    typedef lang_cache_t<
        assembly_reference_cache_key_t, assembly_reference_t *,
        __global_cache_key_assembly_reference
    > assembly_reference_cache_t;

    ////////// ////////// ////////// ////////// //////////

    class analyzer_t;
    class global_context_t;

    // The analyzers of the languages. The tree of an analyzer grows while it analyzes (the nodes of the paths are made when a code goes through them
    // first), so an analyzer is used by one thread at a time: a thread takes one (a free one, or a new one if all are in use), and gives it back
    // when it has done the code of a file. The analyzers that were used are kept for the next files: they have the paths that were made.
    class analyzer_pool_t : public object_t, public no_copy_ctor_t
    {
    public:
        ~analyzer_pool_t();

        // Takes an analyzer of a language.
        analyzer_t * acquire(global_context_t & global_context, lang_id_t lang_id);

        // Gives an analyzer back.
        void release(lang_id_t lang_id, analyzer_t * analyzer);

        X_TO_STRING_IMPL(_T("analyzer_pool_t"))

    private:
        std::mutex                                      __mutex;
        std::map<lang_id_t, std::vector<analyzer_t *>>  __idle;
        std::map<lang_id_t, string_t>                   __patterns;     // The patterns of the languages (they are the same for all the analyzers).
        std::vector<analyzer_t *>                       __all;
    };

    // The names of the languages that a file chooses with `using lang xx = Full.Name;`: the names of the language that the directive gives are
    // `xx` only (the full name stays), and the other names of it (its name, its aliases) are not names of it in the file.
    struct lang_scope_t
    {
        std::map<string_t, lang_id_t>   aliases;        // The names that the directives give.
        std::set<string_t>              hidden;         // The names that the file does not use any more.
    };

    // Global context.
    class global_context_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructor.
        global_context_t(lang_factory_t * lang_factory);

        // Returns language of specified id.
        lang_t * lang_of(lang_id_t lang_id);

        // Returns language id of specified name.
        lang_id_t lang_id_of(const string_t & lang_name);

        // Returns the id of the language of a file that has the languages (the first is cs, and the others are the ids of the languages
        // that the file says with `using language`, in the order of their priority: the one that is first wins when two of them match the same
        // code). The language is made of them the first time that it is asked for.
        lang_id_t merged_lang_id_of(const std::vector<lang_id_t> & members);

        // The same, with the parameters that the file gives to its languages (`using language x(key: value);`): `params` has one item for each member, or none.
        // A key that the language does not declare, or a value that it does not have, is an error (unknown_lang).
        lang_id_t merged_lang_id_of(const std::vector<lang_id_t> & members, const std::vector<lang_params_t> & params);

        // The parameters that the file gave to the members of a merged language (null when it has none).
        const std::vector<lang_params_t> * merged_params_of(lang_id_t lang_id);

        // Returns the members of a language that was made of many (null for a language of its own).
        const std::vector<lang_id_t> * merged_members_of(lang_id_t lang_id);

        // Returns the id of the language of a block of the language `block_lang` (<%x ... %>, `x) that is in the code of the language `host_lang`: the
        // language of the block is the first one of the languages (its rules and its root), and the languages of the host go after it, as the file has them.
        // A language that has no form of a block (merge_block_analyze_pattern) is its own language.
        // The parameters that the block says (`<%x(case: insensitive) ... %>`) are those of its language (an error when it has not the key, or the value).
        // The environment of the block is the one of its host, with what the language of the block takes (the code that the block has inside gets
        // those values for the keys that it does not say); see docs/lang-params.md.
        // `form` is how the block is written, 0 between `<%x` and `%>`, 1 after `` `x `` (it counts for the languages that have two forms: block_has_forms).
        lang_id_t block_lang_id_of(lang_id_t block_lang, lang_id_t host_lang, const lang_params_t & given = lang_params_t(), int form = 0);

        // The environment of a language: the values that the languages written in it have by default for the keys that they declare (what its main
        // language says, changed by the languages of the blocks that it is the code of).
        lang_params_t merged_env_of(lang_id_t lang_id);

        // The names of the languages that the names stand for: a name of a package is replaced by the names of its members (a member that is a package is replaced
        // in its place too), the first of the names that is repeated stays. A package of itself, or a member that is not a full name, is an error.
        std::vector<string_t> expand_lang_names(const std::vector<string_t> & names);

        // Sets the names of the languages that the file chooses (using lang).
        void set_lang_scope(const code_t * code, lang_scope_t && scope);

        // Returns the id of the language that a name has in the code of a file: the names that the file chose, then the names of all.
        lang_id_t lang_id_in(const code_t * code, const string_t & lang_name);

        // Returns memory management.
        memory_t * get_memory() { return &__heap; }

        // Creates a new object.
        template<typename t, typename ... args_t>
        t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(&__heap, std::forward<args_t>(args) ...);
        }

        // The analyzers of the languages.
        analyzer_pool_t analyzer_pool;

        // Lanaguage factory.
        lang_factory_t * const lang_factory;

        // Gets value by language id and key.
        // Auto creates if not exists.
        void * from_cache(lang_id_t lang_id, int32_t key, std::function<void *()> load_func)
        {
            al::concurrent_lock_t<std::recursive_mutex> lock(__cache_lock);
            return al::map_get(__cache, __cache_key_t(lang_id, key), load_func);
        }

        // Returns value by language id and key.
        template<typename t>
        t * from_cache(lang_id_t lang_id, std::function<void *()> load_func)
        {
            return (t *)from_cache(lang_id, (int32_t)t::__cache_key__, load_func);
        }

        // Returns value by language id.
        template<typename t>
        t * from_cache(lang_id_t lang_id = 0)
        {
            return from_cache<t>(lang_id, [this]() { return this->new_obj<t>(); });
        }

        // Returns value of key.
        template<
            typename cache_t, typename load_func_t,
            typename key_t   = typename cache_t::key_t,
            typename value_t = typename cache_t::value_t
        >
        value_t cache_of(const key_t & key, load_func_t load_func)
        {
            return from_cache<cache_t>().get(key, std::function<value_t ()>(load_func));
        }

        xpool_t xpool;

        X_TO_STRING_IMPL(_T("global_context_t"))

    private:
        std::map<lang_id_t, lang_t *> __lang_map;
        std::recursive_mutex __lang_lock;
        std::recursive_mutex __cache_lock;

        std::map<std::vector<lang_id_t>, lang_id_t> __merged_ids;       // The languages that are merged of languages.
        std::map<lang_id_t, std::vector<lang_id_t>> __merged_members;
        std::map<std::pair<std::vector<lang_id_t>, std::vector<string_t>>, lang_id_t> __merged_param_ids;     // The ones that have parameters.
        std::map<lang_id_t, std::vector<lang_params_t>> __merged_params;
        std::map<std::pair<std::vector<lang_id_t>, std::vector<string_t>>, lang_id_t> __block_ids;   // The languages of the blocks (the first member is the language of the block): the members, the parameters of each one, the environment.
        std::map<lang_id_t, lang_params_t> __block_envs;                // The environment of the languages of the blocks.
        std::map<lang_id_t, bool> __block_capable;                      // Whether a language has the form of a block.
        std::map<lang_id_t, int> __block_forms;                         // The form of the blocks of the languages that have two (block_has_forms).
        std::set<lang_id_t> __block_langs;                              // The languages of the blocks (they are merged languages too).
        std::recursive_mutex __merged_lock;

        std::map<const code_t *, lang_scope_t> __lang_scopes;
        std::mutex __lang_scope_lock;

        typedef std::tuple<lang_id_t, int32_t> __cache_key_t;
        std::map<__cache_key_t, void *> __cache;

        al::xheap_t __heap;
    };

    // An analyzer of a language that a thread has taken from the pool; it is given back when the lease ends.
    class analyzer_lease_t : public no_copy_ctor_t
    {
    public:
        analyzer_lease_t(global_context_t & global_context, lang_id_t lang_id)
            : __pool(global_context.analyzer_pool), __lang_id(lang_id)
            , __analyzer(global_context.analyzer_pool.acquire(global_context, lang_id))
        { }

        ~analyzer_lease_t() { __pool.release(__lang_id, __analyzer); }

        analyzer_t * get() const { return __analyzer; }
        analyzer_t * operator -> () const { return __analyzer; }

    private:
        analyzer_pool_t &   __pool;
        lang_id_t           __lang_id;
        analyzer_t *        __analyzer;
    };

    ////////// ////////// ////////// ////////// //////////

    typedef uint16_t compile_log_code_value_t;

    // Compile log codes. The codes are the numbers of the diagnostics (AP0001): the ranges are
    // told in docs/diagnostics.md, a code is never used for another message.
    X_ENUM_(compile_log_code_t, sizeof(compile_log_code_value_t))

        // ---- AP0001 - AP0009: syntax.

        // A syntax error that nothing tells more.
        syntax_error                = 1,

        // A token that cannot be there.
        unexpected_token            = 2,

        // An element that is missing.
        expected_element            = 3,

        // The code ends before a block, a statement or a call is complete.
        unexpected_end_of_file      = 4,

        // Two ways to match the code, nothing tells apart.
        ambiguous_syntax            = 5,

        // A token that cannot be there, and what is expected.
        unexpected_token_expected   = 6,

        // The code can be read in more ways that the grammar accepts: the order of the readings decided (a warning).
        ambiguous_reading           = 7,

        // The code is read by the rules of two languages of the file: the one that is first in the file is taken (a warning).
        ambiguous_language          = 8,

        // The code has the keyword of a language that the file does not say: `using language x;` makes it read.
        missing_using_language      = 9,

        // ---- AP0010 - AP0029: lexical.

        // A multiline comment has no end.
        unterminated_comment        = 10,

        // A string literal is wrong.
        string_literal_error        = 11,

        // A character literal is wrong.
        char_literal_error          = 12,

        // A numeric literal is wrong.
        numeric_literal_error       = 13,

        // A numeric literal does not fit its type.
        numeric_literal_overflow    = 14,

        // ---- AP0030 - AP0039: the code of an embedded language.

        // The language of an embedded code is not known.
        unknown_embedded_language   = 30,

        // The code of an embedded language is missing.
        embedded_code_missing       = 31,

        // The end flag of an embedded code is missing.
        embedded_end_missing        = 32,

        // A directive `using lang xx = Full.Name;` is wrong.
        using_lang_error            = 33,

        // The code of an embedded language cannot be translated: the language tells why.
        embedded_translate_error    = 34,
        dialect_error               = 35,

        // A language that translates the code of a block tells a warning or an information about it (the translation goes on).
        embedded_translate_info     = 1030,
        embedded_translate_warning  = 4030,

        // ---- AP0900 - AP0999: the compiler.

        // Writes assembly error.
        write_assembly_error        = 900,

        // No assembly name.
        no_assembly_name            = 901,

        // A method cannot be compiled: the compiler does not support what it has.
        method_compile_failed       = 902,

        // A file of the resources cannot be read.
        resource_file_unreadable    = 903,

        // A file of the translated documents cannot be read (a warning).
        doc_file_unreadable         = 4040,

        // A translated document is for a declaration that the code does not have: the id was changed or removed (a warning).
        doc_translation_unused      = 4041,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Compile logger.
    class compile_log_t : public object_t
    {
        typedef log_level_t __level_t;

    public:

        // Constructor.
        compile_log_t(lang_t * lang, code_element_t * element, __level_t level,
                            const string_t & name, int code, const string_t & message)
            : lang(lang), level(level), name(name), code(code), message(message), element(element)
        { }

        lang_t *        lang;           // Language.
        __level_t       level;          // Level
        string_t        name;           // Name
        int             code;           // Code
        string_t        message;        // Message
        code_element_t * element;       // Element

        X_TO_STRING_IMPL(_T("compile_log_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // Compile logger.
    class compile_logs_t : public object_t
    {
    public:

        // Appends a log.
        void append(const compile_log_t * log)
        {
            __logs.push_back(log);
        }

        // The first error that was told (null: none).
        const compile_log_t * first_error() const
        {
            for (const compile_log_t * log : __logs)
                if (log->level == log_level_t::error)
                    return log;

            return nullptr;
        }

        // The logs.
        const std::vector<const compile_log_t *> & all() const { return __logs; }

        // Appends the logs of others.
        void append(const compile_logs_t & other)
        {
            __logs.insert(__logs.end(), other.__logs.begin(), other.__logs.end());
        }

        X_TO_STRING_IMPL(_T("compile_logs_t"))

    private:
        std::vector<const compile_log_t *> __logs;
    };

    ////////// ////////// ////////// ////////// //////////

    class assembly_writer_t;

    // The place of a code unit as the user wrote it (the file and the line from 1); false when it has none.
    bool compile_place_of(const code_unit_t * cu, string_t & file, size_t & line);

    // Compile context.
    class compile_context_t : public object_t, public no_copy_ctor_t
    {
        typedef log_level_t                 __log_level_t;
        typedef compile_log_code_value_t    __log_code_t;

    public:

        // Constructor.
        compile_context_t(global_context_t & global_context, assembly_writer_t * writer)
            : global_context(global_context), __writer(writer), __heap(_T("compile_context"))
        { }

        // The context of the work on a file: its objects are in a heap of its own, its logs and its error count are its own (the work on many files is
        // done by many threads), until the parent merges it (merge_child): what it logs after that goes to the parent.
        struct child_tag_t { };

        compile_context_t(compile_context_t & parent, child_tag_t)
            : global_context(parent.global_context), __writer(parent.__writer), __heap(_T("compile_context.file"))
        { }

        // Makes a child of this context (the heap of this context has it).
        compile_context_t * new_child()
        {
            return new_obj<compile_context_t>(*this, child_tag_t());
        }

        // Merges a child: its logs follow those of this context, its errors are counted here, and the child goes on to log to this context.
        void merge_child(compile_context_t * child)
        {
            _A(child != nullptr && child->__merged_to == nullptr);

            logs.append(child->logs);
            __error_count += child->__error_count;
            __recovered_count += child->__recovered_count;
            __syntax_error_lines.insert(child->__syntax_error_lines.begin(), child->__syntax_error_lines.end());
            child->__merged_to = this;
        }

        // What this context logs from now on goes to the parent, and what it has logged until now is left out (a context whose analysis is thrown away, but whose
        // code goes on: the objects that it made log to it).
        void forward_to(compile_context_t * parent)
        {
            _A(parent != nullptr && __merged_to == nullptr);
            __merged_to = parent;
        }

        // The numbers for the names that the compiler makes (__foreach_item3): each file counts its own, the names are of the locals of a method.
        enum class serial_t { deconstruct, foreach, discard, using_, __count__ };

        int next_serial(serial_t kind)
        {
            return ++__serials[(size_t)kind];
        }

        // Creates a new object.
        template<typename obj_t, typename ... args_t>
        obj_t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<obj_t>(&__heap, std::forward<args_t>(args) ...);
        }

        // Returns memory management.
        memory_t * get_memory() { return &__heap; }

        global_context_t & global_context;
        compile_logs_t logs;

        // Logs error message.
        template<typename code_t>
        void log_error(lang_t * lang, code_element_t * element, code_t code,
                                                            const string_t & message)
        {
            log(lang, element, __log_level_t::error, _title(code), (int)code, message);
        }

        // Logs warning message.
        template<typename code_t>
        void log_warning(lang_t * lang, code_element_t * element, code_t code,
                                                            const string_t & message)
        {
            log(lang, element, __log_level_t::warning, _title(code), (int)code, message);
        }

        // Logs info message.
        template<typename code_t>
        void log_info(lang_t * lang, code_element_t * element, code_t code,
                                                            const string_t & message)
        {
            log(lang, element, __log_level_t::info, _title(code), (int)code, message);
        }

        // Log message.
        void log(lang_t * lang, code_element_t * element, __log_level_t level,
                    const string_t & name, int code, const string_t & message)
        {
            if (__merged_to != nullptr)
            {
                __merged_to->log(lang, element, level, name, code, message);
                return;
            }

            // The syntax errors are told, then the code is analyzed as it was repaired: what that code says that is wrong, on the lines that had a syntax error, is
            // the doing of the repair and is not told.
            if (level == __log_level_t::error && element != nullptr)
            {
                string_t file;
                size_t line = 0;
                if (compile_place_of(element->get_code_unit(), file, line))
                {
                    if (__after_syntax_errors)
                    {
                        if (__syntax_error_lines.count(std::make_pair(file, line)) > 0)
                            return;
                    }
                    else
                    {
                        __syntax_error_lines.insert(std::make_pair(file, line));
                    }
                }
            }

            logs.append(new_obj<compile_log_t>(lang, element, level, name, code, message));

            if (level == __log_level_t::error)
            {
                __error_count++;

                // The code of an unknown embedded language is skipped: what is around it is still analyzed.
                if (code == (int)compile_log_code_t::unknown_embedded_language || code == (int)compile_log_code_t::embedded_translate_error)
                    __recovered_count++;
            }
        }

        // Log message.
        template<typename code_t, typename ... args_t>
        void log(__log_level_t level, code_t code, args_t && ... args)
        {
            return log((lang_t *)nullptr, (code_element_t *)nullptr, level,
                _title(code), (int)code, _F(_desc(code), std::forward<args_t>(args) ...)
            );
        }

        // Returns error counts.
        size_t error_count() const
        {
            return __merged_to != nullptr? __merged_to->error_count() : __error_count;
        }

        // The errors after which the code that is around is still analyzed (an embedded language that is not known: its code is skipped).
        size_t recovered_error_count() const
        {
            return __merged_to != nullptr? __merged_to->recovered_error_count() : __recovered_count;
        }

        // Whether what is told about the element is dropped: the code was analyzed after its syntax errors, and the element is on a line that had one.
        bool drops_log_of(code_element_t * element)
        {
            if (__merged_to != nullptr)
                return __merged_to->drops_log_of(element);

            if (!__after_syntax_errors || element == nullptr)
                return false;

            string_t file;
            size_t line = 0;
            return compile_place_of(element->get_code_unit(), file, line) && __syntax_error_lines.count(std::make_pair(file, line)) > 0;
        }

        // The code that has syntax errors is analyzed too (its types and names are known to the editors): from here the errors on the lines of the syntax errors are not told.
        void begin_after_syntax_errors()
        {
            if (__merged_to != nullptr)
                __merged_to->begin_after_syntax_errors();
            else
                __after_syntax_errors = true;
        }

        // Creates output stream of project.
        xostream_t * create_output_stream(ast_project_t * project);

        X_TO_STRING_IMPL(_T("compile_context_t"))

    private:
        lang_factory_t * __lang_factory;
        al::xheap_t __heap;
        size_t __error_count = 0;
        size_t __recovered_count = 0;
        bool __after_syntax_errors = false;
        std::set<std::pair<string_t, size_t>> __syntax_error_lines;     // The lines (of the files) that have an error that was told before the code was analyzed.
        assembly_writer_t * __writer;
        compile_context_t * __merged_to = nullptr;
        int __serials[(size_t)serial_t::__count__] = { 0 };
    };

    ////////// ////////// ////////// ////////// //////////

    // Compile logger.
    class compile_logger_t : public logger_t, public xlogger_t
    {
        typedef compile_log_code_value_t    __log_code_t;

    public:

        // Constructor.
        compile_logger_t(compile_context_t & compile_context, lang_t * lang = nullptr)
            : xlogger_t(*(logger_t *)this), __compile_context(compile_context), __lang(lang)
        { }

        // Log message.
        virtual void log(code_element_t * element, log_level_t level,
                const string_t & name, int code, const string_t & message) override
        {
            __compile_context.log(__lang, element, level, name, code, message);
        }

        // Returns error count.
        size_t error_count() const
        {
            return __compile_context.error_count();
        }

    private:
        compile_context_t & __compile_context;
        lang_t * __lang;
    };

    ////////// ////////// ////////// ////////// //////////

    // How the diagnostics are shown on the console (one setting for the process; april sets it from --diagnostics and --color).
    enum class diagnostics_format_t
    {
        text,       // * error AP0001: message, and the position on the next line.
        json,       // One JSON object a line: {"level":"error","code":"AP0001","message":"...","file":"...","line":1,"column":1}.
    };

    struct diagnostics_settings_t
    {
        diagnostics_format_t    format = diagnostics_format_t::text;
        bool                    color = false;          // Colors of the text format (ANSI sequences).
        bool                    to_stderr = true;       // The standard error stream: the output of a program is the standard output.
    };

    diagnostics_settings_t & diagnostics_settings();

    // The errors that another error caused (the code inside of its place) are not told, unless it is set (april --all-errors).
    bool & ast_all_errors();
    void ast_poison_clear();

    // The symbol query (symbol_query.cpp): what the names, members and calls of the files mean, for the editors (april check --symbols=<file>).
    void symbol_query_enable(bool enabled);
    bool symbol_query_enabled();
    void symbol_query_define(const void * key, const code_unit_t * cu, name_t name);
    void symbol_query_use(expression_t * exp);
    void symbol_query_members(const code_unit_t * marker, type_t * type, bool is_static, type_t * from = nullptr, bool scope = false);
    void symbol_query_type_use(code_element_t * element, name_t last_name, type_t * type);
    void symbol_query_only(const string_t & paths);

    // Tells that a project was compiled (its name, how many are compiled, how many there are): the tool shows the progress of a solution.
    typedef std::function<void(const string_t & project, size_t done, size_t total)> project_progress_t;
    void set_project_progress(project_progress_t progress);
    void symbol_query_languages(const string_t & file, lang_factory_t * factory, const lang_scope_t & scope);

    // The namespaces that a file can name (`using x`): asked once for a key (the document), then given with the place of the file.
    bool symbol_query_wants_namespaces(const void * key);
    void symbol_query_namespaces(const code_unit_t * cu, const std::vector<string_t> & names);

    // A word of the code that the grammar of its language took as a keyword (not as a name): the editors paint exactly these.
    void symbol_query_keyword(const code_unit_t * cu);

    // From here the keywords that are told are the ones that the languages of the file did not tell: they are the ones of a language that the file needs.
    void symbol_query_pending_keywords(bool on);

    // A place that the editors can fix: the options (the title, the text) are put before the line insert_line.
    void symbol_query_fix(const code_unit_t * cu, const std::vector<std::pair<string_t, string_t>> & options, size_t insert_line);

    // The types that the code of a file can name are told for the files that have a place that is completed: asked once for a file, then given.
    bool symbol_query_wants_types(const code_unit_t * cu);

    // What needs the whole project is told after it is walked.
    void symbol_query_defer(std::function<void ()> action);
    void symbol_query_run_deferred();
    void symbol_query_types(const code_unit_t * cu, const std::vector<std::tuple<string_t, string_t, char_t, int>> & types, const std::vector<string_t> & used);

    // While paused, this thread keeps nothing (an analysis that is only tried).
    void symbol_query_pause(bool pause);

    // Whether the analysis that runs is one that is only tried.
    bool symbol_query_paused();
    // The languages that are written in April can change what is expected at a place (the items are the kind, `token` or `rule`, and the text).
    typedef std::function<void(const string_t & lang, std::vector<std::pair<string_t, string_t>> & items)> symbol_query_adjuster_t;
    void symbol_query_set_adjuster(symbol_query_adjuster_t adjuster);
    void symbol_query_expected_at(const code_unit_t * end, const string_t & lang, const std::vector<std::pair<string_t, string_t>> & items);
    bool symbol_query_write(const string_t & path);
    bool symbol_query_text(std::string & utf8);
    void symbol_query_clear();

    // The text of the diagnostics that a thread told while a capture was open in it (the files are read by many threads: the diagnostics of each
    // file are written after, in the order of the files).
    class diagnostics_buffer_t
    {
    public:
        // Writes what was kept to the output of the diagnostics.
        void flush();

        std::wostringstream text;
    };

    // Writes text to the diagnostics: to the buffer that the thread keeps them in, or to the output.
    void diagnostics_write(const std::wstring & text);

    // While it lives, the diagnostics that the thread tells are kept in the buffer, they are not written.
    class diagnostics_capture_t
    {
    public:
        explicit diagnostics_capture_t(diagnostics_buffer_t & buffer);
        ~diagnostics_capture_t();

        diagnostics_capture_t(const diagnostics_capture_t &) = delete;
        diagnostics_capture_t & operator = (const diagnostics_capture_t &) = delete;

    private:
        diagnostics_buffer_t * __previous;
    };

    // A logger for outputing to console.
    class console_logger_t : public logger_t
    {
        typedef lib::console_color_t __color_t;

    public:
        console_logger_t(lang_t * lang) : __lang(lang) { }

        virtual void log(code_element_t * element, log_level_t level,
                const string_t & name, int code, const string_t & message) override;

    private:
        __color_t __get_console_color(log_level_t level, const string_t & name);
        std::set<size_t> __logged_lines;
        size_t __last_invisibled_line = __empty_line;
        lang_t * __lang;

        static const size_t __empty_line = max_value<size_t>();
    };

    ////////// ////////// ////////// ////////// //////////

    // A logger collection.
    class multipy_logger_t : public loggers_t
    {
    public:

        // Constructor.
        multipy_logger_t(compile_context_t & compile_context, lang_t * lang = nullptr)
            : __compile_logger(compile_context, lang)
            , __console_logger(lang)
            , loggers_t({ &__compile_logger, &__console_logger })
            , __compile_context(compile_context)
        { }

        // What is told about the code that was repaired (on the lines of the syntax errors) is not told.
        virtual void log(code_element_t * element, log_level_t level,
                                const string_t & name, int code, const string_t & message) override
        {
            if (__compile_context.drops_log_of(element))
                return;

            loggers_t::log(element, level, name, code, message);
        }

    private:
        compile_context_t & __compile_context;
        compile_logger_t __compile_logger;
        console_logger_t __console_logger;
    };

    ////////// ////////// ////////// ////////// //////////

    // The code of a language that is a member of a file, where it starts in the code of the file (phase 5, docs/merged-languages-phase5.md): the
    // file is read once with the rules of the languages, and these are translated and put in the code of the file for the second reading.
    struct analyze_entry_record_t
    {
        const char_t *  s = nullptr;            // The code (in the text of the file).
        size_t          length = 0;
        lang_id_t       lang = unknown_lang_id; // The language that has it.
        string_t        kind;                   // The public rule that it is an alternative of (primary ...).
        ast_node_t *    node = nullptr;         // What the language built.
    };

    class ast_context_t : public object_t, public no_copy_ctor_t
    {
    public:
        ast_context_t(compile_context_t & compile_context, lang_t * lang)
            : compile_context(compile_context), lang(lang)
            , __logger(compile_context, lang), logger(__logger)
        {
            _A(lang != nullptr);
        }

        compile_context_t & compile_context;    // Compile context.
        lang_t * const lang;                    // Language.
        logger_t & logger;                      // Logger.

        // Where the code of the languages of a file is kept (the code of a file that has languages of April), or null.
        std::vector<analyze_entry_record_t> * entries = nullptr;

        operator compile_context_t & () { return compile_context; }
        operator global_context_t & ()  { return compile_context.global_context; }

        memory_t * get_memory() { return compile_context.get_memory(); }

        X_TO_STRING_IMPL(_T("ast_context_t"))

    private:
        multipy_logger_t __logger;
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface for writing a assembly.
    X_INTERFACE assembly_writer_t
    {
        virtual xostream_t * new_stream(compile_context_t & ctx, ast_project_t * cproject) = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Assembly writer for writing to a file.
    class file_assembly_writer_t : public object_t, public assembly_writer_t
    {
        typedef assembly_writer_t __super_t;

    public:

        // Constructor.
        file_assembly_writer_t(const string_t & directory)
            : __directory(directory)
        {
            _A(directory.length() > 0);
        }

        // Creates a new stream for specified project.
        virtual xostream_t * new_stream(compile_context_t & ctx, ast_project_t * cproject) override;

        X_TO_STRING_IMPL(_T("file_assembly_writer_t"))

    private:
        string_t __directory;
    };

    ////////// ////////// ////////// ////////// //////////

    struct compiler_result_t
    {
        compiler_result_t(assemblies_t * assemblies, size_t error_count)
            : assemblies(assemblies), error_count(error_count)
        { }

        assemblies_t *  assemblies;
        size_t          error_count;
    };

    //-------- ---------- ---------- ---------- ----------

    // Compiler.
    class compiler_t : public object_t
    {
    public:

        // Constructor.
        compiler_t(lang_factory_t * lang_factory,
                   method_compile_controller_t * controller = nullptr)
            : __global_context(lang_factory), controller(controller)
        {
            _A(lang_factory != nullptr);
        }

        // Builds ast for a solution.
        ast_solution_t * build_ast(compile_context_t & context, solution_t * solution);

        // Compiles a solution.
        compiler_result_t compile(compile_context_t & context, ast_solution_t * csolution,
            ref_assemblies_t * ref_assembilies = nullptr);

        // Compiles a solution.
        compiler_result_t compile(memory_t * memory, solution_t * solution,
            assembly_writer_t * writer = nullptr);

        // Compiles a solution.
        compiler_result_t compile(memory_t * memory, solution_t * solution,
            const string_t & output_path);

        // Returns global context.
        global_context_t & get_context() { return __global_context; }

        // Creates a compile context for specified writer.
        compile_context_t * new_compile_context(memory_t * memory, assembly_writer_t * writer);

        X_TO_STRING_IMPL(_T("compiler_t"))

        // Compile controller.
        method_compile_controller_t * controller = nullptr;

    private:
        global_context_t __global_context;              // Global context.
        std::map<void *, void *> __code_relation_map;   // A map for code objects relation.

        typedef pw_t<assemblies_t> __assemblies_t;
        typedef log_level_t         __l_t;
        typedef compile_log_code_t  __c_t;

        class __assembly_loader_t;
        class __assembly_t;
        class __building_context_t;

        // Builds the ast nodes of the files (in parallel when there are many, and the code of them is large).
        void __build_files(compile_context_t & context, const std::vector<file_t *> & files, std::vector<ast_node_t *> & roots);

        // Builds project: `roots` are the ast nodes of the files (from `first`).
        ast_project_t * __build_project(compile_context_t & context, project_t * project,
                                                    const std::vector<ast_node_t *> & roots, size_t first);

        // Compiles project.
        __assembly_t * __compile_project(__building_context_t & bctx, compile_context_t & context,
                ast_project_t * cproject, assembly_loader_t * assembly_loader);

        // Returns method compile controller.
        method_compile_controller_t * __get_controller();
    };

    ////////// ////////// ////////// ////////// //////////

    // Arguments for creates a language.
    struct lang_create_args_t
    {
        lang_id_t lang_id;
    };

    typedef creator_t<lang_t, lang_create_args_t> lang_creator_t;

    //-------- ---------- ---------- ---------- ----------

    // The values that a language has of its own: the tokens (the keywords of lq, the token -> of c) and the branches of the
    // grammar (the clauses of a query). The language numbers them alone: 1, 2, 3 ... (the code). The value that the analyzer
    // sees is the code in the range of the language, the range is made of its id: the codes of two languages are never the
    // same value, and a language does not know of the others.
    //
    // The value is 16 bits (element_value_t): a language has `size` - 1 values of a kind at most, and the languages are
    // 29 at most (the ids 1 to 29, see lang_branch_range_t; 31 for the tokens).
    struct lang_value_range_t
    {
        static const int size = 1024;

        // `first` is where the ranges of the kind begin: the range of the language is first + id * size.
        lang_value_range_t(lang_id_t lang_id, int first)
            : base((element_value_t)(first + (int)lang_id * size))
        {
            _A(lang_id >= 1 && first + (int)lang_id * size + size - 1 <= (int)max_value<element_value_t>());
        }

        const element_value_t base;     // The first value of the range, that no code has.

        // Returns the value of the code (an integer, or an enum of the language).
        template<typename code_t> element_value_t value(code_t code) const
        {
            int number = (int)code;
            _A(number >= 1 && number < size);

            return (element_value_t)(base + number);
        }

        // Returns whether the value is one of the language.
        bool contains(element_value_t value) const
        {
            return value > base && value < base + size;
        }

        // Returns the code of a value of the language.
        int code(element_value_t value) const
        {
            _A(contains(value));
            return value - base;
        }

        // Returns the id of the language that the value is of (the ranges are made of the ids of the languages): the language of a file that has
        // many languages is not the one that has the values of a node.
        static lang_id_t owner_of(int first, element_value_t value)
        {
            return (lang_id_t)(((int)value - first) / size);
        }
    };

    // The range of the values of the tokens of a language. The tokens of cs are the values below the first range (cs numbers
    // its tokens from 0, they are fewer than `size`).
    //
    // The range of a language is in two parts: the first `common_size` values are the common vocabulary (common_token_value_t: the name, the constants,
    // the punctuation, the operators ...) as the language reads it, a value of it is `base + kind`; the codes of the tokens that the language has of its own
    // are after them. A language reads the common vocabulary in its own range, so a token that one language reads is never the token of another one (the
    // name that vb reads is not the name that cs reads), and `kind_of` tells which token of the vocabulary a value is, for the language it is of.
    struct lang_token_range_t : lang_value_range_t
    {
        explicit lang_token_range_t(lang_id_t lang_id) : lang_value_range_t(lang_id, 0) { }

        // The values of the common vocabulary are the first ones of a range (cs has them from the value 0).
        static const int common_size = 256;

        // Returns the value of the code of a token of the language.
        template<typename code_t> element_value_t value(code_t code) const
        {
            int number = (int)code;
            _A(number >= 1 && number < size - common_size);

            return (element_value_t)(base + common_size + number);
        }

        // Returns whether the value is a token of the language (not the one of the common vocabulary).
        bool contains(element_value_t value) const
        {
            return value > base + common_size && value < base + size;
        }

        // Returns the code of a value of the language.
        int code(element_value_t value) const
        {
            _A(contains(value));
            return value - base - common_size;
        }

        // Returns the value of a token of the common vocabulary, as the language reads it.
        element_value_t common_value(element_value_t kind) const
        {
            _A(kind >= 0 && kind < common_size);
            return (element_value_t)(base + kind);
        }

        // Returns whether the value is one of the common vocabulary of the language.
        bool contains_common(element_value_t value) const
        {
            return value >= base && value < base + common_size;
        }

        // Returns the id of the language that the token value is of.
        static lang_id_t owner_of(element_value_t value) { return lang_value_range_t::owner_of(0, value); }

        // Returns the token of the common vocabulary that the value is (common_token_value_t), whatever the language that reads it is: -1 when the value is
        // not one of the vocabulary (a token of a language).
        static int kind_of(element_value_t value)
        {
            if (value < 0)
                return -1;

            int kind = value % size;
            return kind < common_size? kind : -1;
        }
    };

    // The token reader of a language that has a lexicon (lang_lexicon.h): the tokens have the values of the range of the language, the kinds of the lexicon + 1.
    // A language that is written in C++ reads its code this way (vb), as a language that is written in April does.
    // A language that wants other values for the tokens of its lexicon (the name, the constants and the punctuation of the common vocabulary: the patterns of the
    // small languages name them) makes the tokens itself.
    X_INTERFACE lexicon_token_maker_t
    {
        // Makes the token of a kind of the lexicon (the index in lexicon_t::kinds()) that is read at `begin`.
        virtual token_t * make(token_reader_context_t & context, int kind, const char_t * begin, int32_t length, const code_file_t * file) = 0;
    };

    class lexicon_t;
    token_reader_t * new_lexicon_token_reader(token_reader_context_t & context, const lexicon_t & lexicon,
                                                const lang_token_range_t & range, bool ignore_case, lexicon_token_maker_t * maker = nullptr);

    //-------- ---------- ---------- ---------- ----------

    namespace
    {
        // A simple language creator.
        template<typename _lang_t>
        class __simple_creator_t : public object_t, public lang_creator_t
        {
        public:

            // Creates a language with specified arguments.
            virtual lang_t * create(memory_t * memory, const lang_create_args_t & args) override
            {
                _A(memory != nullptr);
                return memory_t::new_obj<_lang_t>(memory, args);
            }

            // Destories a language.
            virtual void destory(memory_t * memory, lang_t * obj) override { }

            X_TO_STRING_IMPL(_T("__simple_creator_t"))
        };
    }

    //-------- ---------- ---------- ---------- ----------

    // A simple language factory.
    class simple_lang_factory_t : public object_t, public lang_factory_t
    {
    public:

        // Creates a language with specified arguments.
        virtual lang_t * create_lang(memory_t * memory, const lang_create_args_t & args) override;

        // Gets language id for specified name.
        virtual lang_id_t get_lang_id(const string_t & name) override;

        // Gets language name for specified id.
        virtual const string_t get_lang_name(lang_id_t lang_id) override;

        // Registers a language creator.
        lang_id_t register_lang(const char_t * name, lang_creator_t * creator);

        // Says that a language was given by a library.
        void set_lang_from_assembly(lang_id_t lang_id, bool has_entries);

        // Registers a package of languages (`using language name;` is `using language` of each of its members): the members are the full names of languages,
        // or names of packages. A package and a language have not the same name.
        void add_lang_package(const char_t * name, const std::vector<string_t> & members);

        // Returns the members of a package of languages, or null.
        virtual const std::vector<string_t> * get_lang_package(const string_t & name) override;

        // Tells whether a language can be written as a block of its own (<%x ... %>): true by default. The main languages and the ones that only add words
        // to cs say that they cannot.

        virtual std::vector<lang_catalog_item_t> get_lang_catalog() override;
        virtual std::vector<string_t> get_lang_package_names() override;

        // Gives an id and a name to the language of a file that has many languages.
        virtual lang_id_t register_merged_lang(const string_t & name) override;

        // Gives another name to a language that is registered: the code of another language names it in
        // the flag that embeds its code, <%linq ... %> and <%lq ... %> are the same language. The name that the
        // language was registered with stays the one that get_lang_name tells. A full name (the namespace and the name of the class)
        // is not hidden by `using lang`.
        void add_lang_alias(lang_id_t lang_id, const char_t * alias, bool full_name = false);

        // Returns the names of a language that are not full names.
        virtual std::vector<string_t> get_lang_short_names(lang_id_t lang_id) override;

        // The things that a language package gives to the program besides its languages (the engine of the languages that are written in April): they
        // have a name, the factory keeps them for as long as it lives. The program takes them by the name, and knows their type (it does not link the
        // library of the package).
        void set_extension(const string_t & name, std::shared_ptr<void> extension);

        // Returns an extension of the factory, or null.
        void * get_extension(const string_t & name);

        // Registers a language creator.
        template<typename _lang_t>
        lang_id_t register_lang_t(const char_t * name)
        {
            return register_lang(name, __pool.new_obj<__simple_creator_t<_lang_t>>());
        }

        // Registers a language creator.
        template<typename _lang_t> lang_id_t register_lang_t()
        {
            return register_lang_t<_lang_t>(_lang_t::__default_name__);
        }

        X_TO_STRING_IMPL(_T("simple_lang_factory_t"))

    private:
        std::map<lang_id_t, lang_creator_t *> __creators;
        std::map<lang_id_t, bool> __from_assembly;      // The languages of the libraries, and whether they have entries.
        std::map<lang_id_t, string_t> __id_name_map;
        std::map<string_t, lang_id_t> __name_id_map;
        std::set<string_t> __full_names;
        std::map<string_t, lang_id_t> __folded_names;      // The names that are not full names, with the case folded: they are not sensitive to the case.
        std::map<string_t, std::vector<string_t>> __packages;
        std::map<string_t, std::shared_ptr<void>> __extensions;

        std::mutex  __lock;
        pool_t      __pool;

        lang_id_t __next_lang_id_value = 1;

        // Returns next language id.
        lang_id_t __next_lang_id()
        {
            return __next_lang_id_value++;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Gets a service for a language.
    template<typename _lang_service_t>
    _lang_service_t * get_lang_service(lang_t * lang)
    {
        _A(lang != nullptr);
        return (_lang_service_t *)lang->get_service(_lang_service_t::service_type);
    }

    // Requires language service, raise exception it not exists.
    template<typename _lang_service_t>
    _lang_service_t * require_lang_service(lang_t * lang)
    {
        _lang_service_t * service = get_lang_service<_lang_service_t>(lang);
        if (service == nullptr)
        {
            throw _E(compile_error_code_t::service_not_supported,
                    sprintf(_T("service \"%1%\" not supported"), _lang_service_t::service_type));
        }

        return service;
    }

    ////////// ////////// ////////// ////////// //////////

    // Language service helper.
    class lang_service_helper_t
    {
    public:

        // Constructor.
        lang_service_helper_t(lang_t * lang)
            : lang(lang)
        {
            _A(lang != nullptr);
        }

        lang_t * const lang;

        // Returns language service.
        template<typename _lang_service_t> _lang_service_t * get_service()
        {
            lang_service_type_t service_type = _lang_service_t::service_type;
            return (_lang_service_t *)__service_of(service_type);
        }

        // Returns language service, raise exceptions if not exists.
        template<typename _lang_service_t> _lang_service_t * require_service()
        {
            _lang_service_t * service = get_service<_lang_service_t>();
            if (service == nullptr)
            {
                throw _E(compile_error_code_t::service_not_supported,
                    sprintf(_T("service \"%1%\" not supported"), _lang_service_t::service_type)
                );
            }

            return service;
        }

        // Token read service
        token_reader_t * create_token_reader(token_reader_context_t & context);

        // Token property service, get property of token.
        const token_property_t * get_token_property(token_value_t value);

        // Token property service, get string description of token.
        const string_t get_token_string(token_value_t value);

        // Token property service, whether the token is a kind of words.
        bool is_token_kind(token_value_t value);

        // Token property service, get string description of branch.
        const string_t get_branch_string(analyze_node_value_t value);

        // Token property service, get string description of node.
        const string_t get_element_string(const analyze_element_t & element);

        // Operator property service
        const operator_property_t * get_operator_property(token_value_t value);

        // Expression build service
        const expression_box_property_t * get_expression_box_property(token_value_t value);

        // Builds expression with specified arguments.
        expression_t * build_expression(lang_expression_build_context_t & ctx,
                                    const lang_expression_build_args_t & args);

        // Statement analyze service
        const string_t get_analyze_pattern(global_context_t & context);

        // Returns node value for given name and node type.
        analyze_node_value_t get_node_value(global_context_t & context,
                            const string_t & name, analyze_node_type_t node_type);

        // Ast build service
        ast_node_t * build_ast(ast_context_t & context, lang_ast_build_args_t & args);

        // Detect which element is missing.
        detect_missing_element_result detect_missing_element(ast_context_t & ast_context,
            analyzer_element_reader_t & reader, const analyze_node_keys_t & possible_keys,
            const code_unit_t * cu);

    private:
        // The services that were asked for: the helper is made in many places (for each expression that is analyzed), a map and a std::function
        // in each of them were the most of the allocations.
        lang_service_t * __service_of(lang_service_type_t service_type)
        {
            size_t index = (size_t)service_type;
            if (index >= __services_size)
                return lang->get_service(service_type);

            if ((__services_known & ((uint32_t)1 << index)) == 0)
            {
                __services[index] = lang->get_service(service_type);
                __services_known |= (uint32_t)1 << index;
            }

            return __services[index];
        }

        static const size_t __services_size = 16;
        lang_service_t * __services[__services_size] = { nullptr };
        uint32_t __services_known = 0;
    };

    ////////// ////////// ////////// ////////// //////////

    // Returns the common patterns (modules/compile/common.src): the public rules that the languages share, to the line
    // %public_end. The patterns of a language that has the grammar of cs begin with them.
    const char_t * get_common_analyze_pattern();

    // Returns the root of the patterns of a file (`$: $import* $declaration* ;`): it is after the common patterns, and the rules of the languages.
    const char_t * get_file_root_pattern();

    ////////// ////////// ////////// ////////// //////////

    // Property cache.
    template<typename key_t, typename property_t>
    class property_cache_t : public object_t
    {
        typedef al::auto_cache_t<key_t, const property_t *> __cache_t;

    public:

        // Constructor.
        template<typename loader_t>
        property_cache_t(loader_t loader) : __cache(loader) { }

        // Tries to get a property.
        const property_t * try_get_property(const key_t & key)
        {
            return __cache[key];
        }

        // Returns property for specified key.
        const property_t * get_property(const key_t & key)
        {
            const property_t * property = try_get_property(key);
            if (property == nullptr)
                throw _ECF(not_found, _T("connot find property of %1%"), key);

            return property;
        }

        X_TO_STRING_IMPL(_T("property_cache_t"))

    private:
        __cache_t __cache;
    };

    //-------- ---------- ---------- ---------- ----------

    // Token property cache.
    template<typename property_t>
    class __token_property_cache_t : public property_cache_t<token_value_t, property_t>
    {
    public:

        // Constructors.
        template<typename loader_t>
        __token_property_cache_t(lang_service_helper_t * service_helper, loader_t loader)
            : property_cache_t<token_value_t, property_t>(std::bind(loader, service_helper, _1))
            , __service_helper(service_helper)
        {
            _A(service_helper != nullptr);
        }

    private:
        lang_service_helper_t * __service_helper;
    };

    //-------- ---------- ---------- ---------- ----------

    template<typename property_t> class token_property_cache_t { };

    //-------- ---------- ---------- ---------- ----------

    // Defines default token property cache.
    #define __DefaultTokenPropertyCache(property_t, loader)                                 \
                                                                                            \
        template<>                                                                          \
        class token_property_cache_t<property_t>                                            \
            : public __token_property_cache_t<property_t>                                   \
        {                                                                                   \
        public:                                                                             \
            token_property_cache_t(lang_service_helper_t * service_helper)                  \
                : __token_property_cache_t<property_t>(                                     \
                    service_helper, &lang_service_helper_t::loader)                         \
            { }                                                                             \
        };

    // Token property cache.
    __DefaultTokenPropertyCache(token_property_t, get_token_property);

    // Operator property cache.
    __DefaultTokenPropertyCache(operator_property_t, get_operator_property);

    // Expression box property cache.
    __DefaultTokenPropertyCache(expression_box_property_t, get_expression_box_property);

    #undef __DefaultTokenPropertyCache

    ////////// ////////// ////////// ////////// //////////

    // Returns format error line.
    string_t format_code_line(const code_unit_t * cu, string_t & out_flag_msg);

    // Output code description for compile.
    void output_code_description(logger_t & logger, code_element_t * ce,
                                                    const code_unit_t * cu = nullptr);

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

#include <modules/compile/__analyze_utils.h>
#include <modules/compile/__expression.h>
#include <modules/compile/__analyze_tree.h>
#include <modules/compile/__analyze_stack.h>
#include <modules/compile/__token_reader.h>
#include <modules/compile/__xilx.h>
#include <modules/compile/__statements.h>
#include <modules/compile/__ast_utils.h>
#include <modules/compile/__ast.h>
#include <modules/compile/__helper.h>
#include <modules/compile/__xil_struct.h>

#endif  // __COMPILE_H__

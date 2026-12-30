#ifndef __CORE_H__
#define __CORE_H__

#include <common.h>
#include <algorithm.h>
#include <jc.h>
#include <arch.h>

namespace X_ROOT_NS::modules::core {

    #define UNCERTERN_PARAM_COUNT   -1

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace al;
        namespace __ns = X_ROOT_NS::modules::core;

        template<typename t, size_t init_size = 2>
        using __vector_t = al::svector_t<t, init_size>;
    }

    class xpool_t;
    class statement_compile_context_t;
    class method_compile_context_t;
    class xilx_write_context_t;

    class statement_region_t;
    class variable_region_t;

    class general_type_t;
    class generic_type_t;

    class cvalue_expression_t;

    typedef int16_t element_value_t;

    #define PropertyIndexName   _T("Item")

    // Core assembly name.
    #define CoreAssembly  _T("System")

    // Defines core type names.
    #define __CoreTypeName(name) CoreAssembly _T(".") name

    // Common types.
    #define CoreType_Type         _T("Reflection.Type")
    #define CoreType_Exception    _T("Exception")
    #define CoreType_Nullable     _T("Nullable<>")
    #define CoreType_Void         _T("Void")
    #define CoreType_Object       _T("Object")
    #define CoreType_Ptr          _T("Ptr")
    #define CoreType_TPtr         _T("Ptr<>")
    #define CoreType_TRef         _T("Ref<>")
    #define CoreType_TInlineArray _T("InlineArray<,>")
    #define CoreType_Attribute    _T("Attribute")
    #define CoreType_Array        _T("Array")
    #define CoreType_Dynamic      _T("Dynamic")
    #define CoreType_TArray       _T("Array<>")
    #define CoreType_ITuple       _T("ITuple<...>")
    #define CoreType_Tuple        _T("Tuple<...>")
    #define CoreType_Delegate     _T("Delegate<,...>")
    #define CoreType_MulticastDelegate _T("MulticastDelegate<,...>")
    #define CoreType_Enum         _T("Enum")
    #define CoreType_Monitor      _T("Threading.Monitor")
    #define CoreType_StringHelper _T("Utilities.StringHelper")
    #define CoreType_Struct       _T("Struct")
    #define CoreType_ValueType    _T("ValueType")
    #define CoreType_Int8         _T("Int8")
    #define CoreType_UInt8        _T("UInt8")
    #define CoreType_Int16        _T("Int16")
    #define CoreType_UInt16       _T("UInt16")
    #define CoreType_Int32        _T("Int32")
    #define CoreType_UInt32       _T("UInt32")
    #define CoreType_Int64        _T("Int64")
    #define CoreType_UInt64       _T("UInt64")
    #define CoreType_NInt         _T("NInt")
    #define CoreType_NUInt        _T("NUInt")
    #define CoreType_Boolean      _T("Boolean")
    #define CoreType_Char         _T("Char")
    #define CoreType_String       _T("String")
    #define CoreType_Single       _T("Single")
    #define CoreType_Double       _T("Double")

    // Reflection.
    #define CoreType_ReflectionInfo     _T("Reflection.ReflectionInfo")
    #define CoreType_Assembly           _T("Reflection.Assembly")
    #define CoreType_Member             _T("Reflection.Member")
    #define CoreType_Method             _T("Reflection.Method")
    #define CoreType_Property           _T("Reflection.Property")
    #define CoreType_Event              _T("Reflection.Event")
    #define CoreType_Field              _T("Reflection.Field")
    #define CoreType_Parameter          _T("Reflection.Parameter")
    #define CoreType_GenericParameter   _T("Reflection.GenericParameter")

    // Exceptions.
    #define CoreType_SystemException            _T("SystemException")
    #define CoreType_NullReferenceException     _T("NullReferenceException")
    #define CoreType_InvalidCastException       _T("InvalidCastException")
    #define CoreType_OutOfRangeException        _T("OutOfRangeException")
    #define CoreType_DivideByZeroException      _T("DivideByZeroException")
    #define CoreType_OverflowException          _T("OverflowException")

    // Attributes.
    #define CoreType_TraceAttribute     _T("Diagnostics.TraceAttribute")
    #define CoreType_ExtensionAttribute _T("Runtime.CompilerServices.ExtensionAttribute")
    #define CoreType_ThreadStaticAttribute _T("ThreadStaticAttribute")
    #define CoreType_AttributeUsageAttribute _T("AttributeUsageAttribute")
    #define CoreType_ObsoleteAttribute _T("ObsoleteAttribute")
    #define CoreType_ConditionalAttribute _T("Diagnostics.ConditionalAttribute")
    #define CoreType_CallerMemberNameAttribute _T("Runtime.CompilerServices.CallerMemberNameAttribute")
    #define CoreType_CallerFilePathAttribute _T("Runtime.CompilerServices.CallerFilePathAttribute")
    #define CoreType_CallerLineNumberAttribute _T("Runtime.CompilerServices.CallerLineNumberAttribute")
    #define CoreType_LanguageAttribute  _T("Compiler.Languages.LanguageAttribute")
    #define CoreType_LanguageClassAttribute _T("Compiler.Languages.LanguageClassAttribute")
    #define CoreType_DelegateDefaultAttribute _T("DelegateDefaultAttribute")
    #define CoreType_CompilerGeneratedAttribute                                 _T("Runtime.CompilerServices.CompilerGeneratedAttribute")

    // Collections.
    #define CoreType_List               _T("Collections.List<>")
    #define CoreType_IEnumerable        _T("Collections.IEnumerable<>")
    #define CoreType_IEnumerator        _T("Collections.IEnumerator<>")

    ////////// ////////// ////////// ////////// //////////

    // Version for assembly.
    struct version_t : compare_operators_t<version_t, int64_t>
    {
        constexpr version_t() : version_t(0, 0, 0, 0) { }
        constexpr version_t(int8_t major, int8_t minor, int16_t build, int16_t revision)
            : major(major), minor(minor), build(build), revision(revision), __reserved__(0)
        { }

        int8_t          major;              // Major version.
        int8_t          minor;              // Minor version.
        int16_t         build;              // Build version.
        int16_t         revision;           // Revision verison.
        int16_t         __reserved__;

        operator int64_t() const { return *(int64_t *)this; }

        // Converts to string.
        operator string_t() const
        {
            return _F(_T("%1%.%2%.%3%.%4%"), major, minor, build, revision);
        }
    };

    // The version of the API of System, the assembly that every program is made over: it is written in System.apl when it is built, and each assembly that is built over it
    // records the version that it saw (its information is `system=<version>`). A program runs with a System of the same version or a newer one; with an older one it tells
    // that a newer april is needed. Raise it when something that the programs use is added to System, or changed.
    inline const version_t system_assembly_version(1, 0, 0, 0);

    // Parses "1.2.3.4" (the parts that are missing are 0). False: it is not a version.
    bool parse_version(const string_t & text, version_t & version);

    ////////// ////////// ////////// ////////// //////////
    // instance_t

    class type_t;
    class field_t;
    class variable_t;
    class generic_param_t;
    class generic_constraint_t;
    class value_constraint_t;
    class runtime_mobject_t { };

    ////////// ////////// ////////// ////////// //////////

    typedef uint16_t msize_t;
    const msize_t unknown_msize = (msize_t)-1;

    ////////// ////////// ////////// ////////// //////////

    // Collection which elements has a owner.
    // Auto set the owner when push elements into it.
    template<typename owner_t, typename t, size_t init_size,
        typename _super_t = __vector_t<t, init_size>
    >
    class owner_collection_t : public _super_t
    {
        typedef _super_t __super_t;

    public:
        owner_collection_t(owner_t owner) : __owner(owner) { }

        // Append a element, auto set owner.
        void push_back(t obj)
        {
            if (obj != nullptr)
                obj->set_owner(__owner);

            __super_t::push_back(obj);
        }

    private:
        owner_t __owner;
    };

    ////////// ////////// ////////// ////////// //////////

    struct code_unit_t;

    // Code file.
    X_INTERFACE code_file_t
    {
        // Source code.
        virtual const char_t * get_source_code() const = 0;

        // Name.
        virtual const string_t & get_file_name() const = 0;

        // Path.
        virtual const string_t & get_file_path() const = 0;

        // The place of a code unit as the user wrote it. The source code of a file can be made of the text that the user wrote and of the text that a
        // language made for a part of it (docs/merged-languages-phase5.md, step 6): a code unit of the made text is told at the code that it is made of.
        // The unit that is returned is of a file that has the text of the user as its source code. By default it is the unit.
        virtual code_unit_t resolve(const code_unit_t & cu) const;

        // The namespaces that the project of the file says that every file uses (<usings> of the project: they are the `using` that the file has
        // without writing them), or null.
        virtual const std::vector<string_t> * get_default_usings() const { return nullptr; }

        // Whether the reader of the family reads the forms of literals that the language `literals` gives (the strings that have holes, the verbatim and the
        // raw strings, here documents ...): the file of cs has them only when it says `using language literals;`. A code that is not a file of cs
        // has all the forms.
        virtual bool has_literal_forms() const { return true; }

        // Whether the names of some language of the file are looked up without the case (the language says `case: insensitive`): the exact name first,
        // then the only one that is the same without the case (docs/lang-vb.md, M6). Each node says it for its own language (ast_node_t::case_mode).
        virtual bool ignore_case() const { return false; }
    };

    ////////// ////////// ////////// ////////// //////////

    // Whether the names are looked up without the case now: it is on while the code of a file that ignores the case is analyzed.
    inline thread_local bool __ignore_case_now = false;

    inline bool ignore_case_now() { return __ignore_case_now; }

    // Turns the lookup without the case on or off while it lives.
    class ignore_case_scope_t
    {
    public:
        explicit ignore_case_scope_t(bool on) : __saved(__ignore_case_now) { __ignore_case_now = on; }
        ~ignore_case_scope_t() { __ignore_case_now = __saved; }

        ignore_case_scope_t(const ignore_case_scope_t &) = delete;
        ignore_case_scope_t & operator = (const ignore_case_scope_t &) = delete;

    private:
        bool __saved;
    };

    // The text without the case (the simple lower case of Unicode; no normalization).
    inline string_t fold_case(const string_t & s)
    {
        string_t r = s;
        for (auto & c : r)
        {
            if (c >= 'A' && c <= 'Z')
                c = (char_t)(c + ('a' - 'A'));
            else if ((size_t)c >= 0x80)
                c = al::unicode_to_lower(c);
        }

        return r;
    }

    ////////// ////////// ////////// ////////// //////////

    // Code unit structure.
    struct code_unit_t
    {
        code_unit_t() = default;
        code_unit_t(const code_unit_t &) = default;

        code_unit_t(const char_t * s, int32_t length, const code_file_t * file)
            : s(s), length(length), file(file)
        { }

        const char_t *  s;              // Code position
        int32_t         length;         // Code length
        const code_file_t * file;       // Code file

        // Returns current line.
        string_t current_line() const;

        // Returns current line position.
        std::pair<const char_t *, const char_t *> current_line_pos() const;

        // Converts to a string.
        operator string_t() const
        {
            return string_t(s, length);
        }
    };

    // Writes code_unit_t to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const code_unit_t & unit)
    {
        return stream << string_t(unit.s, unit.length);
    }

    ////////// ////////// ////////// ////////// //////////

    // Code element with code unit.
    X_INTERFACE code_element_t
    {
        // Returns code position information.
        virtual const code_unit_t * get_code_unit() = 0;

        // Returns code position information.
        operator const code_unit_t * ()
        {
            return get_code_unit();
        }
    };

    // Combines code elements, its code unit will combined.
    const code_unit_t * combine_code_unit(memory_t * memory, const code_unit_t * from,
                                                       const code_unit_t * to);
    // Combines code units.
    typedef al::svector_t<const code_unit_t *> code_units_t;
    code_unit_t * combine_code_units(memory_t * memory, const code_units_t & code_units);

    // Combines code units.
    template<typename ... _code_units_t>
    code_unit_t * combine_all_code_units(memory_t * memory, _code_units_t && ... code_units)
    {
        al::svector_t<const code_unit_t *> cus;
        al::pick_elements(std::back_inserter(cus), std::forward<_code_units_t>(code_units) ...);

        return combine_code_units(memory, cus);
    }

    ////////// ////////// ////////// ////////// //////////
    // logger_t

    // Log levels
    X_ENUM(log_level_t)

        // Information
        info,

        // Warning
        warning,

        // Error
        error,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Logger interface for record log of compilers.
    X_INTERFACE logger_t
    {
        // Log inforation / warning / error messages.
        virtual void log(code_element_t * element, log_level_t level,
            const string_t & name, int code, const string_t & message) = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // A set of useful functions for logger_t.
    class xlogger_t
    {
    public:
        xlogger_t(logger_t & logger) : logger(logger) { }

        // Inner logger.
        logger_t & logger;

        // Log error
        template<typename _code_t>
        void log_error(code_element_t * element, _code_t code, const string_t & message)
        {
            logger.log(element, log_level_t::error, _title(code), (int)code, message);
        }

        // Log error with format.
        template<typename _code_t, typename ... _args_t>
        void log_errorf(code_element_t * element, _code_t code, _args_t && ... args)
        {
            log_error(element, code, _F(_desc(code), std::forward<_args_t>(args) ...));
        }

        // Log warning
        template<typename _code_t>
        void log_warning(code_element_t * element, _code_t code, const string_t & message)
        {
            logger.log(element, log_level_t::warning, _title(code), (int)code, message);
        }

        // Log warning with format.
        template<typename _code_t, typename ... _args_t>
        void log_warningf(code_element_t * element, _code_t code, _args_t && ... args)
        {
            log_warning(element, code, _F(_desc(code), std::forward<_args_t>(args) ...));
        }

        // Log info
        template<typename _code_t>
        void log_info(code_element_t * element, _code_t code, const string_t & message)
        {
            logger.log(element, log_level_t::info, _title(code), (int)code, message);
        }

        // Log info with format.
        template<typename _code_t, typename ... _args_t>
        void log_infof(code_element_t * element, _code_t code, _args_t && ... args)
        {
            log_info(element, code, _F(_desc(code), std::forward<_args_t>(args) ...));
        }

        // Log message.
        template<typename _code_t>
        void log(code_element_t * element, _code_t code, const string_t & message)
        {
            __log(element, code, message);
        }

        // Log message.
        template<typename _code_t>
        void log(code_element_t * element, log_level_t level, _code_t code, const string_t & message)
        {
            logger.log(element, level, _title(code), (int)code, message);
        }

        // Log message with format.
        template<typename _code_t, typename ... _args_t>
        log_level_t logf(code_element_t * element, _code_t code, _args_t && ... args)
        {
            return __log(element, code, _F(_desc(code), std::forward<_args_t>(args) ...));
        }

        // Log message with format.
        template<typename _code_t, typename ... _args_t>
        void logf(code_element_t * element, log_level_t level, _code_t code, _args_t && ... args)
        {
            logger.log(element, level, _title(code), (int)code,
                _F(_desc(code), std::forward<_args_t>(args) ...)
            );
        }

    private:
        template<typename _code_t>
        log_level_t __log(code_element_t * element, _code_t code, const string_t & message)
        {
            // The level of a diagnostic is told by its code: AP1000 - AP1999 are informations,
            // AP4000 - AP4999 are warnings, the others are errors.
            int value = (int)code;
            _A(value > 0 && value < 100000);

            log_level_t level = (value >= 1000 && value < 2000)? log_level_t::info
                              : (value >= 4000 && value < 5000)? log_level_t::warning
                              : log_level_t::error;

            logger.log(element, level, _title(code), (int)code, message);

            return level;
        }
    };

    // Compiler log.
    template<typename code_t, typename ... args_t>
    void cpl_logf(logger_t & logger, object_t * object, log_level_t level,
                                            code_t code, args_t && ... args)
    {
        xlogger_t(logger).logf(as<code_element_t *>(object),
            level, code, std::forward<args_t>(args) ...
        );
    }

    // Compiler log_errorf.
    template<typename code_t, typename ... args_t>
    void cpl_log_errorf(logger_t & logger, object_t * object, code_t code, args_t && ... args)
    {
        cpl_logf(logger, object, log_level_t::error, code, std::forward<args_t>(args) ...);
    }

    // Compiler log_warningf.
    template<typename code_t, typename ... args_t>
    void cpl_log_warningf(logger_t & logger, object_t * object, code_t code, args_t && ... args)
    {
        cpl_logf(logger, object, log_level_t::warning, code, std::forward<args_t>(args) ...);
    }

    // Compiler log_infof.
    template<typename code_t, typename ... args_t>
    void cpl_log_infof(logger_t & logger, object_t * object, code_t code, args_t && ... args)
    {
        cpl_logf(logger, object, log_level_t::info, code, std::forward<args_t>(args) ...);
    }

    // Compiler log.
    template<typename code_t, typename ... args_t>
    void cpl_log(logger_t & logger, object_t * object, log_level_t level,
                                        code_t code, const string_t & message)
    {
        xlogger_t(logger).log(as<code_element_t *>(object), level, code, message);
    }

    // Compiler log error.
    template<typename code_t, typename ... args_t>
    void cpl_log_error(logger_t & logger, object_t * object, code_t code, const string_t & message)
    {
        xlogger_t(logger).log_error(as<code_element_t *>(object), code, message);
    }

    //-------- ---------- ---------- ---------- ----------

    // A logger collection.
    class loggers_t : public logger_t
    {
    public:
        loggers_t(std::initializer_list<logger_t *> loggers) : __loggers(loggers) { }

        // Log messages.
        virtual void log(code_element_t * element, log_level_t level,
                                const string_t & name, int code, const string_t & message)
        {
            for (logger_t * logger : __loggers)
            {
                logger->log(element, level, name, code, message);
            }
        }

    private:
        std::vector<logger_t *> __loggers;
    };

    ////////// ////////// ////////// ////////// //////////

    // A context when commit eobject_t.
    class eobject_commit_context_t : public object_t
    {
    public:
        eobject_commit_context_t(logger_t & logger)
            : logger(logger)
        { }

        logger_t &  logger;

        X_TO_STRING_IMPL(_T("eobject_commit_context_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // A base class for all codedom nodes.
    class eobject_t : public object_t
    {
    public:
        // Commits
        virtual void commit(eobject_commit_context_t & ctx) { }

        X_TO_STRING_IMPL(_T("eobject_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // Codedom types
    X_ENUM(efamily_t)

        assembly, module, document, namespace_, type, method, property, field, event, type_def,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // Struct token_t
    typedef element_value_t token_value_t;
    typedef element_value_t ast_value_t;

    const token_value_t   empty_token_value   =  0;
    const token_value_t   unknown_token_value = -1;

    // The token that starts the code of an embedded language: ``lq from x in xs select x. The
    // reader of the elements analyzes the code that follows it, with the analyzer of that language,
    // that finds where the code ends.
    const token_value_t   embed_token_value   = -4;

    // The token that ends the code of an embedded language: the analyzer adds it after the last token of the code (it
    // is empty), so the last expression ends as the ones that are followed by a token do. A grammar names it code_end.
    const token_value_t   code_end_token_value = -5;

    // The token that starts the code of an embedded language that is written after a flag (``sci 1 + 2): the analyzer adds it before the first token of the code
    // (it is empty), for the language that names it in its grammar (flag_start): the code of a flag has its own grammar, so the language itself tells where the
    // code ends (an expression has no semicolon). The block <%x ... %> has no such token.
    const token_value_t   flag_start_token_value = -6;
    // The token that holds readings of the same characters that disagree (docs/common-lexer.md, L2): its data has the lanes, each one a
    // chain of tokens that ends where the others end. The element reader turns it into a fork element and the analyzer follows every lane.
    const token_value_t   fork_token_value    = -7;

    // The token of a character that no language of the code reads (an error: the data has it): the merged reader makes it, no grammar has it, so the syntax
    // tells it as an unexpected token.
    const token_value_t   unreadable_token_value = -8;

    const element_value_t document_ast_value  = -2;
    const element_value_t module_ast_value    = -3;

    struct token_data_t;

    // Token in source codes.
    struct token_t : code_element_t
    {
        // Constructor.
        token_t(token_value_t value, const char_t * s, int32_t length,
            token_data_t * data = nullptr, const code_file_t * file = nullptr)
            : code_unit(s, length, file), value(value), data(data)
        { } 

        // Constructor.
        token_t(token_value_t value, const char_t * s, int32_t length, const code_file_t * file)
            : token_t(value, s, length, nullptr, file)
        { }

        // Constructor.
        token_t(token_value_t value, const code_unit_t * cu)
            : token_t(value, cu? cu->s : nullptr, cu? cu->length : 0, cu? cu->file : nullptr)
        { }

        // Constructor.
        token_t() = default; 
        token_t(const token_t &o) = default;

        // Token data.
        token_data_t * data;

        // Token value.
        token_value_t value;

        // Converts to string: the characters of the source, or the text that the data has (a token that the lexer makes of the
        // characters of a string that has holes, see lang_cfamily/cfamily_interpolated.cpp).
        operator string_t() const;

        // Code unit.
        code_unit_t code_unit;

        // Converts to code_unit_t *.
        operator code_unit_t * () { return &code_unit; }
        operator const code_unit_t * () const { return &code_unit; }

        // Returns code position information.
        virtual const code_unit_t * get_code_unit() override
        {
            return &code_unit;
        }
    };

    ostream_t & operator << (ostream_t & stream, const token_t & w);

    //-------- ---------- ---------- ---------- ----------

    // Token error codes.
    X_ENUM(token_error_code_t)

        // Missing comment end.
        comment_end_missing,

        // Token unknowned.
        unknown_token,

        // Token string format error.
        string_format_error,

        // Token character format error.
        char_format_error,

        // Token numeric format error.
        numeric_format_error,

        // Token numeric overflow.
        numeric_overflow,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Compiler error codes.
    X_ENUM_(compile_error_code_t, sizeof(uint16_t))

        // Duplicated entry points, two main method.
        duplicated_entry_point = 2601,

        // Entry point method format error: should no return type.
        entry_point_prototype_mistake__should_no_return_type = 2602,

        // Entry point method format error: should not geneirc.
        entry_point_prototype_mistake__should_not_generic = 2603,

        // Entry point method format error: should no params.
        entry_point_prototype_mistake__should_no_params = 2604,

        // Entry point method format error: should be public and static.
        entry_point_prototype_mistake__should_be_public_static = 2605,

        // Entry point method format error.
        entry_point_prototype_mistake__decorate_not_allowed = 2606,

        // Extern method format error: shoud be static..
        extern_method_prototype_mistake__should_be_static = 2611,

        // Extern method format error: shoud be marked with extern..
        extern_method_prototype_mistake__should_be_extern = 2612,

        // Extern method format error: not allowed.
        extern_method_prototype_mistake__not_allowed = 2613,

        // Type not found.
        type_not_found = 3230,

        // Label not found.
        label_not_found = 3231,

        // A generic type is nested too deep: a generic type that makes an instance of itself with a growing argument has no end.
        generic_nesting_too_deep = 3232,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Token error
    struct token_error_t
    {
        token_error_t() = default;
        token_error_t(const token_error_t &) = default;

        token_error_t(token_error_code_t code, const char_t * message=nullptr)
            : code(code), message(message? message : _title(code)) { }

        // Error code
        token_error_code_t code;

        // Error message
        const char_t * message;
    };

    //-------- ---------- ---------- ---------- ----------

    #define __TTypeItem(name) name = (int8_t)value_type_t::name

    // Value types
    X_ENUM(vtype_t)

        __TTypeItem(int8_),

        __TTypeItem(uint8_),

        __TTypeItem(int16_),

        __TTypeItem(uint16_),

        __TTypeItem(int32_),

        __TTypeItem(uint32_),

        __TTypeItem(int64_),

        __TTypeItem(uint64_),

        __TTypeItem(float_),

        __TTypeItem(double_),

        __TTypeItem(bool_),

        __TTypeItem(char_),

        // The integers of the width of the machine that runs the program (NInt, NUInt): 32 or 64 bits, it is not known when the code is compiled.
        arch_int_,

        arch_uint_,

        ptr_,

        string_,

        void_,

        mobject_,

    X_ENUM_END

    #undef __TTypeItem

    //-------- ---------- ---------- ---------- ----------

    // Returns whether it's a user defined class or struct or string.
    X_INLINE bool is_object(vtype_t vtype) _NE
    {
        return vtype == vtype_t::mobject_ || vtype == vtype_t::string_;
    }

    // Returns whether it's a signed int value.
    X_INLINE bool is_signed_integer(vtype_t vtype) _NE
    {
        return al::in(vtype, vtype_t::int8_, vtype_t::int16_, vtype_t::int32_, vtype_t::int64_, vtype_t::arch_int_);
    }

    // Returns whether it's a unsigned int value.
    X_INLINE bool is_unsigned_integer(vtype_t vtype) _NE
    {
        return al::in(vtype, vtype_t::uint8_, vtype_t::uint16_, vtype_t::uint32_, vtype_t::uint64_, vtype_t::arch_uint_);
    }

    // Returns whether it's a int (signed or unsigned) value.
    X_INLINE bool is_integer(vtype_t vtype) _NE
    {
        return (vtype >= vtype_t::int8_ && vtype <= vtype_t::uint64_) || vtype == vtype_t::arch_int_ || vtype == vtype_t::arch_uint_;
    }

    // Returns whether it's a float value. (float or double)
    X_INLINE bool is_float(vtype_t vtype) _NE
    {
        return al::in(vtype, vtype_t::float_, vtype_t::double_);
    }

    // Returns max value of vtype_t.
    const void * get_max_value(vtype_t vtype);

    // Returns min value of vtype_t.
    const void * get_min_value(vtype_t vtype);

    //-------- ---------- ---------- ---------- ----------

    // Constant value type

    X_ENUM(cvalue_type_t)

        // Numeric
        number,

        // String
        string,

        // Null
        null,

        // Type
        type,

        // Nan: unknown type
        nan,

    X_ENUM_END


    //-------- ---------- ---------- ---------- ----------

    // Token data
    struct token_data_t
    {
        token_data_t() : error(nullptr), value(nullptr),
            value_type(cvalue_type_t::__unknown__) { }

        token_data_t(const token_data_t &) = default;

        token_error_t  * error;         // Error
        const void     * value;         // Value
        cvalue_type_t    value_type;    // Value type
        size_t           string_length = (size_t)-1;    // Length of the string value.

        // The text of the token, when it is not the characters of the source (null: the characters of the source).
        const char_t *   text = nullptr;

        // Possible values, a value array, ends with nullptr.
        const token_value_t * possible_values = nullptr;

        // The lanes of a fork token (value fork_token_value): each one is the tokens of one reading. Null for the others.
        const std::vector<std::vector<token_t *>> * lanes = nullptr;

        // What happens to the program when the token is on the code that is left, not when it is read (docs/common-lexer.md, L3): the reading
        // of a token that a path drops must not change anything. The bits are token_effect_*, the analyzer applies them (apply_token_effects).
        uint32_t effects = 0;
    };

    // The token is a directive #...: the null states of the methods are analyzed (nullable_directive_seen).
    const uint32_t token_effect_nullable_directive = 1 << 0;

    // Converts a token to string.
    inline token_t::operator string_t() const
    {
        if (data != nullptr && data->text != nullptr)
            return string_t(data->text);

        return (string_t)code_unit;
    }

    ////////// ////////// ////////// ////////// //////////

    typedef uint16_t operator_priority_t;       // Operator priority, small value is higher.
    typedef uint8_t  operator_arity_t;          // Operator arity, 1 or 2.
    typedef uint8_t  operator_adhere_t;         // Operator position in a expression. 0 or 1.

    //-------- ---------- ---------- ---------- ----------

    // Token properties
    struct token_property_t
    {
        bool is_operator        : 1;    // Is a operator
        bool is_expression_box  : 1;    // Is a side of a expression, e.g. '(' ')'
        bool is_invisible       : 1;    // Invisible, e.g. notes
    };

    //-------- ---------- ---------- ---------- ----------

    // Operators
    X_ENUM_(operator_t, sizeof(token_value_t))
    
        add, sub, mul, div, mod,                                            // + - * / %

        add_assign, sub_assign, mul_assign, div_assign, mod_assign,         // += -= *= /= %=

        left_increment, left_decrement, right_increment, right_decrement,   // ++x --x x++ x--

        minus, positive,                                                    // - +

        left_shift, right_shift, left_shift_assign, right_shift_assign,     // << >> <<= >>=

        bit_and, bit_or, bit_not, bit_xor,                                  // & | ~ ^

        bit_and_assign, bit_or_assign, bit_xor_assign,                      // &= |= ^=

        assign, null_coalescing, null_coalescing_assign,                    // = ?? ??=

        greater,        greater_equal,  less,   less_equal,                 // > >= < <=

        equal,          not_equal,                                          // == !=

        logic_and,      logic_or,       logic_not,                          // && || !

        member_point,                                                       // .

        null_conditional,                                                   // ?.

        null_forgiving,                                                     // x!

        as,     is,                                                         // as, is

        // They are after the others: the operators are written in the assemblies by their values.
        unsigned_right_shift, unsigned_right_shift_assign,                  // >>> >>>=

        __inner_end__,

        __user_defined__ = 1024,

    X_ENUM_END

    // Returns whether the operator is a system defined operator.
    X_INLINE bool is_system_operator(operator_t op)
    {
        return _int(op) < _int(operator_t::__user_defined__);
    }

    // Returns string description of a operator.
    const string_t get_system_operator_string(operator_t op);

    //-------- ---------- ---------- ---------- ----------

    // Operator director
    X_ENUM(operator_direct_t)

        left_to_right = __default__,    // Left to right

        right_to_left,                  // Right to left, e.g. =, +=

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Operator overload model.
    X_ENUM(operator_overload_model_t)

        // Can be overloaded.
        overload = __default__,

        // Cannot be overloaded.
        no_overloaded,

        // Cannot be overloaded, and need no to check. such as "as, is" operators.
        no_check,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Operator prooerties structure.
    struct operator_property_t
    {
        operator_t              op;         // The operator
        operator_direct_t       direct;     // Operator direction
        operator_priority_t     priority;   // Operator priority
        operator_arity_t        arity;      // Operator arity
        operator_adhere_t       adhere;     // Operator position in a expression.
        bool                    is_assign;  // Operator is a assign operator, e.g. =, +=
        operator_overload_model_t overload; // Operator can be overloaded.
        const char_t *          name;       // Operator name.

        // Specified the parent must be this operator, be used for " ? : " operator.
        operator_t              parent_op   = operator_t::__default__;

        // Converts to string.
        operator string_t() const;
    };

    // Gets system operator property, returns nullptr if not a system operator.
    const operator_property_t * get_system_operator_property(operator_t op);

    //-------- ---------- ---------- ---------- ----------

    // Expression box side, left or right.
    // E.g. '(' is left side,  ')' is right side.
    X_ENUM(expression_box_side_t)

        // E.g. '(', ']'
        left        = __default__,

        // E.g. ')', ']'
        right,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Expression box property
    struct expression_box_property_t
    {
        expression_box_side_t   side;           // Left/right side
        token_value_t           pair_to;        // Pair to which token, e.g. '(' pair to ')'
    };

    ////////// ////////// ////////// ////////// //////////

    // Common defined branch values
    X_ENUM_(common_branch_value_t, sizeof(element_value_t))
    
        import,

        using_,

        expression,

        statement,

        type_name,

        cvalue,

        attribute,

        attributes,

        type,

        field,

        property,

        method,

        event,

        __user_defined__ = 1024,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////

    // eobject ast type, a eobject or a eobject collection.
    X_ENUM(eobject_ast_type_t)

        eobject,        // eobject
        
        eobjects,       // eobject collection.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    struct code_unit_t;

    // eobject interface.
    X_INTERFACE eobject_ast_base_t
    {
        // Returns eobject type.
        virtual eobject_ast_type_t get_type() = 0;

        // Walks each eobjects, apply to callback function f for each element.
        virtual void each_eobjects(std::function<void (eobject_t *)> f) = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Base class for eobject_ast_base_t interface with eobject type.
    template<typename _etype_t>
    X_INTERFACE teobject_ast_base_t : eobject_ast_base_t
    {
        typedef _etype_t etype_t;
    };

    //-------- ---------- ---------- ---------- ----------

    // Base class for eobject_ast_base_t interface with eobject type.
    template<typename _etype_t>
    X_INTERFACE eobject_ast_t : teobject_ast_base_t<_etype_t>
    {
        // Returns this eobject.
        virtual _etype_t to_eobject() = 0;

        // Returns eobject type.
        virtual eobject_ast_type_t get_type() override final
        {
            return eobject_ast_type_t::eobject;
        }

        // Walks each ebojects, apply to callback function f for each element.
        virtual void each_eobjects(std::function<void (eobject_t *)> f) override
        {
            f(to_eobject());
        }
    };

    //-------- ---------- ---------- ---------- ----------

    template<typename _etype_t> X_INTERFACE eobjects_ast_t;

    // eobject iterator.
    template<typename _etype_t>
    struct eobjects_ast_iterator_t
    {
        typedef eobjects_ast_t<_etype_t> container_type;
        typedef _etype_t value_type;
        typedef eobjects_ast_iterator_t<_etype_t> __self_t;

        // Constructor.
        eobjects_ast_iterator_t(const container_type & container, size_t index)
            : __container(container), __index(index)
        { }

        // Returns eobject.
        _etype_t operator *() const { return __container.eobject_at(__index); }

        // Moves to next iterator.
        __self_t & operator ++()
        {
            __index++;
            return *this;
        }

        // Moves to next iterator.
        __self_t operator ++(int)
        {
            __self_t r = *this;
            __index++;
            return r;
        }

        // Moves to previous iterator.
        __self_t & operator --()
        {
            __index--;
            return *this;
        }

        // Moves to previous iterator.
        __self_t operator --(int)
        {
            __self_t r = *this;
            __index--;
            return r;
        }

        // Returns whether two iterator is equals.
        bool operator == (const __self_t & o) const { return __index == o.__index; }

        // Returns whether two iterators is not equals.
        bool operator != (const __self_t & o) const { return __index != o.__index; }

    private:
        const container_type & __container;
        size_t __index;
    };

    //-------- ---------- ---------- ---------- ----------

    // eobject collection interface.
    template<typename _etype_t>
    X_INTERFACE eobjects_ast_t : teobject_ast_base_t<_etype_t>
    {
        typedef eobjects_ast_iterator_t<_etype_t> iterator;
        typedef _etype_t value_type;

        // Returns eobject at the index.
        virtual _etype_t eobject_at(size_t index) const = 0;

        // Returns eobject count.
        virtual size_t   eobject_count() const = 0;

        // Returns the begin iterator.
        iterator begin() const { return iterator(*this, 0); }

        // Returns the end iterator.
        iterator end()   const { return iterator(*this, eobject_count()); }

        // Returns eobject count.
        size_t   size()  const { return eobject_count(); }

        // Returns whether the collection is empty.
        bool     empty() const { return size() == 0; }

        // Returns eobject type.
        virtual eobject_ast_type_t get_type() override final
        {
            return eobject_ast_type_t::eobjects;
        }

        // Walks each eobject, Applies each element for callback function f.
        virtual void each_eobjects(std::function<void (eobject_t *)> f) override
        {
            for (size_t index = 0, count = eobject_count(); index < count; index++)
            {
                f(eobject_at(index));
            }
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Implements for eobject_t with specified etype.
    template<typename _etype_t>
    class eobjects_t : public eobject_t
    {
    public:
        typedef _etype_t etype_t;
        typedef etype_t  value_type;
        typedef eobjects_t<_etype_t> * itype_t;

        typedef __vector_t<etype_t> container_t;
        typedef typename container_t::iterator iterator;

        // Constructors
        eobjects_t() = default;
        eobjects_t(std::initializer_list<etype_t> il)
        {
            std::copy(std::begin(il), std::end(il), std::back_inserter(*this));
        }

        eobjects_t(etype_t eobject)
        {
            push_back(eobject);
        }

        container_t eobjects;

        // Append a new eobject at back.
        void push_back(etype_t eobject)
        {
            eobjects.push_back(eobject);
        }

        // Append a new eobject at front.
        template<typename _eobjects_t>
        void push_front(_eobjects_t & objs)
        {
            eobjects.push_front(objs);
        }

        // Returns the begin iterator.
        auto begin() const { return eobjects.begin(); }

        // Returns the end iterator.
        auto end()   const { return eobjects.end();   }

        // Returns whether the collection is empty.
        bool empty() const { return eobjects.empty(); }

        // Returns count of the collection.
        size_t size()  const { return eobjects.size();  }

        // Returns the eobject at specified index.
        etype_t & operator[](size_t index) { return eobjects[index]; }

        // Returns the eobject at specified index.
        etype_t & at(size_t index) { return eobjects[index]; }

        // Returns the eobject at specified index.
        const etype_t & operator[](size_t index) const { return eobjects[index]; }

        // Returns the eobject at specified index.
        const etype_t & at(size_t index) const { return eobjects[index]; }

        // Converts to string.
        operator string_t() const
        {
            return al::join_str(begin(), end(), _T(", "), [](auto & it) {
                return it? _str(it) : empty_str;
            });
        }

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    //-------- ---------- ---------- ---------- ----------

    // A eobject collection with owner.
    template<typename _etype_t, typename _owner_t = eobject_t *>
    class owner_eobjects_t : public eobjects_t<_etype_t>
    {
        typedef eobjects_t<_etype_t> __super_t;

    public:
        using __super_t::__super_t;
        typedef _owner_t owner_t;

        // Sets the owner of eobjects.
        void set_owner(_owner_t owner)
        {
            __owner = owner;

            for (_etype_t eobj : *this)
            {
                eobj->set_owner(owner);
            }
        }

        // Gets the owner.
        _owner_t get_owner() { return __owner; }

    private:
        _owner_t __owner = nullptr;
    };

    //-------- ---------- ---------- ---------- ----------

    // Base class of a eobject with index.
    class with_index_t
    {
    public:
        int index = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Operation of indexed eobject when append.
    struct __indexed_eobjects_operator_t
    {
        // Sets the index when append.
        template<typename _eobjects_t, typename _eobject_t = typename _eobjects_t::etype_t>
        static void on_append(_eobjects_t & eobjects, _eobject_t obj)
        {
            if (obj != nullptr)
                obj->index = eobjects.size();
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Operation of indexed eobject when append.
    template<typename operator_t, typename ... operators_t>
    struct __eobjects_operators_t
    {
        // Sets the index when append.
        template<typename _eobjects_t, typename _eobject_t = typename _eobjects_t::etype_t>
        static void on_append(_eobjects_t & eobjects, _eobject_t obj)
        {
            operator_t::on_append(eobjects, obj);
            __eobjects_operators_t<operators_t ...>::on_append(eobjects, obj);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Operation of eobject when append.
    template<typename operator_t> struct __eobjects_operators_t<operator_t>
    {
        // Appends eobject.
        template<typename _eobjects_t, typename _eobject_t = typename _eobjects_t::etype_t>
        static void on_append(_eobjects_t & eobjects, _eobject_t obj)
        {
            operator_t::on_append(eobjects, obj);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // eobject collection with push_back method.
    template<typename eobject_t, typename ... operator_t>
    struct xeobjects_t : eobjects_t<eobject_t>
    {
        typedef eobjects_t<eobject_t> __super_t;

        using __super_t::__super_t;

        void push_back(eobject_t obj)
        {
            __eobjects_operators_t<operator_t ...>::on_append(*this, obj);
            __super_t::push_back(obj);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Indexed eobject collection.
    template<typename eobject_t>
    using indexed_eobjects_t = xeobjects_t<eobject_t, __indexed_eobjects_operator_t>;

    ////////// ////////// ////////// ////////// //////////

    class ast_node_t;
    typedef eobjects_ast_t<ast_node_t *> asts_t;

    ////////// ////////// ////////// ////////// //////////

    // Wrapper of sid_t for various types of name.
    class name_t : public compare_operators_t<name_t, sid_t>
    {
    public:
        constexpr name_t() : sid(sid_t::null) { }
        name_t(const name_t &) = default;
        constexpr explicit name_t(const sid_t & sid) : sid(sid) { }

        operator sid_t () const { return sid; }
        operator string_t () const { return (string_t)sid; }

        bool operator == (const char_t * s) const _NE { return (string_t)sid == s; }
        bool operator != (const char_t * s) const _NE { return !operator == (s); }

        bool operator == (const string_t & s) const _NE { return (string_t)sid == s; }
        bool operator != (const string_t & s) const _NE { return !operator == (s); }

        bool empty() const { return sid == sid_t::null; }

        sid_t sid;

        const char_t * c_str() const { return sid.c_str(); }

        static const name_t null;
    };

    ////////// ////////// ////////// ////////// //////////

    class mname_t;
    typedef kv_object_t<sid_t, const mname_t *> __mname_cache_t;

    // Multi-name operation context.
    struct mname_operate_context_t
    {
        mname_operate_context_t(al::spool_t & spool, memory_t * memory = nullptr,
                __mname_cache_t * cache = nullptr)
            : spool(spool), memory(memory), cache(cache)
        { }

        memory_t *        memory = nullptr;
        al::spool_t &     spool;
        __mname_cache_t * cache = nullptr;

        // Gets from cache, auto created by load_func it if not found.
        template<typename load_func_t>
        const mname_t * from_cache(const sid_t & sid, load_func_t load_func)
        {
            const mname_t * name;
            if (cache != nullptr && (name = cache->get(sid)) != nullptr)
                return name;

            name = load_func();

            if (cache != nullptr)
                cache->set(sid, name);

            return name;
        }

        // New empty multi-name.
        mname_t * new_mname();

        // New multi-name with sid.
        mname_t * new_mname(const sid_t & sid);

        // New multi-name with mname.
        mname_t * new_mname(const mname_t & mname);
    };

    //-------- ---------- ---------- ---------- ----------

    // Multi-name, e.g. System.Text
    class mname_t : public compare_operators_t<mname_t, sid_t>
    {
    public:
        typedef __vector_t<sid_t> __name_parts_t;

        mname_t() = default;
        mname_t(const sid_t & sid) : sid(sid), parts({ sid }) { }
        mname_t(const mname_t &) = default;

        sid_t sid = 0;
        __name_parts_t parts;

        // Appends a part.
        void append_part(sid_t sid) { parts.push_back(sid); }

        // Commits it.
        void commit(al::spool_t & pool);

        // Returns sid.
        operator sid_t () const { return sid; }

        // Converts to string.
        operator string_t () const { return (string_t)sid; }

        // Returns the begin iterator.
        auto begin() const { return parts.begin(); }

        // Returns the end iterator.
        auto end()   const { return parts.end();   }

        // Returns whether the mname is empty.
        bool empty() const { return sid == sid_t::null; }

        // Returns count of parts.
        size_t part_count() const { return parts.size(); }

        // Returns part at specified index.
        sid_t operator [](size_t index) const { return parts[index]; }

        typedef mname_operate_context_t __context_t;

        // Parse strings to mname
        static const mname_t * parse(__context_t && ctx, const string_t & s);
        static const mname_t * parse(__context_t &  ctx, const string_t & s);

        // Returns part as char_t * at specifed index.
        const char_t * part_of(size_t index) const;

        // Returns last part as char_t *
        const char_t * last_part() const;

        // Combine two mnames.
        static const mname_t * combine(__context_t && ctx, const mname_t * name1,
                                                           const mname_t * name2);
        static const mname_t * combine(__context_t &  ctx, const mname_t * name1,
                                                           const mname_t * name2);

        // Combine two mnames.
        static const mname_t * combine(__context_t && ctx, const mname_t * name1,
                                                           const name_t & name2);
        static const mname_t * combine(__context_t &  ctx, const mname_t * name1,
                                                           const name_t & name2);

        // Returns parent of the mname.
        static const mname_t * get_parent(__context_t && ctx, const mname_t * name);
        static const mname_t * get_parent(__context_t &  ctx, const mname_t * name);

        // Returns child of the mname.
        static const mname_t * get_child(__context_t && ctx, const mname_t * name);
        static const mname_t * get_child(__context_t &  ctx, const mname_t * name);

        // Join parts in the container.
        template<typename container_t>
        static const mname_t * join(__context_t && ctx, container_t & container)
        {
            return join(ctx, container);
        }

        // Join parts in the container.
        template<typename container_t>
        static const mname_t * join(__context_t & ctx, container_t & container)
        {
            return join(ctx, container.begin(), container.end());
        }

        // Join parts in the range [ begin, end ]
        template<typename itor_t>
        static const mname_t * join(__context_t && ctx, itor_t begin, itor_t end)
        {
            return join(ctx, begin, end);
        }

        // Join parts in the range [ begin, end ]
        template<typename itor_t>
        static const mname_t * join(__context_t & ctx, itor_t begin, itor_t end)
        {
            if (begin == end)
                return nullptr;

            string_t s = al::join_str(begin, end, _T("."));
            sid_t sid = ctx.spool.to_sid(s);

            return ctx.from_cache(sid, [&ctx, sid, begin, end]() {
                mname_t * name = ctx.new_mname();
                std::copy(begin, end, std::back_inserter(name->parts));
                name->sid = sid;
                return name;
            });
        }

        // Convert a name to mname.
        static const mname_t * to_mname(__context_t && ctx, const name_t & name);
        static const mname_t * to_mname(__context_t &  ctx, const name_t & name);

        // Put a mname in the pool.
        static const mname_t * to_internal(__context_t && ctx, const mname_t * mname);
        static const mname_t * to_internal(__context_t &  ctx, const mname_t * mname);

        // The empty mname.
        static const mname_t null;
    };

    // eobject of mname.
    class emname_t : public eobject_t
    {
    public:
        emname_t() = default;
        emname_t(const mname_t * mname) : mname(mname) { }

        typedef emname_t * itype_t;

        const mname_t * mname = nullptr;

        X_TO_STRING
    };

    typedef eobject_ast_t<typename emname_t::itype_t> mname_ast_t;

    // Converts emname_t to mname_t
    X_INLINE const mname_t * to_mname(const emname_t * emname)
    {
        if (emname == nullptr)
            return nullptr;

        return emname->mname;
    }

    // Converts mname to sid.
    X_INLINE sid_t to_sid(const mname_t * mname)
    {
        if (mname == nullptr)
            return sid_t::null;

        return mname->sid;
    }

    ////////// ////////// ////////// ////////// //////////

    // Access protect values
    X_ENUM(access_value_t)

        public_, protected_, private_, internal,
        
        protected_or_internal, protected_and_internal,

    X_ENUM_END

    constexpr access_value_t empty_access_value = access_value_t::__default__;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Decorates for types and members.
    struct decorate_value_t : compare_operators_t<decorate_value_t, uint32_t>
    {
        access_value_t access   : 4;

        bool is_static          : 1;
        bool is_sealed          : 1;
        bool is_override        : 1;
        bool is_virtual         : 1;
        bool is_abstract        : 1;
        bool is_new             : 1;
        bool is_const           : 1;
        bool is_readonly        : 1;
        bool is_extern          : 1;
        bool is_partial         : 1;
        bool is_required        : 1;        // A required member: the creation of the object sets it.
        bool is_ref             : 1;        // A ref struct (it lives on the stack: no boxing, no field of a class).

        uint32_t    ____reserve : 16;

        operator uint32_t() const { return *(uint32_t *)this; }
        operator string_t() const;

        static const decorate_value_t default_value;

        static const decorate_value_t public_;
        static const decorate_value_t public_readonly;

        static const decorate_value_t private_;
        static const decorate_value_t private_readonly;
    };

    // Writes a decorate value to a stream.
    template<typename stream_t>
    stream_t & operator << (stream_t & stream, const decorate_value_t & d)
    {
        return stream << *(uint32_t *)&d;
    }

    // Reads a decorate value from a stream.
    template<typename stream_t>
    stream_t & operator >> (stream_t & stream, decorate_value_t & d)
    {
        return stream >> *(uint32_t *)&d;
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // decorate eobject.
    class decorate_t : public decorate_value_t, public eobject_t
    {
        typedef decorate_value_t __super_t;

    public:
        decorate_t() : __super_t(decorate_value_t::default_value) { }

        decorate_t(const decorate_value_t & value) : __super_t(value) { }

        typedef decorate_t * itype_t;

        static const decorate_t default_value;

        X_TO_STRING
    };

    // Returns access value from decorate_t;
    access_value_t to_access_value(const decorate_t * decorate);

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<decorate_t *> decorate_ast_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Base class with decorate.
    struct with_decorate_object_t
    {
        decorate_t * decorate = nullptr;

        bool is_static() const   _NE { return decorate && decorate->is_static; }
        bool is_sealed() const   _NE { return decorate && decorate->is_sealed; }
        bool is_override() const _NE { return decorate && decorate->is_override; }
        bool is_virtual() const  _NE { return decorate && decorate->is_virtual; }
        bool is_abstract() const _NE { return decorate && decorate->is_abstract; }
        bool is_new() const      _NE { return decorate && decorate->is_new; }
        bool is_const() const    _NE { return decorate && decorate->is_const; }
        bool is_readonly() const _NE { return decorate && decorate->is_readonly; }
        bool is_extern() const   _NE { return decorate && decorate->is_extern; }
        bool has_access_modifier() const _NE { return access() != access_value_t::__default__; }

        // Protected model.
        access_value_t access() const _NE
        {
            return decorate? decorate->access : access_value_t::__default__;
        }

        #define __DefineAccessMethod(_name, _value)                             \
            bool is_##_name() const _NE { return access() == access_value_t::_value; }

        __DefineAccessMethod(public, public_)
        __DefineAccessMethod(protected, protected_)
        __DefineAccessMethod(private, private_)
        __DefineAccessMethod(internal, internal)
        __DefineAccessMethod(protected_or_internal, protected_or_internal)
        __DefineAccessMethod(protected_and_internal, protected_and_internal)

        #undef __DefineAccessMethod

        void set_static(bool v)   _NE { __decorate()->is_static = v; }
        void set_sealed(bool v)   _NE { __decorate()->is_sealed = v; }
        void set_override(bool v) _NE { __decorate()->is_override = v; }
        void set_virtual(bool v)  _NE { __decorate()->is_virtual = v; }
        void set_abstract(bool v) _NE { __decorate()->is_abstract = v; }
        void set_new(bool v)      _NE { __decorate()->is_new = v; }
        void set_const(bool v)    _NE { __decorate()->is_const = v; }
        void set_readonly(bool v) _NE { __decorate()->is_readonly = v; }
        void set_extern(bool v)   _NE { __decorate()->is_extern = v; }

    private:
        decorate_t * __decorate() _NE;
    };

    // Returns whether it's static and const.
    X_INLINE bool is_static_const(const with_decorate_object_t * obj)
    {
        _A(obj != nullptr);
        return obj->is_static() && obj->is_const();
    }

    // Returns whether it's virtual or abstract.
    X_INLINE bool is_virtual_or_abstract_or_override(const with_decorate_object_t * obj)
    {
        _A(obj != nullptr);
        return obj->is_virtual() || obj->is_abstract() || obj->is_override();
    }

    ////////// ////////// ////////// ////////// //////////

    class expression_t;

    // A constant value with various types.
    class cvalue_t : public eobject_t
    {
    public:
        typedef cvalue_t * itype_t;

        cvalue_t(const char_t * string)
            : value_type(cvalue_type_t::string), string(string) { }

        // A string that has the character 0 (a literal with \u0000): the length is kept.
        cvalue_t(const char_t * string, size_t length)
            : value_type(cvalue_type_t::string), string(string), string_length(length) { }

        // A string of the virtual machine (UTF-16): the constants of an assembly that is run have them.
        // The pointer is kept as it is: it is read by rt_string(), not by the code of the compiler.
        explicit cvalue_t(const rt_char_t * rt_string)
            : value_type(cvalue_type_t::string), string((const char_t *)rt_string) { }

        // Returns the string of the virtual machine of a constant that was read from an assembly that
        // is run.
        const rt_char_t * rt_string() const { return (const rt_char_t *)string; }

        cvalue_t(const tvalue_t & number)
            : value_type(cvalue_type_t::number), number(number) { }

        cvalue_t(int8_t value)      : cvalue_t(tvalue_t(value)) { }
        cvalue_t(uint8_t value)     : cvalue_t(tvalue_t(value)) { }
        cvalue_t(int16_t value)     : cvalue_t(tvalue_t(value)) { }
        cvalue_t(uint16_t value)    : cvalue_t(tvalue_t(value)) { }
        cvalue_t(int32_t value)     : cvalue_t(tvalue_t(value)) { }
        cvalue_t(uint32_t value)    : cvalue_t(tvalue_t(value)) { }
        cvalue_t(int64_t value)     : cvalue_t(tvalue_t(value)) { }
        cvalue_t(uint64_t value)    : cvalue_t(tvalue_t(value)) { }
        cvalue_t(bool value)        : cvalue_t(tvalue_t(value)) { }
        cvalue_t(rt_char_t value)   : cvalue_t(tvalue_t(value)) { }

        // A character of the host (a character literal of the source code): it is a Char of 16 bits.
        cvalue_t(char_t value)      : cvalue_t(tvalue_t((rt_char_t)value)) { }
        cvalue_t(float value)       : cvalue_t(tvalue_t(value)) { }
        cvalue_t(double value)      : cvalue_t(tvalue_t(value)) { }

        cvalue_t() : cvalue_t(nullptr) { }
        cvalue_t(std::nullptr_t) : value_type(cvalue_type_t::null) { }
        cvalue_t(cvalue_type_t value_type, object_t * mobject = nullptr)
            : value_type(value_type), mobject(mobject) { }

        cvalue_type_t value_type;
        union
        {
            const char_t * string;
            tvalue_t       number;
            object_t     * mobject;
        };

        // The length of the string, npos if it ends with the character 0 (the string has none).
        size_t string_length = (size_t)-1;

        // Returns the length of the string of a constant.
        size_t get_string_length() const _NE
        {
            return string_length != (size_t)-1? string_length : (string == nullptr? 0 : al::strlen(string));
        }

        // Returns the string of a constant.
        string_t get_string() const { return string == nullptr? string_t() : string_t(string, get_string_length()); }

        bool operator == (const cvalue_t & other) const _NE;
        bool operator != (const cvalue_t & other) const _NE;
        bool operator <  (const cvalue_t & other) const _NE;
        bool operator >  (const cvalue_t & other) const _NE;
        bool operator <= (const cvalue_t & other) const _NE;
        bool operator >= (const cvalue_t & other) const _NE;

        bool operator == (bool value) const _NE;
        bool operator != (bool value) const _NE;

        bool operator == (std::nullptr_t) const _NE { return is_null();  }
        bool operator != (std::nullptr_t) const _NE { return !is_null(); }

        static const cvalue_t nan;
        static const cvalue_t null;

        bool is_nan() const _NE  { return value_type == cvalue_type_t::nan; }
        bool is_null() const _NE { return value_type == cvalue_type_t::null; }

        cvalue_t change_type(vtype_t vtype) const _NE;

        #define __X_TYPE_OP(_type)                                                      \
            operator __X_NUMERIC(_type)() const { return number.get_value<__X_NUMERIC(_type)>(); }
        __X_EACH_TYPES
        #undef __X_TYPE_OP

        X_TO_STRING
    };

    // Converts a type_t to constant value.
    X_INLINE cvalue_t to_cvalue(type_t * type) _NE
    {
        return cvalue_t(cvalue_type_t::type, (object_t *)type);
    }

    // Returns whether a const value is nan.
    X_INLINE bool is_nan(const cvalue_t & v) _NE
    {
        return v.value_type == cvalue_type_t::nan;
    }

    // Returns whether a const value is a number.
    X_INLINE bool is_number(const cvalue_t & v) _NE
    {
        return v.value_type == cvalue_type_t::number;
    }

    // Returns whether a const value is a string.
    X_INLINE bool is_string(const cvalue_t & v) _NE
    {
        return v.value_type == cvalue_type_t::string;
    }

    // Returns whether a const value is null.
    X_INLINE bool is_null(const cvalue_t & v) _NE
    {
        return v.value_type == cvalue_type_t::null;
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<cvalue_t *>     cvalue_ast_t;
    typedef eobject_ast_t<expression_t *> expression_ast_t;
 
    ////////// ////////// ////////// ////////// //////////
    // xil

    // The xil interface. Assembly middle language.
    X_INTERFACE xil_t
    {
        // Empty.
    };

    //-------- ---------- ---------- ---------- ----------

    // Statement exit type.
    X_ENUM_(statement_exit_type_t, sizeof(int16_t))

        // None
        none            = __default__,

        // Pass through
        pass            = 1 << 1,

        // Return.
        return_         = 1 << 2,

        // Break.
        break_          = 1 << 3,

        // Continue.
        continue_       = 1 << 4,

        // Throw.
        throw_          = 1 << 5,

        // Goto.
        goto_           = 1 << 6,

        // Dead cycle, cannot exit.
        dead_cycle      = 1 << 7,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Statement exit type context.
    class statement_exit_type_context_t : public object_t
    {
    public:

        // Constructor.
        statement_exit_type_context_t() { }

        X_TO_STRING_IMPL(_T("statement_exit_type_context_t"))
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Statement eobject.
    X_INTERFACE statement_t : eobject_t
    {
        // Compiles this statement.
        virtual void compile(statement_compile_context_t & ctx) = 0;

        // Returns exit type of this statement.
        virtual statement_exit_type_t exit_type(statement_exit_type_context_t & ctx) = 0;

        // Returns whether the statement is empty.
        virtual bool is_empty() = 0;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<statement_t *> statement_ast_t;
    typedef eobjects_t<statement_t *> statements_t;
    typedef eobject_ast_t<statements_t *> statements_ast_t;

    ////////// ////////// ////////// ////////// //////////

    class assembly_t;
    class generic_arg_t;

    typedef indexed_eobjects_t<generic_arg_t *> generic_args_t;

    //-------- ---------- ---------- ---------- ----------

    class ast_walk_context_t;

    // Typename eobject.
    class type_name_t : public eobject_t
    {
    public:
        type_name_t() = default;
        type_name_t(type_t * type) : type(type) { }

        // Resolves the type now, with the names that the context sees (the arguments of a generic type first): a name that
        // is resolved before the walk gets to it (the alias of a type). Does nothing for a type name that has its type.
        virtual void resolve(ast_walk_context_t & context) { }

        typedef type_name_t * itype_t;

        type_t * type = nullptr;

        // Whether it is annotated with ? and the type is a reference, or a generic param:
        // String? can be null (see the nullable analysis).
        bool nullable = false;

        // The names of the items, when the type is a tuple that is written with them: (Int32 Number, String Str),
        // or a typedef of it. An item that has no name is name_t::null.
        std::vector<name_t> item_names;

        // The default values of the params of a delegate type that is written with them: Delegate<Int32, Int32 a, Int32 b = 2>, by the
        // positions of item_names (the first one is the return type, it has none); null for a param that has none. They are constants.
        std::vector<expression_t *> item_defaults;

        // The type names of the generic arguments (of the element, for an array), that tell the names of the items of
        // the tuples that are in them: List<(Int32 A, Int32 B)>. A type name that has units tells them by its units; the
        // others (the type of a var, a typedef, what a library has) keep them here, args_known marks that.
        std::vector<type_name_t *> arg_type_names;
        bool args_known = false;

        // The count of the type names of the generic arguments.
        virtual size_t arg_name_count() const { return arg_type_names.size(); }

        // The type name of the generic argument, null if it is unknown.
        virtual type_name_t * arg_name_at(size_t index) const
        {
            return index < arg_type_names.size()? arg_type_names[index] : nullptr;
        }

        // Returns whether it, or a generic argument of it, has the names of the items of a tuple.
        bool has_item_names(int depth = 0) const;

        // Takes the names of the items from another type name (the type of a var).
        void take_item_names(const type_name_t * from);

        X_TO_STRING
    };

    typedef eobject_ast_t<typename type_name_t::itype_t> type_name_ast_t;

    type_t * to_type(type_name_t * type_name);

    ////////// ////////// ////////// ////////// //////////
    // attribute_t

    class argument_t;
    class method_t;
    class type_impl_t;
    typedef indexed_eobjects_t<argument_t *> arguments_t;

    // Attribute eobject.
    class attribute_t : public eobject_t
    {
    public:
        typedef attribute_t * itype_t;

        type_name_t * type_name   = nullptr;
        arguments_t * arguments   = nullptr;
        method_t    * constructor = nullptr;

        // Sets owner of attribute.
        virtual void set_owner(eobject_t * object);

        // Commits it.
        virtual void commit(eobject_commit_context_t & ctx) override;

        runtime_mobject_t * attribute_object = nullptr;
        eobject_t   * bind_object = nullptr;

        X_TO_STRING

    private:
        type_impl_t * __get_impl();
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<attribute_t::itype_t> attribute_ast_t;
    typedef owner_eobjects_t<attribute_t::itype_t> attributes_t;
    typedef eobject_ast_t<attributes_t *> attributes_ast_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Base class with attribute.
    class with_attributes_object_t
    {
    public:
        attributes_t * attributes = nullptr;

        typedef al::svector_t<attribute_t *> output_attributes_t;

        // Returns all attributes with specified attribute type.
        void get_attributes(output_attributes_t & out_attributes,
                general_type_t * attribute_type, bool inherit = false);

        // Returns first attribute with specified attribute type.
        attribute_t * get_attribute(general_type_t * attribute_type, bool inherit = false);

        // Returns whether the attribute is specified.
        bool has_attribute(general_type_t * attribute_type, bool inherit = false)
        {
            return get_attribute(attribute_type, inherit) != nullptr;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Argument name type
    X_ENUM(argument_name_type_t)

        param,      // is a param

        field,      // is a field, be used for attribute assign a value to field.

        item,       // is an item of a collection initializer: it has no name (new List<Int32> { 1, 2 }).

        index,      // is an index of an object initializer: [key] = value (new Dictionary<String, Int32> { ["a"] = 1 }).

        spread,     // is the items of a collection that are added: [a, ..b] (the expression is the collection).

        nested,     // is a member whose members are set: Name = { A = 1, 2 } (new Q { Inner = { X = 2 }, List = { 4, 5 } }).

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Param type
    X_ENUM(param_type_t)

        default_ = __default__,

        ref,        // e.g. ref int value

        out,        // e.g. out int value   or   out T (for generic params)

        params,     // e.g. params int[] values

        extends,    // e.g. TArgs ... args

    X_ENUM_END

    // Returns it's a ref or out param.
    X_INLINE bool is_addr_param(param_type_t param_type) _NE
    {
        return param_type == param_type_t::ref || param_type == param_type_t::out;
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Argument eobject.
    class argument_t : public with_attributes_object_t
                     , public with_index_t
                     , public eobject_t
                     , public runtime_mobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef argument_t * itype_t;

        name_t               name       = name_t::null;                 // Arguments
        param_type_t         atype      = param_type_t::__default__;    // Argument type.
        argument_name_type_t name_type  = argument_name_type_t::param;  // Name type.
        expression_t *       expression = nullptr;                      // Value.

        // The keys of an index initializer (name_type is index): [a, b] = value.
        std::vector<expression_t *> keys;

        // The initializers of the members of a member (name_type is nested): Name = { A = 1, 2 }.
        std::vector<argument_t *> nested_inits;

        // The argument was made for a param that a named argument skipped: its value is the default value of the param (expression).
        bool                 is_default = false;

        // The argument of a language that writes no ref at the call (ByRef of vb): it is passed by reference when the param is ref, whatever it is.
        bool                 implicit_ref = false;

        // Returns argument type.
        type_t * get_type() const;

        // Converts to string.
        operator string_t() const;
        
        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<argument_t *> argument_ast_t;
    typedef eobject_ast_t<arguments_t *> arguments_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Param eobject.
    class param_t : public with_attributes_object_t
                  , public with_index_t
                  , public eobject_t, public runtime_mobject_t
    {
    public:
        typedef param_t * itype_t;

        // Constructors
        param_t() = default;
        param_t(type_name_t * type_name, name_t name,
                param_type_t ptype = param_type_t::__default__,
                expression_t * default_value = nullptr)
            : type_name(type_name), name(name), ptype(ptype), default_value(default_value)
        { }

        type_name_t  *  type_name       = nullptr;                      // Param type.
        name_t          name            = name_t::null;                 // Param name.
        param_type_t    ptype           = param_type_t::__default__;    // Param type, ref, out ...
        expression_t *  default_value   = nullptr;                      // Default value.

        // Returns type of the param.
        type_t * get_type() const;

        // Converts to string.
        operator string_t() const;

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }

        // Append to a string stream.
        void append_to(stringstream_t & ss, bool include_name);
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<param_t *> param_ast_t;
    typedef indexed_eobjects_t<param_t *> params_t;
    typedef eobject_ast_t<params_t *> params_ast_t;

    // The order of the arguments that have names: F(b: 1, a: 5) of F(a, b). `names` has the name of each argument (name_t::null when it has none:
    // those go first, in the order of the params), `params` the params of the method. order[p] is the index of the argument for the param p, or
    // (size_t)-1 when it has none: its default value is used. Returns false when a name is not a param, a param has two arguments, a param that
    // has no default value has none, or an argument without name follows one with a name.
    bool arrange_named_arguments(const std::vector<name_t> & names, const std::vector<param_t *> & params,
                                                                            std::vector<size_t> & order);

    // Converts value_type (defines in common module) to vtype.
    vtype_t to_vtype(value_type_t value_type) _NE;

    // Converts type_t to vtype.
    vtype_t to_vtype(type_t * type);

    // Returns whether a vtype can convert to another type
    // E.g. int can convert to long.
    bool is_vtype_compatible(vtype_t from, vtype_t to) _NE;

    // Returns whether a vtype is a integer type.
    bool is_integer_vtype(vtype_t vtype) _NE;

    // Returns whether a vtype is a float type.
    bool is_float_vtype(vtype_t vtype) _NE;

    // Returns whether a vtype is a numberic.
    bool is_numberic_vtype(vtype_t vtype) _NE;

    // Returns default value of a vtype.
    cvalue_t default_value_of(vtype_t vtype) _NE;

    // Returns whether a vtype is signed.
    bool is_signed_vtype(vtype_t vtype) _NE;

    // Returns whether a vtype is unsigned.
    bool is_unsigned_vtype(vtype_t vtype) _NE;

    // Returns default value of a type.
    template<typename _t> _t default_value_of() _NE
    {
        return (_t)0;
    }

    // Returns size of a vtype.
    constexpr msize_t get_vtype_size(vtype_t vtype) _NE
    {
        switch (vtype)
        {
            case vtype_t::void_:
                return 0;

            case vtype_t::int8_:
            case vtype_t::uint8_:
            case vtype_t::bool_:
                return 1;

            case vtype_t::int16_:
            case vtype_t::uint16_:
            case vtype_t::char_:
                return 2;

            case vtype_t::int32_:
            case vtype_t::uint32_:
            case vtype_t::float_:
                return 4;

            case vtype_t::int64_:
            case vtype_t::uint64_:
            case vtype_t::double_:
                return 8;

            // The integers of the width of the machine.
            case vtype_t::arch_int_:
            case vtype_t::arch_uint_:
            case vtype_t::ptr_:
            case vtype_t::mobject_:
            case vtype_t::string_:
            default:
                return sizeof(void *);
        }
    }

    //-------- ---------- ---------- ---------- ----------

    // Mobject type.
    X_ENUM(mtype_t)

        tuple,          // Tuple
        tuple_interface,    // ITuple, the interface of the tuples

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Category of a type.
    X_ENUM(ttype_t)

        class_,         // Class

        struct_,        // Struct

        interface_,     // Interface

        enum_,          // Enum

    X_ENUM_END

    // Returns whether the ttype is reference type.
    X_INLINE bool is_ref_type(ttype_t ttype)
    {
        return ttype == ttype_t::class_ || ttype == ttype_t::interface_;
    }

    // Returns whether the ttype is value type.
    X_INLINE bool is_value_type(ttype_t ttype)
    {
        return ttype == ttype_t::struct_;
    }

    //-------- ---------- ---------- ---------- ----------

    // Kind of a type.
    X_ENUM(gtype_t)

        general,        // General type, defined in the code.

        generic,        // Generic type, implemented by general template and type arguments.

        generic_param,  // Generic params.
        
        array,          // Array type.

        const_value,    // A constant that is a generic argument (4 of InlineArray<Int32, 4>), see const_value_type_t.

        const_expr,     // A constant that is calculated from generic params (N + 1 of Pair<N, (N + 1)>), see const_expr_type_t.

        type_def_param, // Param in typedef.
        
        null,           // Null type.

        unknown,        // Unknown type.

        uncertain,      // Uncertaind type.

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////
    // type_t, member_type_t, ttype_t

    // Member type
    X_ENUM(member_type_t)

        field       =   1 << 0,     // Field member

        method      =   1 << 1,     // Method member
    
        property    =   1 << 2,     // Property member

        event       =   1 << 3,     // Event member

        type        =   1 << 4,     // Nest type member

        type_def    =   1 << 5,     // Typedef defined in a type.

        all         =   -1,         // All member types.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------
    // member_t

    // Method family.
    X_ENUM(member_family_t)

        // General method, defined in source codes.
        general,

        // Generic method, Dynamic defined when used.
        // Composited with general template and type arguments..
        generic,

        // Implemenation for a generic method.
        impl,

        // Specified member by position, from index 0.
        position,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Base class of member eobject.
    class member_t : public eobject_t
                   , public with_attributes_object_t, public with_decorate_object_t
                   , public runtime_mobject_t
    {
        typedef eobject_t __super_t;

    public:
        type_t * host_type = nullptr;

        // Returns member type
        virtual member_type_t this_type() = 0;

        // Returns name.
        virtual name_t get_name() const = 0;

        // Returns a prototype name.
        virtual string_t to_prototype() const;

        // Sets a host type as the member owner.
        void set_owner(type_t * host_type) { this->host_type = host_type; }

        // Returns family.
        virtual member_family_t this_family() const { return member_family_t::general; }

        // Returns type of this member.
        virtual type_t * get_type() = 0;

        // Returns access value of specified member.
        access_value_t get_access_value();

        // Get assembly of a member.
        assembly_t * get_assembly();

        // Converts to string.
        operator string_t() const { return _T("type member"); }

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    // Returns whether it's a private member.
    X_INLINE bool is_private(member_t * member)
    {
        _A(member != nullptr);
        return member->get_access_value() == access_value_t::private_;
    }

    // Returns whether the two members has the same access modifier.
    bool is_same_access_modifier(member_t * member1, member_t * member2);

    //-------- ---------- ---------- ---------- ----------
    // __named_base_t
    
    // Base class of a named object.
    template<typename _super_t>
    class __named_base_t : public _super_t
    {
        typedef _super_t __super_t;

    public:
        using __super_t::__super_t;

        // Object name.
        name_t name  = name_t::null;

        // Returns name of the object.
        virtual name_t get_name() const override { return name; }
    };

    typedef __named_base_t<member_t> __named_member_t;

    //-------- ---------- ---------- ---------- ----------
    struct typex_t;

    // Argument type structure with a type and it's argument type.
    struct atype_t
    {
        atype_t() = default;
        atype_t(typex_t typex) _NE;
        atype_t(type_t * type, param_type_t ptype = param_type_t::__default__) _NE
            : type(type), ptype(ptype) { }

        type_t * type = nullptr;
        param_type_t ptype = param_type_t::__default__;

        // The argument can be given to a param that is ref (see argument_t::implicit_ref).
        bool implicit_ref = false;

        // The name of a named argument (F(b: 1)), name_t::null for the others.
        name_t name = name_t::null;

        // The method of the argument that is a lambda, nullptr for the others: the types of its
        // params and its return type are given by the type of the param that takes it.
        method_t * lambda = nullptr;

        // The expression of the argument when it can be a constant integer (the constant converts to the type of a param that holds its
        // value: F(1) of F(UInt64 x), new P(1, 2) of P(UInt8 a, Int16 b)), nullptr for the others.
        expression_t * constant = nullptr;

        // The argument is a collection expression ([1, 2]) that is not made for a type: it has no type, and it is made for the one of the param that takes it.
        bool collection = false;

        // Converts to a string.
        operator string_t() const;
    };

    // Writes to a stream.
    template<typename _stream_t> _stream_t & operator << (_stream_t & stream, atype_t & atype)
    {
        return stream << ((string_t)atype).c_str(), stream;
    }

    typedef al::svector_t<atype_t, 8> atypes_t;
    typedef al::svector_t<type_t *, 8> arg_types_t;

    //-------- ---------- ---------- ---------- ----------
    // method_trait_t

    // Method traits, Be used for searching members in a type.
    X_ENUM(method_trait_t)

        default_ = __default__,

        normal,                 // Normal method.

        constructor,            // Constructor.

        static_constructor,     // Static Constructor.

        destructor,             // Destructor.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------
    // type_t

    const int __unknown_size = -1;

    // Analyze arguments for searching members in a type.
    class analyze_member_args_t
    {
    public:
        // Constructor.
        analyze_member_args_t(member_type_t member_type, name_t name,
                atypes_t * atypes = nullptr, generic_args_t * generic_args = nullptr,
                type_t * return_type = nullptr)
            : member_type(member_type), name(name)
            , atypes(atypes), generic_args(generic_args), return_type(return_type)
        { }

        member_type_t       member_type;        // Member type.
        name_t              name;               // Member name.
        type_t *            return_type;        // Return type.
        atypes_t *          atypes;             // Argument types.
        generic_args_t *    generic_args;       // Generic arguments.
        method_trait_t      method_trait    = method_trait_t::__default__;  // Method trait.
        arg_types_t         out_arg_types;      // Generic types auto determined
        size_t              generic_args_count = 0; // Generic argument count when fetch nest types.
        type_t *            owner = nullptr;    // Member owner (an inerface type)

        bool                exact_match     = false;    // Whether exact match the member.
        bool                throw_on_not_found = false; // Throw exception when not found.

        // Returns name of member, if name is null, returns name from context
        // (constructor, destructor, static_constructor ...).
        string_t get_name() const;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef __vector_t<member_t *> members_t;

    // Extension analyze arguments for searching members in a type.
    class analyze_members_args_t : public analyze_member_args_t
    {
        typedef analyze_member_args_t __super_t;

    public:
        using __super_t::__super_t; 

        // Output members.
        members_t out_members;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Method compare error code.
    X_ENUM(method_compare_error_code_t)

        // None of methods matched.
        not_match,

        // More than one methods matched.
        conflict,

        // Failed to determined generic parameters.
        auto_determined_failed,

    X_ENUM_END

    // Exception of method compare error.
    class method_compare_error_t
    {
        typedef error_t __super_t;

    public:

        // Constructors.
        method_compare_error_t(method_compare_error_code_t error_code)
            : error_code(error_code) { }

        template<typename _methods_t>
        method_compare_error_t(method_compare_error_code_t error_code, const _methods_t & methods)
            : error_code(error_code), related_methods(methods) { }

        // Error code.
        method_compare_error_code_t error_code;

        // Related methods.
        al::svector_t<method_t *> related_methods;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    class namespace_t;

    // Base class of types.
    class type_t : public member_t
    {
        typedef member_t __super_t;

    public:
        typedef type_t * itype_t;

        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() = 0;
        virtual ttype_t this_ttype() = 0;
        virtual vtype_t this_vtype() = 0;
        virtual mtype_t this_mtype() = 0;

        // Returns members descripted by args.
        virtual member_t * get_member(analyze_member_args_t & args) = 0;

        // Returns members descripted by args.
        member_t * get_member(analyze_member_args_t & args, bool include_base_types);

        // Returns memeber descripted by args.
        virtual void get_members(analyze_members_args_t & args) = 0;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) = 0;

        // Returns type of this member.
        virtual type_t * get_type() override { return this; }

        // Checks whether it's duplicate.
        virtual member_t * check_duplicate(member_t * member) { return nullptr; }

        // Checks whether it's duplicate.
        member_t * check_duplicate(member_t * member, bool include_base_types);

        // Enum all super types.
        typedef std::function<bool (type_t *)> each_super_type_callback_t;
        virtual type_t * each_super_type(each_super_type_callback_t callback) { return nullptr; }

        // Return this type of member.
        virtual member_type_t this_type() override final
        {
            return member_type_t::type;
        }

        // Returns vsize.
        virtual msize_t get_vsize()   { return unknown_msize; }

        // Returns count of ref type.
        virtual msize_t get_rcount()  { return unknown_msize; }

        // Returns whether the type has the super type.
        virtual bool has_super_type(type_t * super);

        // Returns base type.
        virtual type_t * get_base_type();

        // Converts to string.
        virtual const string_t to_string() const override { return to_full_name(); }

        // Returns the short name.
        virtual const string_t to_short_name() const { return (string_t)*this; }

        // Returns the full name.
        virtual const string_t to_full_name() const { return (string_t)*this; };

        // Returns the identity string of the type, e.g. System.Tuple<int,int>
        virtual const string_t to_identity() const = 0;

        // Converts to string.
        operator string_t() const { return to_identity(); }

        // Commits it.
        virtual void commit(eobject_commit_context_t & ctx) override;

        // This family.
        static const efamily_t __family__ = efamily_t::type;

    private:
        std::set<type_t *> __super_types;
    };

    typedef __named_base_t<type_t> __named_type_t;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Returns whether a type is a base type of specified type.
    bool is_base_type(type_t * drived, type_t * base);

    // Returns whether a type is a super type of specified type, includes interfaces.
    bool is_super_type(type_t * drived, type_t * super);

    // Returns whether two type are compatiable.
    // Determines whether a type can convert to another type.
    // E.g. int32 -> int64. System.String -> System.Object.
    bool is_type_compatible(type_t * from, type_t * to);

    // Returns whether the type is an inline array, an instance of System.InlineArray<T, N> (Int32[4] is InlineArray<Int32, 4>): its length N, and
    // the type of its items T (Int32[8] for Int32[4][8]).
    bool is_inline_array(type_t * type, uint32_t * out_length = nullptr, type_t ** out_element = nullptr);

    // The conversion of an array to an inline array (Int32[] to Int32[4], Int32[2][3]): the compiler makes it, the items are copied.
    // 0: there is none; 1: the items one after the other (T[] of the items of the first dimension, or E[] of the items of the last one);
    // 2: an array of arrays of the items of the last dimension, for the rows of two dimensions (E[][] to Int32[2][3]).
    int inline_array_conversion_kind(type_t * from, type_t * to);

    // Returns the type of the items of the last dimension of an inline array (Int32 of Int32[4][8]), the type itself when it is not one.
    type_t * inline_array_leaf_type(type_t * type);

    // Finds the method of a user conversion (implicit operator, explicit operator, explicit operator checked) that
    // converts a value of the type from to the type to: the type that is converted, or the type that is made, has
    // it. An explicit conversion takes an implicit one too; a checked context takes the checked one first. Returns
    // null if there is none.
    method_t * find_user_conversion(type_t * from, type_t * to, bool explicit_conversion, bool checked);

    // Returns the primitive type (a number, a Boolean, a Char, a String) that an implicit operator of the type converts
    // it to: the type prefer if the type converts to it, or to a type that converts to it; else the first one. Null if
    // the type has none. It is for the operands of the operators that the language has for the primitive types.
    type_t * find_user_conversion_target(type_t * from, type_t * prefer);

    // Returns the type that both types are converted to, null if there is none:
    // int and long: long. null and String: String. int and uint: long. null and int: int?.
    // Two classes: their nearest common base class. A type that is null (not known) takes the other.
    type_t * get_compatible_type(type_t * type1, type_t * type2);

    // Returns whether a type is a void type.
    bool is_void_type(type_t * type);

    // Returns whether a type is a string type.
    bool is_string_type(type_t * type);

    // Returns whether a type is a pointer type.
    bool is_ptr_type(type_t * type);

    // Returns whether a type is user defined class, struct or string.
    bool is_object(type_t * type);

    // Returns whether a type is class, interface or null.
    bool is_ref_type(type_t * type);

    // Returns whether a type is struct.
    bool is_value_type(type_t * type);

    // Returns whether a type is a general type, ( defined in source code. )
    X_ALWAYS_INLINE bool is_general(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::general;
    }

    // Returns whether a type is a generic type.
    X_ALWAYS_INLINE bool is_generic(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::generic;
    }

    // Returns whether a type is System.Array<T> type.
    bool is_tarray(type_t * type);

    // Returns general type if it's a generic type, otherwise, returns itself.
    type_t * to_general(type_t * type);

    // Returns whether a type is a generic param.
    X_ALWAYS_INLINE bool is_generic_param(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::generic_param;
    }

    // Returns whether it's a generic type with generic params.
    bool has_generic_params(type_t * type);

    // Returns whether a type is a array type.
    X_ALWAYS_INLINE bool is_array(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::array;
    }

    // Returns whether a type is a param of typedef.
    X_ALWAYS_INLINE bool is_type_def_param(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::type_def_param;
    }

    // Returns whether a type is a struct type.
    X_ALWAYS_INLINE bool is_struct(type_t * type)
    {
        return type != nullptr && type->this_ttype() == ttype_t::struct_;
    }

    // Returns whether a type is a class type.
    X_ALWAYS_INLINE bool is_class(type_t * type)
    {
        return type != nullptr && type->this_ttype() == ttype_t::class_;
    }

    // Returns whether a type is enum type.
    X_ALWAYS_INLINE bool is_enum(type_t * type)
    {
        return type != nullptr && type->this_ttype() == ttype_t::enum_;
    }

    // Returns whether a type is interface type.
    X_ALWAYS_INLINE bool is_interface(type_t * type)
    {
        return type != nullptr && type->this_ttype() == ttype_t::interface_;
    }

    // Returns whether it's a custom defined struct type.
    bool is_custom_struct(type_t * type);

    // Returns whether it's a custom defined struct type or class type.
    bool is_custom_class_or_struct(type_t * type);

    // Returns whether a type is unmanaged: a number, bool, char, pointer, an enum, or a struct whose
    // instance fields are all unmanaged. It has no references, so a pointer to it can be used freely.
    // A generic param is not (its constraint tells).
    // A generic param is not, unless param_is_unmanaged says it is (its constraint tells: a struct Pair<T> in a method whose T is unmanaged).
    bool is_unmanaged(type_t * type, const std::function<bool (type_t *)> * param_is_unmanaged = nullptr);

    // Returns whether it's a tuple type.
    bool is_tuple(type_t * type);

    // Returns the params generic parameter that a tuple type has as its items (ITuple<TItems ...>
    // is the items of TItems), null if the type is not one.
    generic_param_t * get_tuple_pack_param(type_t * type);

    // Returns whether it's a null type.
    // Returns T if the type is Nullable<T>, otherwise nullptr.
    type_t * get_nullable_underlying(type_t * type);

    // Returns whether a value of the type can be null: a reference (a string, an array too).
    bool can_be_null(type_t * type);

    // Returns whether the type is System.Delegate<..>: a struct that has a null (no method), written null in the code.
    bool is_delegate_value(type_t * type);

    // Set when a source has a directive #nullable, the null states of the methods are analyzed.
    extern bool nullable_directive_seen;

    // Does what a token on the code that is left asks (token_effect_*).
    void apply_token_effects(uint32_t effects);

    // The analysis of the null states is enabled for the whole file, from its beginning (the
    // option --nullable, <nullable>enable</nullable> of the project): #nullable disable stops it.
    void enable_nullable_by_default(const code_file_t * file);

    // Returns whether the analysis is enabled for the file by default.
    bool is_nullable_enabled_by_default(const code_file_t * file);

    // The symbols that are defined for the file (the option -D, <defines> of the project): [Conditional("DEBUG")] calls are kept
    // when the symbol is defined.
    void define_symbols(const code_file_t * file, const std::vector<string_t> & symbols);

    // Returns whether the symbol is defined for the file.
    bool is_symbol_defined(const code_file_t * file, const string_t & symbol);

    // Analyzes the null states of a method, and warns (see #nullable enable). The analyzer
    // is that of the compiler, that sets it: the programs have no compiler.
    typedef void (* nullable_analyzer_t)(method_t * method, logger_t & logger);
    extern nullable_analyzer_t nullable_analyzer;

    // The analyzer of the compiler.
    void analyze_nullable(method_t * method, logger_t & logger);

    // Checks the flow of a method (the variables are assigned before they are read, the out params are assigned, break and continue
    // are in loops, the cases do not fall through, unreachable code): tells the errors and the warnings, returns false when there is
    // an error. The checker is that of the compiler, that sets it: the programs have no compiler.
    typedef bool (* flow_analyzer_t)(method_t * method, logger_t & logger);
    extern flow_analyzer_t flow_analyzer;

    bool analyze_flow(method_t * method, logger_t & logger);

    // Checks the arguments of a generic type name (Box<String?>): an argument that can be null is
    // not that of a param that is constrained by notnull, or class (without ?). Warns.
    void check_nullable_constraints(type_name_t * type_name, code_element_t * element,
                                    logger_t & logger);

    // Analyzes the constructors that have no body (the default ones): the fields that cannot
    // be null must be initialized.
    void analyze_nullable_constructors(assembly_t * assembly, logger_t & logger);

    // Returns whether a constant integer expression converts to an integer type that holds
    // its value: byte b = 5; uint u = 5;
    bool is_constant_compatible(expression_t * exp, type_t * to);

    // If the expression is a lambda that has no return type yet, and the type is a delegate
    // type, the return type of the lambda is that of the delegate.
    void bind_lambda_to_type(expression_t * exp, type_t * to);

    // Returns the method of the expression if it's a lambda, nullptr if it is not.
    method_t * get_lambda_method(expression_t * exp);

    X_ALWAYS_INLINE bool is_null(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::null;
    }

    // Returns whether it's a unknown type.
    X_ALWAYS_INLINE bool is_unknown(type_t * type)
    {
        return type != nullptr && type->this_gtype() == gtype_t::unknown;
    }

    // Returns whether it's a system value type.
    X_ALWAYS_INLINE bool is_system_value_type(vtype_t vtype)
    {
        return vtype >= vtype_t::int8_ && vtype <= vtype_t::ptr_;
    }

    // Transform generic type.
    type_t * transform_type(type_t * type, std::function<type_t * (name_t)> type_provider);

    const vtype_t default_enum_underlying_vtype = vtype_t::int32_;

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<type_t *> type_ast_t;

    ////////// ////////// ////////// ////////// //////////
    // Uncertain type.

    class uncertain_type_t : public __named_type_t
    {
        typedef type_t __super_t;

    public:
        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::uncertain; }
        virtual ttype_t this_ttype() override final { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override final { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override final { return mtype_t::__unknown__; }

        // Returns member descripted by specified args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by specified args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Converts to full name.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Converts to short name.
        virtual const string_t to_short_name() const override { return (string_t)*this; }

        // Converts to identity of this type.
        virtual const string_t to_identity() const override { return _T("<uncertain>"); }

        // Signle instance of uncertain type.
        static uncertain_type_t * instance();

    };

    ////////// ////////// ////////// ////////// //////////

    // Null type. the type of null value, can convert to any ref types.
    class null_type_t : public __named_type_t
    {
        typedef type_t __super_t;

    public:
        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::null; }
        virtual ttype_t this_ttype() override final { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override final { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override final { return mtype_t::__unknown__; }

        // Returns member descripted by specified args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by specified args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Converts to full name.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Converts to short name.
        virtual const string_t to_short_name() const override { return (string_t)*this; }

        // Converts to identity of this type.
        virtual const string_t to_identity() const override { return _T("<null>"); }

        // Signle instance of null type.
        static null_type_t * instance();
    };

    ////////// ////////// ////////// ////////// //////////

    // Unknown type, use as an error type..
    class unknown_type_t : public __named_type_t
    {
        typedef type_t __super_t;

    public:
        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::unknown; }
        virtual ttype_t this_ttype() override final { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override final { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override final { return mtype_t::__unknown__; }

        // Returns member descripted by specified args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by specified args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Converts to full name.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Converts to short name.
        virtual const string_t to_short_name() const override { return (string_t)*this; }

        // Converts to identity of this type.
        virtual const string_t to_identity() const override { return _T("<unknown>"); }

        // Signle instance of null type.
        static unknown_type_t * instance();
    };

    ////////// ////////// ////////// ////////// //////////

    // A constant that is a generic argument: InlineArray<Int32, 4> has the types Int32 and 4. The type of the constant is the number (or the bool, the
    // char) with its vtype, one for each value, so the identity of a generic type that has constants is that of its template and its arguments, as it
    // is for the types, and the runtime keeps them in the same table (the mapping of the generic params of an instance gives the value of a param).
    class const_value_type_t : public __named_type_t
    {
        typedef type_t __super_t;

    public:
        // Constructor.
        const_value_type_t(vtype_t value_vtype, int64_t value, type_t * enum_type = nullptr)
            : value_vtype(value_vtype), value(value), enum_type(enum_type) { }

        vtype_t     value_vtype;        // The type of the value: Int32, UInt8, Bool, Char...
        int64_t     value;              // The value (an unsigned number is kept as its bits).
        type_t *    enum_type;          // The enum when the value is an item of one (Color.Red): the constants of two enums are two types.

        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override { return gtype_t::const_value; }
        virtual ttype_t this_ttype() override { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override { return mtype_t::__unknown__; }

        // The members: none.
        virtual member_t * get_member(analyze_member_args_t & args) override { return nullptr; }
        virtual void get_members(analyze_members_args_t & args) override { }
        virtual void get_all_members(members_t & out_members) override { }

        // Converts to the names: the value.
        virtual const string_t to_full_name() const override { return to_identity(); }
        virtual const string_t to_short_name() const override { return to_identity(); }
        virtual const string_t to_identity() const override;
        virtual string_t to_prototype() const override { return to_identity(); }
    };

    ////////// ////////// ////////// ////////// //////////
    // generic_param_t

    // Generic param type.
    X_ENUM(generic_param_type_t)

        // Default.
        default_ = __default__,

        // Only for writing.
        in,

        // Only for reading.
        out,

        // Multipy params.
        params,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Generic param.
    class generic_param_t : public __named_type_t, public with_index_t
    {
        typedef type_t __super_t;

    public:
        typedef generic_param_t * itype_t;

        // Generic param type.
        generic_param_type_t param_type = generic_param_type_t::__default__;

        // The variance (in, out) of a pack (in TArgs ...): its param_type is params. The other params have it as param_type.
        generic_param_type_t pack_variance = generic_param_type_t::__default__;

        // Returns the variance of the param: in, out, or default (invariant).
        generic_param_type_t variance() const
        {
            return param_type == generic_param_type_t::params? pack_variance : param_type;
        }

        // The type of the value of a param that is a constant (Int32 N of InlineArray<T, Int32 N>); null for the params that are types.
        type_name_t * value_type_name = nullptr;

        // Returns whether the param is a constant.
        bool is_value() const { return value_type_name != nullptr; }

        // The constraints (where T : ...) of the param: its members are those of their types.
        std::vector<generic_constraint_t *> constraints;

        // Returns the types that the param is constrained to (not the types of class, struct, new).
        void each_constraint_type(std::function<bool (type_t *)> f);

        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::generic_param; }
        virtual ttype_t this_ttype() override final { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override final { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override final { return mtype_t::__unknown__; }

        // Returns member descripted by specified args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by specified args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Converts to full name.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Converts to short name.
        virtual const string_t to_short_name() const override { return (string_t)*this; }

        // Converts to a identity of thiis type.
        // E.g. System.Tuple<int,long>
        virtual const string_t to_identity() const override;
    };

    // Returns whether it's a multipy generic params.
    bool is_generic_params(type_t * type);

    // The name of what the compiler makes: __ap_<usage>_<detail>_<hash> (the detail can be empty).
    // The hash is made of the usage, the owner and the detail: it is the same every time the code
    // is compiled.
    string_t to_generated_name(const char_t * usage, const string_t & detail,
                               const string_t & owner);

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<generic_param_t *> generic_param_ast_t;

    typedef indexed_eobjects_t<generic_param_t *> generic_params_t;
    typedef eobject_ast_t<generic_params_t *>     generic_params_ast_t;

    ////////// ////////// ////////// ////////// //////////

    X_ENUM(generic_arg_type_t)

        ref     = (int)param_type_t::ref,       // ref int

        out     = (int)param_type_t::out,       // out int

        params  = (int)param_type_t::params,    // params int[]

    X_ENUM_END

    // Generic argument of eobject.
    class generic_arg_t : public with_index_t, public eobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef generic_arg_t * itype_t;

        // Type of the generic argument.
        type_name_t * type_name = nullptr;

        // Argument type.
        generic_arg_type_t atype = generic_arg_type_t::__default__;

        // The name of the item, when the arguments are the items of a tuple type: (Int32 Number, String Str).
        name_t name = name_t::null;

        // The default value of the param, when the arguments are the types of the params of a delegate type: Delegate<Int32, Int32 a = 2>.
        expression_t * default_value = nullptr;

        // The argument that is an expression of the params, written in brackets: Pair<N, (N + 1)>; null for the others.
        expression_t * value_expression = nullptr;

        // Returns type of the generic argument.
        type_t * get_type() const { return type_name? type_name->type : nullptr; }

        // Converts to a string.
        operator string_t() const;

        // Converts to a string.
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<generic_arg_t *> generic_arg_ast_t;
    typedef eobject_ast_t<generic_args_t *> generic_args_ast_t;

    ////////// ////////// ////////// ////////// //////////
    // generic_constraint_t

    // Generic constraint.
    X_ENUM(generic_constraint_ttype_t)

        // Class, ref type
        class_      = 1 << 1,

        // Struct, value type
        struct_     = 1 << 2,

        // Has no arguments constructors.
        new_        = 1 << 3,

        // The argument cannot be null (notnull), the nullability of the references.
        notnull_    = 1 << 4,

        // class?: the class can be null.
        nullable_   = 1 << 5,

        // The argument is an unmanaged type (see is_unmanaged): no references in it.
        unmanaged_  = 1 << 6,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Generic constraint.
    class generic_constraint_t : public eobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef generic_constraint_t * itype_t;

        // Param name, e.g. T1 in type System.Tuple<T1, T2>.
        name_t param_name = name_t::null;

        // Geneirc constraint.
        generic_constraint_ttype_t cttype = generic_constraint_ttype_t::__default__;

        // Types or super types.
        __vector_t<type_name_t *> type_names;

        // The condition of a constraint on values (where N % 2 == 0): the expression as it is written (a constraint that has it is not about a type).
        expression_t * value_expression = nullptr;

        // Appends a type or super type.
        void append(type_name_t * type_name)
        {
            _A(type_name != nullptr);
            type_names.push_back(type_name);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // The operators of the conditions on values: false when the calculation cannot be made (a division by 0, an overflow, a shift out of the number).
    bool evaluate_value_operator(operator_t op, int64_t operand, int64_t & result);
    bool evaluate_value_operator(operator_t op, int64_t a, int64_t b, int64_t & result);

    // A node of a condition on the values of the generic params that are constants.
    struct value_constraint_node_t
    {
        enum class kind_t : uint8_t { constant, param, unary, binary };

        kind_t      kind  = kind_t::constant;
        operator_t  op    = (operator_t)0;      // Of a unary or a binary node.
        int64_t     value = 0;                  // Of a constant.
        int32_t     param = 0;                  // Of a param: its index in the params of the type or of the method.
        int32_t     left  = -1;                 // The operands: the indexes of the nodes (they are before the node).
        int32_t     right = -1;
    };

    // A condition on the values of the generic params that are constants: where N >= 0 and N <= 100, where N % M == 0. A boolean expression of the
    // values of the params and of integer constants (a Bool and a Char are numbers, an item of an enum is its number); it is kept as a tree in a list,
    // the root is the last node, so the assemblies keep it (a table of the metadata) and the types of other assemblies are checked with it.
    class value_constraint_t : public object_t
    {
    public:
        typedef value_constraint_node_t node_t;

        std::vector<node_t> nodes;              // The nodes: the operands are before the operators, the root is the last.
        string_t            text;               // As it is written, for the messages.

        // Adds a node, returns its index.
        int add_constant(int64_t value);
        int add_param(int index);
        int add_unary(operator_t op, int operand);
        int add_binary(operator_t op, int left, int right);

        bool empty() const { return nodes.empty(); }

        // Returns whether the values of the params (by their indexes) satisfy the condition. A calculation that cannot be made (a division by 0, an
        // overflow, a shift that is out of the number) is a condition that is not satisfied.
        bool is_satisfied(const std::vector<int64_t> & values) const;

    private:
        bool __evaluate(int index, const std::vector<int64_t> & values, int64_t & result) const;
    };

    // Proves that the condition of a generic declaration holds for the arguments of an instance that is written in other generic declarations, whose
    // params that are constants are the arguments (Pair<N, M> in Outer<Int32 N, Int32 M>): the conditions of the declarations that have them are the facts.
    // The proof is sound (it says yes only when the condition holds) and not complete (see value_proof.cpp for what it knows).
    class value_proof_t
    {
    public:
        typedef const void * var_t;

        // The argument of a param of the condition: a constant, or a param of the declaration that has the instance (a var).
        struct arg_t
        {
            bool        is_var = false;
            int64_t     value = 0;
            var_t       var = nullptr;

            // An expression of the params of the declaration (N + 1): its nodes and its params by their indexes.
            std::vector<value_constraint_node_t>    nodes;
            std::vector<var_t>                      vars;
        };

        value_proof_t();
        ~value_proof_t();
        value_proof_t(const value_proof_t &) = delete;
        value_proof_t & operator = (const value_proof_t &) = delete;

        // Names a var for the reason that is told.
        void set_name(var_t var, const string_t & name);

        // The values that a var can have by its type.
        void set_range(var_t var, int64_t low, int64_t high);

        // A condition that holds: vars[k] is the param k of it (null for a param that is a type).
        void add_fact(const value_constraint_t * constraint, const std::vector<var_t> & vars);

        // Returns whether the condition holds for the arguments; the part of it that is not proved is told by reason.
        bool prove(const value_constraint_t * goal, const std::vector<arg_t> & args, string_t * reason);

        // Returns whether the facts cannot hold at once (no values of the vars fit them); false is "not known".
        bool contradicts();

    private:
        struct __impl_t;
        __impl_t * __impl;
    };

    ////////// ////////// ////////// ////////// //////////

    // Calculates the nodes of an expression of integers (the nodes of a condition: constants, params by their indexes, operators of numbers) with the
    // values of the params, as the integers of mathematics: the sums, the differences and the products have no overflow of their own. Returns false
    // when a calculation cannot be made (a division by 0, a shift out of the number, a number that is larger than 2^62), or when the result does not
    // fit the type.
    bool evaluate_const_expr(vtype_t value_vtype, const std::vector<value_constraint_node_t> & nodes, const std::vector<int64_t> & values, int64_t & result);

    // Returns whether the value fits the type of numbers.
    bool const_value_fits(vtype_t value_vtype, int64_t value);

    // The type of an argument of a generic param that is a constant when it is calculated from the params of the declaration that has the instance
    // (Pair<N, (N + 1)> in Outer<Int32 N>). The expression is in its canonical form (a sum of terms that are products of params, sorted; the other
    // operators are the terms that they are made of): (1 + N), (N + 1), (N + 2 - 1) are the same type, and (N + 1 - 1) is N. The instance of the
    // declaration replaces the params by the values and the expression by its value.
    class const_expr_type_t : public const_value_type_t
    {
        typedef const_value_type_t __super_t;

    public:
        const_expr_type_t(vtype_t value_vtype, const std::vector<value_constraint_node_t> & nodes, const std::vector<type_t *> & params, const string_t & text)
            : __super_t(value_vtype, 0, nullptr), nodes(nodes), params(params), text(text) { }

        std::vector<value_constraint_node_t>    nodes;          // The expression: the operands are before the operators, the root is the last.
        std::vector<type_t *>                   params;         // The generic params (that are constants) that the nodes have, by their indexes.
        string_t                                text;           // The canonical form as it is written: N + 1.

        // Returns gtype.
        virtual gtype_t this_gtype() override { return gtype_t::const_expr; }

        // Converts to the names: the canonical form.
        virtual const string_t to_full_name() const override { return text; }
        virtual const string_t to_short_name() const override { return text; }
        virtual const string_t to_identity() const override { return text; }
    };

    // A value that is a polynomial of the params (and of the operations that are not of a polynomial) in a canonical form. A failed calculation is null.
    class const_expr_poly_t;
    typedef std::shared_ptr<const_expr_poly_t> const_expr_value_t;

    // Makes the canonical forms of expressions of constants and of the params that are constants.
    namespace const_expr
    {
        const_expr_value_t constant(int64_t value);
        const_expr_value_t param(type_t * generic_param);
        const_expr_value_t unary(operator_t op, const_expr_value_t operand);
        const_expr_value_t binary(operator_t op, const_expr_value_t left, const_expr_value_t right);

        // The value of an argument of a generic param: a constant, a param, a calculated constant; null for the others. The params of a calculated
        // constant are replaced by the types that the function tells (it returns null to keep them).
        const_expr_value_t of_type(type_t * type, const std::function<type_t * (type_t *)> & replace = nullptr);

        // The value of an expression that is kept as nodes (the nodes of a calculated constant), with the types of its params.
        const_expr_value_t of_nodes(const std::vector<value_constraint_node_t> & nodes, const std::vector<type_t *> & params,
                                    const std::function<type_t * (type_t *)> & replace = nullptr);

        // Returns the number when the value is a constant, a param when it is only one.
        bool is_constant(const const_expr_value_t & value, int64_t & number);
        type_t * single_param(const const_expr_value_t & value);

        // The type of the value: a constant (new_const_value_type), the param, or a calculated constant; null when it does not fit the vtype.
        type_t * to_type(const const_expr_value_t & value, vtype_t value_vtype);

        // The canonical form as it is written.
        string_t to_text(const const_expr_value_t & value);
    }

    typedef eobject_ast_t<generic_constraint_t::itype_t> generic_constraint_ast_t;
    typedef eobjects_t<generic_constraint_t *> generic_constraints_t;
    typedef eobject_ast_t<generic_constraints_t *> generic_constraints_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // The import eobject
    class import_t : public eobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef import_t * itype_t;

        // Constructors.
        import_t() = default;
        import_t(emname_t * package, const name_t & alias)
            : package(package), alias(alias) { }

        // Package name
        emname_t * package  = nullptr;

        // Assembly name
        emname_t * assembly = nullptr;

        // Alias name
        name_t     alias    = name_t::null;

        // Converts to string.
        operator string_t() const;
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    typedef eobject_ast_t<import_t *> import_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // The using namespace eobject.
    class using_namespace_t : public eobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef using_namespace_t * itype_t;

        // Constructors.
        using_namespace_t() = default;
        using_namespace_t(emname_t * ns, const name_t & alias)
            : ns(ns), alias(alias) { }

        // Namespace.
        emname_t * ns    = nullptr;

        // Alias name.
        name_t     alias = name_t::null;

        // using static System.Math; : `ns` is a type, its static members are names of the code.
        bool       is_static = false;

        // Converts to string.
        operator string_t() const;
        virtual const string_t to_string() const override { return (string_t)*this; }
    };

    typedef eobject_ast_t<using_namespace_t *> using_namespace_ast_t;

}   // namespace X_ROOT_NS::modules::core

#include <modules/core/__xil.h>

namespace X_ROOT_NS::modules::core {

    // The body of a method.
    // Compisited by statements.
    // The delimiters of a block as the language wrote them: the braces of C#, the line of the header and the End of Visual Basic. The compiler does not know
    // what they are: the language that read the block tells their places (code units; the file is null for a part that the language has not), and the debugger
    // stops at them.
    struct block_places_t
    {
        code_unit_t begin = code_unit_t(nullptr, 0, nullptr);
        code_unit_t end   = code_unit_t(nullptr, 0, nullptr);
    };

    class method_body_t : public eobject_t
    {
        typedef eobject_t __super_t;

    public:
        typedef method_body_t * itype_t;

        // Constructor.
        method_body_t() = default;

        // Constructor.
        method_body_t(variable_region_t * variable_region)
            : variable_region(variable_region)
        { }

        // Constructor.
        method_body_t(std::initializer_list<statement_t *> initializer,
            variable_region_t * variable_region = nullptr)
            : statements(initializer), variable_region(variable_region)
        { }

        // Statements.
        statements_t statements;

        // Current variable region.
        variable_region_t * variable_region = nullptr;

        // The delimiters of the body.
        block_places_t places;

        // Pushes statements after the first count ones.
        template<typename _statements_t>
        void push_after(_statements_t & statements, size_t count)
        {
            this->statements.eobjects.insert(statements, count < this->statements.size()? count : this->statements.size());
        }

        // Pushes statements at front.
        template<typename _statements_t>
        void push_front(_statements_t & statements)
        {
            this->statements.push_front(statements);
        }

        // Pushes a statement at front.
        void push_front(statement_t * statement)
        {
            _A(statement != nullptr);

            statement_t * statements[] = { statement };
            this->statements.push_front(statements);
        }

        // Pushes statements at back.
        template<typename _statements_t>
        void push_back(_statements_t & statements)
        {
            std::copy(
                statements.begin(), statements.end(), std::back_inserter(this->statements)
            );
        }

        // Pushes a statement at back.
        void push_back(statement_t * statement)
        {
            _A(statement != nullptr);
            this->statements.push_back(statement);
        }
    };

    typedef eobject_ast_t<method_body_t *> method_body_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Method inline types
    X_ENUM(method_inline_type_t)

        // Default, auto determined.
        default_ = __default__,

        // Always inline.
        always,

        // Never inline.
        never,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    class local_variable_t;
    class iterator_info_t;
    class xil_buffer_t;
    class xil_pool_t;

    struct default_mt_template_t;
    typedef uint16_t __assembly_layout_version_t;

    // Assembly layout, be used reading information of a assembly.
    template<
        typename spool_t, __assembly_layout_version_t lv, typename mt_template_t
    > class assembly_layout_t;

    typedef class assembly_layout_t<al::spool_t, 0, default_mt_template_t> __assembly_layout_t;

    //-------- ---------- ---------- ---------- ----------

    // Local variable defination in method.
    struct local_variable_defination_t
    {
        // Variable type, ref_t is a type reference in assembly.
        ref_t       type;

        // Variable index defination in method.
        msize_t     index;

        // The variable is a temporary one of the compiler (defined when a statement is compiled, after all the variables
        // of the blocks): it has a place of its own, it does not share the one of the other variables. It is the highest
        // bit of the index in the assembly.
        bool        is_temp = false;

        // The highest bit of the index.
        static const msize_t temp_flag = 0x8000;

        // Write the local variable as xil to buffer.
        void write(__assembly_layout_t & layout, xil_buffer_t & buffer);
    };

    //-------- ---------- ---------- ---------- ----------

    // Method stub type. Components of method.
    X_ENUM(method_stub_type_t)

        // Empty.
        empty           = __default__,

        // Variable definations.
        variable        = 1,

        // Switch-case table.
        switch_table    = 2,

        // Xil blocks.
        xil_block       = 3,

        // commands.
        xil             = 15,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Method stub, the method headers.
    // Description parts of method.
    struct method_stub_t
    {
        method_stub_t() = default;
        method_stub_t(method_stub_type_t type)
            : __type((byte_t)type), __data1(0), __data2(0), __data3(0)
        { }

        byte_t      __type      : 4;
        byte_t      __data1     : 4;
        uint8_t     __data2;
        uint16_t    __data3;

        // Stub type.
        method_stub_type_t type() const { return (method_stub_type_t)__type; }

        // Write the method stub to a buffer.
        void write(xil_buffer_t & buffer);
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    namespace
    {
        // Method stub.
        template<method_stub_type_t _type>
        struct __t_method_stub_t : method_stub_t
        {
            typedef method_stub_t __super_t;

            // Constructor.
            __t_method_stub_t() : __super_t(_type) { }

            static const method_stub_type_t __type__ = _type;
        };

        // Method stub with count.
        template<method_stub_type_t _type>
        struct __t_count_method_stub_t : __t_method_stub_t<_type>
        {
            // Constructor.
            __t_count_method_stub_t(uint16_t count)
            {
                this->__data3 = count;
            }

            // Returns count.
            uint16_t count() const { return this->__data3; }

            // Sets count.
            void set_count(uint16_t count) { this->__data3 = count; }
        };
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Method variable stub.
    struct method_variable_stub_t : __t_count_method_stub_t<method_stub_type_t::variable>
    {
        typedef __t_count_method_stub_t<method_stub_type_t::variable> __super_t;
        using __super_t::__super_t;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Method switch-case table stub.
    struct method_switch_table_stub_t : __t_count_method_stub_t<method_stub_type_t::switch_table>
    {
        typedef __t_count_method_stub_t<method_stub_type_t::switch_table> __super_t;
        using __super_t::__super_t;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef int local_label_t;

    // A switch-case row.
    struct switch_row_t
    {
        switch_row_t() = default;
        switch_row_t(int32_t value, local_label_t label)
            : value(value), label(label) { }

        int32_t     value;
        int32_t     step    = 0;

        local_label_t label;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Switch-case table header.
    struct switch_table_header_t
    {
        // Constructors.
        switch_table_header_t() = default;
        switch_table_header_t(uint16_t count) : count(count), __reserved__(0) { }

        // Switch-case counts.
        uint16_t    count;
        uint16_t    __reserved__;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Switch table.
    struct switch_table_t : switch_table_header_t
    {
        typedef switch_table_header_t __super_t;

        // Constructors.
        switch_table_t() = default;
        switch_table_t(int index, int count) : __super_t(count), index(index) { }

        // Switch-table index
        int             index;

        // Label default.
        local_label_t   default_label = 0;

        // Label default jmp position.
        int32_t         default_step  = 0;

        // Jmp xil. ?
        xil_t *         jmp_xil = nullptr;

        // Switch-case rows.
        switch_row_t    rows[0];

        // Returns the begin row iterator.
        switch_row_t * begin() const { return (switch_row_t *)rows; }

        // Returns the end row iterator.
        switch_row_t * end()   const { return (switch_row_t *)rows + count; }

        // Writes the switch-table to a buffer.
        void write(xil_buffer_t & buffer);
    };

    //-------- ---------- ---------- ---------- ----------

    // Method xil block stub.
    struct method_xil_block_stub_t : __t_count_method_stub_t<method_stub_type_t::xil_block>
    {
        typedef __t_count_method_stub_t<method_stub_type_t::xil_block> __super_t;

        using __super_t::__super_t;
    };

    //-------- ---------- ---------- ---------- ----------

    // Xil block types.
    X_ENUM(method_xil_block_type_t)

        // When specified exception raised.
        catch_,

        // When leaved from protected block.
        finally_,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Method xil block.
    struct method_xil_block_t
    {
        method_xil_block_type_t type = method_xil_block_type_t::__default__;
        uint8_t     __reserved_1__  = 0;
        uint16_t    __reserved_2__  = 0;

        uint32_t    xil_start   = 0;
        uint32_t    xil_end     = 0;
        uint32_t    entry_point = 0;

        ref_t       relation_type = ref_t::null;

        // Converts to string.
        operator string_t() const;
    };

    //-------- ---------- ---------- ---------- ----------

    // Method xil stub.
    struct method_xil_stub_t : __t_method_stub_t<method_stub_type_t::xil>
    {
        typedef __t_method_stub_t<method_stub_type_t::xil> __super_t;
    };

    //-------- ---------- ---------- ---------- ----------

    // Switch-case manager.
    class switch_manager_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructors.
        switch_manager_t() : __heap(_T("switch_manager")) { }

        // Appends table with row count.
        switch_table_t * append_table(int row_count);

        // Commits it.
        void commit(statement_compile_context_t & ctx);

        // Write the switch-case to a buffer.
        void write(xil_buffer_t & buffer);

        // Calls the function with the label of each case and each default.
        template<typename _f_t> void each_label(_f_t f)
        {
            for (switch_table_t * table : __tables)
            {
                f(table->default_label);

                for (switch_row_t * row = table->begin(); row != table->end(); row++)
                    f(row->label);
            }
        }

        X_TO_STRING_IMPL(_T("switch_manager_t"))

    private:
        int __tbl_index = 0;
        al::xheap_t __heap;
        al::svector_t<switch_table_t *, 2> __tables;
    };

    //-------- ---------- ---------- ---------- ----------

    typedef chain_node_t<local_variable_t> local_variable_chain_node_t;

    // Local variables.
    class local_variables_t
    {
        typedef local_variable_chain_node_t __node_t;

    public:
        // Write loca variables to a buffer.
        void write(__assembly_layout_t & layout, xil_buffer_t & buffer) const;

        // Appends a variable.
        __node_t ** head_addr() _NE { return &__head; }

        // Enumerate all local variables.
        void each(std::function<void (local_variable_t *)> f) const;

        // Returns count of variables.
        size_t size() const _NE;

        // Returns whether it's empty.
        bool empty() const _NE { return __head == nullptr; }

        // Converts to string.
        operator string_t() const;

    private:
        __node_t * __head = nullptr;
    };

    //-------- ---------- ---------- ---------- ----------

    // Method compiles controller.
    X_INTERFACE method_compile_controller_t
    {
        // Returns whether specified code need optimized.
        virtual bool optimize(int code) = 0;

        // A default controller.
        static method_compile_controller_t * default_();
    };

    //-------- ---------- ---------- ---------- ----------
    // typex_t

    struct typex_t : compare_operators_t<typex_t, void *>
    {
        typedef generic_arg_type_t __gatype_t;

        typex_t() _NE : __v(nullptr) { }
        typex_t(type_t * type) _NE : __v(type) { }
        typex_t(type_t * type, __gatype_t atype) _NE : __v(al::incorp(type, atype)) { }
        typex_t(type_t * type, param_type_t ptype) _NE : __v(al::incorp(type, ptype)) { }
        typex_t(param_t * param) : __v(al::incorp(param->get_type(), param->ptype)) { }

        type_t *  type() const _NE     { return incorp_p((type_t *)__v);  }
        __gatype_t atype() const _NE   { return incorp_v<__gatype_t>(__v); }
        param_type_t ptype() const _NE { return (param_type_t)atype(); }

        operator type_t * () const _NE     { return type(); }
        operator __gatype_t () const _NE   { return atype(); }
        operator param_type_t () const _NE { return ptype(); }
        operator void *   () const _NE     { return __v; }

        // Converts to string.
        operator string_t() const;

    private:
        void * __v;
    };

    // Type collection.
    typedef __vector_t<typex_t> type_collection_t;

    // Converts generic arguments to a type collection.
    type_collection_t to_type_collection(generic_args_t * args);

    // Fill generic arguments to a type collection.
    void fill_type_collection(type_collection_t & tc, generic_args_t * args);

    //-------- ---------- ---------- ---------- ----------

    // Context for compile a method.
    class method_compile_context_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructors.
        method_compile_context_t(__assembly_layout_t & layout,
             xil_buffer_t & buffer, xil_pool_t & xil_pool, logger_t & logger,
             method_compile_controller_t * controller = method_compile_controller_t::default_())
            : layout(layout), xil_pool(xil_pool), buffer(buffer), logger(logger)
            , controller(controller? controller : method_compile_controller_t::default_())
        { }

        __assembly_layout_t &   layout;
        xil_buffer_t &          buffer;
        xil_pool_t &            xil_pool;
        logger_t &              logger;

        method_compile_controller_t * const controller;

        X_TO_STRING_IMPL(_T("method_compile_context_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // Param type collection.
    X_INTERFACE param_types_t
    {
        // Returns type count.
        virtual size_t param_count() const = 0;

        // Returns type at specified index.
        virtual typex_t param_type_at(size_t index) const = 0;

        // Returns vtype at specified index.
        vtype_t param_vtype_at(size_t index) const;

        // Returns the param at the specified index (default value, params), nullptr if the
        // types have no param objects.
        virtual param_t * param_object_at(size_t index) const { return nullptr; }
    };

    //-------- ---------- ---------- ---------- ----------

    // Base class of method.
    X_INTERFACE method_base_t : public param_types_t
    {
        // Returns name.
        virtual name_t get_name() const = 0;

        // Returns this family.
        virtual member_family_t this_family() const = 0;

        // Returns the method of interface defination.
        virtual type_t * get_owner_type() = 0;

        // Returns host type of this method.
        virtual type_t * get_host_type() = 0;

        // Returns method trait.
        virtual method_trait_t get_trait() const = 0;

        // Returns the return type of this method.
        virtual type_t * get_type() = 0;

        // Returns original type, returns generic param type if it's a generic_method.
        virtual type_t * get_original_type() { return get_type(); }

        // Returns Decorates.
        virtual decorate_t * get_decorate() = 0;

        // Returns access value.
        virtual access_value_t get_access_value() = 0;

        // Converts to a string.
        virtual const string_t to_string() const = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    class method_variable_t;

    // General method.
    class method_t : public method_base_t, public __named_member_t
    {
        friend class variable_region_t;
        typedef method_base_t __super_t;

    public:
        typedef method_t * itype_t;

        type_name_t *       owner_type_name = nullptr;      // Interface type defined the method.
        std::vector<type_name_t *> implements_type_names;   // Interface types of the methods that it implements: the name may differ (VB: Implements IShape.Area, IDrawable.Draw).
        std::vector<name_t> implements_names;                // Names of the methods of the interfaces that it implements (the same order).
        type_name_t *       type_name       = nullptr;      // Returns type of the method.
        generic_params_t *  generic_params  = nullptr;      // Generic parameters.
        params_t *          params          = nullptr;      // Params.
        method_body_t *     body            = nullptr;      // Method body.
        method_variable_t * variable        = nullptr;      // Relation variable.

        generic_constraints_t * constraints =  nullptr; // Generic constraints.

        // The condition on the values of the generic params that are constants (where N >= 0 and N <= 100); null when there is none.
        value_constraint_t * value_constraint = nullptr;

        // Method trait.
        method_trait_t      trait           = method_trait_t::__default__;

        // Method inline type, inline, noinline or default.
        method_inline_type_t inline_type    = method_inline_type_t::default_;

        // The constructor of a class that has a primary constructor: the first statements of the body assign the parameters to the fields, they are before
        // the initial values of the fields (that use the parameters).
        size_t primary_assign_count = 0;

        // Whether it is the method of a lambda.
        bool is_lambda = false;

        // The params of the lambda have no types: they are those of the delegate.
        bool lambda_implicit = false;

        // The lambda uses local variables of the method that has it: the object of its delegate
        // is made by this expression, it is an object of a class that has the values of them.
        expression_t * lambda_env_new = nullptr;

        // The variables of the method that has the lambda that its environment has (the field of the environment that has each): the
        // calls of a local function that is declared later make its environment from them.
        std::vector<std::pair<variable_t *, variable_t *>> lambda_variable_map;

        // The class of that environment, and its field that has the object of the method that made the lambda (this of it): the members
        // of the object are reached through it, as the object of the lambda is the environment. It is null when the lambda does not
        // have the object.
        type_t * lambda_env_type = nullptr;
        field_t * lambda_this_field = nullptr;

        // The method of a state machine (an iterator, a method that awaits) that has the lambda, or that has the lambda that has this one:
        // the lambda shares the variables of that method that it modifies (see lambda_ast_node_t).
        method_t * lambda_state_method = nullptr;

        // The method that is a local function that has type params (T Id<T>(T x) => x;): the name that it has in the code, and the names of the variables
        // and the params of the method that has it (it cannot use them: it is a method of the type).
        name_t                 generic_local_name = name_t::null;
        std::vector<name_t> *  generic_local_outer = nullptr;

        // The variable of the method is not defined when the method is walked: the lambda
        // is walked where the variables of the method that has it are seen.
        bool lambda_walk_inside = false;

        // The body of the lambda is a block that returns no value: a lambda that is called at once
        // returns void.
        bool lambda_no_value = false;

        // The body of the lambda is written  => ref expression .
        bool lambda_ref_body = false;

        // The return type of a lambda that is not converted to a delegate is made from what its
        // returns return: it is the type that all of them are converted to.
        bool lambda_return_inferred = false;

        // The items of the walk of the lambda, that are walked when its type is needed.
        void * lambda_pending = nullptr;

        // The names of the variables that the lambda uses: a lambda in it uses them too.
        std::vector<name_t> lambda_captured_names;

        // The statements that are run at the start of the method: they make the cells of the params that lambdas modify.
        std::vector<statement_t *> lambda_prologue;

        // The arithmetic of the method raises on overflow: a lambda in checked(...) or
        // checked { ... }, 0 is not set, 1 is checked, 2 is unchecked.
        int checked_mode = 0;

        // The expression that is the body of a lambda, null for a block. It is a lambda too
        // when the lambda returns a lambda: (int a) => (int b) => b.
        expression_t * lambda_expression = nullptr;

        // The method that does the work of an iterator, see type_ast_node_t: the local
        // variables are fields of the state object, that is its first param.
        object_t * iterator_info = nullptr;       // An iterator_info_t of the compiler.

        // Relation property or event.
        member_t * relation_member = nullptr;

        // Returns name.
        virtual name_t get_name() const override { return name; }

        // Returns a prototype name.
        virtual string_t to_prototype() const override;

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::general;
        }

        // Returns this member type.
        virtual member_type_t this_type() override final
        {
            return member_type_t::method;
        }

        // Returns generic param count.
        size_t generic_param_count() const
        {
            return generic_params? generic_params->size() : 0;
        }

        // Returns whether the method is a generic method.
        bool is_generic() const { return generic_param_count() > 0; }

        // Returns method trait.
        virtual method_trait_t get_trait() const override { return trait; }

        // Returns return type of the method.
        virtual type_t * get_type() override;

        // Returns original type, returns generic param type if it's a generic_method.
        virtual type_t * get_original_type() override;

        // Returns param count.
        virtual size_t param_count() const override
        {
            return params? params->size() : 0;
        }

        // Returns param type at specified index.
        virtual typex_t param_type_at(size_t index) const override;

        // Returns the param at the specified index.
        param_t * param_at(size_t index) const
        {
            _A(index < param_count());
            return (*params)[index];
        }

        // Returns the param at the specified index.
        virtual param_t * param_object_at(size_t index) const override
        {
            return (params != nullptr && index < params->size())? (*params)[index] : nullptr;
        }

        // Finds the param by the specified name.
        generic_param_t * find_param(const name_t & name);

        // Returns interface type defined the method.
        virtual type_t * get_owner_type() override
        {
            return owner_type_name? owner_type_name->type : nullptr;
        }

        // Returns host type of this method.
        virtual type_t * get_host_type() override
        {
            return host_type;
        }

        // Returns method decorate.
        virtual decorate_t * get_decorate() override { return decorate; }

        // Returns access value.
        virtual access_value_t get_access_value() override
        {
            return __named_member_t::get_access_value();
        }

        // Compile the method to xil.
        void compile(method_compile_context_t & ctx);

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }
        operator string_t() const;

        static const efamily_t __family__ = efamily_t::method;

    private:
        local_variables_t __local_variables;

        // Append generic params and params.
        void __append_params(stringstream_t & ss, bool include_param_name) const;
    };

    // Returns whether the method is a constructor or static constructor or destructor.
    X_INLINE bool is_constructor_or_destructor(method_t * method)
    {
        _A(method != nullptr);

        return method->trait == method_trait_t::constructor
            || method->trait == method_trait_t::static_constructor
            || method->trait == method_trait_t::destructor;
    }

    //-------- ---------- ---------- ---------- ----------
    // impl_method_t

    // Implemention method of generic method.
    // Converted all generic types with specified types.
    class impl_method_t : public method_t
    {
        typedef method_t __super_t;

    public:
        using __super_t::__super_t;

        // The raw general template method.
        method_t * raw = nullptr;

        // Type arguments.
        type_collection_t args;

        // The method of a generic param (t.Get(), where T : IFoo<T, int>): the type arguments of
        // the interface that has it.
        type_collection_t host_args;

        // Returns param count.
        virtual size_t param_count() const override;

        // Returns param type of specified index.
        virtual typex_t param_type_at(size_t index) const override;

        // Returns original type, returns generic param type if it's a generic_method.
        virtual type_t * get_original_type() override;

        // Builds with generic args.
        void build(method_t * raw, type_collection_t & args);

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::impl;
        }
    };

    //-------- ---------- ---------- ---------- ----------
    // generic_method_t

    // Generic method.
    class generic_method_t : public method_base_t, public eobject_t
    {
        typedef eobject_t __super_t;

    public:

        // Constructor.
        generic_method_t() = default;

        // Constructor.
        template<typename _type_collection_t>
        generic_method_t(method_t * template_, _type_collection_t && args, type_t * host_type)
            : template_(template_), args(std::forward<_type_collection_t>(args))
            , host_type(host_type)
        {
            _A(host_type != nullptr);
        }

        // Returns name.
        virtual name_t get_name() const override { return __template()->name; }

        // Returns the family.
        virtual member_family_t this_family() const _NE override
        {
            return member_family_t::generic;
        }

        // Returns method trait.
        virtual method_trait_t get_trait() const override
        {
            return __template()->get_trait();
        }

        // Returns interface type that defined the method.
        virtual type_t * get_owner_type() override;

        // Returns host type of this method.
        virtual type_t * get_host_type() override
        {
            return host_type;
        }

        // Returns the return type.
        virtual type_t * get_type() override;

        // Returns original type, returns generic param type if it's a generic_method.
        virtual type_t * get_original_type() override;

        // Returns param count.
        virtual size_t param_count() const override;

        // Returns param type of specified index.
        virtual typex_t param_type_at(size_t index) const override;

        // Returns the param at the specified index.
        virtual param_t * param_object_at(size_t index) const override;

        // Returns method decorate.
        virtual decorate_t * get_decorate() override
        {
            return __template()->get_decorate();
        }

        // Returns access value of specified member.
        virtual access_value_t get_access_value() override
        {
            return __template()->get_access_value();
        }

        // Converts to string.
        X_TO_STRING

        // General template.
        method_t * template_ = nullptr;

        // Generic type arguments.
        type_collection_t args;

        // Host type.
        type_t * host_type = nullptr;

    private:

        // Returns the count of the types of the params generic parameter, -1 if there is none.
        int __pack_count() const;

        // Returns general template.
        method_t * __template() const
        {
            _A(template_ != nullptr);
            return template_;
        }

        // Replace to real type if it's a general param.
        type_t * __revise_type(type_t * type) const;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Gets its general method.
    method_t * to_general(method_base_t * method);

    typedef eobject_ast_t<method_t *> method_ast_t;

    ////////// ////////// ////////// ////////// //////////

    class property_variable_t;

    // Property member.
    class property_t : public __named_member_t
    {
        typedef member_t __super_t;

    public:
        typedef property_t * itype_t;

        type_name_t *   owner_type_name = nullptr;  // Interface type defined the property.
        type_name_t *   type_name       = nullptr;  // Property type.
        params_t *      params          = nullptr;  // Index params.

        method_t *      get_method      = nullptr;  // The get method binded.
        method_t *      set_method      = nullptr;  // The set method binded.

        // The set method is an init: it is called only in an object initializer, in the
        // constructors of the type, and by itself (new T { Name = value }).
        bool            is_init_only    = false;

        property_variable_t * variable  = nullptr;  // Property variable.

        // Returns this type.
        virtual member_type_t this_type() override final
        {
            return member_type_t::property;
        }

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::general;
        }

        // Returns type of this member.
        virtual type_t * get_type() override { return to_type(type_name); }

        // Returns whether it's a index. ( name is empty )
        bool is_index() const { return name == name_t::null; }

        // Converts to stirng.
        virtual const string_t to_string() const override { return (string_t)*this; }
        operator string_t() const;

        static const efamily_t __family__ = efamily_t::property;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<property_t *> property_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Impl property.
    class impl_property_t : public property_t
    {
        typedef property_t __super_t;

    public:
        using __super_t::__super_t;

        property_t * raw = nullptr;

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::impl;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    class event_variable_t;
    class field_t;

    // Returns whether the field is a static field that each thread has its own copy of ([ThreadStatic]).
    bool is_thread_static_field(field_t * field);

    // Event member.
    class event_t : public __named_member_t
    {
        typedef __named_member_t __super_t;

    public:
        typedef event_t * itype_t;

        type_name_t *   owner_type_name = nullptr;  // Interface type defined ths event.
        type_name_t *   type_name       = nullptr;  // Event type.

        method_t *      add_method      = nullptr;  // The add method when add a delegate.
        method_t *      remove_method   = nullptr;  // The rmove method when remove a delegate.
        method_t *      raise_method    = nullptr;  // The raise method when the event is raised.

        // The field that keeps the handlers (a MulticastDelegate), when the event has no accessors
        // of its own (event Handler Changed;).
        field_t *       field           = nullptr;

        event_variable_t * variable     = nullptr;  // The event variable.

        // Returns this type.
        virtual member_type_t this_type() override final
        {
            return member_type_t::event;
        }

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::general;
        }

        // Returns type of this member.
        virtual type_t * get_type() override { return to_type(type_name); }

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }
        operator string_t() const;

        static const efamily_t __family__ = efamily_t::event;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<event_t *> event_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Impl event.
    class impl_event_t : public event_t
    {
        typedef event_t __super_t;

    public:
        using __super_t::__super_t;

        event_t * raw = nullptr;

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::impl;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    class field_variable_t;

    // Field member.
    class field_t : public __named_member_t
    {
        typedef __named_member_t __super_t;

    public:
        typedef field_t * itype_t;

        type_name_t *   type_name   = nullptr;  // Interface type defined the event.
        expression_t *  init_value  = nullptr;  // Initialize default value.
        msize_t         offset      = unknown_msize;    // Offset in it's type.
        bool            is_enum_item = false;   // It's an item of an enum: Red in enum Color { Red }.

        field_variable_t * variable = nullptr;  // Field variable.

        // Returns this type.
        virtual member_type_t this_type() override final
        {
            return member_type_t::field;
        }

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::general;
        }

        // Returns type of this member.
        virtual type_t * get_type() override { return to_type(type_name); }

        // Returns the size.
        msize_t get_size();

        // Returns type of this field.
        vtype_t get_vtype();

        // Returns whether it's a reference type.
        bool is_ref_type();

        // Converts a string.
        virtual const string_t to_string() const override { return (string_t)*this; }
        operator string_t() const;

        static const efamily_t __family__ = efamily_t::field;

    private:
        msize_t __size = unknown_msize;
        msize_t __get_size();
    };

    typedef eobject_ast_t<field_t *> field_ast_t;
    typedef eobjects_ast_t<field_t *> fields_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Impl field.
    class impl_field_t : public field_t
    {
        typedef field_t __super_t;

    public:
        using __super_t::__super_t;

        field_t * raw = nullptr;

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::impl;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Position field.
    class position_field_t : public field_t
    {
        typedef field_t __super_t;

    public:
        using __super_t::__super_t;

        int position = 0;

        virtual member_family_t this_family() const override
        {
            return member_family_t::position;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Param param of typedef.
    class type_def_param_t : public __named_type_t, public with_index_t
    {
        typedef __named_type_t __super_t;

    public:
        using __super_t::__super_t;

        typedef type_def_param_t * itype_t;

        bool    extends = false;

        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::type_def_param; }
        virtual ttype_t this_ttype() override final { return ttype_t::__unknown__; }
        virtual vtype_t this_vtype() override final { return vtype_t::__unknown__; }
        virtual mtype_t this_mtype() override final { return mtype_t::__unknown__; }

        // Returns member descripted by the args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by the args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Converts to string.
        virtual const string_t to_string() const override { return (string_t)*this; }

        // Returns the short name.
        virtual const string_t to_short_name() const override { return (string_t)*this; }

        // Returns the identity.
        virtual const string_t to_identity() const override { return _T("?") + _str(name); }
    };

    typedef eobject_ast_t<type_def_param_t *> type_def_param_ast_t;
    typedef indexed_eobjects_t<type_def_param_t *> type_def_params_t;
    typedef eobject_ast_t<type_def_params_t *> type_def_params_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // typedef member.
    class type_def_t : public __named_member_t
    {
        typedef __named_member_t __super_t;

    public:
        using __super_t::__super_t;

        typedef type_def_t * itype_t;

        type_name_t *       type_name  = nullptr;   // Type defined.
        type_def_params_t * params     = nullptr;   // Generic params.
        namespace_t *       namespace_ = nullptr;   // Its namespace, (When not defined in a type).

        // Returns this type.
        virtual member_type_t this_type() override final
        {
            return member_type_t::type_def;
        }

        // Returns type of this member.
        virtual type_t * get_type() override { return to_type(type_name); }

        // Resolves the type that it names now, in the place where it is declared: the code that uses the alias before the
        // walk got to it needs it (the base types of a class). Returns null when it cannot be resolved (it was told).
        virtual type_t * ensure_type(ast_walk_context_t & context) { return get_type(); }

        // Converts to a string.
        virtual const string_t to_string() const override { return (string_t)*this; }

        // Returns param count.
        size_t param_count() const
        {
            return params? params->size() : 0;
        }

        // Returns whether the last param is a pack (using Func<TRet, TArgs...> = Delegate<TRet, TArgs...>;): it takes
        // any count of arguments, none too.
        bool has_pack() const
        {
            return params != nullptr && params->size() > 0 && (*params)[params->size() - 1]->extends;
        }

        // The count of params that the alias is kept by: an alias that has a pack is apart from the ones that have as
        // many params as it has and no pack.
        static const size_t pack_key_offset = 0x10000;

        size_t key_param_count() const
        {
            return has_pack()? param_count() + pack_key_offset : param_count();
        }

        // Find param by specified name.
        type_def_param_t * find_param(const name_t & name);

        // Converts to string.
        operator string_t() const;
    };

    typedef eobject_ast_t<typename type_def_t::itype_t> type_def_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Impl typedef.
    class impl_type_def_t : public type_def_t
    {
        typedef type_def_t __super_t;

    public:
        using __super_t::__super_t;

        type_def_t * raw = nullptr;

        // Returns this family.
        virtual member_family_t this_family() const override
        {
            return member_family_t::impl;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Member collection.
    template<typename _member_t, size_t size>
    class __member_vector_t : public al::svector_t<_member_t, size>
    {
        typedef al::svector_t<_member_t, size> __super_t;

    public:
        using __super_t::__super_t;

        // Pushes a member to back.
        _member_t push_back(_member_t member)
        {
            _A(member != nullptr);

            __super_t::push_back(member);

            name_t name = member->get_name();
            __member_map[name] = member;
            __members_map.insert(std::make_pair(name, member));

            return member;
        }

        // Gets its name.
        _member_t get(name_t name)
        {
            auto it = __member_map.find(name);
            if (it == __member_map.end())
                return nullptr;

            return it->second;
        }

        // Enumerate all member with specified name.
        template<typename _f_t> _member_t each(name_t name, _f_t f)
        {
            for (auto it = __members_map.lower_bound(name),
                      it_end = __members_map.upper_bound(name); it != it_end; ++it)
            {
                if(!f(it->second))
                    return it->second;
            }

            return nullptr;
        }

    private:
        std::map<name_t, _member_t>         __member_map;
        std::multimap<name_t, _member_t>  __members_map;
    };

    //-------- ---------- ---------- ---------- ----------

    // Nest type member collection.
    template<size_t size>
    class __member_vector_t<type_t *, size> : public al::svector_t<type_t *, size>
    {
        typedef al::svector_t<type_t *, size> __super_t;
        typedef int __generic_args_count_t;

        typedef std::tuple<name_t, __generic_args_count_t> __key_t;

    public:
        using __super_t::__super_t;

        // Spushes a nest type to back.
        type_t * push_back(type_t * type);

        // Enumerate all nest types with specified name.
        template<typename _f_t>
        type_t * each(name_t name, _f_t f)
        {
            for (auto it = __type_map.lower_bound(name), it_end = __type_map.upper_bound(name);
                it != it_end; ++it)
            {
                if(!f(it->second))
                    return it->second;
            }

            return nullptr;
        }

        // Enumerate all nest types with specified name and generic param count.
        type_t * get(name_t name, int generic_param_count)
        {
            __key_t key(name, generic_param_count);
            for (auto it = __types_map.lower_bound(key), it_end = __types_map.upper_bound(key);
                it != it_end; ++it)
            {
                return it->second;
            }

            return nullptr;
        }

    private:
        std::multimap<name_t, type_t *> __type_map;
        std::multimap<__key_t, type_t *> __types_map;
    };

    //-------- ---------- ---------- ---------- ----------

    // Method member collection.
    template<size_t size>
    class __member_vector_t<method_t *, size> : public al::svector_t<method_t *, size>
    {
        typedef al::svector_t<method_t *, size> __super_t;
        typedef int __generic_args_count_t;
        typedef type_t * __owner_t;

        typedef std::tuple<name_t, __generic_args_count_t,  __owner_t> __key_t;

    public:
        using __super_t::__super_t;

        // Pushes a method to back.
        method_t * push_back(method_t * method)
        {
            _A(method != nullptr);

            __super_t::push_back(method);

            type_t * owner_type = method->get_owner_type();

            __method_map.insert(std::make_pair(
                __key_t(method->name, method->generic_param_count(), owner_type), method
            ));

            __method_map.insert(std::make_pair(
                __key_t(method->name, __unknown_size,  owner_type), method
            ));

            return method;
        }

        // Search methods by name, generic param count and it's owner type.
        // Applies them by calling function f.
        template<typename _f_t>
        method_t * each(name_t name, int generic_param_count, type_t * owner_type, _f_t f)
        {
            __key_t key(name, generic_param_count, owner_type);
            for (auto it = __method_map.lower_bound(key), it_end = __method_map.upper_bound(key);
                it != it_end; ++it)
            {
                if(!f(it->second))
                    return it->second;
            }

            return nullptr;
        }

        // Search methods by name, generic param count.
        // Applies them by calling function f.
        template<typename _f_t>
        method_t * each(name_t name, int generic_param_count, _f_t f)
        {
            return each(name, generic_param_count, (type_t *)nullptr, f);
        }

        // Search methods by name.
        // Applies them by calling function f.
        template<typename _f_t>
        method_t * each(name_t name, _f_t f)
        {
            return each(name, __unknown_size, f);
        }

        // Search methods by trait.
        // Applies them calling function f.
        template<typename _f_t>
        method_t * each(method_trait_t trait, _f_t f)
        {
            __ensure_init_trait_method_map();

            for (auto it = __trait_method_map.lower_bound(trait),
                it_end = __trait_method_map.upper_bound(trait); it != it_end; ++it)
            {
                if(!f(it->second))
                    return it->second;
            }

            return nullptr;
        }

    private:
        std::multimap<__key_t, method_t *> __method_map;
        std::multimap<method_trait_t, method_t *> __trait_method_map;

        // Ensure initialized the method map.
        void __ensure_init_trait_method_map()
        {
            if (__trait_method_map.empty())
            {
                for (method_t * method : *this)
                {
                    __trait_method_map.insert(std::make_pair(method->trait, method));
                }
            }
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // A slot of an interface of a type, and the method that implements it. The table of a
    // type has all the slots of all its interfaces (the ones of its base types and the super
    // interfaces too), in the order that the virtual table is built, so that no lookup by
    // name is needed after the compile.
    struct interface_impl_t
    {
        type_t *    interface_type   = nullptr;     // The interface that declares the method.
        method_t *  interface_method = nullptr;     // The method of the interface.
        method_t *  impl_method      = nullptr;     // The implementation: a method of the type, or of its base type.
                                                    // The interface method itself for a default one.
        bool        is_explicit      = false;       // Explicit implementation (IShape.Area).
        bool        is_default       = false;       // The type does not implement it: the interface has the body.
    };

    // General like type.
    class __general_type_like_base_t : public type_t
    {
        typedef type_t __super_t;

        template<typename t, size_t size = 2>
        using __list_t = owner_collection_t<type_t *, t, size, __member_vector_t<t, size>>;

    public:
        // Constructors
        __general_type_like_base_t()
            : methods(this), properties(this)
            , fields(this), events(this), nest_types(this), type_defs(this)
        { }

        using __super_t::get_member;

        typedef __vector_t<type_name_t *>     super_type_name_list_t;
        typedef __list_t<method_t *, 5>       method_list_t;
        typedef __list_t<property_t *, 5>     property_list_t;
        typedef __list_t<event_t *>           event_list_t;
        typedef __list_t<field_t *, 5>        field_list_t;
        typedef __list_t<type_t *>            nest_type_list_t;
        typedef __list_t<type_def_t *>        type_def_list_t;

        super_type_name_list_t  super_type_names;       // Super types
        method_list_t           methods;                // Methods
        property_list_t         properties;             // Properties
        field_list_t            fields;                 // Fields.
        event_list_t            events;                 // Events.
        nest_type_list_t        nest_types;             // Nest types.
        type_def_list_t         type_defs;              // Typedefs.

        std::vector<interface_impl_t> interface_impls;  // The implementations of the interface methods (class and struct).

        // Returns member descripted by specified args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by specified args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Checks whether it's duplicate.
        virtual member_t * check_duplicate(member_t * member) override;

        // Commits
        virtual void commit(eobject_commit_context_t & ctx) override;

        // Returns whether it is commited.
        bool committed() const { return __committed; }

        // Returns vsize.
        virtual msize_t get_vsize() override;

        // Returns count of reference types.
        virtual msize_t get_rcount() override;

        // Returns base type.
        virtual type_t * get_base_type() override;

        // Enum all super types. Applies each types for calling callback method.
        virtual type_t * each_super_type(each_super_type_callback_t callback) override;

        // Returns underlying type of enum type.
        vtype_t get_underlying_vtype();

    protected:

        msize_t __rcount = unknown_msize, __value_size = unknown_msize;

        class __transform_context_t;
        void __transform(__transform_context_t & tctx);

        // Adds the fields that the template has and this type has not.
        void __sync_fields(__transform_context_t & tctx);

        // Returns type of specified name.
        type_t * __type_at(general_type_t * template_, const type_collection_t & args,
                                                                name_t name) const;

        // Returns types of specified name. (for extends generic arguments)
        bool __types_at(general_type_t * template_, const type_collection_t & args,
                            name_t type_name, std::function<void (typex_t)> f);

    private:

        // Ensure size is initialized.
        void __ensure_size_initialize();
        bool __committed = false;

        typedef __transform_context_t __tctx_t;

        // Transform member to its implementation with type arguments.
        template<typename _members_t>
        void __transform_members(__tctx_t & tctx, _members_t & members, _members_t & out_members);

        // Transform typename to its implemenation with type arguments.
        type_name_t * __transform_type_name(__tctx_t & tctx, type_name_t * type_name);

        // Transform field to its implemenation with type arguments.
        field_t *     __transform_member(__tctx_t & tctx, field_t * field);

        // Transform method to its implemenation with type arguments.
        method_t *    __transform_member(__tctx_t & tctx, method_t * method);

        // Transform property to its implemenation with type arguments.
        property_t *  __transform_member(__tctx_t & tctx, property_t * property);

        // Transform event to its implemenation with type argumentss.
        event_t *     __transform_member(__tctx_t & tctx, event_t * event);

        // Transform nest type to its implemenation with type arguments.
        general_type_t * __transform_member(__tctx_t & tctx, type_t * nest_type);

        // Transform typedef to its implemenation with type arguments.
        type_def_t *  __transform_member(__tctx_t & tctx, type_def_t * type_def);

        // Transform type_name to its implemenation with type arguments.
        type_name_t * __transform_member(__tctx_t & tctx, type_name_t * type_name);

        // Transform params.
        params_t * __transform_params(__tctx_t & tctx, params_t * params);

        // Transform tuple type.
        void __transform_tuple_type(__tctx_t & tctx); 

        // Find type(s) of specified name.
        template<typename _pred_t, typename _f_t>
        bool __find_type(general_type_t * template_, const type_collection_t & args,
                                    _pred_t pred, _f_t f) const;
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface of core type implemention.
    X_INTERFACE type_impl_t : object_t
    {
        // Commit it.
        virtual void commit(eobject_commit_context_t & ctx, eobject_t * bind_object) = 0;

        static type_impl_t * default_();
    };

    ////////// ////////// ////////// ////////// //////////

    // General type.
    class general_type_t : public __general_type_like_base_t
    {
        typedef __general_type_like_base_t __super_t;

    public:
        using __super_t::__super_t;

        // Constructor.
        general_type_t() = default;

        name_t        name       = name_t::null;    // Name.
        assembly_t  * assembly   = nullptr;         // Its assembly.
        namespace_t * namespace_ = nullptr;         // Its namespace.

        generic_params_t * params = nullptr;        // Generic params.
        generic_constraints_t * constraints =  nullptr; // Generic constraints.

        // The condition on the values of the generic params that are constants (where N >= 0 and N <= 100); null when there is none.
        value_constraint_t * value_constraint = nullptr;

        // System.InlineArray<T, N>: the position (from 1) of the param that tells how many times the only field is repeated (N, the 2nd); 0 for the others.
        uint32_t inline_length = 0;

        type_impl_t * impl = type_impl_t::default_();   // Type implemenation for core types.

        vtype_t vtype = vtype_t::mobject_;          // vtype.
        ttype_t ttype = ttype_t::class_;            // ttype.
        mtype_t mtype = mtype_t::__default__;       // mtype.

        // Appends a member.
        void append_member(member_t * member);

        // Nest depth.
        size_t nest_depth() const;

        // Returns gtype, ttype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::general; }
        virtual ttype_t this_ttype() override final { return ttype; }
        virtual vtype_t this_vtype() override final;
        virtual mtype_t this_mtype() override final { return mtype; }

        // Returns the name of the type.
        virtual name_t get_name() const override { return name; }

        // Returns full name of the type.
        virtual const string_t to_full_name() const override;

        // Returns short name of the type.
        virtual const string_t to_short_name() const override;

        // Returns identity of the type.
        virtual const string_t to_identity() const override;

        // Returns param count.
        size_t params_count() const { return params? params->size() : 0; }

        // Returns param at specified position.
        generic_param_t * param_at(size_t index) const;

        // Returns if specified param count match this type.
        bool is_match(size_t params_count) const;

        // Returns whether it is has generic params.
        bool is_generic() const { return params_count() > 0; }

        // Returns if it has uncertain count params.
        bool uncertain_params() const;

        // Commits it.
        virtual void commit(eobject_commit_context_t & ctx) override;

        // Find param by name.
        generic_param_t * find_param(const name_t & name);

        // Returns vsize.
        virtual msize_t get_vsize() override;

        // Returns count of reference type.
        virtual msize_t get_rcount() override;

    private:
        bool __ensure_size_initialize();
    };

    //-------- ---------- ---------- ---------- ----------
    // generic_type_t

    // Generic type.
    class generic_type_t : public __general_type_like_base_t, public param_types_t
    {
        typedef __general_type_like_base_t __super_t;

    public:

        // Constructor
        generic_type_t() = default;

        // Constructor.
        template<typename _type_collection_t>
        generic_type_t(general_type_t * template_, _type_collection_t && args,
                                                    type_t * host_type = nullptr)
            : template_(template_), args(std::forward<_type_collection_t>(args))
        {
            this->host_type = host_type;
        }

        // General template type.
        general_type_t * template_ = nullptr;

        // Type arguments.
        type_collection_t args;

        // The depth of the generic types in this one: Int32 has 0, Box<Int32> has 1, Box<Pair<Int32, Int32>> has 2 (set by xpool_t).
        uint16_t nesting = 1;

        // The deepest generic type that the compiler makes: a type that has a member that gives a type of itself with a growing argument
        // (Box<T> has Box<Pair<K, T>> Wrap<K>()) makes instances without end, and the compiler runs out of memory.
        static const uint16_t max_nesting = 32;

        // Returns gtype.
        virtual gtype_t this_gtype() _NE override final { return gtype_t::generic; }

        // Returns ttype.
        virtual ttype_t this_ttype() _NE override final
        {
            return template_? template_->this_ttype() : ttype_t::__unknown__;
        }

        // Returns vtype.
        virtual vtype_t this_vtype() _NE override final
        {
            return template_? template_->this_vtype() : vtype_t::__unknown__;
        }

        virtual mtype_t this_mtype() _NE override final
        {
            return template_? template_->this_mtype() : mtype_t::__unknown__;
        }

        // Gets the name of the member.
        virtual name_t get_name() const override
        {
            return template_? template_->get_name() : name_t::null;
        }

        // Returns a prototype name.
        virtual string_t to_prototype() const override;

        // Commits it.
        void commit(eobject_commit_context_t & ctx) override;

        // Adds the fields that the template got after this type was committed: the fields of the
        // state object of an iterator are made when the code of its method is analyzed.
        void sync_template_fields();

        // Returns generic argument count.
        size_t argument_count() const _NE { return args.size(); }

        // Returns whether it has any typedef param.
        bool any_type_def_param() const _NE;

        // Returns type at specified index.
        type_t * type_at(size_t index) const;

        // Returns type of specified name.
        type_t * type_at(name_t name) const;

        // Returns param type count. (for delegate type)
        virtual size_t param_count() const override;

        // Returns type at specified index. (for delegate type)
        virtual typex_t param_type_at(size_t index) const override;

        // Returns fullname of the type.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Returns short name of the type.
        virtual const string_t to_short_name() const override;

        // Returns identity of the type.
        virtual const string_t to_identity() const override;

        // Returns whether it has no specified argument type.
        bool is_no_specialization() const { return al::all_of_empty(args); }

        // Returns whether is is partial specialization.
        bool is_partial_specialization() const { return al::any_of_empty(args); }
    };

    //-------- ---------- ---------- ---------- ----------
    // Implements of template<size_t size> __member_vector_t<type_t *, size>

    // Pushes a general nest type to back.
    template<size_t size>
    type_t * __member_vector_t<type_t *, size>::push_back(type_t * type)
    {
        _A(type != nullptr);
        __super_t::push_back(type);

        switch (type->this_gtype())
        {
            case gtype_t::general: {
                general_type_t * general_type = (general_type_t *)type;
                __type_map.insert(std::make_pair(general_type->name, type));
                __types_map.insert(std::make_pair(
                    __key_t(general_type->name, general_type->params_count()), type
                ));
            }   break;

            case gtype_t::generic: {
                generic_type_t * generic_type = (generic_type_t *)type;
                general_type_t * general_type = generic_type->template_;
                __type_map.insert(std::make_pair(general_type->name, type));
                __types_map.insert(std::make_pair(
                    __key_t(general_type->name, general_type->params_count()), type
                ));
            }   break;

            default:
                X_UNEXPECTED();
        }

        return type;
    }

    //-------- ---------- ---------- ---------- ----------
    // array_type_t

    typedef int16_t dimension_t;
    typedef al::svector_t<dimension_t, 2> dimensions_t;

    // Array type.
    class array_type_t : public type_t
    {
    public:

        // Constructor.
        array_type_t(type_t * base_type, type_t * element_type, dimension_t dimension)
            : base_type(base_type), element_type(element_type), dimension(dimension)
        {
            _A(base_type != nullptr);
        }

        type_t *    element_type  = nullptr;        // Element type of the array.
        type_t *    base_type     = nullptr;        // Base type.
        dimension_t dimension     = 1;              // Dimension.

        // Returns gtype, gtype, vtype.
        virtual gtype_t this_gtype() override final { return gtype_t::array;  }
        virtual ttype_t this_ttype() override final { return ttype_t::class_; }
        virtual vtype_t this_vtype() override final { return vtype_t::mobject_; }
        virtual mtype_t this_mtype() override final { return mtype_t::__default__; }

        // Returns name of the type.
        virtual name_t get_name() const override
        {
            return element_type? element_type->get_name() : name_t::null;
        }

        // Returns base type.
        virtual type_t * get_base_type() override { return base_type; }

        // Returns a prototype name, such as Int32[,].
        virtual string_t to_prototype() const override;

        // Returns member descripted by the args.
        virtual member_t * get_member(analyze_member_args_t & args) override;

        // Returns members descripted by the args.
        virtual void get_members(analyze_members_args_t & args) override;

        // Returns all members.
        virtual void get_all_members(members_t & out_members) override;

        // Checks whether it's duplicate.
        virtual member_t * check_duplicate(member_t * member) override;

        // Enum super types by applying each elements for callback function.
        virtual type_t * each_super_type(each_super_type_callback_t callback) override;

        // Commits it.
        virtual void commit(eobject_commit_context_t & ctx) override;

        // Returns vsize.
        virtual msize_t get_vsize() override;

        // Returns count of reference types.
        virtual msize_t get_rcount() override;

        // Returns full name of the array type.
        virtual const string_t to_full_name() const override { return (string_t)*this; }

        // Returns identity of the array type. e.g. System.Int32[] .
        virtual const string_t to_identity() const override;

    private:
        type_t * __base_type;
    };

    ////////// ////////// ////////// ////////// //////////
    // namespace

    class general_type_t;

    // Namespace eobject.
    class namespace_t : public with_attributes_object_t
                      , public with_decorate_object_t
                      , public eobject_t
    {
    public:
        typedef namespace_t * itype_t;

        typedef __vector_t<type_t *, 5>   type_list_t;
        typedef __vector_t<namespace_t *> namespace_list_t;
        typedef __vector_t<type_def_t *>  type_def_list_t;

        emname_t *          name        = nullptr;      // Name
        const mname_t *     full_name   = nullptr;      // Fullname
        type_list_t         types;                      // All types.
        namespace_list_t    namespaces;                 // Sub namespaces.
        type_def_list_t     type_defs;                  // All typedefs.

        // Append a type.
        void append_type(general_type_t * type);

        // Converts to string.
        operator string_t() const;
        virtual const string_t to_string() const override { return (string_t)*this; }

        static const efamily_t __family__ = efamily_t::namespace_;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    typedef eobject_ast_t<namespace_t *> namespace_ast_t;

    ////////// ////////// ////////// ////////// //////////

    // Finds the alias that a name with the count of arguments is, in a list of the aliases of a place: the alias that has as
    // many params and no pack wins, then the one with a pack that has the most params before it.
    template<typename _list_t>
    type_def_t * find_type_def_in(const _list_t & type_defs, const name_t & name, size_t arg_count)
    {
        type_def_t * pack = nullptr;

        for (type_def_t * type_def : type_defs)
        {
            if (type_def->name != name)
                continue;

            if (!type_def->has_pack())
            {
                if (type_def->param_count() == arg_count)
                    return type_def;
            }
            else if (type_def->param_count() <= arg_count + 1
                        && (pack == nullptr || pack->param_count() < type_def->param_count()))
            {
                pack = type_def;
            }
        }

        return pack;
    }

    // Finds the alias of a list that the other one would be a second of (the same name and the same kind of params).
    template<typename _list_t>
    type_def_t * find_same_type_def_in(const _list_t & type_defs, type_def_t * other)
    {
        for (type_def_t * type_def : type_defs)
        {
            if (type_def->name == other->name && type_def->key_param_count() == other->key_param_count())
                return type_def;
        }

        return nullptr;
    }

    ////////// ////////// ////////// ////////// //////////
    // document

    // Document eobject.
    class document_t : public eobject_t
    {
    public:

        // Adds a import eobject.
        void add_import(import_t * import)
        {
            _A(import != nullptr);
            __imports.push_back(import);
        }

        // Adds a using eobject.
        void add_using(using_namespace_t * using_namespace)
        {
            _A(using_namespace != nullptr);
            __using_namespaces.push_back(using_namespace);
        }

        // Applies all import eobjects for callback function.
        template<typename callback_t> void all_imports(callback_t callback)
        {
            al::for_each(__imports, callback);
        }

        // Returns all import eobjects.
        auto all_imports() { return _range(__imports); }

        // Applies all using namespace for callback function.
        template<typename callback_t> void all_using_namespaces(callback_t callback)
        {
            al::for_each(__using_namespaces, callback);
        }

        // Returns all using namespaces.
        auto all_using_namespaces() { return _range(__using_namespaces); }

        static const efamily_t __family__ = efamily_t::document;

    private:
        __vector_t<import_t *, 10> __imports;
        __vector_t<using_namespace_t *, 10> __using_namespaces;
    };

    typedef eobject_ast_t<document_t *> document_ast_t;

    ////////// ////////// ////////// ////////// //////////
    // module_t

    // Module eobject.
    class module_t : public eobject_t
    {
    public:

        // Register commit eobject that needed.
        void register_commit(eobject_t * eobj);

        // Commits it.
        virtual void commit(eobject_commit_context_t & ctx) override;

        static const efamily_t __family__ = efamily_t::module;

        // Converts to string.
        X_TO_STRING

    private:
        std::vector<eobject_t *> __need_commit_eobjects;
    };

    ////////// ////////// ////////// ////////// //////////
    // type_collection_cache_t

    typedef multikey_t<type_collection_t> type_collection_key_t;

    // Key of type collection.
    struct type_collection_id_t : compare_operators_t<type_collection_id_t, void *>
    {
        typedef void * __id_t;

        // Constructor.
        type_collection_id_t() : __id(nullptr) { }
        type_collection_id_t(__id_t id) : __id(id) { }

        // Returns the id.
        operator __id_t () const { return __id; }

        // Converts to string.
        operator string_t() const { return _F(_T("%1%"), __id); }

        __id_t __id;

        // Returns whether the id is empty.
        bool empty() const { return __id == nullptr; }
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Type collection cache.
    class type_collection_cache_t : public object_t
    {
        typedef type_collection_id_t  __tcid_t;
        typedef type_collection_key_t __key_t;

    public:

        // Returns type collection id.
        template<typename _type_collection_t>
        __tcid_t get_tcid(_type_collection_t && types)
        {
            if (types.empty())
                return __tcid_t(nullptr);

            if (types.size() == 1)
                return __tcid_t((void *)types[0]);

            auto r = __set.insert(__key_t(std::forward<_type_collection_t>(types)));
            return __tcid_t((void *)&(*r.first));
        }

        X_TO_STRING_IMPL(_T("type_collection_cache_t"))

    private:
        std::set<type_collection_key_t> __set;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Generic type cache key.
    typedef std::tuple<general_type_t *, type_collection_id_t, type_t *> generic_type_cache_key_t;
    typedef kv_object_t<generic_type_cache_key_t, generic_type_t *>  __generic_type_cache_t;

    // Array type cache key.
    typedef std::tuple<type_t *, dimension_t> array_type_cache_key_t;
    typedef kv_object_t<array_type_cache_key_t, array_type_t *> __array_type_cache_t;

    // Generic method cache key.
    typedef std::tuple<method_t *, type_collection_id_t, type_t *> generic_method_cache_key_t;
    typedef kv_object_t<generic_method_cache_key_t, generic_method_t *> __generic_method_cache_t;

    // Assembly reference cache key.
    class assembly_reference_t;
    typedef std::tuple<const mname_t *, const mname_t *> assembly_reference_cache_key_t;
    typedef kv_object_t<assembly_reference_cache_key_t, assembly_reference_t *>
                                                                __assembly_reference_cache_t;

    ////////// ////////// ////////// ////////// //////////

    // Extesion type collection.
    struct xtype_collection_t : no_copy_ctor_t
    {
    public:

        // Constructor.
        xtype_collection_t(const type_collection_t & types) : types(types) { }
        xtype_collection_t(const type_collection_t & types, type_collection_id_t tcid)
            : types(types), tcid(tcid)
        { }

        const type_collection_t & types;    // Type collections.
        type_collection_id_t      tcid;     // Type collection id.

        // Returns type collection.
        operator const type_collection_t & () const _NE { return types; }

        // Return size.
        size_t size()  const _NE { return types.size(); }

        // Returns whether the collection is empty.
        bool   empty() const _NE { return size() == 0;  }

        // Returns type collection id.
        type_collection_id_t get_tcid();
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Xpool, including all of the arguments for compiling.
    // Including string pool, memory management etc.
    class xpool_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructor
        xpool_t(memory_t * memory);

        // Initialize.
        void initialize();

        al::spool_t         spool;                      // String pool.
        memory_t * const    memory = nullptr;           // Memory management.

        // The caches of the pool (the names of types, the types that are made of others) are not made for threads: the syntax of the files is read in
        // parallel (concurrent_mode), what of the pool it uses is done with this lock.
        std::recursive_mutex mutex;
        __mname_cache_t *   mname_cache = nullptr;      // Mname cache.

        // Generic type cache.
        __generic_type_cache_t   * generic_type_cache   = nullptr;

        // Array type cache.
        __array_type_cache_t     * array_type_cache     = nullptr; 

        // Generic method cache.
        __generic_method_cache_t * generic_method_cache = nullptr;

        // Assembly reference cache.
        __assembly_reference_cache_t * assembly_reference_cache = nullptr;

        // Type collection.
        type_collection_cache_t type_collection;

        // Creates a new name_t object of specified string.
        name_t to_name(const char_t * s) { return name_t(spool.to_sid(s)); }

        // Creates a new name_t object of specified string.
        name_t to_name(const string_t & s) { return to_name(s.c_str()); }

        // Creates a new generic type.
        generic_type_t * new_generic_type(general_type_t * template_,
                                          xtype_collection_t & types, type_t * host_type);

        // Creates a new generic type.
        generic_type_t * new_generic_type(general_type_t * template_,
                                          type_collection_t & types, type_t * host_type);

        // Creates a new array type.
        array_type_t * new_array_type(type_t * element_type, dimension_t dimension);

        // Returns the type of a constant that is a generic argument (one for each value of a type).
        const_value_type_t * new_const_value_type(vtype_t value_vtype, int64_t value, type_t * enum_type = nullptr);

        // Returns the type of a constant that is calculated from generic params (one for each canonical expression of a type).
        const_expr_type_t * new_const_expr_type(vtype_t value_vtype, const std::vector<value_constraint_node_t> & nodes,
                                                const std::vector<type_t *> & params, const string_t & text);

        // Creates a new generic method.
        generic_method_t * new_generic_method(method_t * template_, type_collection_t & types,
                                          type_t * host_type);

        // Creates a new generic method.
        generic_method_t * new_generic_method(method_t * template_, xtype_collection_t & types,
                                          type_t * host_type);

        // Creates a new assembly reference.
        assembly_reference_t * new_reference(const mname_t * package_name, assembly_t * assembly);

        // Returns compile time attribute.
        attribute_t    * get_compile_time_attribute();

        // Returns type of the vtype.
        general_type_t * get_internal_type(vtype_t vtype);

        // Returns type of the value type.
        general_type_t * get_internal_type(value_type_t value_type);

        // Returns type of the name.
        general_type_t * get_internal_type(name_t name);

        // Returns System.Object type.
        general_type_t * get_object_type();

        // Returns System.Object type name.
        type_name_t * get_object_type_name();

        // Returns System.Void type.
        general_type_t * get_void_type();

        // Returns System.Array<> type.
        general_type_t * get_tarray_type();

        // Returns System.Array type.
        general_type_t * get_array_type();

        // Returns System.Dynamic type, the type of `dynamic`.
        general_type_t * get_dynamic_type();

        // Returns System.String type.
        general_type_t * get_string_type();

        // Returns System.Type type.
        general_type_t * get_type_type();

        // Returns System.Enum type.
        general_type_t * get_enum_type();

        // Returns System.Threading.Monitor type: the lock statement calls it.
        general_type_t * get_monitor_type();

        // Returns System.StringHelper type (the methods that the compiler calls for the strings that have holes and for the chains of +).
        general_type_t * get_string_helper_type();

        // Returns System.Struct type name: the base type of the structs.
        type_name_t * get_struct_type_name();

        // Returns System.Ptr type.
        general_type_t * get_ptr_type();

        // Returns System.Ptr<> type.
        general_type_t * get_tptr_type();

        // Returns System.InlineArray<T, N> type: Int32[4] is InlineArray<Int32, 4>; null while it is not made (the library is being compiled).
        general_type_t * get_inline_array_type();

        // Returns System.Ref<> type: what a method that returns ref T returns (the address of a T).
        general_type_t * get_tref_type();

        // Returns System.Delegate type.
        general_type_t * get_delegate_type();

        // Returns System.MulticastDelegate type.
        general_type_t * get_multicast_delegate_type();

        // Returns System.Collections.List<> type.
        general_type_t * get_list_type();

        // Returns System.Collections.IEnumerable<> type.
        general_type_t * get_ienumerable_type();

        // Returns System.Collections.IEnumerator<> type.
        general_type_t * get_ienumerator_type();

        // Returns System.Exception type.
        general_type_t * get_exception_type();

        // Returns System.Nullable<T> type: the type of int? and the others.
        general_type_t * get_nullable_type();

        // Returns System.Tuple<...> type.
        general_type_t * get_tuple_type();

        // Returns System.ITuple<...> type.
        general_type_t * get_ituple_type();

        // Returns System.Diagnostics.TraceAttribute type.
        general_type_t * get_trace_attribute_type();

        // Returns System.ThreadStaticAttribute type, null when the core library does not have it.
        general_type_t * get_thread_static_attribute_type();

        // Returns System.AttributeUsageAttribute type, null when the core library does not have it.
        general_type_t * get_attribute_usage_type();

        // Returns System.ObsoleteAttribute type, null when the core library does not have it.
        general_type_t * get_obsolete_attribute_type();

        // Returns System.Diagnostics.ConditionalAttribute type, null when the core library does not have it.
        general_type_t * get_conditional_attribute_type();

        // Returns the caller attribute type: 0 CallerMemberNameAttribute, 1 CallerFilePathAttribute,
        // 2 CallerLineNumberAttribute (System.Runtime.CompilerServices); null when the core library does not have it.
        general_type_t * get_caller_attribute_type(int kind);

        // Returns System.Runtime.CompilerServices.ExtensionAttribute type, that marks the
        // extension methods, the classes that have them and the assemblies that have the classes.
        // It is null when the core assembly has not the type.
        general_type_t * get_extension_attribute_type();

        // Returns System.Compiler.Languages.LanguageAttribute type (a class of a language written in April),
        // and LanguageClassAttribute (the mark of its assembly). They are null when the core assembly has not them.
        general_type_t * get_language_attribute_type();
        general_type_t * get_language_class_attribute_type();

        // Returns System.DelegateDefaultAttribute: the default value of a param of a delegate type (null when the core assembly has not it).
        general_type_t * get_delegate_default_attribute_type();

        // Returns System.Runtime.CompilerServices.CompilerGeneratedAttribute type, that marks what
        // the compiler makes.
        general_type_t * get_compiler_generated_attribute_type();

        // Returns System.Reflection.ReflectionInfo type.
        general_type_t * get_reflection_info_type();

        // Returns System.Reflection.Assembly type.
        general_type_t * get_assembly_type();

        // Returns System.Reflection.Member type.
        general_type_t * get_member_type();

        // Returns System.Reflection.Method type.
        general_type_t * get_method_type();

        // Returns System.Reflection.Property type.
        general_type_t * get_property_type();

        // Returns System.Reflection.Event type.
        general_type_t * get_event_type();

        // Returns System.Reflection.Field type.
        general_type_t * get_field_type();

        // Returns System.Reflection.Parameter type.
        general_type_t * get_parameter_type();

        // Returns System.Reflection.GenericParameter type.
        general_type_t * get_generic_parameter_type();

        // Creates a new object.
        template<typename t, typename ... args_t> t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(memory, std::forward<args_t>(args) ...);
        }

        // Append a new type.
        void append_new_type(type_t * type);

        // Returns whether it's a core assembly.
        bool is_core_assembly(assembly_t * assembly);

        // Commit types.
        void commit_types(logger_t & logger);

        // Returns the typename of vtype.
        type_name_t * to_type_name(vtype_t vtype);

        // Returns the typename of type.
        type_name_t * to_type_name(type_t * type);

        // Returns cvalue_expression_t of specified cvalue.
        cvalue_expression_t * get_cvalue_expression(cvalue_t cvalue);

        // Returns decorate of specified value.
        decorate_t * to_decorate(decorate_value_t value);

        // Returns current xpool.
        static xpool_t & current()
        {
            _A(__current != nullptr);
            return *__current;
        }

        X_TO_STRING_IMPL(_T("xpool_t"))

    private:
        attribute_t * __compile_time_attribute = nullptr;
        std::queue<type_t *> __new_types;
        std::map<sid_t, general_type_t *> __new_system_type_dict;

        // Returns specified type with cache.
        general_type_t * __get_specified_type(const char_t * name, general_type_t * & __cache);

        general_type_t * __object_type      = nullptr;
        general_type_t * __void_type        = nullptr;
        general_type_t * __tarray_type      = nullptr;
        general_type_t * __array_type       = nullptr;
        general_type_t * __dynamic_type     = nullptr;
        general_type_t * __string_type      = nullptr;
        general_type_t * __type_type        = nullptr;
        general_type_t * __enum_type        = nullptr;
        general_type_t * __monitor_type     = nullptr;
        general_type_t * __string_helper_type = nullptr;
        general_type_t * __struct_type      = nullptr;
        type_name_t      __struct_type_name;
        general_type_t * __ptr_type         = nullptr;
        general_type_t * __tptr_type        = nullptr;
        general_type_t * __tref_type        = nullptr;
        std::map<std::tuple<int, int64_t, type_t *>, const_value_type_t *> __const_value_types;
        std::map<std::pair<int, string_t>, const_expr_type_t *> __const_expr_types;
        general_type_t * __inline_array_type = nullptr;
        general_type_t * __delegate_type    = nullptr;
        general_type_t * __multicast_delegate_type = nullptr;
        general_type_t * __list_type        = nullptr;
        general_type_t * __ienumerable_type = nullptr;
        general_type_t * __ienumerator_type = nullptr;

        general_type_t * __exception_type   = nullptr;
        general_type_t * __nullable_type    = nullptr;
        general_type_t * __tuple_type       = nullptr;
        general_type_t * __ituple_type      = nullptr;
        general_type_t * __trace_attribute_type = nullptr;
        general_type_t * __extension_attribute_type = nullptr;
        general_type_t * __thread_static_attribute_type = nullptr;
        general_type_t * __attribute_usage_type = nullptr;
        general_type_t * __obsolete_attribute_type = nullptr;
        general_type_t * __conditional_attribute_type = nullptr;
        general_type_t * __caller_attribute_types[3] = { nullptr, nullptr, nullptr };
        general_type_t * __language_attribute_type = nullptr;
        general_type_t * __language_class_attribute_type = nullptr;
        general_type_t * __delegate_default_attribute_type = nullptr;
        general_type_t * __compiler_generated_attribute_type = nullptr;

        general_type_t * __reflection_info_type = nullptr;
        general_type_t * __assembly_type    = nullptr;
        general_type_t * __member_type      = nullptr;
        general_type_t * __method_type      = nullptr;
        general_type_t * __property_type    = nullptr;
        general_type_t * __event_type       = nullptr;
        general_type_t * __field_type       = nullptr;
        general_type_t * __parameter_type   = nullptr;
        general_type_t * __generic_parameter_type = nullptr;

        type_name_t __object_type_name;

        sid_t __core_assembly_name = sid_t::null;

        // Vtype -> typename cache.
        std::map<vtype_t, type_name_t *> __vtype_type_name_map;

        // type_t * -> typename cache.
        std::map<type_t *, type_name_t *> __type_type_name_map;

        // decorate_value_t -> decorate_t * cache.
        std::map<decorate_value_t, decorate_t *> __decorate_map;

        class __cvalue_t : public cvalue_t
        {
        public:
            __cvalue_t(const cvalue_t & value)
            {
                *(cvalue_t *)this = value;
            }

            bool operator < (const __cvalue_t & other) const
            {
                if (value_type == cvalue_type_t::number && other.value_type == cvalue_type_t::number)
                {
                    if (number.type != other.number.type)
                        return number.type < other.number.type;

                    return number < other.number;
                }

                return *(cvalue_t *)this < *(cvalue_t *)&other;
            }
        };

        // cvalue_t -> cvalue_expression_t * cache.
        std::map<__cvalue_t, cvalue_expression_t *> __cvalue_expression_map;

        static xpool_t * __current; 
    };

    #define __XPool     xpool_t::current()
    #define __SPool     __XPool.spool
    #define __Memory    __XPool.memory

    // Returns whether it is a compile time attribute.
    X_INLINE bool is_compile_time_attribute(attribute_t * attr)
    {
        return __XPool.get_compile_time_attribute() == attr;
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Converts pool to mname operation context.
    X_INLINE mname_operate_context_t to_mname_operate_context()
    {
        return mname_operate_context_t(__XPool.spool, __XPool.memory, __XPool.mname_cache);
    }

    ////////// ////////// ////////// ////////// //////////
    // variable_t

    X_ENUM_(variable_type_t, 2)

        local           =   1 << 0,             // Local valiable in method.

        param           =   1 << 1,             // Param variable of method.

        field           =   1 << 2,             // Field variable of type.

        property        =   1 << 3,             // Property variable of type.

        event           =   1 << 4,             // Event variable of type.

        method          =   1 << 5,             // Method variable of type.

        array_index     =   1 << 6,             // Array index variable.

        property_index  =   1 << 7,             // Property index.

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Variable
    X_INTERFACE variable_t : object_t
    {
        // Returns variable name.
        virtual name_t get_name() const = 0;

        // Returns type of the varible.
        virtual type_t * get_type() = 0;

        // Returns this variable's type.
        virtual variable_type_t this_type() = 0;

        // Returns if it's allowd duplicate in a region, like methods.
        virtual bool allow_duplicate() = 0;

        // Returns whether this will call a method.
        virtual bool is_calling() = 0;

        // Execute the variable.
        virtual cvalue_t execute() = 0;

        // Returns vtype.
        virtual vtype_t get_vtype() = 0;

        // Returns relation member.
        virtual member_t * get_relation_member() { return nullptr; }

        // Returns whether it's a left value.
        virtual bool is_lvalue() = 0;

        // Write count.
        uint16_t write_count = 0;

        // Read count.
        uint16_t read_count = 0;
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    namespace
    {
        // Base class of variable.
        template<variable_type_t _type, bool _allow_duplicate = false>
        class __variable_base_t : public variable_t
        {
            typedef variable_t __super_t;

        public:

            // Returns this variable's type.
            virtual variable_type_t this_type() _NE override { return _type; }

            // Returns if it's allowd duplicate in a region, like methods.
            virtual bool allow_duplicate() _NE override { return _allow_duplicate; }

            // Returns whether this will call a method.
            virtual bool is_calling() _NE override { return false; }

            // Execute the variable.
            virtual cvalue_t execute() override
            {
                return cvalue_t::nan;
            }

            static const variable_type_t type = _type;
            static const bool allow_duplicate_ = _allow_duplicate;
        };

        // - - - - - - - - - - - - - - - - - - - - - - - - - -

        // Base class of index variable .
        template<variable_type_t _type>
        class __index_variable_base_t : public __variable_base_t<_type>
        {
            typedef __variable_base_t<_type> __super_t;

        public:
            __index_variable_base_t(arguments_t * arguments) : arguments(arguments)
            {
                _A(arguments != nullptr);
            }

            arguments_t * arguments = nullptr;

            dimension_t dimension() const
            {
                return arguments == nullptr? 0 : arguments->size();
            }

            // Returns whether this will call a method.
            virtual bool is_calling() _NE override { return true; }
        };
    }

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Local variable.
    class local_variable_t : public __variable_base_t<variable_type_t::local>
    {
    public:

        // Constructor.
        local_variable_t(type_name_t * type_name, name_t name)
            : type_name(type_name), name(name)
        {
            _A(type_name != nullptr);
            _A(name != name_t::null);
        }

        type_name_t *  type_name    = nullptr;          // Type of the variable.
        name_t         name         = name_t::null;     // Name of the variable.
        field_variable_t * hoisted  = nullptr;          // The field of the state object that holds it.
        bool           no_hoist     = false;            // It stays a local variable.

        // The variable that a lambda modifies is a field of a cell, an object that the method and the lambdas share (the
        // variable is the cell_local, a local variable of the method that declares it; its uses are the field cell_value).
        void *         definition   = nullptr;          // The item of the statement that defines it.
        method_t *     owner_method = nullptr;          // The method that defines it.
        local_variable_t * cell_local = nullptr;
        field_variable_t * cell_value = nullptr;

        // A local function: the method of its lambda. A call of the variable is a call of the method, when the lambda has no environment.
        void *         direct_source = nullptr;
        method_t *  (* direct_method_of)(void * source) = nullptr;

        // The method of the lambda of a local function, with or without an environment (see direct_method_of: the one for a call that
        // needs no delegate).
        method_t *  (* function_method_of)(void * source) = nullptr;

        // A local function that is declared in the block but the walk has not reached its declaration: the calls before it are
        // calls of its method, the delegate is not made yet.
        bool           function_pending = false;

        // The same for the analysis step, where the calls are analyzed: the calls analyzed before it are the ones before the declaration.
        bool           function_unanalyzed = false;

        // The code position of the declaration of a local function: a call that is written before it is a forward call.
        const char_t * function_position = nullptr;
        msize_t        identity     = unknown_msize;    // Identity of the variable.
        msize_t        index        = unknown_msize;    // Index of the variable.
        bool           is_temp      = false;            // A temporary variable of the compiler.
        bool           constant     = false;            // A constant variable.
        bool           inline_      = false;            // Cound be inline. ( only write/read once. )
        expression_t * expression   = nullptr;          // Constant initialize value.

        // Returns this variable's type.
        virtual type_t * get_type() override { return to_type(type_name); }

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns name of this variable.
        virtual name_t get_name() const override { return name; }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return true; }

        // Execute the variable.
        cvalue_t execute() override;

        // Converts to a string.
        X_TO_STRING
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Param variable.
    class param_variable_t : public __variable_base_t<variable_type_t::param>
    {
    public:

        // Constructor.
        param_variable_t(param_t * param) : param(param)
        {
            _A(param != nullptr);
        }

        // Param relation.
        param_t * param     = nullptr;

        // A param that a lambda modifies is a field of a cell, like a local variable (see local_variable_t::cell_local): the
        // cell is made, and holds the value of the param, at the start of the method.
        local_variable_t * cell_local = nullptr;
        field_variable_t * cell_value = nullptr;
        bool               cell_ready = false;          // The code that makes the cell is added to the method.

        // Returns type of the param.
        virtual type_t * get_type() override;

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns name of the param.
        virtual name_t get_name() const override
        {
            return param->name;
        }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return true; }

        // Converts to a string.
        X_TO_STRING
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Field variable.
    class field_variable_t : public __variable_base_t<variable_type_t::field>
    {
    public:

        // Constructor.
        field_variable_t(field_t * field) : field(field)
        {
            _A(field != nullptr);
        }

        // Relation field.
        field_t * field = nullptr;

        // The variable that is the object of the field, for the field of the state object of an
        // iterator: it is the first param of the method that does the work. (Null: this.)
        variable_t * hoist_base = nullptr;

        // Returns type of the field.
        virtual type_t * get_type() override
        {
            return to_type(field->type_name);
        }

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns relation member.
        virtual member_t * get_relation_member() override { return field; }

        // Retuns name of the field.
        virtual name_t get_name() const override
        {
            return field->name;
        }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return true; }

        // Execute the variable.
        virtual cvalue_t execute() override;

        // Converts to a string.
        X_TO_STRING
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Property variable.
    class property_variable_t : public __variable_base_t<variable_type_t::property>
    {
    public:

        // Constructor.
        property_variable_t(property_t * property) : property(property)
        {
            _A(property != nullptr);
        }

        // Relation property.
        property_t * property = nullptr;

        // The indexers (the properties that have params) can be overloaded.
        virtual bool allow_duplicate() _NE override { return property->params != nullptr; }

        // Returns type of the property.
        virtual type_t * get_type() override
        {
            return to_type(property->type_name);
        }

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns relation member.
        virtual member_t * get_relation_member() override { return property; }

        // Returns name of the property.
        virtual name_t get_name() const override
        {
            return property->name;
        }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return false; }

        // Returns whether this will call a method.
        virtual bool is_calling() _NE override { return true; }

        // Converts to a string.
        X_TO_STRING
    };

    //-------- ---------- ---------- ---------- ----------

    // Property index variable.
    class property_index_variable_t
        : public __index_variable_base_t<variable_type_t::property_index>
    {
        typedef __index_variable_base_t<variable_type_t::property_index> __super_t;

    public:

        // Constructor.
        property_index_variable_t(property_t * property, arguments_t * arguments)
            : __super_t(arguments), property(property)
        {
            _A(property != nullptr);
        }

        // Relation property.
        property_t * property = nullptr;

        // Returns type of the property index.
        virtual type_t * get_type() override
        {
            return to_type(property->type_name);
        }

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns relation member.
        virtual member_t * get_relation_member() override { return property; }

        // Returns name of the property.
        virtual name_t get_name() const override
        {
            return property->get_name();
        }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return false; }

        // Converts to a string.
        X_TO_STRING
    };

    //-------- ---------- ---------- ---------- ----------

    // Array index varible.
    class array_index_variable_t
        : public __index_variable_base_t<variable_type_t::array_index>
    {
        typedef __index_variable_base_t<variable_type_t::array_index> __super_t;

    public:

        // Constructor.
        array_index_variable_t(expression_t * body, type_t * element_type, arguments_t * arguments);

        // Main body of the array.
        expression_t * body = nullptr;

        // Element type of the variable.
        type_t * element_type = nullptr;

        // Returns type of the element in the array.
        virtual type_t * get_type() override;

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns name of the array index.
        virtual name_t get_name() const override;

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return true; }

        // Returns array type.
        type_t * get_array_type();

        // Converts to string.
        X_TO_STRING
    };

    //-------- ---------- ---------- ---------- ----------

    // Event variable.
    class event_variable_t : public __variable_base_t<variable_type_t::event>
    {
    public:

        // Constructor.
        event_variable_t(event_t * event) : event(event)
        {
            _A(event != nullptr);
        }

        // Relation event.
        event_t * event = nullptr;

        // Returns type of the event: the type of the handlers that are kept, a list, when it
        // has a field; the delegate type of it, when it is added or removed.
        virtual type_t * get_type() override;

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns relation member.
        virtual member_t * get_relation_member() override { return event; }

        // Returns name of the event.
        virtual name_t get_name() const override
        {
            return event->name;
        }

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return true; }

        // Converts to string.
        X_TO_STRING
    };

    //-------- ---------- ---------- ---------- ----------

    // Method variable.
    class method_variable_t : public __variable_base_t<variable_type_t::method, true>
    {
    public:

        // Constructor.
        method_variable_t(method_t * method);

        // Relation method.
        method_t * method = nullptr;

        // Returns type of the method.
        virtual type_t * get_type() override;

        // The type is made again by the next call, after the return type of a lambda is known.
        void reset_type() { __type = nullptr; }

        // Returns vtype.
        virtual vtype_t get_vtype() override;

        // Returns relation member.
        virtual member_t * get_relation_member() override { return method; }

        // Returns name of the method.
        virtual name_t get_name() const override;

        // Returns whether it's a left value.
        virtual bool is_lvalue() override { return false; }

        // Converters to string.
        X_TO_STRING

    private:
        type_t * __type = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    // Ast error codes.
    X_ENUM(ast_error_t)

        // Variable duplicated.
        variable_duplicated,

        // Unexpected variable defination.
        variable_defination_unexpected,

    X_ENUM_END

    ////////// ////////// ////////// ////////// //////////
    // variable_region_t

    // Variable region.
    class variable_region_t : public object_t
    {
        typedef local_variable_chain_node_t  __local_variable_t;

        std::vector<type_def_t *> __type_defs;

    public:

        // Constructor.
        variable_region_t(variable_region_t * previous,
                variable_type_t mask = (variable_type_t)0xFF, object_t * owner = nullptr);

        // Constructor.
        variable_region_t(variable_region_t * previous, variable_type_t mask, method_t * owner);

        // Previous variable region.
        variable_region_t * previous = nullptr;

        // Adds an alias that is declared in the block (using Name = Type; in a method).
        void add_type_def(type_def_t * type_def) { __type_defs.push_back(type_def); }

        // Finds the alias that this block declares and no other one of the blocks that it is in.
        type_def_t * find_type_def_here(const name_t & name, size_t arg_count) const
        {
            return find_type_def_in(__type_defs, name, arg_count);
        }

        // Finds the alias of the block that the other one would be a second of.
        type_def_t * find_same_type_def(type_def_t * other) const
        {
            return find_same_type_def_in(__type_defs, other);
        }

        // Finds the alias that the block, or the blocks that it is in, declares.
        type_def_t * find_type_def(const name_t & name, size_t arg_count)
        {
            for (variable_region_t * region = this; region != nullptr; region = region->previous)
            {
                if (type_def_t * type_def = region->find_type_def_here(name, arg_count))
                    return type_def;
            }

            return nullptr;
        }

        // Defines a local variable. The slot of a variable that is defined by an expression
        // (out int value, o is string s) is its own: the regions below the one that has it
        // were made before it, and they have used the slots that are after those of the variables
        // that were defined, the lifetimes overlap.
        local_variable_t * define_local(type_name_t * type_name, const name_t & name,
                bool constant = false, expression_t * expression = nullptr,
                bool own_slot = false);

        // Defines a param.
        param_variable_t * define_param(param_t * param);

        // Defines a field.
        field_variable_t * define_field(field_t * field);

        // Defines a property.
        property_variable_t * define_property(property_t * property);

        // Defines an event.
        event_variable_t * define_event(event_t * event);

        // Defines a method.
        method_variable_t * define_method(method_t * method);

        // Gets the variable of the name (the only one that is the same without the case, when the code ignores the case).
        variable_t * get(const name_t & name);

        // Returns current local index, usually used for temp name of new local variables.
        int current_local_index() { return __current_local_index(); }

        X_TO_STRING_IMPL(_T("variable_region_t"))

    private:
        std::multimap<name_t, variable_t *> __variables;    // Variable map.
        variable_type_t     __mask;                         // Variable mask.

        void * __last_local_variable; // The last local variable node.

        // Gets the variable of exactly the name, or the only one that is the same without the case.
        variable_t * __get_exact(const name_t & name);
        variable_t * __get_ignoring_case(const name_t & name);

        // The region of a method: its local variables are counted from 0, even if it is below
        // the region of another method, a lambda that sees the variables of the one that has it.
        bool __method_root = false;

        static const msize_t __empty_index = unknown_msize;
        msize_t __local_index = __empty_index, __local_identity = 0;

        // The slots that the regions of the method have used, the root has it.
        msize_t __max_local_index = 0;

        // Returns the region of the method.
        variable_region_t * __root_region();

        // Returns a slot that no region has used.
        msize_t __next_own_local_index();

        // Returns whether the varible type is supported.
        // Determined by __mask.
        bool __is_supported(variable_type_t type) const
        {
            return bit_has_flag(__mask, type);
        }

        // Returns whether the variable type is supported.
        bool __is_local_supported() const
        {
            return __is_supported(variable_type_t::local);
        }

        // Checks whether it has a variable with the same name in the region context.
        void __check_duplicate(variable_t * variable);

        // Returns next local identity.
        msize_t __next_local_identity();

        // Returns current local identity.
        msize_t & __current_local_identity();

        // Returns next local index.
        msize_t __next_local_index();

        // Returns current local index.
        msize_t & __current_local_index();

        // Creates a new variable.
        template<typename _variable_t, typename ... args_t>
        _variable_t * __new_variable(args_t && ... args);

        // Defines a new variable.
        template<typename _variable_t, typename ... args_t>
        _variable_t * __define(args_t && ... args);
    };

    ////////// ////////// ////////// ////////// //////////
    // ast_walk_context_layer_t

    // Ast walk context layer states.
    X_ENUM(ast_walk_context_layer_state_t)

        #define __Ls(name)  name = (int)efamily_t::name

        // Assembly
        __Ls(assembly),

        // Module
        __Ls(module),

        // Document
        __Ls(document),

        // Namespace
        __Ls(namespace_),

        // Type
        __Ls(type),

        // Method
        __Ls(method),

        // Property
        __Ls(property),

        // Event
        __Ls(event),

        // Field
        __Ls(field),

        // Typedef
        __Ls(type_def),

        // Region
        region,

        #undef __Ls

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    class ast_walk_context_t;

    // Ast walk context layer.
    X_INTERFACE ast_walk_context_layer_t
    {
        typedef ast_walk_context_t __context_t;
        typedef ast_walk_context_layer_t __layer_t, __self_t;
        typedef ast_walk_context_layer_state_t __layer_state_t;

        // Constructors.
        ast_walk_context_layer_t(__context_t & context, __self_t * previous,
                                                        object_t * owner = nullptr)
            : context(context), previous(previous)
        { }

        __context_t & context;
        __layer_t * previous = nullptr;     // Previous layer.

        // Gets the eobject of specified layer state.
        virtual void * get(__layer_state_t state) = 0;
    };

    //-------- ---------- ---------- ---------- ----------
    // assembly_loader_t

    // Interface for assembly loader.
    X_INTERFACE assembly_loader_t
    {
        // Load assembly by package name and assembly name.
        virtual assembly_t * load_assembly(
            const mname_t * package_name, const mname_t * assembly_name) = 0;
    };

    //-------- ---------- ---------- ---------- ----------
    // ast_walk_queue_t

    // Ast walk queue.
    template<typename element_t, size_t queue_size>
    class ast_walk_queue_t : public object_t
    {
        typedef object_t __super_t;
        static const size_t __queue_size = queue_size;

    public:

        // Constructor
        ast_walk_queue_t()
        {
            for (size_t index = 0; index < __queue_size; index++)
            {
                __qitems[index] = memory_t::new_obj<__queue_item_t>(&__qitems_pool);
            }
        }

        // Enque item with specified priory.
        void enque(element_t item, int priory)
        {
            _A(priory < __queue_size);

            __qitems[priory]->enque(item);
        }

        // Deque an item.
        bool deque(element_t * out_element)
        {
            for (; __qitem_index < __queue_size; __qitem_index++)
            {
                if (__qitems[__qitem_index]->deque(out_element))
                    return true;
            }

            return false;
        }

        X_TO_STRING_IMPL(_T("ast_walk_queue_t"))

    private:

        // Queue item.
        class __queue_item_t : public object_t
        {
        public:

            // Enque an element.
            void enque(element_t item)
            {
                __queue.push(item);
            }

            // Deque an element.
            bool deque(element_t * out_element)
            {
                if (__queue.empty())
                    return false;

                *out_element = __queue.front();
                __queue.pop();

                return true;
            }

            X_TO_STRING_IMPL(_T("__queue_item_t"))

        private:
            std::queue<element_t> __queue;
        };

        __queue_item_t * __qitems[__queue_size];
        pool_t __qitems_pool;
        size_t __qitem_index = 0;
    };

    //-------- ---------- ---------- ---------- ----------
    // ast_walk_context_t

    // Ast walk context.
    class ast_walk_context_t : public object_t, public no_copy_ctor_t
    {
        typedef ast_walk_context_layer_t        __layer_t;
        typedef ast_walk_context_layer_state_t  __layer_state_t;

        // Walk nodes.
        template<typename _module_ast_node_t>
        friend void ast_walk(ast_walk_context_t & walk_context,
                                const std::vector<ast_node_t *> & nodes);

    public:

        // Constructor.
        ast_walk_context_t(assembly_t & assembly,
            assembly_loader_t * assembly_loader, logger_t & logger, __layer_t * layer = nullptr
        );

        // Push a namespace.
        void push(namespace_t * namespace_);

        // Push a type.
        void push(type_t * type);

        // Push a type that has the variable region of another part of it (a partial type).
        void push(type_t * type, variable_region_t * region);

        // Push a method.
        void push(method_t * method);

        // Push a property.
        void push(property_t * property);

        // Push an event.
        void push(event_t * event);

        // Push a field.
        void push(field_t * field);

        // Push a typedef.
        void push(type_def_t * type_def);

        // Push a new region.
        void push_new_region();

        // Push a new document.
        document_t * push_new_document();

        // Push a new module.
        module_t * push_new_module();

        // Pop the top element.
        void pop();

        // Goes to the layer of the type, below that of the method, to walk a method that
        // cannot see the variables of the one that has it: a lambda. Returns the layer to go
        // back to with leave_type_level().
        ast_walk_context_layer_t * enter_type_level();

        // Goes back to the layer.
        void leave_type_level(ast_walk_context_layer_t * layer) { __current_layer = layer; }

        // Goes to a layer (the place where an alias is declared), returns the layer to go back to with leave_type_level().
        ast_walk_context_layer_t * enter_layer(ast_walk_context_layer_t * layer)
        {
            ast_walk_context_layer_t * saved = __current_layer;
            if (layer != nullptr)
                __current_layer = layer;

            return saved;
        }

        assembly_t & assembly;
        logger_t &   logger;

        // Creates a new object.
        template<typename t, typename ... args_t> t * new_obj(args_t && ... args)
        {
            return __xheap.new_obj<t>(std::forward<args_t>(args) ...);
        }

        // Returns current assembly.
        assembly_t * current_assembly()
        {
            return &assembly;
        }

        // Returns current module.
        module_t * current_module()
        {
            return (module_t *)__current_layer->get(__layer_state_t::module);
        }

        // Returns current document.
        document_t * current_document()
        {
            return (document_t *)__current_layer->get(__layer_state_t::document);
        }

        // Returns current namespace.
        namespace_t * current_namespace()
        {
            return (namespace_t *)__current_layer->get(__layer_state_t::namespace_);
        }

        // Returns current type.
        type_t * current_type()
        {
            return (type_t *)__current_layer->get(__layer_state_t::type);
        }

        // Returns current method.
        method_t * current_method()
        {
            return (method_t *)__current_layer->get(__layer_state_t::method);
        }

        // Returns current property.
        property_t * current_property()
        {
            return (property_t *)__current_layer->get(__layer_state_t::property);
        }

        // Returns current event.
        event_t * current_event()
        {
            return (event_t *)__current_layer->get(__layer_state_t::event);
        }

        // Returns current field.
        field_t * current_field()
        {
            return (field_t *)__current_layer->get(__layer_state_t::field);
        }

        // Returns current typedef.
        type_def_t * current_type_def()
        {
            return (type_def_t *)__current_layer->get(__layer_state_t::type_def);
        }

        // Returns current region.
        variable_region_t * current_region()
        {
            return (variable_region_t *)__current_layer->get(__layer_state_t::region);
        }

        // Returns current layer.
        __layer_t * current_layer() const { return __current_layer; }

        // Added to the analysis steps of the nodes that are delayed: the body of a lambda that has
        // no types of params is analyzed after the statements that give them.
        int delay_bias = 0;

        // The arithmetic of the node that is walked: 0 is not set by checked or unchecked, 1 is
        // checked, 2 is unchecked. The lambda has that of the place where it is.
        int checked_mode = 0;

        // The items of a lambda, that are delayed while it is walked: they are kept apart, and
        // walked together, when the type of the lambda is needed (a lambda that is called at once,
        // the type of a variable), or at the time of the lambda.
        class pending_t;

        // The items that are delayed after it are kept apart, till end_pending().
        pending_t * begin_pending();

        // Ends the items that are kept apart.
        void end_pending(pending_t * pending);

        // Walks the items that are kept apart, if they were not.
        void run_pending(pending_t * pending);

        // Delay walk specified node.
        // Push the node in the queue.
        void delay(ast_node_t * node, int step = 0, void * tag = nullptr)
        {
            // The steps from the analysis to the post analysis: the node is walked later with
            // its step.
            int priory = step;
            if (delay_bias != 0 && step >= 26 && step < 30)
                priory += delay_bias;

            __walk_item_t item { __current_layer, node, step, tag };

            // The steps before the analysis give the types of the params and the variables.
            if (__redirect != nullptr && priory >= 26 && priory < 30)
                __enque_pending(priory, item);
            else
                __walk_items.enque(item, priory);
        }

        // Returns the parent mname.
        const mname_t * parent_of(const mname_t * mname);

        // Returns the child of mname.
        const mname_t * child_of(const mname_t * mname);

        // Combines two mnames.
        const mname_t * combine(const mname_t * name1, const mname_t * name2);

        // Combines two mnames.
        const mname_t * combine(const mname_t * name1, const name_t & name2);

        // Load assembly by package name and assembly name.
        assembly_t * load_assembly(const mname_t * package_name, const mname_t * assembly_name);

        // Commit types.
        void commit_types();

        X_TO_STRING_IMPL(_T("ast_walk_context_t"))

    private:

        // Walk item
        struct __walk_item_t
        {
            __layer_t  *    layer;      // Current layer.
            ast_node_t *    node;       // Node
            int             step;       // The step identity.
            void *          tag;        // Argument.
        };

        pending_t * __redirect = nullptr;                   // The items are kept apart.
        void __enque_pending(int priory, const __walk_item_t & item);

        xheap_t __xheap;                                    // Memory management.
        __layer_t * __current_layer = nullptr;              // Current layer.
        assembly_loader_t * __assembly_loader;              // Assembly loader.
        ast_walk_queue_t<__walk_item_t, 32> __walk_items;   // Items to walk.

        std::map<const mname_t *, const mname_t *> __parent_mnames; // Parent names cache
        std::map<const mname_t *, const mname_t *> __child_mnames;  // Child names cache.

        // Combine names map.
        typedef std::tuple<const mname_t *, const mname_t *> __combine_name_key_t;
        std::map<__combine_name_key_t, const mname_t *> __combine_names;

        // Combine names map.
        typedef std::tuple<const mname_t *, name_t> __combine_name_key2_t;
        std::map<__combine_name_key2_t, const mname_t *> __combine_names2;

        // Assembly cache.
        typedef std::tuple<const mname_t *, const mname_t *> __assembly_cache_key_t;
        std::map<__assembly_cache_key_t, assembly_t *> __assembly_cache;

        // Push a new layer.
        template<typename layer_t, typename ... args_t>
        layer_t * __push_new_layer(args_t && ... args)
        {
            __current_layer = new_obj<layer_t>(*this,
                __current_layer, std::forward<args_t>(args) ...
            );

            return (layer_t *)__current_layer;
        }

        // Begin walk.
        void __walk();
    };

    class module_ast_node_t;

    // Walk ast nodes.
    template<typename _module_ast_node_t = module_ast_node_t>
    void ast_walk(ast_walk_context_t & walk_context, const std::vector<ast_node_t *> & nodes)
    {
        _module_ast_node_t * module_node = __XPool.new_obj<_module_ast_node_t>();

        for (ast_node_t * node : nodes)
        {
            module_node->append(node);
        }

        walk_context.delay(module_node);
        walk_context.__walk();
    }

    // Walk ast node from root.
    template<typename _module_ast_node_t = module_ast_node_t>
    void ast_walk(ast_walk_context_t & walk_context, ast_node_t * root)
    {
        _A(root != nullptr);

        ast_walk<_module_ast_node_t>(walk_context, std::vector<ast_node_t *>({ root }));
    }

    ////////// ////////// ////////// ////////// //////////
    // Class ast_node_t

    // Ast node.
    class ast_node_t : public eobject_t, public code_element_t
    {
    public:

        // Returns Ast value.
        virtual ast_value_t value() const = 0;

        // Returns child count.
        virtual size_t child_count() const = 0;

        // Returns ast node at specified index.
        virtual ast_node_t * child_at(size_t index) const = 0;

        // Sets ast node at specified index.
        virtual void set_child(size_t index, ast_node_t * node) = 0;

        // On walk the ast node.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag);

        // On commit it.
        virtual void on_commit() { }

        // Returns ast node at index.
        ast_node_t * operator[](size_t index) const
        {
            return child_at(index);
        }

        // Converts to a string.
        operator string_t() const
        {
            return this->to_string();
        }

        // Returns code position information.
        virtual const code_unit_t * get_code_unit() override
        {
            return code_unit;
        }

        const code_unit_t * code_unit = nullptr;

        // Parent node.
        ast_node_t * parent = nullptr;

        // How the names of the node are compared, by the language that made it: 0 as the node that has it (its parents), 1 with the case, 2 without it.
        int8_t case_mode = 0;
    };

    // Set when a node of a language that ignores the case is made (a compile of cs only never looks at the parents of its nodes).
    inline std::atomic<bool> ast_case_modes_used { false };

    // Whether the names of a node are looked up without the case: the language of the node says it (the nodes of the common rules take it from their
    // parents). A file that has no such language looks up with the case.
    inline bool ast_ignores_case(const ast_node_t * node)
    {
        const code_unit_t * cu = node == nullptr? nullptr : node->code_unit;
        if (cu == nullptr)
            return ignore_case_now();

        // No node of a language that ignores the case was made: nothing to look for.
        if (!ast_case_modes_used.load(std::memory_order_relaxed))
            return false;

        for (const ast_node_t * n = node; n != nullptr; n = n->parent)
        {
            if (n->case_mode != 0)
                return n->case_mode == 2;
        }

        return false;
    }

    ////////// ////////// ////////// ////////// //////////

    // Array ast node.
    template<size_t _child_count>
    class array_ast_node_t : public ast_node_t
    {
    public:
        using ast_node_t::ast_node_t;

        // Returns child count.
        virtual size_t child_count() const override { return _child_count; }

        // Returns ast node at specifed index.
        virtual ast_node_t * child_at(size_t index) const override
        {
            _A(index < _child_count);

            return __childs[index];
        }

        // Sets ast node at specified index.
        virtual void set_child(size_t index, ast_node_t * node) override
        {
            _A(index < _child_count);
            _A(node != nullptr);

            __childs[index] = node;
            node->parent = this;
        }

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return _T("[array ast]");
        }

    private:
        ast_node_t * __childs[_child_count];
    };

    ////////// ////////// ////////// ////////// //////////

    // A simple ast node with no child.
    class single_ast_node_t : public array_ast_node_t<0>
    {
    public:
        using array_ast_node_t<0>::array_ast_node_t;

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return _T("[single ast]");
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Multipy ast node with element value.
    template<element_value_t _value>
    class tsingle_ast_node_t : public single_ast_node_t
    {
    public:
        using single_ast_node_t::single_ast_node_t;

        // Returns the element value.
        virtual element_value_t value() const { return _value; }
    };

    ////////// ////////// ////////// ////////// //////////

    // Multipy ast node.
    class multipy_ast_node_t : public ast_node_t
    {
    public:
        using ast_node_t::ast_node_t;

        // Returns child count.
        virtual size_t child_count() const override;

        // Returns ast node at specified index.
        virtual ast_node_t * child_at(size_t index) const override;

        // Sets ast node at specified index.
        virtual void set_child(size_t index, ast_node_t * node) override;

        // Append a ast node.
        void append(ast_node_t * node);

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return _T("[multipy ast]");
        }

    private:
        std::vector<ast_node_t *> __childs;
    };

    //-------- ---------- ---------- ---------- ----------

    // Multipy ast node with element value.
    template<element_value_t _value>
    class tmultipy_ast_node_t : public multipy_ast_node_t
    {
    public:
        using multipy_ast_node_t::multipy_ast_node_t;

        // Returns the element value.
        virtual element_value_t value() const { return _value; }
    };

    //-------- ---------- ---------- ---------- ----------

    // Applies all subnodes for callback function.
    void expand_ast_node(ast_node_t * node, std::function<void (ast_node_t *)> callback);

    ////////// ////////// ////////// ////////// //////////
    // document_ast_node_t

    // Document ast node.
    class document_ast_node_t : public multipy_ast_node_t
    {
        typedef multipy_ast_node_t __super_t;

    public:

        // Returns ast value.
        virtual ast_value_t value() const override final
        {
            return document_ast_value;
        }

        // Converts to a string.
        virtual const string_t to_string() const override
        {
            return _T("[document ast]");
        }

        // On commit it.
        virtual void on_commit() override;

        // On walk it.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;

        // The document has its imports and usings of the project, and its children are not walked yet.
        virtual void on_document_ready(ast_walk_context_t & context, document_t * document) { }
    };

    ////////// ////////// ////////// ////////// //////////
    // module_ast_node_t

    // Module ast node.
    class module_ast_node_t : public multipy_ast_node_t
    {
        typedef multipy_ast_node_t __super_t;

    public:

        // Returns ast value.
        virtual ast_value_t value() const override final
        {
            return module_ast_value;
        }

        // Converts to a string.
        virtual const string_t to_string() const override
        {
            return _T("[module ast]");
        }

        // On commit it.
        virtual void on_commit() override;

        // On walk it.
        virtual bool on_walk(ast_walk_context_t & context, int step, void * tag) override;

        // Walk it.
        virtual bool do_walk(ast_walk_context_t & context, int step, void * tag);

        // Returns module.
        module_t * get_module() { return __module; }

    protected:
        module_t * __module;
    };

    ////////// ////////// ////////// ////////// //////////
    // named_object_t

    // Interface for named object.
    X_INTERFACE named_object_t
    {
        // Constructor
        named_object_t(const mname_t * name) : name(name) { }

        // Name
        const mname_t * name;

        // Converts to string.
        const string_t to_string() const
        {
            if (name == nullptr)
                return empty_str;

            return (string_t)*name;
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Interface for object with a tag.
    X_INTERFACE tag_object_t
    {
        // Constructors.
        tag_object_t() = default;
        tag_object_t(void * tag) : tag(tag) { }    

        // The tag.
        void * tag = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////
    // Class ast_sulution_t

    class ast_project_t;

    // Ast solution eobject.
    class ast_solution_t : public object_t, public named_object_t, public tag_object_t
    {
        typedef named_object_t __super_t;

    public:

        // Constructor.
        ast_solution_t(const mname_t * name) : named_object_t(name) { }

        // Adds a project.
        void add_project(ast_project_t * cproject);

        // Gets project of specified name.
        ast_project_t * get_project(const mname_t * name);

        // Returns begin iterator.
        auto begin() const { return __projects.begin(); }

        // Returns end iterator.
        auto end()   const { return __projects.end();   }

        // Converts to string.
        X_TO_STRING_IMPL_
        {
            return _T("ast_solution_t");
        }

    private:
        std::map<sid_t, ast_project_t *> __project_map;
        std::vector<ast_project_t *> __projects;
    };

    ////////// ////////// ////////// ////////// //////////
    // Class ast_project_t

    class ast_file_t;

    // Ast project object.
    class ast_project_t : public object_t, public named_object_t, public tag_object_t
    {
        typedef named_object_t __super_t;

    public:

        // Constructor.
        ast_project_t(const mname_t * name) : named_object_t(name) { }

        // Adds a file.
        void add_file(ast_file_t * cfile);

        // Gets a file of specified name.
        ast_file_t * get_file(const mname_t * name);

        // Returns begin iterator.
        auto begin() const { return __files.begin(); }

        // Returns end iterator.
        auto end()   const { return __files.end();   }

        // Its solution.
        ast_solution_t * solution = nullptr;

        // Assembly path.
        string_t         assembly_path;

        // The files that are embedded in the assembly: name and path.
        std::vector<std::pair<string_t, string_t>> resources;

        // The documents: the mode (none, embed, xml, or empty) and the files of the translations (the language, the path).
        string_t doc_mode;
        std::vector<std::pair<string_t, string_t>> doc_files;

        // The debug information: none, embed, file, or empty.
        string_t debug_mode;

        X_TO_STRING_IMPL(_T("ast_project_t"))

    private:
        std::map<sid_t, ast_file_t *>   __file_map;
        std::vector<ast_file_t *>       __files;
    };

    ////////// ////////// ////////// ////////// //////////

    // Ast file object.
    class ast_file_t : public object_t, public named_object_t, public tag_object_t
    {
        typedef named_object_t __super_t;

    public:

        // Constructor
        ast_file_t(const mname_t * name, ast_node_t * root)
            : named_object_t(name), root(root)
        {
            _A(root != nullptr);
        }

        // Root node.
        ast_node_t * root;

        // Its project.
        ast_project_t * project = nullptr;

        // Converts to a string.
        X_TO_STRING_IMPL_
        {
            return __super_t::to_string();
        }
    };

    ////////// ////////// ////////// ////////// //////////

    // Expression types.
    X_ENUM(expression_type_t)

        // A simple expression.
        simple,

        // A operation expression.
        op,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Expression execution error code.
    X_ENUM(expression_execute_error_code_t)

        // Excepts a const expression.
        expect_const_expression,

        // Invalid binary operator.
        invalid_binary_operator,

        // Invalid unitary operator.
        invalid_unitary_operator,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Context for compile an expression.
    class expression_compile_context_t : public object_t
    {
    public:

        // Constructor.
        expression_compile_context_t(xilx_write_context_t & ctx);

        // Relation xilx write context.
        xilx_write_context_t & xilx_ctx;

        // Relation statement context.
        statement_compile_context_t & statement_ctx;

        // Variable region.
        variable_region_t * variable_region;

        // Defines a local variable.
        local_variable_t * define_temp_local(type_t * type);

        // The arithmetic raises on overflow, in checked(expression) and checked { ... }.
        bool checked = false;

        // The operator expression (x += y, x++) whose method is called to make the value that
        // is assigned: it is compiled as the value, without the assignment.
        expression_t * overload_assign_value = nullptr;

        // x op= y (x++) of a property or an indexer of a generic param: the value is made as the one of the operator is, and is the argument of the setter.
        expression_t * overload_assign_argument = nullptr;

        // The objects that the object initializers (new T { Name = value }) that are being compiled set
        // the members of: each is in a temp local variable. The properties that are init only are set
        // there.
        std::vector<local_variable_t *> initializer_targets;

        // Relation statement context.
        operator statement_compile_context_t & () const
        {
            return statement_ctx;
        }

        // Relation method compile context.
        operator method_compile_context_t & () const;

        X_TO_STRING_IMPL(_T("expression_compile_context_t"))

    private:
        byte_t __new_variable_region[sizeof(variable_region_t)] = { 0 };
    };

    //-------- ---------- ---------- ---------- ----------

    // Expression family.
    X_ENUM(expression_family_t)

        name, cvalue, unitary, binary, expressions, function, index,

        new_, new_array, default_value, type_of, type_name, type_cast,

        this_, base, name_unit, is, as, checked, tuple,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Expression behaviour.
    // Be used for compiling a expression, some type os behaviour will be ignored.
    X_ENUM(expression_behaviour_t)

        default_ = __default__, assign, execute, new_,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    X_ENUM(type_mark_t)
    
        default_ = __default__, ref, value,

        // The value of a call that is an argument of another call: the place of it is made for it, as for
        // value, but it is not copied to the destination of the caller of the method that the code is of.
        argument,

    X_ENUM_END

    // Expression compile environment.
    struct expression_compile_environment_t
    {
        // Constructors.
        expression_compile_environment_t() _NE : dtype(xil_type_t::empty), type(nullptr) { }
        expression_compile_environment_t(xil_type_t dtype) _NE : dtype(dtype), type(nullptr) { }

        expression_compile_environment_t(xil_type_t dtype, bool is_ref) _NE
            : dtype(dtype), type(nullptr)
            , type_mark(is_ref? type_mark_t::ref : type_mark_t::value) { }

        expression_compile_environment_t(type_mark_t mark) _NE
            : dtype(xil_type_t::empty), type(nullptr), type_mark(mark)
        {
            _A(mark != type_mark_t::__default__);
        }

        expression_compile_environment_t(type_t * type) _NE
            : type(type), dtype(to_xil_type(type)) { }

        expression_compile_environment_t(type_t * type, bool is_ref) _NE
            : type(type), dtype(to_xil_type(type))
            , type_mark(is_ref? type_mark_t::ref : type_mark_t::value) { }
        
        type_t * const      type;           // Real type.
        const xil_type_t    dtype;          // Data type.
        const type_mark_t   type_mark = type_mark_t::default_;
                                            // When value type but marked with ref type,
                                            //   it should be box to heap.
        // Converts to data type.
        operator xil_type_t () const _NE { return dtype; }

        // Converts to real type.
        operator type_t * () const _NE { return type; }

        // Converts to string.
        operator string_t() const;

        // Returns whether the value of a call is wanted in a place that is made for it (value, argument).
        bool is_value_mark() const _NE { return type_mark == type_mark_t::value || type_mark == type_mark_t::argument; }

        // Returns whether it's value type.
        bool is_value() const;

        // Returns whether it's ref type.
        bool is_ref() const;

        // A empty object.
        static const expression_compile_environment_t empty;
    };

    // Expression.
    class expression_t : public eobject_t, public code_element_t
    {
        typedef eobject_t __super_t;

    public:
        typedef expression_t * itype_t;

        // Returns this family.
        virtual expression_family_t this_family() const = 0;

        // Returns expression count.
        virtual size_t expression_count() const = 0;

        // Returns expression at specified index.
        virtual expression_t * expression_at(size_t index) const = 0;

        // Returns whether it is the condition expression (c? a : b).
        virtual bool is_condition() const { return false; }

        // Converts to a string.
        virtual const string_t to_string() const override;

        // Returns expression at specified index.
        expression_t * operator[](size_t index) const
        {
            return expression_at(index);
        }

        // Execute the expression.
        virtual cvalue_t execute() { return cvalue_t::nan; }

        // Compile the expression.
        virtual void compile(expression_compile_context_t & ctx, xil_pool_t & pool,
          const expression_compile_environment_t & env = expression_compile_environment_t::empty)
        {
            throw _unimplemented_error(this, _T("compile"));
        }

        // Returns whether it's do nothing.
        virtual bool is_empty() { return false; }

        // Returns vtype.
        virtual vtype_t get_vtype() const
        {
            throw _unimplemented_error(this, _T("get_vtype"));
        }

        // Returns the type of the expression.
        virtual type_t * get_type() const
        {
            throw _unimplemented_error(this, _T("get_type"));
        }

        // Returns the type_name of expression.
        virtual type_name_t * get_type_name() const
        {
            return __XPool.to_type_name(get_type());
        }

        // Returns the behaviour.
        virtual expression_behaviour_t get_behaviour() const
        {
            throw _unimplemented_error(this, _T("get_behaviour"));
        }

        // Returns code position information.
        virtual const code_unit_t * get_code_unit() override;

        // Parent expression.
        expression_t * parent = nullptr;

        // Code position information.
        const code_unit_t * code_unit = nullptr;

        // Whether it is walked.
        bool walked = false;

        // How the names of the expression are compared, by the language of the node that has it: 0 as the code around it, 1 with the case, 2 without it.
        int8_t case_mode = 0;
    };

    typedef eobject_ast_t<typename expression_t::itype_t> expression_ast_t;

    // Returns whether it is a top expression ( no parent. )
    X_INLINE bool is_top_expression(expression_t * exp)
    {
        return exp != nullptr && exp->parent == nullptr;
    }

    // Returns whether it is a constant expression.
    X_INLINE bool is_constant_expression(expression_t * exp)
    {
        return exp->execute() == cvalue_t::nan;
    }

    // Executes the expression.
    X_INLINE cvalue_t execute_expression(expression_t * exp)
    {
        if (exp == nullptr)
            return cvalue_t::nan;

        return exp->execute();
    }

    ////////// ////////// ////////// ////////// //////////

    // Expression with specified expression count.
    template<size_t _exp_count>
    class texpression_t : public expression_t
    {
        typedef expression_t __super_t;

    public:

        using __super_t::__super_t;

        // Constructor.
        template<typename ... exps_t> texpression_t(exps_t ... exps_)
        {
            static_assert(sizeof ... (exps_) == _exp_count, "expression count not match");

            al::assign(exps, exps_ ...);
            al::each([this](expression_t * exp) { __set_parent(exp); }, exps_ ...);
        }

        // Returns expression count.
        virtual size_t expression_count() const override final
        {
            return _exp_count;
        }

        // Returns the expression at specified index.
        virtual expression_t * expression_at(size_t index) const override final
        {
            return exps[index];
        }

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::default_;
        }

        // Expression array.
        expression_t * exps[_exp_count];

    private:

        void __set_parent(expression_t * exp)
        {
            _A(exp != nullptr);
            exp->parent = this;
        }
    };

    //-------- ---------- ---------- ---------- ----------

    namespace
    {
        // Base class of simple expressions.
        class __simple_expression_base_t : public expression_t
        {
            typedef expression_t __super_t;

        public:

            // Returns expression count.
            virtual size_t expression_count() const override final { return 0; }

            // Returns expression at specified index.
            virtual expression_t * expression_at(size_t index) const override final
            {
                return nullptr;
            }

            // Returns behaviour.
            virtual expression_behaviour_t get_behaviour() const override
            {
                return expression_behaviour_t::default_;
            }
        };
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for varible expression.
    X_INTERFACE variable_expression_t
    {
        // Returns whether it is a variable expression.
        virtual bool is_variable_expression() const = 0;

        // Return the variable of the expression.
        virtual variable_t * get_variable() = 0;

        // Converts to string.
        virtual const string_t to_string() const = 0;
    };

    // Returns the expression as a variable expression (a name, an index), or null. It is asked for each expression of the code, so the family
    // is read (a dynamic_cast to an interface is slow).
    variable_expression_t * as_variable_expression(expression_t * exp);

    // Returns the variable of the expression.
    variable_t * to_variable(expression_t * exp);

    //-------- ---------- ---------- ---------- ----------

    // Name expression type.
    X_ENUM(name_expression_type_t)

        variable,               // A variable.
        
        type,                   // A type.
        
        type_def,               // A typedef.

        generic_value,          // A param of a generic type that is a constant (N of Int32 N): the value of the instance.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Name expression.
    class name_expression_t : public __simple_expression_base_t
                            , public variable_expression_t
    {
        typedef __simple_expression_base_t __super_t;

    public:

        // Constructors.
        name_expression_t() = default;
        name_expression_t(const name_t & name) : name(name) { }

        // Constructors.
        template<typename _var_t>   // variable_t, type_t, type_def_t
        name_expression_t(_var_t * var) : name(var->get_name())
        {
            this->set(var);
        }

        // Name
        name_t name = name_t::null;

        // The type of the variable that the name declares: out int value, o is string s. The
        // variable is defined in the region of the expression when it is walked.
        type_name_t * declare_type_name = nullptr;

        // o is var v: the variable has the type of o, and the test is always true (also when o is null).
        bool declare_var_pattern = false;

        // Name expression type.
        name_expression_type_t expression_type = name_expression_type_t::__default__;

        union
        {
            variable_t * variable = nullptr;    // A variable
            type_t *     type;                  // A type
            type_def_t * type_def;              // A typedef
        };

        // Returns whether it's a variable expression.
        virtual bool is_variable_expression() const override
        {
            return expression_type == name_expression_type_t::variable;
        }

        // Returns the variable if it's a variable expression, otherwise returns nullptr.
        virtual variable_t * get_variable() override
        {
            return variable;
        }

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::name;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Returns type if this is type or type_def
        type_t * get_actual_type() const;

        // Sets variable.
        void set(variable_t * variable);

        // Sets type.
        void set(type_t * type);

        // Sets typedef.
        void set(type_def_t * type_def);

        // Executes the expression.
        virtual cvalue_t execute() override;

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override;

        // Converts to a string.
        virtual const string_t to_string() const override;
    };

    // Returns type if specified expression is name_expression_t or name_unit_expression_t,
    // and it is a type or type_def.
    type_t * to_actual_type(expression_t * exp);

    //-------- ---------- ---------- ---------- ----------

    // Name unit expression.
    class name_unit_expression_t : public name_expression_t
    {
        typedef name_expression_t __super_t;

    public:

        // Constructors.
        using __super_t::__super_t;

        name_unit_expression_t(name_t name, generic_args_t * generic_args)
            : __super_t(name), generic_args(generic_args)
        { }

        generic_args_t * generic_args = nullptr;

        size_t generic_args_count() const
        {
            return generic_args == nullptr? 0 : generic_args->size();
        }

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::name_unit;
        }

        // Converts to a string.
        virtual const string_t to_string() const override;
    };

    // The chain of the members that has the operator ?. or ?[ (a?.b.c[0]): the object of the
    // member of a binary expression (a.b), or of an index expression (a[0]).
    expression_t * null_conditional_object(expression_t * exp);

    // Returns whether the expression is a member of a chain that has a member of ?. or ?[ : when
    // the object of that is null, the whole chain is null.
    bool in_null_conditional_chain(expression_t * exp);

    // Returns whether the expression is the last member of a chain: its value is that of the
    // chain, a value type is nullable.
    bool is_null_conditional_chain_top(expression_t * exp);

    // Returns the type of the value of a chain that is null when its object is.
    type_t * to_null_conditional_type(type_t * type);

    // Returns whether it's a name_expression_t or name_unit_expression_t.
    bool is_name_expression(expression_t * exp);

    // Returns whether it's a type expression.
    bool is_type_expression(expression_t * exp);

    // Returns whether it's a variable expression.
    bool is_variable_expression(expression_t * exp, variable_t ** out_variable = nullptr);

    // Returns whetner it's a variable expression.
    bool is_field_variable_expression(expression_t * exp,
                        field_variable_t ** out_variable = nullptr);

    //-------- ---------- ---------- ---------- ----------


    // Typename expression.
    class type_name_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:

        // Constructors.
        type_name_expression_t(type_name_t * type_name) : type_name(type_name) { }
        type_name_expression_t() { }

        // Type name.
        type_name_t * type_name = nullptr;

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::type_name;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to a string.
        virtual const string_t to_string() const override
        {
            return _str(type_name);
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Type cast expression, e.g. (int)value.
    class type_cast_expression_t : public texpression_t<1>
    {
        typedef texpression_t<1> __super_t;

    public:
        using __super_t::__super_t;

        // Constructor.
        type_cast_expression_t(type_name_t * type_name, expression_t * expression) _NE
                : __super_t(expression), type_name(type_name)
        { }

        // Type name.
        type_name_t  * type_name = nullptr;

        // The cast that the analysis inserted for an implicit conversion of the types.
        bool is_implicit = false;

        // Expression.
        expression_t * expression() const _NE { return exps[0]; }

        // Set expression.
        void set_expression(expression_t * expression);

        // Returns this family.
        virtual expression_family_t this_family() const _NE override
        {
            return expression_family_t::type_cast;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Executes the expression.
        virtual cvalue_t execute() override;

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return _F(_T("(%1%)%2%"), type_name, expression());
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // checked(expression), unchecked(expression): the arithmetic of the expression raises
    // OverflowException when the result does not fit its type, or it does not.
    class checked_expression_t : public texpression_t<1>
    {
        typedef texpression_t<1> __super_t;

    public:
        using __super_t::__super_t;

        // Constructor.
        checked_expression_t(bool checked, expression_t * expression) _NE
                : __super_t(expression), checked(checked)
        { }

        // checked or unchecked.
        bool checked = true;

        // The expression is an await: its operand is the call that waits for the task (the checked-ness is not changed).
        bool is_await = false;

        // The expression is a throw (x ?? throw e): its operand is the exception, until it is the call that throws it and
        // returns what the expression stands for.
        bool is_throw = false;

        // In a method that is a state machine: the statement that gets the awaiter and suspends the method when the task has not
        // ended (a statement_t), the state of the method after it, and the label where the method goes on.
        object_t * await_prepare = nullptr;
        int        await_state   = 0;
        int        await_label   = -1;

        // Expression.
        expression_t * expression() const _NE { return exps[0]; }

        // Set expression.
        void set_expression(expression_t * expression);

        // Returns this family.
        virtual expression_family_t this_family() const _NE override
        {
            return expression_family_t::checked;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Returns behaviour: that of the expression.
        virtual expression_behaviour_t get_behaviour() const override;

        // Executes the expression.
        virtual cvalue_t execute() override;

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return _F(_T("%1%(%2%)"), checked? _T("checked") : _T("unchecked"), expression());
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Constant value expression.
    class cvalue_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:

        // Constructor.
        cvalue_expression_t(cvalue_t * value) : value(value)
        {
            _A(value != nullptr);
        }

        // constant value.
        cvalue_t * value = nullptr;

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::cvalue;
        }

        // Converts to string.
        virtual const string_t to_string() const override
        {
            return (string_t)*this;
        }

        // Converts to string.
        operator string_t() const
        {
            return value != nullptr? (string_t)*value : empty_str;
        }

        // Executes the expression.
        virtual cvalue_t execute() override
        {
            return value? *value : cvalue_t();
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;
    };

    // Returns whether the exp is null.
    X_INLINE bool is_null(cvalue_expression_t * exp)
    {
        _A(exp != nullptr);

        return exp->value == nullptr || is_null(*exp->value);
    }

    //-------- ---------- ---------- ---------- ----------

    // Operator expression base.
    class op_expression_base_t
    {
    public:

        // Returns operator property.
        virtual const operator_property_t * get_operator_property() = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Expression with operator.
    template<size_t _exp_count>
    class op_expression_t : public texpression_t<_exp_count>
                          , public op_expression_base_t
    {
        typedef texpression_t<_exp_count> __super_t;

    public:

        // Constructor.
        template<typename ... exps_t>
        op_expression_t(const operator_property_t * op_property, exps_t ... exps)
            : texpression_t<_exp_count>(exps ...), op_property(op_property)
        {
            _A(op_property != nullptr);
        }

        // Constructor.
        template<typename ... exps_t>
        op_expression_t(operator_t op, exps_t ... exps)
            : op_expression_t(get_system_operator_property(op), std::forward<exps_t>(exps) ...)
        { }

        // Operator property.
        const operator_property_t * const op_property;

        // Operator.
        operator_t op() const { return op_property->op; }

        // Overload method.
        method_t * overload_method = nullptr;

        // Returns type.
        virtual type_t * get_type() const override
        {
            return overload_method? overload_method->get_type() : nullptr;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override
        {
            return overload_method? to_vtype(overload_method->get_type()) : vtype_t::__unknown__;
        }

        // Returns operator property.
        virtual const operator_property_t * get_operator_property() override
        {
            return op_property;
        }

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            if (op_property->is_assign)
                return expression_behaviour_t::assign;

            if (overload_method != nullptr)
                return expression_behaviour_t::execute;

            return expression_behaviour_t::default_;
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Unitary expression.
    class unitary_expression_t : public op_expression_t<1>
    {
        typedef op_expression_t<1> __super_t;

    public:
        using __super_t::__super_t;

        // Returns the expression.
        expression_t * exp() const { return expression_at(0); }

        // Returns the family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::unitary;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Execute the expression.
        cvalue_t execute() override;

        // Converts to string.
        virtual const string_t to_string() const override;
    };

    //-------- ---------- ---------- ---------- ----------

    // Binary expression.
    class binary_expression_t : public op_expression_t<2>
    {
        typedef op_expression_t<2> __super_t;

    public:

        // Constructors. The operator ?. is the member operator, that is null conditional.
        template<typename ... exps_t>
        binary_expression_t(const operator_property_t * op_property, exps_t ... exps)
            : __super_t(op_property->op == operator_t::null_conditional?
                            get_system_operator_property(operator_t::member_point) : op_property,
                        exps ...)
        {
            null_conditional = op_property->op == operator_t::null_conditional;
        }

        template<typename ... exps_t>
        binary_expression_t(operator_t op, exps_t && ... exps)
            : binary_expression_t(get_system_operator_property(op), std::forward<exps_t>(exps) ...)
        { }

        // Whether it is a member that is accessed only when the object is not null: a?.b
        bool null_conditional = false;

        // The item of a tuple that has a name, Number: 1: the expression of the name and the value, it is not an operation.
        bool named_item = false;

        // The call that the operation is: x += y of a type that has the instance operator += is x.op_AddAssign(y). It is what is compiled and what
        // the type of the expression is told by.
        expression_t * lowered = nullptr;

        // Returns whether this is the member of a chain that has a null conditional member
        // (a?.b.c): when the object of that is null, the whole chain is null.
        bool in_null_conditional_chain() const { return core::in_null_conditional_chain((expression_t *)this); }

        // Returns whether this is the last member of a null conditional chain: its value is
        // that of the chain, a value type is nullable.
        bool is_null_conditional_chain_top() const
        {
            return core::is_null_conditional_chain_top((expression_t *)this);
        }

        // Returns the first expression.
        expression_t * exp1() const { return expression_at(0); }

        // Returns the second expression.
        expression_t * exp2() const { return expression_at(1); }

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::binary;
        }

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override;

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Executes the expression.
        virtual cvalue_t execute() override;

        // Converts to string.
        virtual const string_t to_string() const override;
    };

    //-------- ---------- ---------- ---------- ----------

    // Multipy expression. e.g. ( a = 10, b = 20, a + b )
    class expressions_t : public expression_t
    {
        typedef expression_t __super_t;

    public:
        typedef expression_t * value_type;
        expressions_t() = default;

        // Constructor with range [begin, end]
        template<typename exp_itor_t>
        expressions_t(exp_itor_t begin, exp_itor_t end)
        {
            append(begin, end);
        }

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::expressions;
        }

        // Returns expression count.
        virtual size_t expression_count() const override
        {
            return __expressions.size();
        }

        // Returns expression at specified index.
        virtual expression_t * expression_at(size_t index) const override
        {
            _A(index < __expressions.size());
            return __expressions[index];
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to a string.
        virtual const string_t to_string() const override
        {
            string_t s = al::join_str(__expressions.begin(), __expressions.end(), _T(", "),
                [this](expression_t * exp) { return _str(exp); }
            );

            return sprintf(_T("(%1%)"), s);
        }

        // Append a expression.
        void append(expression_t * expression)
        {
            _A(expression != nullptr);
            __expressions.push_back(expression);
            expression->parent = this;
        }

        // Push a expression back.
        void push_back(expression_t * expression)
        {
            append(expression);
        }

        // Append expressions.
        template<typename exp_itor_t>
        void append(exp_itor_t begin, exp_itor_t end)
        {
            for (exp_itor_t it = begin; it != end; ++it)
            {
                append(*it);
            }
        }

        // Execute the expression.
        virtual cvalue_t execute() override
        {
            throw _EC(unimplemented);
        }

        // Gets the behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::default_;
        }

        // Returns the begin iterator.
        auto begin() const { return __expressions.begin(); }

        // Returns the end iterator.
        auto end()   const { return __expressions.end();   }

    private:
        std::vector<expression_t *> __expressions;
    };

    //-------- ---------- ---------- ---------- ----------

    // A tuple literal: (1, "2"). Its items are the expressions that it has. The analysis turns it into an
    // expression that makes the tuple (lowered), by the type that the context wants: new Tuple<A, B>(..) for
    // a struct, ITuple.Create<A, B>(..) for a reference type (it is made in the heap, not boxed).
    class tuple_expression_t : public expressions_t
    {
        typedef expressions_t __super_t;

    public:
        using __super_t::__super_t;

        // The kind of an item of a collection expression ([a, ..b, k: v], the language collections).
        enum class item_kind_t { value, spread, key, pair_value };

        // A collection expression: its items are the elements (a value, ..spread, or a pair k: v that is two items, the key and its value), it has no type of
        // its own: it is made for the type that the context wants (List<Int32> list = [1, 2]; the type is told by retarget).
        bool is_collection = false;
        std::vector<item_kind_t> item_kinds;    // The kind of each item, when it is a collection.

        bool         closed  = false;       // It is in parentheses: a comma after it makes a new tuple.
        std::vector<name_t> item_names;     // The names of the items: (Number: 1, Str: "2"), name_t::null for an item that has none.
        expression_t * lowered = nullptr;   // The expression that makes the tuple.
        type_t *     target  = nullptr;     // The type that the tuple is made for.

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::tuple;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // The behaviour is that of what it is lowered to: a new expression, or a call.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return lowered != nullptr? lowered->get_behaviour() : expression_behaviour_t::default_;
        }

        // Converts to a string.
        virtual const string_t to_string() const override;
    };

    //-------- ---------- ---------- ---------- ----------

    X_ENUM(namex_type_t)

        name,

        expression,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    namespace
    {
        // The base class type of expression with argument.
        class __arguments_expression_base_t : public expression_t
        {
            typedef expression_t __super_t;

        public:
            __arguments_expression_base_t() = default;

            // Constructor.
            __arguments_expression_base_t(arguments_t * arguments)
            {
                set_arguments(arguments);
            }

            // Sets arguments.
            void set_arguments(arguments_t * arguments)
            {
                __arguments = arguments;

                if (arguments != nullptr)
                {
                    for (argument_t * arg : *arguments)
                    {
                        arg->expression->parent = this;
                    }
                }
            }

            // Returns arguments.
            arguments_t * arguments() const { return __arguments; }

            // Returns argument count.
            size_t argument_count() const
            {
                return __arguments? __arguments->size() : 0;
            }

            // Returns argument at specified index.
            argument_t * argument_at(size_t index) const
            {
                if (__arguments == nullptr || index >= __arguments->size())
                    return nullptr;

                return (*__arguments)[index];
            }

            // Returns expression count.
            virtual size_t expression_count() const override final
            {
                return argument_count();
            }

            // Returns expression at specified index.
            virtual expression_t * expression_at(size_t index) const override final
            {
                if (__arguments == nullptr)
                    return nullptr;

                return (*__arguments)[index]->expression;
            }

        private:
            arguments_t * __arguments = nullptr;
        };
    }

    //-------- ---------- ---------- ---------- ----------

    X_ENUM(function_expression_type_t)

        method,

        variable,

    X_ENUM_END

    // Function expression.
    class function_expression_t : public __arguments_expression_base_t
    {
        typedef __arguments_expression_base_t   __super_t;
        typedef function_expression_type_t      __ftype_t;
        typedef arch_uint_t                     __uint_t;

    public:

        // Constructor.
        function_expression_t() = default;
        function_expression_t(method_t * method, arguments_t * arguments)
            : __super_t(arguments)
        {
            _A(method != nullptr);
            this->set_method(method);
        }

        expression_t    * namex         = nullptr;      // Name
        generic_args_t  * generic_args  = nullptr;      // Generic arguments.

        // The call of a local function before its declaration (the method is called, with the environment that is made here).
        bool              forward_local_call = false;

        // d(k) of vb for a variable that has an indexer: the call that it is, d.get_Item(k). It is what is compiled and what the type is told by.
        expression_t *    lowered = nullptr;

        // The call is left out: the method has [Conditional("X")] and X is not defined for the file. Its arguments are checked, not run.
        bool              omitted = false;

        // A namespace where the extension methods are searched for this call, as if the file had `using` it (the calls that a language makes: the methods of a query are those of System.Linq).
        const char_t *    implicit_extension_namespace = nullptr;

        // Sets namex, namex maybe a name or an expression.
        void set_namex(expression_t * namex) _NE;

        // Sets method.
        void set_method(method_base_t * method) _NE;

        // Gets method.
        method_base_t * get_method() const _NE;

        // Sets variable.
        void set_variable(variable_t * variable) _NE;

        // Gets variable.
        variable_t * get_variable() const _NE;

        // Returns function expression relation object type.
        __ftype_t get_ftype() const _NE { return (__ftype_t)__relation_data; }

        // Returns generic argument count.
        size_t generic_args_count() const
        {
            return generic_args? generic_args->size() : 0;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::function;
        }

        // Returns type.
        virtual type_t * get_type() const override;

        // Gets name.
        name_t get_name() const;

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::execute;
        }

        // Converts to string.
        virtual const string_t to_string() const override;

    private:

        incorp_t<void, __ftype_t> __relation_data;
    };

    // Returns delegate return type, (type at index 0).
    type_t * get_delegate_return_type(type_t * type);

    // Returns delegate return type, (type at index 0).
    type_t * get_delegate_return_type(generic_type_t * type);

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Index expression.
    class index_expression_t : public __arguments_expression_base_t
                             , public variable_expression_t
    {
        typedef __arguments_expression_base_t __super_t;

    public:
        variable_t *   variable = nullptr;

        // The call that the index is, when it is not an indexer: a[1..3] is System.RangeHelper.Slice(a, 1..3), a[^1] of a call is At(f(), ^1).
        // It is read only (a variable has none).
        expression_t * lowered = nullptr;

        // Whether it is a member that is accessed only when the object is not null: a?[0]
        bool null_conditional = false;

        // Returns whether this is a member of a chain that has a null conditional member.
        bool in_null_conditional_chain() const
        {
            return core::in_null_conditional_chain((expression_t *)this);
        }

        // Returns whether this is the last member of a null conditional chain.
        bool is_null_conditional_chain_top() const
        {
            return core::is_null_conditional_chain_top((expression_t *)this);
        }

        // Sets name.
        void set_namex(expression_t * exp);

        // Gets name.
        expression_t * namex() const;

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::index;
        }

        // Returns vtype.
        virtual vtype_t  get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to string.
        virtual const string_t to_string() const override;

        // Returns behaviour of the expression.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::execute;
        }

        // Returns whether it is a variable expression.
        virtual bool is_variable_expression() const override
        {
            return lowered == nullptr;
        }

        // Returns variable expression.
        virtual variable_t * get_variable() override
        {
            return variable;
        }

    private:
        expression_t * __namex    = nullptr;
    };

    typedef eobject_ast_t<index_expression_t *> index_expression_ast_t;

    //-------- ---------- ---------- ---------- ----------

    // New expression.
    class new_expression_t : public __arguments_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:
        type_name_t * type_name   = nullptr;        // Type name
        method_t    * constructor = nullptr;        // Constructor.

        // The members that an object initializer sets (new T { Name = value }): the name and the
        // value as they are written, and the assignments that are made of them, they are compiled
        // after the constructor (the object is on the top of the stack, the target of them).
        __vector_t<argument_t *>   inits;
        __vector_t<expression_t *> init_assigns;

        // The expression that makes the object, when the type is a generic param (new T()): the call
        // of System.Activator.CreateInstance<T>().
        expression_t * lowered = nullptr;

        virtual expression_family_t this_family() const override
        {
            return expression_family_t::new_;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Returns the type_name of expression.
        virtual type_name_t * get_type_name() const override
        {
            return type_name;
        }

        // Converts to string.
        virtual const string_t to_string() const override;

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return lowered != nullptr? lowered->get_behaviour() : expression_behaviour_t::new_;
        }
    };

    //-------- ---------- ---------- ---------- ----------

    // Array initialize element type.
    X_ENUM(array_initialize_element_type_t)

        // A initializer, contains lots elements.
        initializer,

        // Expression.
        expression,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Array initialize checking error code.
    X_ENUM(array_initialize_check_error_code_t)

        // Mixture elements.
        mixture_elements,

        // Unaligned.
        unaligned,

        // Overflow.
        dimension_overflow,

    X_ENUM_END

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    class array_initializer_t;

    // Array initialize element.
    struct array_initialize_element_t
    {
        typedef eobject_t __super_t;
        typedef array_initialize_element_t __self_t;
        typedef array_initialize_element_type_t __type_t;

    public:

        // Constructor.
        array_initialize_element_t(array_initializer_t * initializer)
            : type(__type_t::initializer), initializer(initializer)
        {
            _A(initializer != nullptr);
        }

        // Constructor.
        array_initialize_element_t(expression_t * expression)
            : type(__type_t::expression), expression(expression)
        {
            _A(expression != nullptr);
        }

        // Converts to a string.
        operator string_t() const;

        __type_t type;

        union
        {
            array_initializer_t *   initializer;
            expression_t *          expression;
        };
    };

    // - - - - - - - - - - - - - - - - - - - - - - - - - -

    // Array initializer.
    class array_initializer_t : public eobject_t
    {
        typedef eobject_t __super_t;
        typedef array_initialize_element_type_t __type_t;

    public:
        __vector_t<array_initialize_element_t> elements;

        // Appends expression.
        void append(expression_t * expression);

        // Append initializer.
        void append(array_initializer_t * initializer);

        // Returns size.
        size_t size()  const { return elements.size(); }

        // Returns whether it is empty.
        bool   empty() const { return size() == 0;     }

        // Returns element at the specified index.
        array_initialize_element_t & operator [](size_t index)
        {
            return elements[index];
        }

        // Returns element at the specified index.
        const array_initialize_element_t & operator [](size_t index) const
        {
            return elements[index];
        }

        // The element enumerating callback function.
        typedef std::function<bool(expression_t * exp)> each_element_callback_t;

        // Enumerates all elements.
        bool each_element(each_element_callback_t f);

        // Sets parent for all element expressions.
        void set_parent(expression_t * parent);

        // Checks whether it is corrent.
        // Raise expression when failed.
        void check();

        // Converts to string.
        X_TO_STRING
    };

    typedef eobject_ast_t<array_initializer_t *> array_initializer_ast_t;

    //-------- ---------- ---------- ---------- ----------

    typedef eobjects_t<expression_t *> array_lengths_t;
    typedef eobject_ast_t<array_lengths_t *> array_lengths_ast_t;

    //-------- ---------- ---------- ---------- ----------

    // New array expression.
    class new_array_expression_t : public expression_t
    {
        typedef expression_t __super_t;

    public:
        new_array_expression_t() = default;

        // Constructor.
        new_array_expression_t(array_lengths_t * lengths)
        {
            set_lengths(lengths);
        }

        type_name_t * type_name  = nullptr;             // Array element type name.

        array_initializer_t * initializer()             // Value initializer.
        {
            return __initializer;
        }

        // Sets initializer
        void set_initializer(array_initializer_t * initializer);

        // Returns array type.
        type_t * to_array_type() const;

        // Returns element type.
        type_t * get_element_type() const;

        // Returns array length.
        array_lengths_t * lengths() const { return __lengths; }

        // Returns dimension.
        dimension_t dimension() const
        {
            return __lengths == nullptr? 0 : __lengths->size();
        }

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::new_array;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to a string.
        virtual const string_t to_string() const override;

        // Returns behaviour.
        virtual expression_behaviour_t get_behaviour() const override
        {
            return expression_behaviour_t::default_;
        }

        // Sets array lengths
        void set_lengths(array_lengths_t * lengths);

        // Gets the length at specified dimension.
        expression_t * length_at(dimension_t dimension) const;

        // Sets length for specified dimension.
        void set_length(dimension_t dimension, expression_t * length);

        // Returns expression count.
        virtual size_t expression_count() const override final
        {
            return __lengths == nullptr? 0 : __lengths->size();
        }

        // Returns expression at specified index.
        virtual expression_t * expression_at(size_t index) const override final
        {
            return length_at(index);
        }

    private:
        array_lengths_t     * __lengths = nullptr;
        array_initializer_t * __initializer = nullptr;
    };

    //-------- ---------- ---------- ---------- ----------

    // Default value expression.
    class default_value_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;
        
    public:

        // Constructor.
        default_value_expression_t() = default;
        default_value_expression_t(type_name_t * type_name)
            : type_name(type_name) { }

        // Type name
        type_name_t * type_name = nullptr;

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::default_value;
        }

        // Returns this vtype.
        virtual vtype_t get_vtype() const override;

        // Returns this type.
        virtual type_t * get_type() const override;

        // Converts to string.
        virtual const string_t to_string() const override;

        // Execute the expression.
        virtual cvalue_t execute() override;
    };

    //-------- ---------- ---------- ---------- ----------

    // Type of expression.
    class type_of_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:
        type_name_t * type_name = nullptr;  // Type name

        // Returns this family.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::type_of;
        }

        // Returns this vtype.
        virtual vtype_t get_vtype() const override;

        // Returns this type.
        virtual type_t * get_type() const override;

        // Converts to string.
        virtual const string_t to_string() const override;

        // Executes the expression.
        virtual cvalue_t execute() override;
    };

    //-------- ---------- ---------- ---------- ----------

    // This expression, e.g. this
    class this_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:

        // Constructor.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::this_;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to a string.
        virtual const string_t to_string() const override;

        // Execute the expression.
        virtual cvalue_t execute() override;

        // Set type.
        void set_type(type_t * type) { __type = type; }

        // The object that an object initializer sets the members of: it is the object that is on the
        // top of the stack (new T { Name = value }), its type is the one of the new expression.
        void set_new_target(type_t * type) { __type = type; __new_target = true; }
        bool is_new_target() const { return __new_target; }

    private:
        type_t * __type = nullptr;
        bool     __new_target = false;
    };

    //-------- ---------- ---------- ---------- ----------

    // Base expression. e.g. base
    class base_expression_t : public __simple_expression_base_t
    {
        typedef __simple_expression_base_t __super_t;

    public:

        // Constructor.
        virtual expression_family_t this_family() const override
        {
            return expression_family_t::base;
        }

        // Returns vtype.
        virtual vtype_t get_vtype() const override;

        // Returns type.
        virtual type_t * get_type() const override;

        // Converts to string.
        virtual const string_t to_string() const override;

        // Execute the expression.
        virtual cvalue_t execute() override;

        // Sets type.
        void set_type(type_t * type) { __type = type; }

    private:
        type_t * __type = nullptr;
    };

    ////////// ////////// ////////// ////////// //////////

    // Gets the type of the expression.
    type_t * get_expression_type(expression_t * expression);

    //-------- ---------- ---------- ---------- ----------

    // Creates a new expression.
    template<typename exp_t, typename ... args_t>
    X_INLINE exp_t * __new_exp(memory_t * memory, args_t ... args)
    {
        return memory_t::new_obj<exp_t>(memory, args ...);
    }

    // Cretates a new expression.
    X_INLINE cvalue_expression_t * to_exp(memory_t * memory, cvalue_t * value)
    {
        return memory_t::new_obj<cvalue_expression_t>(memory, value);
    }

    // Cretates a new expression.
    X_INLINE name_expression_t * to_exp(memory_t * memory, const name_t & name)
    {
        return __new_exp<name_expression_t>(memory, name);
    }

    // Cretates a new expression.
    X_INLINE unitary_expression_t * to_exp(memory_t * memory,
                    const operator_property_t * property, expression_t * exp)
    {
        return __new_exp<unitary_expression_t>(memory, property, exp);
    }

    // Cretates a new expression.
    X_INLINE binary_expression_t * to_exp(memory_t * memory,
        const operator_property_t * property, expression_t * exp1, expression_t * exp2)
    {
        return __new_exp<binary_expression_t>(memory, property, exp1, exp2);
    }

    // Cretates a new operator expression.
    template<typename ... exps_t>
    X_INLINE op_expression_t<sizeof ... (exps_t)> * to_exp(memory_t * memory,
                    const operator_property_t * property, exps_t && ... exps)
    {
        return __new_exp<op_expression_t<sizeof ... (exps_t)>>(
            memory, property, std::forward<exps_t>(exps) ...
        );
    }

    // Cretates a new operator expression.
    template<typename ... exps_t>
    X_INLINE texpression_t<sizeof ... (exps_t)> * to_exp(memory_t * memory, exps_t && ... exps)
    {
        return __new_exp<texpression_t<sizeof ... (exps_t)>>(
            memory, std::forward<exps_t>(exps) ...
        );
    }

    //-------- ---------- ---------- ---------- ----------

    // Walk sub expression by applies all sub expression for calling callback function.
    template<typename callback_t>
    X_INLINE bool each_expression(expression_t * expression, callback_t callback,
                                                             bool deep = false)
    {
        if (expression == nullptr)
            return true;

        for (size_t index = 0, count = expression->expression_count(); index < count; index++)
        {
            expression_t * exp = expression->expression_at(index);

            if (!callback(exp))
                return false;

            if (deep && !each_expression(exp, callback, true))
                return false;
        }

        return true;
    }

    ////////// ////////// ////////// ////////// //////////

    // Statement exit point type
    X_ENUM(statement_exit_point_type_t)

        none    = __default__,

        break_,         // When break.

        continue_,      // When continue.

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Xilx block manager.
    class xilx_block_manager_t : public object_t, public no_copy_ctor_t
    {
        typedef method_xil_block_type_t __block_type_t;

    public:

        // Appends block.
        void append_block(__block_type_t type, local_label_t begin, local_label_t end,
                  local_label_t entry_point, type_t * relation_type);

        // Commits it.
        void commit(statement_compile_context_t & ctx);

        // Writes to buffer.
        void write(statement_compile_context_t & ctx, xil_buffer_t & buffer);

        // Calls the function with each label that a block has.
        template<typename _f_t> void each_label(_f_t f)
        {
            for (const __xilx_block_t & block : __blocks)
            {
                f(block.begin);
                f(block.end);
                f(block.entry_point);
            }
        }

        X_TO_STRING_IMPL(_T("xilx_block_manager_t"))

    private:

        // Xilx block.
        struct __xilx_block_t
        {
            __block_type_t  type;
            local_label_t   begin, end, entry_point;
            type_t *        relation_type;
        };

        // Blocks.
        al::svector_t<__xilx_block_t> __blocks;
    };

    //-------- ---------- ---------- ---------- ----------
    // Debug information (april build --debug): what the compiler tells about a method, for the debuggers.

    // A place of the code: the first xil of a statement (an expression) and where the statement is written.
    struct debug_point_t
    {
        xil_t *                 xil;
        const code_unit_t *     unit;
    };

    // A local variable of the method: the name, the slot (index) and the type. A slot can be shared by variables of different blocks.
    struct debug_local_t
    {
        string_t                name;
        msize_t                 index;
        type_t *                type;
        bool                    is_temp;
    };

    // Called when a method was compiled to xils, with the places of its statements (the xils are numbered: pool.index_of(xil)) and its locals. It is set
    // only when the debug information is asked for.
    typedef void (* debug_info_hook_t)(method_t * method, xil_pool_t & pool,
                const std::vector<debug_point_t> & points, const std::vector<debug_local_t> & locals);
    extern debug_info_hook_t debug_info_hook;

    // Called by a method before and after its statements are compiled, when the debug information is asked for: the places of the braces of the body.
    typedef void (* debug_braces_hook_t)(statement_compile_context_t & ctx, method_body_t * body, bool open);
    extern debug_braces_hook_t debug_braces_hook;

    // Called by the writer of an assembly when all its methods are compiled and before the resources are written: the place for the resources that come from the
    // compilation of the methods (the debug information).
    typedef void (* late_resources_hook_t)(assembly_t * assembly);
    extern late_resources_hook_t late_resources_hook;

    //-------- ---------- ---------- ---------- ----------

    // Context for write xilx.
    class xilx_write_context_t : public object_t, public no_copy_ctor_t
    {
        typedef object_t __super_t;

    public:

        // Constructor.
        xilx_write_context_t(statement_compile_context_t & sc_context,
                 xilx_block_manager_t & block_manager, statement_region_t * region);

        // Statement compile context.
        statement_compile_context_t & sc_context;

        // Converts to statement context.
        operator statement_compile_context_t & () const { return sc_context; }

        // Converts to method context.
        operator method_compile_context_t & () const;

        // Standalone regions.
        std::queue<statement_region_t *> regions;

        // Current variable region.
        variable_region_t * variable_region = nullptr;

        // Xilx block manager.
        xilx_block_manager_t & block_manager;

        // Where the debug information of the statements is collected (null: it is not asked for).
        std::vector<debug_point_t> * debug_points = nullptr;

        X_TO_STRING_IMPL(_T("xilx_write_context_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for xilx.
    X_INTERFACE xilx_t : object_t
    {
        // The arithmetic raises on overflow: it is in checked(...) or checked { ... }, when the
        // xilx is made. It is written after the statements are compiled.
        bool checked = false;

        // Write to a pool.
        virtual void write(xilx_write_context_t & ctx, xil_pool_t & pool) = 0;

        // Converts to a string.
        virtual const string_t to_string() const override { return _T("xilx"); }
    };

    //-------- ---------- ---------- ---------- ----------

    // Interface for statement point.
    X_INTERFACE statement_point_t
    {
        // Returns a local label.
        virtual local_label_t to_position() = 0;
    };

    //-------- ---------- ---------- ---------- ----------

    // Statement region properties.
    X_ENUM(statement_region_property_t)

        // Default property.
        none                = 0,

        // A protected block, such as try block.
        protected_block     = 1 << 0,

        // A protected block, with finally.
        with_finally        = 1 << 1,

    X_ENUM_END

    //-------- ---------- ---------- ---------- ----------

    // Statement region.
    class statement_region_t : public object_t
    {
        typedef statement_exit_point_type_t __point_type_t;

    public:

        // Constructor.
        statement_region_t();

        // Parent region.
        statement_region_t * parent = nullptr;

        // Current variable region.
        variable_region_t * variable_region = nullptr;

        // Sets point with point type.
        virtual void set_point(__point_type_t point_type, statement_point_t * point);

        // Gets point with point type.
        virtual statement_point_t * get_point(__point_type_t point_type);

        // Returns whether the specified point type can be blocked.
        virtual bool can_block(__point_type_t point_type) { return false; }

        // Returns statement region property.
        virtual statement_region_property_t get_property()
        {
            return statement_region_property_t::none;
        }

        // Enum all xilxes.
        template<typename f_t> void each(f_t f)
        {
            al::for_each(__xilxes, f);
        }

        // Append a xilx.
        void append_xilx(xilx_t * xilx)
        {
            _A(xilx != nullptr);
            __xilxes.push_back(xilx);
        }

        // Write xilxes to a pool.
        virtual void write(xilx_write_context_t & ctx, xil_pool_t & pool);

        X_TO_STRING_IMPL(_T("statement_region_t"))

    private:
        statement_point_t * __points[(size_t)__point_type_t::__end__];
        al::svector_t<xilx_t *, 16> __xilxes;
    };

    //-------- ---------- ---------- ---------- ----------

    // Region xilx.
    class region_xilx_t : public xilx_t
    {
    public:

        // Constructor.
        region_xilx_t(statement_region_t * region) : __region(region)
        {
            _A(region != nullptr);
        }

        // Write to a pool.
        virtual void write(xilx_write_context_t & ctx, xil_pool_t & pool) override;

        // Converts to a string.
        virtual const string_t to_string() const override
        {
            return _F(_T("region xilx: %1%"), _str(__region));
        }

    private:
        statement_region_t * __region;
    };

    //-------- ---------- ---------- ---------- ----------

    // Xil buffer.
    class xil_buffer_t : public memory_base_t, public object_t
    {
    public:

        // Constructor.
        xil_buffer_t(memory_t * memory = nullptr)
            : memory_base_t(memory) { }

        // Writes to a data structure.
        template<typename t> void write(const t & v)
        {
            write((const byte_t *)&v, sizeof(t));
        }

        // Writes bytes.
        void write(const byte_t * bytes, size_t size);

        // Reads bytes.
        size_t read(byte_t * buffer, size_t size);

        // Returns size.
        size_t size() const { return __p - __buffer; }

        // Returns bytes at begin.
        const byte_t * bytes() const { return __buffer; }

        // Destructor.
        virtual ~xil_buffer_t() override;

        X_TO_STRING_IMPL(_T("xil_buffer_t"))

    private:
        byte_t * __buffer = nullptr, * __p = nullptr, * __p_read = nullptr;
        size_t   __size   = 0;

        void __ensure_size(size_t size);
    };

    //-------- ---------- ---------- ---------- ----------

    typedef uint32_t xil_index_t;

    // Xil pool.
    class xil_pool_t : public object_t, public no_copy_ctor_t
    {
        typedef xil_pool_t  __self_t;
        typedef object_t    __super_t;

        // The wrapper.
        template<typename _xil_t> struct __xil_wrapper_t
        {
            template<typename ... args_t>
            __xil_wrapper_t(args_t && ... args) : xil(std::forward<args_t>(args) ...) { }

            xil_index_t index;
            _xil_t      xil;
        };

        typedef al::svector_t<xil_t *, 128> __xils_t;
        typedef __xil_wrapper_t<byte_t> __v_xw_t;
        typedef arch_int_t __i_t;

        // Index of xil.
        static xil_index_t & __index_of(void * xw)
        {
            return *(xil_index_t *)((byte_t *)xw + (__i_t)(&((__v_xw_t *)nullptr)->index));
        }

        // Index of xil.
        static xil_index_t & __index_of(xil_t * xil)
        {
            return __index_of((void *)((byte_t *)xil - (__i_t)(&((__v_xw_t *)nullptr)->xil)));
        }

        X_TO_STRING_IMPL(_T("xil_pool_t"))

    public:

        xil_pool_t() : __heap(_T("xil_pool")) { }

        // Append a xil.
        template<typename _xil_t, typename ... args_t>
        _xil_t * append(args_t && ... args)
        {
            typedef __xil_wrapper_t<_xil_t> xw_t;
            xw_t * x = memory_t::new_obj<xw_t>(&__heap, std::forward<args_t>(args) ...);

            _xil_t * xil = &x->xil;
            __xils.push_back(xil);

            return xil;
        }

        // Returns the begin iterator.
        auto begin()  const { return __xils.begin(); }

        // Returns the end iterator.
        auto end()    const { return __xils.end();   }

        // Returns whether the xil collection is empty.
        bool empty()  const { return __xils.empty(); }

        // Returns size of the xil collection.
        size_t size() const { return __xils.size();  }

        // Returns xil at specified index.
        xil_t * operator[](size_t index) { return __xils[index]; }

        // Commits it.
        void commit();

        // Returns index of a xil.
        xil_index_t index_of(xil_t * xil);

        // Removes the xils that the predicate selects, after the pool was committed, and numbers the others again. The index of a
        // xil that was removed is that of the xil that follows it: what refers to it (a label, a jmp) goes to that one.
        template<typename _pred_t> size_t erase_if(_pred_t pred)
        {
            size_t removed = 0, kept = 0;
            xil_index_t index = 0;

            // The place that each old index has now: the labels are not in the pool, they have the index of the xil that follows them.
            std::vector<xil_index_t> places(__xils.size() + 1);

            for (size_t k = 0, count = __xils.size(); k < count; k++)
            {
                xil_t * xil = __xils[k];
                __index_of(xil) = index;
                places[k] = index;

                if (pred(xil))
                {
                    removed++;
                    continue;
                }

                __xils[kept++] = xil;
                index++;
            }

            places[__xils.size()] = index;
            __xils.truncate(kept);

            for (auto & label : __labels)
            {
                label.second = places[label.second];
                __index_of(label.first) = label.second;
            }

            return removed;
        }

    private:
        xheap_t     __heap;
        __xils_t    __xils;

        // The labels, that commit() took from the pool, and the index of the xil that follows each.
        std::vector<std::pair<xil_t *, xil_index_t>> __labels;
    };

    //-------- ---------- ---------- ---------- ----------

    // jmp xil manager.
    class jmp_manager_t : public object_t, public no_copy_ctor_t
    {
    public:

        // Constructor
        jmp_manager_t() { }

        // Appends jmp xil with label.
        void append_jmp(jmp_xil_t * xil, local_label_t label);

        // Appends jmp xil with name.
        void append_jmp(jmp_xil_t * xil, name_t name);

        // Sets jmp point with label.
        void set_point(local_label_t label, xil_t * xil);

        // Sets jmp point with name.
        void set_point(name_t name, xil_t * xil);

        // Returns xil of label, nullptr when not found
        xil_t * label_xil(local_label_t label);

        // Commits.
        void commit(statement_compile_context_t & ctx);

        // Returns the local label that a jmp xil jumps to; false when it jumps to a name.
        bool label_of(jmp_xil_t * xil, local_label_t * label);

        // Makes a jmp xil jump to another label.
        void set_label(jmp_xil_t * xil, local_label_t label);

        // A jmp xil that was removed.
        void forget(jmp_xil_t * xil);

        // Calls the function with the label of each jump (a local label).
        template<typename _f_t> void each_jump_label(_f_t f)
        {
            for (auto && it : __local_jmp_map)
                f(it.second);
        }

        // Calls the function with each xil that is a label of the method (the places that anything can go to).
        template<typename _f_t> void each_label(_f_t f)
        {
            for (auto && it : __local_point_map)
                f(it.second);

            for (auto && it : __global_point_map)
                f(it.second);
        }

        // Calls the function with each xil that is a point of a name (the places that the jumps to names go to).
        template<typename _f_t> void each_named_point(_f_t f)
        {
            for (auto && it : __global_point_map)
                f(it.second);
        }

        X_TO_STRING_IMPL(_T("jmp_manager_t"))

    private:
        std::map<jmp_xil_t *, local_label_t> __local_jmp_map;
        std::map<jmp_xil_t *, name_t> __global_jmp_map;

        std::map<local_label_t, xil_t *> __local_point_map;
        std::map<name_t, xil_t *> __global_point_map;
    };

    //-------- ---------- ---------- ---------- ----------

    // The code of the compile controller that asks whether the xils of a method are optimized (compile_optimize_code_t::optimize_xils).
    static const int xil_optimize_code = 7;

    // Optimizes the xils of a method, when the pool was committed and the jumps were not (the passes: modules/core/xil_tools.cpp).
    // The passes run when the controller asks (requested), or when the environment has APRIL_XIL_OPT=1 (the test suites use it: the
    // legacy optimizations of -O are not run by the compile of files, see docs/xil.md). APRIL_NO_XIL_OPT=1 stops them.
    void xil_optimize(statement_compile_context_t & sctx, xilx_block_manager_t & blocks, xil_pool_t & pool, bool requested);

    // Whether the optimization of the xils is on for the controller: the passes, and the shapes of the code that the statements make
    // for them (the loops that test their condition at their end).
    bool xil_optimize_enabled(method_compile_controller_t * controller);

    // The tools to see the xils of a method, after its jumps were committed. The environment says what they do:
    //   APRIL_DUMP_XIL=<text>  prints the xils of the methods that have the text in their names (* is all of them),
    //   APRIL_XIL_STATS=1      prints the count of the xils of the process when it ends, by the commands,
    //   APRIL_VERIFY_XIL=1     checks the structure of the xils (the jumps), a mistake is an error of the compiler.
    void xil_debug(method_t * method, xil_pool_t & pool);

    // The text of a xil at the index of its method, with the target of the jump (the xil that APRIL_DUMP_XIL prints).
    string_t xil_to_text(const xil_t * xil, long long index);

    //-------- ---------- ---------- ---------- ----------

    // Context for compile statements.
    class statement_compile_context_t : public object_t, public no_copy_ctor_t
    {
        typedef statement_exit_point_type_t __point_type_t;

    public:

        // Constructor.
        statement_compile_context_t(method_compile_context_t & mctx, method_t * method);

        method_compile_context_t & mctx;        // Method compile context.

        // The variables of the exception of the catch blocks that are being compiled,
        // the innermost last: `throw;` throws the one of the innermost.
        std::vector<variable_t *> catch_variables;

        method_t *              method;                 // Method.

        // The arithmetic raises on overflow: in checked { ... }.
        bool                    checked = false;

        // The awaits (checked_expression_t) whose code that waits has been made.
        std::vector<void *>     awaits_made;

        // The labels that goto jumps to: the local label of each name, and the depth of the protected blocks (try) that
        // it is in (a goto cannot jump into a block or out of one).
        std::map<string_t, int>   goto_labels;
        std::map<string_t, int>   goto_label_depths;

        // The switch statements that are being compiled, the innermost last (goto case jumps to a label of one).
        std::vector<object_t *> switches;

        jmp_manager_t           jmp_manager;            // Jmp manager.
        switch_manager_t        switch_manager;         // Switch-case manager.

        // Begins a region.
        template<typename _region_t, typename ... args_t>
        _region_t * begin_region(args_t && ... args)
        {
            _region_t * region = __new_region<_region_t>(std::forward<args_t>(args) ...);

            if (region->parent != nullptr)
                region->parent->append_xilx(new_obj<region_xilx_t>(region));

            return region;
        }

        // Converts to method compile context.
        operator method_compile_context_t & () const { return mctx; }

        // Completes a region.
        statement_region_t * end_region();

        // Returns assembly layout.
        __assembly_layout_t & assembly_layout() { return mctx.layout; }

        // Returns xil pool.
        xil_pool_t & xil_pool() { return mctx.xil_pool; }

        // Returns index of local label.
        xil_index_t index_of(local_label_t label);

        // Creates a new global object.
        template<typename t, typename ... args_t>
        t * new_global_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(__XPool.memory, std::forward<args_t>(args) ...);
        }

        // Creates a new object.
        template<typename t, typename ... args_t>
        t * new_obj(args_t && ... args)
        {
            return memory_t::new_obj<t>(&__xheap, std::forward<args_t>(args) ...);
        }

        // Returns current region.
        statement_region_t * current_region() { return __current_region; }

        // Appends xilx.
        template<typename _xilx_t, typename ... args_t>
        _xilx_t * append_xilx(args_t && ... args)
        {
            _xilx_t * xilx = new_obj<_xilx_t>(std::forward<args_t>(args) ...);
            xilx->checked = this->checked;
            current_region()->append_xilx(xilx);

            return xilx;
        }

        // Converts a string to name_t.
        name_t to_name(const string_t & name)
        {
            return name_t(__XPool.spool.to_sid(name));
        }

        // Returns assembly.
        assembly_t * get_assembly();

        // Returns next local label.
        local_label_t next_local_label()
        {
            return ++__current_local_label;
        }

        // Sets point with point_type.
        void set_point(__point_type_t point_type, statement_point_t * point);

        // Returns memory management.
        memory_t * get_memory() { return &__xheap; }

        X_TO_STRING_IMPL(_T("statement_compile_context_t"))

    private:
        xheap_t                 __xheap;                        // Memory managerment.
        statement_region_t *    __current_region = nullptr;     // Current region.
        assembly_t *            __assembly       = nullptr;     // Assembly.
        local_label_t           __current_local_label = 0;      // Current local label.

        // Creates a new region.
        template<typename t, typename ... args_t>
        t * __new_region(args_t && ... args)
        {
            t * region =  memory_t::new_obj<t>(&__xheap, std::forward<args_t>(args) ...);
            region->parent = __current_region;
            __current_region = region;

            return region;
        }
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::core

#include <modules/core/__utils.h>
#include <modules/core/__assembly.h>
#include <modules/core/__assembly_layout.h>
#include <modules/core/__vtype_traits.h>

namespace X_ROOT_NS::modules::core {

    // Gets system type by the name.
    general_type_t * get_system_type(const string_t & type_name);

    // Returns owner type of member.
    type_t * get_owner_type(member_t * member);

    // Check whether the access is allowed.
    bool check_access(type_t * from_type, member_t * to_member);

    // Check whether the access is allowed.
    bool check_access(type_t * from_type, method_base_t * to_method);

    // Check whether the access is allowed.
    bool check_access(type_t * from_type, type_t * host_type, access_value_t av);

    // Check whether the access is allowed.
    bool check_access(type_t * from_type, type_t * to_type);

    // Check whether the access is allowed.
    bool check_access(assembly_t * from_assembly, type_t * host_type);

    // Check whether the access is allowed.
    bool check_access(assembly_t * from_assembly, member_t * to_member);

    // Check whether the access is allowed.
    bool check_access(assembly_t * from_assembly, method_base_t * to_method);

}   // namespace X_ROOT_NS::modules::core

#endif // __CORE_H__


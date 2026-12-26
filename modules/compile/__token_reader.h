#ifndef __COMPILE_TOKEN_READER_H__
#define __COMPILE_TOKEN_READER_H__

#include <core.h>
#include <algorithm.h>
#include <lib.h>

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Token reader.
    template<typename token_enumerator_t>
    class ttoken_reader_t : public token_reader_t
    {
    public:

        // Constructor.
        ttoken_reader_t(token_reader_context_t & context, lang_t * lang)
            : __context(context), __lang(lang)
        { }

        // Returns token enumerator.
        virtual token_enumerator_t * read(const char_t * code, size_t length,
                                          const code_file_t * file) override
        {
            return __context.compile_context.new_obj<token_enumerator_t>(
                __context, __lang, code, length, file
            );
        }

    private:
        token_reader_context_t & __context;
        lang_t * __lang;
    };

    ////////// ////////// ////////// ////////// //////////

    // Base class of token enumerator.
    class token_enumerator_base_t : public token_enumerator_t, public object_t
    {
    public:

        // Constructor.
        token_enumerator_base_t(token_reader_context_t & context, lang_t * lang,
                const char_t * code, size_t length, const code_file_t * file);
        
        X_TO_STRING_IMPL(_T("token_enumerator_base_t"))

    protected:
        token_reader_context_t & __context;
        lang_t *                 __lang;
        compile_logger_t         __logger;
        const code_file_t *      __file;

        typedef al::cptr_t<char_t> __cptr_t;
        __cptr_t __p;

        std::map<token_value_t, const token_value_t *> __possible_values_cache;

        const core::token_t * __last();
        token_value_t __last_value();

        // Returns whether equals the keyword.
        template<size_t n>
        X_INLINE static bool __equals_keyword(const char_t * p, const char_t (&keyword)[n])
        {
            return al::starts_with<char_t, n - 1>(p, keyword + 1) && !al::is_word(p[n - 2]);
        }

        // Returns new token error.
        token_error_t * __new_token_error(token_error_code_t error_code,
            const char_t * error_message=nullptr);

        // Returns new token data.
        token_data_t * __new_token_data(token_error_code_t error_code,
            const char_t * error_message=nullptr);

        // Returns new token data.
        token_data_t * __new_token_data(
            cvalue_type_t value_type, const void * value,
            token_error_code_t error_code=token_error_code_t::__default__,
            const char_t * error_message=nullptr);

        // Returns new token data.
        token_data_t * __new_token_data(const tvalue_t & value,
            token_error_code_t error_code=token_error_code_t::__default__,
            const char_t * error_message=nullptr);

        // Returns new token data.
        token_data_t * __new_token_data(const string_t & value,
            token_error_code_t error_code=token_error_code_t::__default__,
            const char_t * error_message=nullptr);

        // Returns new string.
        template<typename ... args_t>
        const char_t * __new_string(const char_t * format, args_t ... args)
        {
            return __new_string(sprintf(format, args ...));
        }

        // Returns new string.
        const char_t * __new_string(const string_t & s);

        // Skips whitespace.
        bool __skip_whitespace();

        // Reads comment.
        token_data_t * __read_line_comment();

        // Reads multi-line commit.
        token_data_t * __read_multiline_comment();

        // Reads number.
        token_data_t * __read_number();

        // Reads name.
        token_data_t * __read_name();

        // Reads unknown token.
        token_data_t * __read_unknown();

        // Reads string.
        token_data_t * __read_string();

        // Reads multi-line string.
        token_data_t * __read_multiline_string();

        // Reads char.
        token_data_t * __read_char();

        // Creates new token values.
        template<typename ... values_t>
        const token_value_t * __new_token_values(token_value_t first, values_t ... values)
        {
            auto it = __possible_values_cache.find(first);
            if (it != __possible_values_cache.end())
                return it->second;

            size_t size = sizeof...(values) + 2;

            token_value_t * value_array = __token_values.acquire(size);
            al::assign(value_array, first, values...);
            value_array[size - 1] = unknown_token_value;

            __possible_values_cache[first] = value_array;
            return value_array;
        }

        // Creates new token data with values.
        template<typename ... values_t>
        token_data_t * __new_token_values_data(values_t ... values)
        {
            token_data_t * data = __token_datas.new_obj();
            data->possible_values = __new_token_values(values...);
            return data;
        }

        // Tries to escape char.
        bool __try_escape_char(char_t * out_c, char_t * out_c2 = nullptr);

        // Returns new token.
        token_t * __new_token(token_value_t value, const char_t * s, int32_t length,
                token_data_t * data = nullptr)
        {
            return __tokens.new_obj(value, s, length, data, __file);
        }

        // Returns a new, empty token data.
        token_data_t * __new_data()
        {
            return __token_datas.new_obj();
        }

        // Returns a new token that is not in the source: it has the place of the characters that made it (s, length: for the messages
        // of the compiler and the places of the expressions), and its own text (it must live as long as the token).
        token_t * __new_token_with_text(token_value_t value, const char_t * s, int32_t length, const char_t * text)
        {
            token_data_t * data = __token_datas.new_obj();
            data->text = text;

            return __tokens.new_obj(value, s, length, data, __file);
        }

    private:
        al::heap_t<token_t>             __tokens;
        al::heap_t<tvalue_t>            __values;
        al::heap_t<char_t[]>            __strings;
        al::heap_t<token_error_t>       __token_errors;
        al::heap_t<token_data_t>        __token_datas;
        al::heap_t<token_value_t[]>     __token_values;
    };

    ////////// ////////// ////////// ////////// //////////

    // The contextual keywords of a language that is embedded in another one (select of lq, par of lm): the words are names in
    // the code of the language that has the other, and keywords in the code of the embedded one.
    class contextual_keywords_t : public no_copy_ctor_t
    {
    public:

        // `name_value` is the value of the token of a name: a word that is a keyword is a name too, the analyzer takes the one
        // that fits (a variable can be called sum in a lambda of a query).
        contextual_keywords_t(token_value_t name_value) : __name_value(name_value) { }

        // Returns the value of the token of a name.
        token_value_t name_value() const { return __name_value; }

        // Sets it (the language that reads the common vocabulary in its own range gives its name: the keywords are made before the range is used).
        void set_name_value(token_value_t value) { __name_value = value; }

        // The words are matched without the case of their letters (a language that is not sensitive to it: `words nocase`).
        void set_ignore_case(bool value) { __ignore_case = value; }

        // Adds a keyword: its word, and the value of its token. A reserved word is not a name where the language is read (`sizeof(x)` is the
        // operator of c, not a call of a method sizeof of cs); the others are names too.
        void add(const char_t * text, token_value_t value, bool reserved = false);

        // Adds a keyword that is reserved only after some words (`not` after `is`, `and`, `or`, `not`: `x is not Int32` is a negation, not a variable of the type
        // not); elsewhere it is a name too.
        void add_after(const char_t * text, token_value_t value, std::vector<const char_t *> words);

        // As find(), for a word that follows the word `before` (null when it is the first of the code).
        const token_value_t * find(const char_t * s, size_t length, const char_t * before, size_t before_length) const;

        // Returns the values that the token of a word can have (the keyword, the name, and the end of the list), or null when
        // the word is not a keyword.
        const token_value_t * find(const char_t * s, size_t length) const;

    private:
        struct __item_t
        {
            const char_t *  text;
            size_t          length;
            token_value_t   values[3];      // The keyword, the name (not for a reserved word), and the end of the list.
            token_value_t   reserved[2];    // The keyword alone: its values after the words of `after`.
            std::vector<const char_t *> after;
        };

        token_value_t           __name_value;
        bool                    __ignore_case = false;
        std::vector<__item_t>   __items;
    };

    // The parameter `case` of the languages that have contextual words (docs/lang-params.md): the words are sensitive to the case of their letters (the
    // default), or they are not.
    inline void declare_case_param(std::vector<lang_param_decl_t> & decls)
    {
        decls.push_back(lang_param_decl_t { _T("case"), { _T("sensitive"), _T("insensitive") }, _T("sensitive") });
    }

    inline bool params_ignore_case(const lang_params_t & params)
    {
        auto it = params.find(_T("case"));
        return it != params.end() && it->second == _T("insensitive");
    }

    // The contextual words of a reader that has its own case: they live as long as the reader (the memory of the context).
    class owned_keywords_t : public object_t
    {
    public:
        owned_keywords_t(token_value_t name_value) : keywords(name_value) { }

        contextual_keywords_t keywords;

        X_TO_STRING_IMPL(_T("owned_keywords_t"))
    };

    //-------- ---------- ---------- ---------- ----------

    // Token reader of a language that has contextual keywords: the tokens are those of the reader that it wraps, the names that
    // are keywords have the keyword and the name as the values that they can have.
    class contextual_keyword_reader_t : public token_reader_t, public object_t
    {
    public:

        // Constructor: the keywords must live as long as the reader.
        contextual_keyword_reader_t(token_reader_context_t & context, token_reader_t * base,
                                                        const contextual_keywords_t & keywords)
            : __context(context), __base(base), __keywords(keywords)
        { }

        // Returns token enumerator.
        virtual token_enumerator_t * read(const char_t * code, size_t length,
                                          const code_file_t * file) override;

        X_TO_STRING_IMPL(_T("contextual_keyword_reader_t"))

    private:
        token_reader_context_t &        __context;
        token_reader_t *                __base;
        const contextual_keywords_t &   __keywords;
    };

    // The tokens of an enumerator, with the names that are keywords marked (what contextual_keyword_reader_t reads): for a reader of a language that
    // is derived from another reader and has contextual keywords (lq, lm).
    token_enumerator_t * new_contextual_keyword_enumerator(token_reader_context_t & context, token_enumerator_t * base,
                                                            const contextual_keywords_t & keywords);

    // The probe of the words of a language that is read at a place (a file that has the language): it reads the identifier at the place, and gives it when it is
    // one of the keywords, with the extent that the `name` of the reader of C# has (the merged reader puts the two readings in one token that has the values
    // of both, docs/merged-languages-step7.md). Nothing is given when the text is not a keyword. The keywords must live as long as the probe.
    token_probe_t * new_contextual_keyword_probe(token_reader_context_t & context, const contextual_keywords_t & keywords,
                                                            const char_t * code, size_t length, const code_file_t * file);

    // A symbol that a language reads itself (`|` between the stages of a query of lm, `=>` of a switch of patterns): its characters, the value of its
    // token, and the characters that must not follow it (`|` is not the beginning of `||` and `|=`: those are the operators of the host).
    struct contextual_symbol_t
    {
        const char_t *  text;
        token_value_t   value;
        const char_t *  not_before = _T("");
        bool            extends = false;    // The host reads the first characters of it as other tokens (`-` of `->`): they are dropped, not read.
    };

    // The probe of the words and the symbols of a language: the probe of the words (new_contextual_keyword_probe), and the symbols that the language reads
    // itself. The token of a symbol has the value of the language, and the value of the host when it reads the same characters as one token (the bar of the bits
    // of cs): the analyzer takes the one that fits. A host that does not have the symbol (vb) has it from the language alone. The symbols are copied.
    token_probe_t * new_contextual_symbol_probe(token_reader_context_t & context, const contextual_keywords_t & keywords,
                                                std::vector<contextual_symbol_t> symbols,
                                                const char_t * code, size_t length, const code_file_t * file);

    ////////// ////////// ////////// ////////// //////////

    // The reader of a language that is a member of a file and has the contextual words (lq, lm ...): it reads the common vocabulary (the names, the constants, the
    // punctuation) as the reader of the common vocabulary does, with the values in the range of the language (`base`: lang_token_range_t), and reads its own
    // words and symbols with `own` (its probe). So the tokens that the language reads are its own, not the ones of another language of the file.
    token_reader_t * new_member_token_reader(token_reader_context_t & context, element_value_t base, token_reader_t * own);

    // The reader of a language that is the top of a block (or of the code that the services of the languages below read): the reader of the services below, and the
    // member reader of the language, at the same places. `fallback` when they cannot read at the places.
    token_reader_t * new_layered_token_reader(token_reader_context_t & context, token_reader_t * below, token_reader_t * member, token_reader_t * fallback);

    // A language that reads its own tokens, and the reader that it registers (docs/common-lexer.md).
    struct merged_token_member_t
    {
        token_reader_t *    reader;
    };

    // The reader of the code of a file that has more languages: each language reads at the same place with its own reader, and the readings
    // are put together. L1 of the design: what the languages read at a place is
    //   - the candidates that are one token and have the same end: one token that has the values of all (`<` of cs and the `<` of another language);
    //   - the candidates of other ends: the one of the first language is taken (the order of `using language`), the others are not read yet.
    class merged_token_reader_t : public token_reader_t, public object_t
    {
    public:

        // `describe` writes the name of the value of a token (it is used by APRIL_DUMP_LANG=merged_tokens only).
        merged_token_reader_t(token_reader_context_t & context, std::vector<merged_token_member_t> members,
                              std::function<string_t (token_value_t)> describe = nullptr)
            : __context(context), __members(std::move(members)), __describe(std::move(describe))
        { }

        // Returns whether all the readers can read at a place.
        static bool can_read_all(const std::vector<merged_token_member_t> & members);

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override;

        // The probe of the readings of all the members (a reader over the reader of a code that has the language already, a query in a query).
        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override;
        virtual bool reads_literal_forms() override;
        virtual bool reads_newlines() override;

        X_TO_STRING_IMPL(_T("merged_token_reader_t"))

    private:
        token_reader_context_t &                    __context;
        std::vector<merged_token_member_t>          __members;
        std::function<string_t (token_value_t)>     __describe;
    };

    // The reader that reads a language with its probe (APRIL_PROBE_READ=1): the same tokens as the enumerator of the language, made at a place
    // one after the other. Used to prove that the reading at a place is the same as the reading in a row.
    class probe_driven_reader_t : public token_reader_t, public object_t
    {
    public:
        probe_driven_reader_t(token_reader_context_t & context, token_reader_t * base)
            : __context(context), __base(base)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override;

        X_TO_STRING_IMPL(_T("probe_driven_reader_t"))

    private:
        token_reader_context_t &    __context;
        token_reader_t *            __base;
    };

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::modules::compile


#endif // __COMPILE_TOKEN_READER_H__

#ifndef __LANG_CFAMILY_H__
#define __LANG_CFAMILY_H__

#include <compile.h>
#include <deque>
#include <modules/lang_cfamily/__cfamily_token_type.h>

// The reader of the languages of the C family (docs/common-lexer.md, L6): C#, C, and the languages that are embedded in the code of C# and read like it
// (lq, lm). It is a reader in C++ (a switch), not a lexicon, and it knows nothing of the language of C#: the tokens that it makes are the values of
// cfamily_token_value_t (the tokens that the grammar of C# names), the services of the languages do the rest.

namespace X_ROOT_NS::modules::lang_cfamily {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // Who reads the forms of the language literals (the strings with a suffix, @"" $"" """, here documents, the numbers 2i 123n): by_file is the reader that is
    // alone (a block, a hole): it reads them when the file has the language, and tells that it has not when it has not; none is the reader of a language of a file that
    // has the reader of the forms (it leaves them); only is that reader (it reads the forms and nothing else).
    enum class cfamily_forms_t { by_file, none, only };

    // A tag of a raw string (json"""...""" xml"""...""", the language literals gives them): the reader checks the text of the string when the code is compiled
    // (`check` is given the text, with the character U+E000 for each hole; it tells the template that the program gets, or the error), and makes the call
    // `type.Of("template", holes ...)`: `type` is a name with dots.
    struct cfamily_tag_t
    {
        const char_t *  name;
        const char_t *  type;
        bool            (*check)(const string_t & text, string_t & checked, string_t & error);
    };

    typedef std::vector<cfamily_tag_t> cfamily_tags_t;

    // What a language of the family adds to the reading of C#: each language that uses the reader says it (docs/common-lexer.md, L6).
    struct cfamily_reader_options_t
    {
        cfamily_forms_t forms = cfamily_forms_t::by_file;
        const cfamily_tags_t * tags = nullptr;          // The tags of the raw strings that the forms have (null: none).
        token_value_t   arrow = unknown_token_value;    // The value of the token `->` (C): the characters - and > that are together; none: they are two tokens.
    };

    // The token enumerator of the languages of the C family (C#, C, the embedded languages that read like C#).
    class cfamily_token_enumerator_t : public token_enumerator_base_t
    {
    public:

        // Constructor.
        template<typename ... _args_t>
        cfamily_token_enumerator_t(_args_t && ... args)
            : token_enumerator_base_t(std::forward<_args_t>(args) ...)
        { }

        // Returns next token.
        virtual token_t * next() override;

        // What the language adds (the holes of a string are read with the same options).
        cfamily_reader_options_t options;

        // Starts again at a place of the code: the left side is the last token that was read before it (null: none). The next token that is
        // read is the one that the code has there (the reading of a place does not depend on what was read before: `docs/common-lexer.md`).
        void restart(const char_t * place, const token_t * left);

        // The place after the characters that were read.
        const char_t * position() const { return __p; }

        // The token that was made with the one that was read, in its chain (the second one of `>>`, the rest of an interpolated string): null
        // when there is no more.
        token_t * next_in_chain();

        // Whether the token of the next place is the one of what cs cannot read (the token that nothing wants).
        static bool is_unknown(const token_t * token);

        // Whether a form of the language literals was read since `restart` (the reader that has the forms only: what else it reads is not its own).
        bool form_read() const { return __form_read; }

        // Whether a raw string that has a tag (json"""...""") starts at the place.
        const cfamily_tag_t * tag_at(const char_t * p) const { return __tag_at(p); }

        X_TO_STRING_IMPL(_T("cfamily_token_enumerator_t"))

    private:
        // The value of the token that is before: the one that was given by `restart`, or the last one that this reader made.
        token_value_t __left_value();
        const token_t * __left = nullptr;
        bool            __left_given = false;

        // The tokens that were made and are not given yet (the rest of a string that has holes, see cs_interpolated.cpp).
        std::deque<token_t *> __pending;

        // Reads a string that has holes ($"..{x}.."), or a raw string ("""...""").
        token_t * __read_interpolated(const char_t * p0, int dollars, bool verbatim);

        // The tag that a raw string has at the place (json"""..."""): null when it has none. Reads it when it has (the tag is `__tag` while it is read).
        const cfamily_tag_t * __tag_at(const char_t * p) const;
        const cfamily_tag_t * __tag = nullptr;
        token_t * __read_tagged(const char_t * p0, const cfamily_tag_t * tag);

        // Reads a here document (<<END, the lines, END) when the code has one at the place (__p is at the second <): null when it has not.
        token_data_t * __read_here_document();

        // A token of a form that the language literals gives (the strings that have holes, the verbatim and the raw strings): when the file does not have
        // the language, the token has the error that tells it.
        token_t * __literal_form(token_t * token);

        // Reads a number, or a decimal: the number that ends with m (1.5m) is the text of it, the character 1 is its first one.
        // The forms of the language literals (1.5f16, 2i, 123i128, 123u128, 123n) are a text too: the character 2, the suffix, the character 2,
        // the value (the compiler writes the call of a method of NumberLiteral: append_cvalue in modules/compile/ast.cpp).
        token_data_t * __read_number_or_decimal();

        // The suffix after a string ("abc"u8): when the token is a string and a suffix of the language literals follows, the token that
        // has the text of the literal (the character 2, the suffix, the character 2, the text of the string). Else the token.
        token_t * __string_suffix(token_t * token);

        // Whether this reader reads the forms of the language literals (see cfamily_forms_t).
        bool __forms_on() const;
        bool __form_read = false;

        token_t * __next_token = nullptr;
        bool      __word_pending = false;       // The last token is is, and, or, not (the words of the patterns).
        bool      __square_pending = false;     // The last token is [.
    };

    // The probe of the C family: it reads what C# has at any place of the code (the enumerator is started there with the token before).
    class cfamily_token_probe_t : public token_probe_t, public object_t
    {
    public:
        cfamily_token_probe_t(token_reader_context_t & context, lang_t * lang, const cfamily_reader_options_t & options,
                                                    const char_t * code, size_t length, const code_file_t * file)
            : __enumerator(context.compile_context.new_obj<cfamily_token_enumerator_t>(context, lang, code, length, file))
            , __end(code + length), __memory(context.memory())
        {
            __enumerator->options = options;
        }

        virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override;

        // The reader that has the forms reads them, the others leave them.
        virtual void literal_forms_elsewhere() override
        {
            if (__enumerator->options.forms != cfamily_forms_t::only)
                __enumerator->options.forms = cfamily_forms_t::none;
        }

        X_TO_STRING_IMPL(_T("cfamily_token_probe_t"))

    private:
        cfamily_token_enumerator_t * __enumerator;
        const char_t *          __end;
        memory_t *              __memory;       // The memory of the chains.
    };

    // The token reader of the C family. Each language of the family has a reader of its own that is derived from this one (cs_token_reader_t,
    // c_token_reader_t, lq_token_reader_t, lm_token_reader_t): it says the options, and what it adds to the tokens. `lang` is the language that the
    // log of the reader tells (it may be null: the reader logs nothing).
    class cfamily_token_reader_t : public token_reader_t
    {
    public:
        cfamily_token_reader_t(token_reader_context_t & context, lang_t * lang, const cfamily_reader_options_t & options = cfamily_reader_options_t())
            : __context(context), __lang(lang), __options(options)
        { }

        virtual token_enumerator_t * read(const char_t * code, size_t length, const code_file_t * file) override
        {
            cfamily_token_enumerator_t * enumerator = __context.compile_context.new_obj<cfamily_token_enumerator_t>(
                __context, __lang, code, length, file
            );

            enumerator->options = __options;
            return enumerator;
        }

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
        {
            return __context.compile_context.new_obj<cfamily_token_probe_t>(__context, __lang, __options, code, length, file);
        }

        virtual bool reads_literal_forms() override { return __options.forms == cfamily_forms_t::only; }

    protected:
        token_reader_context_t &    __context;
        lang_t *                    __lang;
        cfamily_reader_options_t    __options;
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cfamily

#endif  // __LANG_CFAMILY_H__

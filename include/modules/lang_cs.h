
#ifndef __LANG_CS_H__
#define __LANG_CS_H__

#include <compile.h>
#include <deque>
#include <modules/lang_cs/__cs_token_type.h>

namespace X_ROOT_NS::modules::lang_cs {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace compile;
    }

    ////////// ////////// ////////// ////////// //////////

    // CS language.
    class cs_lang_t : public lang_base_t
    {
    public:

        // Constructor.
        cs_lang_t(const lang_create_args_t & args);

        static const char_t * const __default_name__;

        X_TO_STRING_IMPL(_T("cs_lang_t"))
    };

    ////////// ////////// ////////// ////////// //////////

    // Cs log code.
    X_ENUM_(cs_log_code_t, sizeof(common_log_code_t))

        // informations
        __info__    = 10000,

        // warnings
        __warning__ = 14000,

        // errors
        __error__   = 17000,

        // Unexpected.
        unexpected  = 17100,

        // the end
        __the_end__ = 20000,

    X_ENUM_END

    #undef __LogCode

    ////////// ////////// ////////// ////////// //////////

    // Cs token enumerator.
    class cs_token_enumerator_t : public token_enumerator_base_t
    {
    public:

        // Constructor.
        template<typename ... _args_t>
        cs_token_enumerator_t(_args_t && ... args)
            : token_enumerator_base_t(std::forward<_args_t>(args) ...)
        { }

        // Returns next token.
        virtual token_t * next() override;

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

        X_TO_STRING_IMPL(_T("cs_token_enumerator_t"))

    private:
        // The value of the token that is before: the one that was given by `restart`, or the last one that this reader made.
        token_value_t __left_value();
        const token_t * __left = nullptr;
        bool            __left_given = false;

        // The tokens that were made and are not given yet (the rest of a string that has holes, see cs_interpolated.cpp).
        std::deque<token_t *> __pending;

        // Reads a string that has holes ($"..{x}.."), or a raw string ("""...""").
        token_t * __read_interpolated(const char_t * p0, int dollars, bool verbatim);

        // Reads a number, or a decimal: the number that ends with m (1.5m) is the text of it, the character 1 is its first one.
        token_data_t * __read_number_or_decimal();

        token_t * __next_token = nullptr;
        bool      __is_pending = false;         // The last token is is.
        bool      __square_pending = false;     // The last token is [.
    };

    // The probe of cs: it reads what C# has at any place of the code (the enumerator is started there with the token before).
    class cs_token_probe_t : public token_probe_t, public object_t
    {
    public:
        cs_token_probe_t(token_reader_context_t & context, lang_t * lang, const char_t * code, size_t length, const code_file_t * file)
            : __enumerator(context.compile_context.new_obj<cs_token_enumerator_t>(context, lang, code, length, file))
            , __end(code + length), __memory(context.memory())
        { }

        virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override;

        X_TO_STRING_IMPL(_T("cs_token_probe_t"))

    private:
        cs_token_enumerator_t * __enumerator;
        const char_t *          __end;
        memory_t *              __memory;       // The memory of the chains.
    };

    // The token reader of cs.
    class cs_token_reader_t : public ttoken_reader_t<cs_token_enumerator_t>
    {
        typedef ttoken_reader_t<cs_token_enumerator_t> __super_t;

    public:
        cs_token_reader_t(token_reader_context_t & context, lang_t * lang)
            : __super_t(context, lang), __context(context), __lang(lang)
        { }

        virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
        {
            return __context.compile_context.new_obj<cs_token_probe_t>(__context, __lang, code, length, file);
        }

    private:
        token_reader_context_t &    __context;
        lang_t *                    __lang;
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_cs

#endif  // __LANG_CS_H__

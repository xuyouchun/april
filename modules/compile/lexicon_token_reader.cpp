#include <compile.h>
#include <lang_lexicon.h>
#include <lib.h>
#include <algorithm.h>
#include <unordered_map>

namespace X_ROOT_NS::modules::compile {

    using namespace core;

    ////////// ////////// ////////// ////////// //////////
    // The token reader of a language that has a lexicon (lang_lexicon.h). It was a part of the language apl (a language that is written in April): a language that
    // is written in C++ (vb) reads its code with a lexicon the same way (docs/lang-vb.md).

    namespace
    {
        // The offset of a place in the code (the line and the column from 1).
        size_t __offset_of(const char_t * code, size_t length, int line, int column)
        {
            size_t p = 0;
            int current = 1;

            while (p < length && current < line)
            {
                if (code[p++] == _T('\n'))
                    current++;
            }

            return std::min(length, p + (size_t)std::max(column - 1, 0));
        }

        // The tokens of a code that is read with a lexicon: the lexer reads all of them at once, the errors become tokens at the end.
        class __token_enumerator_t : public token_enumerator_t, public object_t
        {
        public:
            __token_enumerator_t(token_reader_context_t & context, const lexicon_t & lexicon,
                    const lang_token_range_t & range, const char_t * code, size_t length,
                    const code_file_t * file, bool ignore_case, lexicon_token_maker_t * maker)
                : __context(context), __range(range), __code(code), __file(file), __maker(maker)
                , __error_value(range.value(lexicon.kinds().size() + 1))
            {
                lexicon_error_t error;
                if (!lexicon.tokenize(code, length, __tokens, error, ignore_case))
                {
                    __has_error = true;
                    __error_begin = __offset_of(code, length, error.line, error.column);
                    __error_length = error.unclosed? length - __error_begin : (__error_begin < length? 1 : 0);
                    __error_message = error.message;
                    __unclosed = error.unclosed;
                }
            }

            // Reads the next token.
            virtual token_t * next() override
            {
                compile_context_t & cc = __context.compile_context;

                if (__index < __tokens.size())
                {
                    const lexicon_token_t & t = __tokens[__index++];
                    if (__maker != nullptr)
                        return __maker->make(__context, t.kind, __code + t.begin, (int32_t)t.length, __file);

                    return cc.new_obj<token_t>(__range.value(t.kind + 1), __code + t.begin,
                                            (int32_t)t.length, (token_data_t *)nullptr, __file);
                }

                // What the lexer cannot read: a token that nothing wants, the syntax tells where it is.
                if (__has_error && !__error_read)
                {
                    __error_read = true;

                    char_t * message = __strings.acquire(__error_message.length() + 1);
                    std::char_traits<char_t>::copy(message, __error_message.c_str(), __error_message.length() + 1);

                    token_data_t * data = __datas.new_obj();
                    data->error = __errors.new_obj(
                        __unclosed? token_error_code_t::comment_end_missing : token_error_code_t::unknown_token, message
                    );

                    return cc.new_obj<token_t>(__error_value, __code + __error_begin,
                                                        (int32_t)__error_length, data, __file);
                }

                return nullptr;
            }

            X_TO_STRING_IMPL(_T("lexicon_token_enumerator_t"))

        private:
            token_reader_context_t &    __context;
            lang_token_range_t          __range;
            const char_t *              __code;
            const code_file_t *         __file;
            lexicon_token_maker_t *     __maker;

            std::vector<lexicon_token_t>    __tokens;
            size_t                          __index = 0;
            token_value_t                   __error_value;      // The value of the token of what cannot be read: no pattern has it.

            bool        __has_error = false, __error_read = false, __unclosed = false;
            size_t      __error_begin = 0, __error_length = 0;
            string_t    __error_message;

            al::heap_t<char_t[]>        __strings;
            al::heap_t<token_error_t>   __errors;
            al::heap_t<token_data_t>    __datas;
        };

        // The probe of a language that has a lexicon: it reads at a place, with the state that the token before left (the one that the lexicon asks for
        // its conditions). The comments are not given as candidates yet (docs/common-lexer.md, L4): they are read as spaces.
        class __token_probe_t : public token_probe_t, public object_t
        {
        public:
            __token_probe_t(token_reader_context_t & context, const lexicon_t & lexicon, const lang_token_range_t & range,
                            const char_t * code, size_t length, const code_file_t * file, bool ignore_case, lexicon_token_maker_t * maker)
                : __context(context), __range(range), __code(code), __length(length), __file(file), __maker(maker)
                , __reader(lexicon.reader(code, length, ignore_case)), __error_value(range.value(lexicon.kinds().size() + 1))
            { }

            virtual void read_at(const char_t * place, const token_t * left, token_candidates_t & candidates) override
            {
                if (place < __code || place >= __code + __length)
                    return;

                lexicon_state_t empty;
                const lexicon_state_t * state = &empty;

                if (left != nullptr)
                {
                    auto it = __states.find(left);
                    if (it != __states.end())
                        state = &it->second;
                }

                compile_context_t & cc = __context.compile_context;
                size_t position = (size_t)(place - __code);

                lexicon_read_t read;
                lexicon_state_t current = *state;

                while (__reader->read_at(position, current, read))
                {
                    // A comment is read as spaces, unless the place has another reading (a rule that is maybe): then both are given.
                    if (read.comment && read.others.empty())
                    {
                        position = read.begin + read.length;
                        continue;
                    }

                    // A character that no rule fits: the language does not read here (the merged reader makes the token of the error, when no
                    // other language reads the place).
                    if (read.unreadable)
                        return;

                    __append(read, false, candidates);

                    for (const lexicon_read_t & other : read.others)
                    {
                        if (!other.unreadable)
                            __append(other, true, candidates);
                    }

                    return;
                }
            }

            // A lexicon stops at its first error (as `tokenize` does).
            virtual bool stops_at_unreadable() override { return true; }

            X_TO_STRING_IMPL(_T("lexicon_token_probe_t"))

        private:
            // Appends a candidate of what was read.
            void __append(const lexicon_read_t & read, bool alternative, token_candidates_t & candidates)
            {
                compile_context_t & cc = __context.compile_context;

                token_candidate_t candidate;
                candidate.begin = __code + read.begin;
                candidate.length = (uint32_t)read.length;
                candidate.alternative = alternative;

                if (read.comment)
                {
                    // A comment that is a reading of the place: it has no token, the grammar does not see it.
                    candidate.trivia = true;
                }
                else if (read.unclosed)
                {
                    token_data_t * data = __datas.new_obj();
                    data->error = __errors.new_obj(token_error_code_t::comment_end_missing, (const char_t *)nullptr);

                    candidate.unknown = true;
                    candidate.ends_code = true;
                    candidate.tokens.push_back(cc.new_obj<token_t>(__error_value, candidate.begin, (int32_t)read.length, data, __file));
                }
                else
                {
                    token_t * token = __maker != nullptr?
                        __maker->make(__context, read.kind, candidate.begin, (int32_t)read.length, __file)
                      : cc.new_obj<token_t>(__range.value(read.kind + 1), candidate.begin,
                                                          (int32_t)read.length, (token_data_t *)nullptr, __file);

                    __states[token] = read.state;
                    candidate.tokens.push_back(token);
                }

                candidates.push_back(std::move(candidate));
            }

            token_reader_context_t &    __context;
            lang_token_range_t          __range;
            const char_t *              __code;
            size_t                      __length;
            const code_file_t *         __file;
            lexicon_token_maker_t *     __maker;

            std::unique_ptr<lexicon_reader_t>                       __reader;
            token_value_t                                           __error_value;
            std::unordered_map<const token_t *, lexicon_state_t>    __states;   // The state after each token that was read.

            al::heap_t<char_t[]>        __strings;
            al::heap_t<token_error_t>   __errors;
            al::heap_t<token_data_t>    __datas;
        };

        // The token reader of a language that has a lexicon.
        class __token_reader_t : public token_reader_t, public object_t
        {
        public:
            __token_reader_t(token_reader_context_t & context, const lexicon_t & lexicon,
                                                            const lang_token_range_t & range, bool ignore_case, lexicon_token_maker_t * maker)
                : __context(context), __lexicon(lexicon), __range(range), __ignore_case(ignore_case), __maker(maker)
            { }

            virtual token_enumerator_t * read(const char_t * code, size_t length,
                                                        const code_file_t * file) override
            {
                // A lexicon that has rules that are maybe reads the code at a place, the readings that disagree are forks (docs/common-lexer.md).
                if (__lexicon.has_maybe())
                    return new_probe_enumerator(__context, probe(code, length, file), code, length, file);

                return __context.new_obj<__token_enumerator_t>(__context, __lexicon, __range,
                                                                            code, length, file, __ignore_case, __maker);
            }

            virtual token_probe_t * probe(const char_t * code, size_t length, const code_file_t * file) override
            {
                return __context.new_obj<__token_probe_t>(__context, __lexicon, __range, code, length, file, __ignore_case, __maker);
            }

            virtual bool reads_newlines() override { return __lexicon.kind_of(_T("line_end")) >= 0; }

            X_TO_STRING_IMPL(_T("lexicon_token_reader_t"))

        private:
            token_reader_context_t &    __context;
            const lexicon_t &           __lexicon;
            lang_token_range_t          __range;
            bool                        __ignore_case;
            lexicon_token_maker_t *     __maker;
        };
    }

    // Returns the token reader of a lexicon: the tokens are in the range of the language, the code is read by the rules of the lexicon.
    token_reader_t * new_lexicon_token_reader(token_reader_context_t & context, const lexicon_t & lexicon,
                                                const lang_token_range_t & range, bool ignore_case, lexicon_token_maker_t * maker)
    {
        return context.new_obj<__token_reader_t>(context, lexicon, range, ignore_case, maker);
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::compile

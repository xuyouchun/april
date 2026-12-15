
#ifndef __LANG_LEXICON_H__
#define __LANG_LEXICON_H__

#include <core.h>
#include <memory>
#include <vector>
#include <string>

// The lexicon of a language that is written in April: how its code is split in tokens. The language says it as a text (Language.GetLexicon()):
//
//      base csharp                                     the lexer of C# (the default)
//      base csharp words shout, par ;                  the lexer of C#, and the contextual words of the language (names in the code that has not it)
//
//   or the rules of its own lexer:
//
//      # a comment to the end of the line
//      digit    fragment = [0-9] ;                     a part of other rules: it makes no token
//      space    skip     = [ \t\r\n]+ ;                a rule that has skip is read and left out
//      comment  skip     = "//" [^\n]* ;
//      block    skip     = nested("/*", "*/") ;        a comment that has comments in it
//      number            = digit+ ("." digit+)? ;
//      name              = [A-Za-z_] [A-Za-z0-9_]* ;
//      string            = "\"" ([^"\\] | "\\" .)* "\"" ;
//      transpose         = "'" when prev in (name, number, ")", "]", "'") and not space_before ;
//
//   name [skip|fragment|words|maybe|binary "op"|prefix "op"|postfix "op"] = pattern [when condition] ;
//                   binary "*": the tokens are a binary operator of the language, that has the priority and the direction of the operator * of C# (prefix
//                   and postfix the same for the operators of one operand). The expression that has it is the code of the language in a file (entry).
//                   maybe: the rule is a reading of the characters that goes with the one of the other rules, when it fits (the code is read both
//                   ways, the grammar tells which: `# b` is a comment or an operator): tokenize reads it as any rule.
//
//   pattern:    "text" (a string: \n \t \r \\ \" \xHH \uHHHH), [a-z] [^"] (a class: \d \w \s too), . (any character but a new line),
//               ( ) groups, | alternatives, * + ? {n} {n,} {n,m} repeats, the name of a fragment, nested("open", "close").
//               nested("{", "}", csharp) is a block of C# (a text, a character or a comment in it has no effect on the braces), nested("{", "}", lexicon)
//               is one of a lexicon ("...", [...] and # comments): the whole block is one token (as the blocks `tokens {...}` and `code {...}` of a dialect).
//   condition:  prev in (name, "text", ...)   the token before (a rule, or a text, as ")" ),    space_before   space_after   line_start
//               bracket == "("                the bracket that is open ( [ {,    not condition,    condition and condition.
//
// The token that is read is the longest one of all the rules (the rule that is before is taken when two are of the same length). The literals
// that the pattern of the language has (the punctuators + - ( ) ; and the keywords select) are tokens without a rule: they are the `extra
// literals` of the lexicon. A literal that is a word is a keyword: a token of the rule `name` that has its text is the keyword. The rule that makes the words is the one that says `words` (`ident words = ... ;`), or `name`.

namespace X_ROOT_NS::modules::compile {

    namespace
    {
        using namespace core;
    }

    // The error of the text of a lexicon, or of the code that is read: the place (the line and the column from 1).
    struct lexicon_error_t
    {
        string_t    message;
        int         line = 0;
        int         column = 0;
        bool        unclosed = false;   // A comment that is not closed (the code that is read).
    };

    // A token that the lexer read.
    struct lexicon_token_t
    {
        int         kind = -1;      // The index in lexicon_t::kinds().
        size_t      begin = 0;      // The place in the code.
        size_t      length = 0;
        int         line = 0;       // From 1.
        int         column = 0;     // From 1.
    };

    class lexicon_impl_t;

    // What the conditions of the rules ask about the code that was read before a place: the token before and the brackets that are open. A
    // reading at a place gets it (the code before the place is not read again), and gives the one that follows the token.
    struct lexicon_state_t
    {
        int                 prev_kind = -1;
        string_t            prev_text;
        std::vector<char_t> brackets;
    };

    // What is read at a place (a token, a comment, or what cannot be read).
    struct lexicon_read_t
    {
        size_t              begin = 0;          // The place of the first character (after the spaces).
        size_t              length = 0;
        int                 kind = -1;          // The index in lexicon_t::kinds() (a comment: the rule that is skip: -1).
        bool                comment = false;    // A rule that is skip and is not spaces.
        bool                unreadable = false; // A character that no rule fits (the length is 1).
        bool                unclosed = false;   // A comment that is not closed (it is the rest of the code).
        lexicon_state_t     state;              // The state after it (the one before it for a comment, and for what cannot be read).

        // Other readings of the same place, that the rules that are `maybe` give (a reading is the one that the rules that are not maybe give,
        // the other is the longest of the rules that are): the first reading is the one that tokenize takes.
        std::vector<lexicon_read_t> others;
    };

    class lexicon_reader_impl_t;

    // The reading of a code at a place, with the same rules as tokenize (docs/common-lexer.md): it lives as long as the lexicon that made it.
    class lexicon_reader_t
    {
    public:
        ~lexicon_reader_t();

        // Reads at the place: the spaces are skipped. False at the end of the code.
        bool read_at(size_t position, const lexicon_state_t & state, lexicon_read_t & out);

    private:
        friend class lexicon_t;
        lexicon_reader_t();
        std::unique_ptr<lexicon_reader_impl_t> __impl;
    };

    // A lexicon that was read and checked.
    class lexicon_t
    {
    public:
        ~lexicon_t();

        // Reads the text of a lexicon. `literals` are the literals that the pattern of the language has (see above). Null when there is an
        // error: it is told in the error.
        static std::shared_ptr<lexicon_t> parse(const string_t & text, const std::vector<string_t> & literals,
                                                lexicon_error_t & error);

        // Whether it is `base csharp`: the lexer of C# reads the code (it has no rules).
        bool is_base() const;

        // Whether a rule is maybe: the code can be read in more ways (the reading is by the probe, not by tokenize).
        bool has_maybe() const;

        // The name of the base lexer (csharp) when it is a base lexicon.
        const string_t & base_name() const;

        // The contextual words of a base lexicon (`words shout, par ;`): keywords of the language, names in the code that has not the language. Empty
        // for a lexicon that has rules (its keywords are tokens of it).
        const std::vector<string_t> & words() const;

        // The contextual words (and the keywords of the lexicon) are not sensitive to the case of their letters: `words nocase`.
        // (A lexicon that says `nocase when key == value` has it only for the parameters that have the value: ignore_case() is false, see the next one.)
        bool ignore_case() const;

        // The same, for the language that has the parameters (`nocase when case == insensitive`).
        bool ignore_case(const std::map<string_t, string_t> & params) const;

        // The parameter that `nocase when key == value` asks for (the key, the value, and whether it is == or !=). False when the words have no condition.
        bool ignore_case_condition(string_t & key, string_t & value, bool & equal) const;

        // The kinds of the tokens: the names of the rules that make tokens, then the literals of the pattern. A token has its index.
        const std::vector<string_t> & kinds() const;

        // The index of a kind (a rule, or a literal), -1 when it is not one.
        int kind_of(const string_t & name) const;

        // Whether the kind is a literal of the pattern (not a rule).
        bool is_literal(int kind) const;

        // Whether the tokens of the kind are the operator of the language (`name binary "*" = "**" ;`): binary, prefix or postfix, and the operator of C#
        // that it is like (the priority and the direction of that operator are its own).
        bool operator_of(int kind, string_t & arity, string_t & like) const;

        // How the operator is placed among the others (`name binary > "*" left = "**" ;`): `relation` is = (the same priority as the operator that it is like),
        // > (tighter) or <  (looser); `like_is_rule` tells that `like` is the name of another operator of the lexicon, not the text of one of C#; `assoc` is
        // left, right, or empty (the direction of the operator that it is like).
        bool operator_style_of(int kind, char_t & relation, bool & like_is_rule, string_t & assoc) const;

        // Reads all the tokens of the code (the ones of the rules that are skip are left out). False when a character cannot be read: it is told
        // in the error (the tokens that were read are kept).
        bool tokenize(const char_t * code, size_t length, std::vector<lexicon_token_t> & tokens, lexicon_error_t & error) const;

        // The same, with the case of the words that the language has (see ignore_case(params)).
        bool tokenize(const char_t * code, size_t length, std::vector<lexicon_token_t> & tokens, lexicon_error_t & error, bool ignore_case) const;

        // The reader of a code that reads at a place (the code must live as long as the reader).
        std::unique_ptr<lexicon_reader_t> reader(const char_t * code, size_t length) const;
        std::unique_ptr<lexicon_reader_t> reader(const char_t * code, size_t length, bool ignore_case) const;

        // The characters that a string takes in the code, after the marker is found: the `skip` of a block (the end of its code is found
        // by the markers, see find_marker).
        // Finds the first marker (%> ...) that is in the code, not in a string or a comment that the lexicon has: the position, or false.
        bool find_marker(const char_t * code, size_t length, size_t start, const char_t * const * markers, size_t marker_count,
                         size_t & position, size_t & marker_index) const;

    private:
        lexicon_t();
        std::unique_ptr<lexicon_impl_t> __impl;
    };

}   // namespace X_ROOT_NS::modules::compile

#endif  // __LANG_LEXICON_H__

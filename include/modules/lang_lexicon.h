
#ifndef __LANG_LEXICON_H__
#define __LANG_LEXICON_H__

#include <core.h>
#include <memory>
#include <vector>
#include <string>

// The lexicon of a language that is written in April: how its code is split in tokens. The language says it as a text (Language.GetLexicon()):
//
//      base csharp                                     the lexer of C# (the default)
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
//   name [skip|fragment|words] = pattern [when condition] ;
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

        // The name of the base lexer (csharp) when it is a base lexicon.
        const string_t & base_name() const;

        // The kinds of the tokens: the names of the rules that make tokens, then the literals of the pattern. A token has its index.
        const std::vector<string_t> & kinds() const;

        // The index of a kind (a rule, or a literal), -1 when it is not one.
        int kind_of(const string_t & name) const;

        // Whether the kind is a literal of the pattern (not a rule).
        bool is_literal(int kind) const;

        // Reads all the tokens of the code (the ones of the rules that are skip are left out). False when a character cannot be read: it is told
        // in the error (the tokens that were read are kept).
        bool tokenize(const char_t * code, size_t length, std::vector<lexicon_token_t> & tokens, lexicon_error_t & error) const;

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

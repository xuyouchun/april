#ifndef __LANG_DIALECT_H__
#define __LANG_DIALECT_H__

#include <modules/lang_apl.h>
#include <vector>

// The language `dialect`: a .dialect file is the text of a language that is written in April (docs/dialect.md), and it is turned to the C# text of the
// class of the language (it derives from System.Compiler.Languages.DialectLanguage), that is compiled with the other sources:
//
//      dialect Calc                                            the class (a namespace before the name is its namespace)
//      {
//          name "calc";                                        the name of the language, and its aliases: none of them is needed (the full name tells it)
//          alias "cc";
//          info { description "Arithmetic."; }                 (optional) the details: <info><description>...</description></info>
//          tokens { number = [0-9]+ ; space skip = [ ]+ ; }    (optional) the lexicon (lang_lexicon.h), `tokens base csharp;` is the default
//
//          operators expr over primary                         expr: the operators of the levels that follow, over the operands of `primary`
//          {
//              left "+" "-" ;                                  a level, from the lowest priority: left | right | prefix | postfix
//              left "*" "/" => $"{a} {op} {b}" ;               the action: an expression of April that gives C# text; a, op, b are the values
//          }
//
//          rule primary                                        rule: the alternatives, an alternative is a sequence of elements
//          {
//              number => $"{number}L" ;                        the value of an element is its text (a token) or the value of its rule
//              "(" e:expr ")" => $"({e})" ;                    e: a label; a literal has no value
//              name "(" args:expr % "," ")" => name + "(" + String.Join(", ", args) + ")" ;
//          }
//
//          root expr ;                                         the value of the root is the C# expression that takes the place of the block
//      }
//
// An element is a name (a token of the lexicon, or a rule), or a literal ("+", a keyword), with `?` (the value is null when it is absent), `*` or `+` (the
// value is String[]), or `% "separator"` (a list: String[]). An alternative that has no action must have one element that has a value: it is its value.
// In an action, fail("message") and fail(label, "message") are the errors of the code of the block (the second one at the place of the label).
// The file may begin with `import` and `using` lines (they are the ones of the class).
//
// The language of the files is itself a language of the framework, as lq or lm are: its grammar is a pattern (modules/lang_dialect/text.src) that the
// analyzer matches, and its lexicon is in the same file; the file is the code of a whole file (it has no markers <% %>). The compiler (dialect_compiler.cpp)
// reads the tree that was matched, checks it, and writes the C# text that is the translation of the file.
//
// The text that is made has the lines of the file: the actions are at the line where they are written (the columns are not), so the errors of C# are at
// the right line of the .dialect file. The pattern, the lexicon and the code that reads the tree are after the last line.

namespace X_ROOT_NS::modules::lang_dialect {

    ////////// ////////// ////////// ////////// //////////

    namespace
    {
        using namespace core;
        using namespace lang_apl;
    }

    // An error of the file: the place is the line and the column from 1.
    struct dialect_error_t
    {
        string_t    message;
        int         line = 0;
        int         column = 0;
    };

    // Turns the tree that the pattern of the dialect matched in the text of a file to the C# text of its class. False when there are errors (they are told,
    // the code is not usable).
    bool compile_dialect(const apl_syntax_t & root, const string_t & text, string_t & code, std::vector<dialect_error_t> & errors);

    // The definition of the language `dialect`: its names, its pattern, its lexicon, and its translation (compile_dialect). The compiler adds it to its languages.
    apl_language_def_t dialect_language_def();

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS::modules::lang_dialect

#endif  // __LANG_DIALECT_H__

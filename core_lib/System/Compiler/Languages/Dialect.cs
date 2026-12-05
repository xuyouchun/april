/*
 *  System.dll
 *
 *  The base class of the languages that are written as a dialect (a .dialect file, see docs/dialect.md). The compiler turns the file into a class
 *  that derives from DialectLanguage: the pattern, the lexicon, and the code that reads the tree are made from the rules of the file, the
 *  actions of the rules are the bodies of methods. This class has what that code needs.
 */

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

public abstract class DialectLanguage : Language
{
    // IsNode, IsToken, Fail and Warn that the code of the actions calls are the ones of Language.
}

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
    // Whether the child i of the node is a node of the rule.
    protected static Boolean IsNode(ParseNode node, Int32 index, String rule)
    {
        if (index >= node.ChildCount)
            return false;

        if (node.IsToken(index))
            return false;

        ParseNode child = node.Node(index);
        return child.Is(rule);
    }

    // Whether the child i of the node is a token of the kind (the name of a rule of the lexicon, or the text of a literal).
    protected static Boolean IsToken(ParseNode node, Int32 index, String kind)
    {
        if (index >= node.ChildCount)
            return false;

        if (!node.IsToken(index))
            return false;

        ParseToken child = node.Token(index);
        return child.Is(kind);
    }

    // The code of the actions says `fail("message")` or `fail(label, "message")`: an error of the code of the block, at the element of the label.
    protected static String Fail(String message)
    {
        throw new LanguageException(message);
    }

    protected static String Fail(ParseElement at, String message)
    {
        Int32 line = 0;
        Int32 column = 0;

        if (at.IsToken)
        {
            ParseToken token = at.Token;
            line = token.Line;
            column = token.Column;
        }
        else
        {
            ParseNode node = at.Node;
            line = node.Line;
            column = node.Column;
        }

        throw new LanguageException(message, line, column);
    }
}

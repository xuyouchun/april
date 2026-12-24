/*
 *  System.dll
 *
 *  Languages that are written in April: the base class of a language, the attributes that mark it, and the exception of its errors.
 *
 *      [Language("calc", Aliases = "cc", Info = "<info><author>ann</author><version>1.0</version></info>")]
 *      public class Calc : Language
 *      {
 *          public override String GetPattern() => "...";
 *          public override String Translate(ParseTree tree, LanguageContext context) => "...";       // C# text
 *      }
 *
 *  The compiler finds the class by its attribute, asks the pattern (and the lexicon) once, and gives the tree of every block of the language
 *  (ParseTree: the memory that the compiler wrote) to Translate, that returns the C# text that takes the place of the block.
 *
 *  The names: Name is one word of lowercase letters (1 to 16), each alias is a short word of lowercase letters and digits that starts with a letter (1 to 8).
 *  The full name of a language is the namespace and the class (case sensitive): System.ScientificComputing.Scientific; a block can use it too.
 */

using Collections;
using Reflection;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

// Marks a class that is a language: <%name ... %> blocks are given to it.
[AttributeUsage(AttributeTargets.Class)]
public class LanguageAttribute : Attribute
{
    // The name: one word of lowercase letters (it can be empty: the language has its full name, and its aliases).
    public String Name;

    // The abbreviations, separated by a comma or a space: "lq", "lq, l".
    public String Aliases;

    // The details, as XML: <info><author/><copyright/><url/><version/><description/><usage/></info>.
    public String Info;

    // The documents of the language (text of Markdown, embedded in the assembly as resources): the language of each (a culture: en, zh, zh-CN) and the name of its
    // resource, as "en=Sci.en.md;zh=Sci.zh.md". The first is the default; "Sci.md" (no culture) is a document that has no language. See docs/language-docs.md.
    public String Doc;

    // What the IDE knows of the language (colors, completion, templates of files): the class that derives from LanguageSupport (the library of the IDE), as
    // "Namespace.Class" of the assembly that has the language, or "File.apl:Namespace.Class" of another assembly (next to it). Empty: the IDE shows the code as text.
    public String Support;

    public LanguageAttribute(String name) { Name = name; }
}

////////// ////////// ////////// ////////// //////////

// Marks an assembly that has a language, with its class. The compiler writes it for every class that has LanguageAttribute: it is quick to know
// that an assembly has languages, and which ones, without looking at all its types (a program cannot list them).
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public class LanguageClassAttribute : Attribute
{
    // The class.
    public Type Class;

    public LanguageClassAttribute(Type type) { Class = type; }
}

////////// ////////// ////////// ////////// //////////

// An error of the code of a block: the compiler shows it at the place of the code.
public class LanguageException : Exception
{
    // The place in the code of the block: the line and the column from 1 (0: not known).
    public Int32 Line;
    public Int32 Column;

    public LanguageException(String message) : base(message) { }

    public LanguageException(String message, Int32 line, Int32 column) : base(message)
    {
        Line = line;
        Column = column;
    }

    // An error at a node of the tree.
    public LanguageException(String message, ParseNode node) : base(message)
    {
        Line = node.Line;
        Column = node.Column;
    }

    // An error at a token of the tree.
    public LanguageException(String message, ParseToken token) : base(message)
    {
        Line = token.Line;
        Column = token.Column;
    }
}

////////// ////////// ////////// ////////// //////////

// The base class of a language that is written in April. The classes that derive from it have a constructor without parameters.
public abstract class Language
{
    // What the language keeps between its blocks (LanguageContext.Shared) and the numbers of the names that it made (LanguageContext.NewName).
    internal Dictionary<String, Object> SharedState = new Dictionary<String, Object>();
    internal Dictionary<String, Int32> NameCounters = new Dictionary<String, Int32>();

    private static LanguageContext? __context;

    // The patterns of the language (the text that the compiler reads like the text of the patterns of its own languages).
    public abstract String GetPattern();

    // The parameters of the language (`using language x(key: value);`, docs/lang-params.md): a line for each key, `key=value1|value2|value3` (the first value is the
    // default). The default is none. At most 256 combinations.
    public virtual String GetParams() => "";

    // The final pattern for the values of the parameters (a text without directives): null (the default) is GetPattern(). The compiler asks it once for each
    // combination that a file uses; GetPattern() is the text for the other uses (the names of its rules are those of all the combinations).
    public virtual String? GetPatternFor(Dictionary<String, String> values) => null;

    // The lexicon of the language: how its code is split in tokens. The default is the lexer of C#.
    // A language that keeps the lexer of C# can say its keywords, the words that are names in the code that has not the language and keywords where its
    // patterns ask them: "base csharp\nwords shout, par ;". A name that is not a token of C# and not one of the words is an error in the pattern.
    public virtual String GetLexicon() => "base csharp";

    // What can be written at a place of the code of the language, for an editor: the grammar tells it from the pattern (the tokens that it takes there and the names of
    // its rules), and the language can add what it knows (the names of its functions ...) or take away. `items` and the answer are a line for each one: `token`, a tab and
    // the text (a keyword or a sign), or `rule`, a tab and the name of the rule (a kind of thing: type, expression ...). The default gives the items as they are.
    public virtual String AdjustCompletion(String items) => items;

    // Translates the tree of a block to the C# text that takes its place (an expression or statements, as the pattern says). An error of the
    // code is a LanguageException, or Error() of the context.
    //
    // A language gives its code as a text (Translate) or as a tree of nodes (TranslateNode: Ast.Call(...), Ast.Expr("f($0)", a), see SyntaxNode.cs):
    // it overrides one of them. The one that it does not override is made from the other.
    public virtual String Translate(ParseTree tree, LanguageContext context)
    {
        if (__translating)
            throw new InvalidOperationException("a language must override Translate or TranslateNode");

        __translating = true;
        try
        {
            return TranslateNode(tree, context).ToCode();
        }
        finally
        {
            __translating = false;
        }
    }

    // Translates the tree of a block to the nodes that take its place.
    public virtual SyntaxNode TranslateNode(ParseTree tree, LanguageContext context)
    {
        if (__translating)
            throw new InvalidOperationException("a language must override Translate or TranslateNode");

        __translating = true;
        try
        {
            return Ast.Raw(Translate(tree, context));
        }
        finally
        {
            __translating = false;
        }
    }

    private Boolean __translating;

    ////////// ////////// ////////// ////////// //////////

    // The context of the block that is translated now: for the helpers that are static (the methods that the actions of a dialect call). It is only valid
    // while Translate runs.
    protected static LanguageContext Context
    {
        get
        {
            if (__context == null)
                throw new InvalidOperationException("no block is translated now: the context is only valid while Translate runs");

            return __context;
        }
    }

    internal static Void SetContext(LanguageContext? context)
    {
        __context = context;
    }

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

    // An error of the code of the block: it ends the translation, at the place (the element, or the line and the column of the code).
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

    // A warning of the code of the block: the translation goes on. It gives "" so it can be a part of an expression of text.
    protected static String Warn(String message)
    {
        Context.Warning(message);
        return "";
    }

    protected static String Warn(ParseElement at, String message)
    {
        Context.Warning(message, at);
        return "";
    }
}

////////// ////////// ////////// ////////// //////////

// The rules of the names of a language: the name is one word of lowercase letters (1 to 16), an alias is lowercase letters and digits that
// starts with a letter (1 to 8). A name or an alias that is longer is an error: the names are typed in the code, short ones are for it.
public static class LanguageNames
{
    public const Int32 MaxNameLength = 16;
    public const Int32 MaxAliasLength = 8;

    // The problem of the name and the aliases (separated by a comma or a space), or null when they are right.
    public static String? Check(String? name, String? aliases)
    {
        // The name is not needed: a language that has not it is told by its full name (and by its aliases).
        if (name != null && name.Length > MaxNameLength)
            return "the name '" + name + "' is longer than " + MaxNameLength + " characters";

        if (name != null)
        {
            for (Int32 k = 0; k < name.Length; k++)
            {
                if (name[k] < 'a' || name[k] > 'z')
                    return "the name '" + name + "' has a character that is not a lowercase letter";
            }
        }

        if (aliases == null)
            return null;

        Int32 start = 0;
        for (Int32 k = 0; k <= aliases.Length; k++)
        {
            if (k < aliases.Length && aliases[k] != ',' && aliases[k] != ' ')
                continue;

            if (k > start)
            {
                String alias = aliases.Substring(start, k - start);
                String? problem = __CheckAlias(alias);
                if (problem != null)
                    return problem;
            }

            start = k + 1;
        }

        return null;
    }

    private static String? __CheckAlias(String alias)
    {
        if (alias.Length > MaxAliasLength)
            return "the alias '" + alias + "' is longer than " + MaxAliasLength + " characters";

        for (Int32 k = 0; k < alias.Length; k++)
        {
            Char c = alias[k];
            Boolean letter = c >= 'a' && c <= 'z';
            Boolean digit = c >= '0' && c <= '9';

            if (!letter && !(digit && k > 0))
                return "the alias '" + alias + "' must be lowercase letters and digits, and start with a letter";
        }

        return null;
    }
}

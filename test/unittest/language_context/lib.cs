// Languages that use the context of the block (LanguageContext): ctxinfo tells what the context knows, check tells messages.

import System;

using System;
using System.Compiler.Languages;

// The code is names: the text is a string that tells the file, the form, the name of the language, the place of the code, the place of its last name
// in the file, and two names that were made.
[Language("ctxinfo")]
class CtxInfo : Language
{
    public override String GetPattern() => "$: name+ code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode root = tree.Root;
        ParseToken last = root.Token(root.ChildCount - 1);
        SourcePosition at = context.Position(last);

        return "\"" + context.FileName + " " + context.Form + " " + context.Name + " " + context.BeginLine + ":" + context.BeginColumn
            + "-" + context.EndLine + ":" + context.EndColumn + " last " + at.Line + ":" + at.Column + " " + context.NewName("t") + " " + context.NewName("t")
            + " [" + context.Text + "]\"";
    }
}

// A name that has more than 5 characters is a warning, `info` is an information, `bad` an error, `boom` an exception.
[Language("check")]
class Check : Language
{
    public override String GetPattern() => "$: name+ code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode root = tree.Root;
        for (Int32 k = 0; k < root.ChildCount; k++)
        {
            ParseToken token = root.Token(k);
            if (token.Text == "bad")
                context.Error("the name 'bad' is not good", token);
            else if (token.Text == "boom")
                throw new LanguageException("boom", token);
            else if (token.Text == "info")
                context.Info("an information", token);
            else if (token.Text.Length > 5)
                context.Warning("the name '" + token.Text + "' is long", token);
        }

        return "\"ok\"";
    }
}

// A language that does not use the context.
[Language("plain")]
class Plain : Language
{
    public override String GetPattern() => "$: name+ code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context) => "\"plain\"";
}

// The text has a name that does not exist (Missing) at the place of the second token, and one that does (Present) at the first: the error of C# is told at the
// second token (LanguageContext.At), not at the whole block.
[Language("mark")]
class Mark : Language
{
    public override String GetPattern() => "$: name+ code_end? ;";

    public override String Translate(ParseTree tree, LanguageContext context)
    {
        ParseNode root = tree.Root;
        return "(" + context.At(root.Token(0), "1") + " + " + context.At(root.Token(1), "Missing") + ")";
    }
}

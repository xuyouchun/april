/*
 *  System.dll
 *
 *  LanguageContext: what a language knows about the block that it translates, besides its tree (System.Compiler.Languages).
 *
 *      public override String Translate(ParseTree tree, LanguageContext context)
 *      {
 *          SourcePosition at = context.Position(tree.Root);             // the place of the node in the file: file, line, column from 1
 *          if (context.Form == LanguageForm.Flag) ...
 *          context.Warning("the name is long", tree.Root.Node(0));      // a warning at a node: the translation goes on
 *          String temp = context.NewName("t");                          // __t1, __t2 ...: a name that the file has not used
 *          ...
 *      }
 *
 *  The compiler makes one for each block, and it is valid while Translate runs. The lines and the columns of the nodes and the tokens of the tree
 *  are in the code of the block (1 is its first line); Position() tells the ones in the file.
 */

using Collections;

namespace Compiler.Languages;

////////// ////////// ////////// ////////// //////////

// How the code of the language is in the host code.
public enum LanguageForm
{
    Block = 0,          // <%name code %>
    Flag = 1,           // ``name code
    File = 2,           // the code of a whole file (a file of the language)
}

////////// ////////// ////////// ////////// //////////

// The level of a message of a language.
public enum LanguageLevel
{
    Error = 0,
    Warning = 1,
    Info = 2,
}

////////// ////////// ////////// ////////// //////////

// A place in a file: the line and the column start from 1 (0: not known).
public struct SourcePosition
{
    public String File;
    public Int32 Line;
    public Int32 Column;

    public SourcePosition(String file, Int32 line, Int32 column)
    {
        File = file;
        Line = line;
        Column = column;
    }

    // "file(line,column)".
    public String Describe() => File + "(" + Line + "," + Column + ")";
}

////////// ////////// ////////// ////////// //////////

// One message of the translation: the compiler shows it at its place in the code of the block.
public sealed class LanguageMessage
{
    public LanguageLevel Level;
    public String Text;

    // The place in the code of the block (0: the whole block).
    public Int32 Line;
    public Int32 Column;

    public LanguageMessage(LanguageLevel level, String text, Int32 line, Int32 column)
    {
        Level = level;
        Text = text;
        Line = line;
        Column = column;
    }
}

////////// ////////// ////////// ////////// //////////

public sealed class LanguageContext
{
    private List<LanguageMessage> __messages = new List<LanguageMessage>();
    private Language __language;

    // The separator of the fields of the text that the compiler gives (see Parse).
    internal const Char Separator = (Char)1;

    // The file that has the block: its path and its name.
    public String FilePath { get; private set; }
    public String FileName { get; private set; }

    // The name of the assembly that is compiled.
    public String AssemblyName { get; private set; }

    // How the code is written in the host code, and the word that tells the language there (`sci`, an alias, or the full name).
    public LanguageForm Form { get; private set; }
    public String Name { get; private set; }

    // The code of the block, as it is in the file (the tree has the positions in it).
    public String Text { get; private set; }

    // The place of the code of the block in the file: the first character, and the one after the last (lines and columns from 1).
    public Int32 BeginLine { get; private set; }
    public Int32 BeginColumn { get; private set; }
    public Int32 EndLine { get; private set; }
    public Int32 EndColumn { get; private set; }

    internal LanguageContext(Language language, String filePath, String fileName, String assemblyName, LanguageForm form, String name,
                                Int32 beginLine, Int32 beginColumn, Int32 endLine, Int32 endColumn, String text)
    {
        __language = language;
        FilePath = filePath;
        FileName = fileName;
        AssemblyName = assemblyName;
        Form = form;
        Name = name;
        BeginLine = beginLine;
        BeginColumn = beginColumn;
        EndLine = endLine;
        EndColumn = endColumn;
        Text = text;
    }

    // A context for the tests of a language, that has no compiler: the code is at the line 1 of a file of the name.
    public static LanguageContext ForTest(Language language, String text)
    {
        Int32 lines = 1;
        Int32 last = 0;
        for (Int32 k = 0; k < text.Length; k++)
        {
            if (text[k] == '\n')
            {
                lines++;
                last = k + 1;
            }
        }

        return new LanguageContext(language, "test.cs", "test.cs", "test", LanguageForm.Block, "test", 1, 1, lines, text.Length - last + 1, text);
    }

    // Reads the text that the compiler gives: the fields separated by Separator, the code of the block is the last one (it may have the separator).
    internal static LanguageContext Parse(Language language, String blob)
    {
        String[] fields = blob.Split(Separator);
        if (fields.Length < 10)
            throw new InvalidOperationException("the context of the block is wrong: " + fields.Length + " fields");

        Int32 start = 0;
        for (Int32 k = 0; k < 9; k++)
            start += fields[k].Length + 1;

        return new LanguageContext(language, fields[0], fields[1], fields[2], (LanguageForm)Int32.Parse(fields[3]), fields[4],
                                    Int32.Parse(fields[5]), Int32.Parse(fields[6]), Int32.Parse(fields[7]), Int32.Parse(fields[8]),
                                    blob.Substring(start));
    }

    ////////// ////////// ////////// ////////// //////////

    // The place in the file of a place in the code of the block (the line and the column of the tree).
    public SourcePosition Position(Int32 line, Int32 column)
    {
        if (line <= 0)
            return new SourcePosition(FilePath, BeginLine, BeginColumn);

        if (line == 1)
            return new SourcePosition(FilePath, BeginLine, BeginColumn + column - 1);

        return new SourcePosition(FilePath, BeginLine + line - 1, column);
    }

    public SourcePosition Position(ParseNode node) => Position(node.Line, node.Column);

    public SourcePosition Position(ParseToken token) => Position(token.Line, token.Column);

    public SourcePosition Position(ParseElement element) => element.IsToken? Position(element.Token) : Position(element.Node);

    ////////// ////////// ////////// ////////// //////////

    // The messages: an error stops the translation after it ends (the compiler tells all of them, then the block is the number 0); a warning
    // or an information does not.
    public void Error(String message) => Add(LanguageLevel.Error, message, 0, 0);

    public void Error(String message, Int32 line, Int32 column) => Add(LanguageLevel.Error, message, line, column);

    public void Error(String message, ParseNode node) => Add(LanguageLevel.Error, message, node.Line, node.Column);

    public void Error(String message, ParseToken token) => Add(LanguageLevel.Error, message, token.Line, token.Column);

    public void Error(String message, ParseElement element) => Add(LanguageLevel.Error, message, LineOf(element), ColumnOf(element));

    public void Warning(String message) => Add(LanguageLevel.Warning, message, 0, 0);

    public void Warning(String message, Int32 line, Int32 column) => Add(LanguageLevel.Warning, message, line, column);

    public void Warning(String message, ParseNode node) => Add(LanguageLevel.Warning, message, node.Line, node.Column);

    public void Warning(String message, ParseToken token) => Add(LanguageLevel.Warning, message, token.Line, token.Column);

    public void Warning(String message, ParseElement element) => Add(LanguageLevel.Warning, message, LineOf(element), ColumnOf(element));

    public void Info(String message) => Add(LanguageLevel.Info, message, 0, 0);

    public void Info(String message, ParseNode node) => Add(LanguageLevel.Info, message, node.Line, node.Column);

    public void Info(String message, ParseToken token) => Add(LanguageLevel.Info, message, token.Line, token.Column);

    // Whether an error was told.
    public Boolean HasErrors
    {
        get
        {
            for (Int32 k = 0; k < __messages.Count; k++)
            {
                if (__messages[k].Level == LanguageLevel.Error)
                    return true;
            }

            return false;
        }
    }

    // The messages that were told, in order.
    public Int32 MessageCount => __messages.Count;

    public LanguageMessage MessageAt(Int32 index) => __messages[index];

    internal void Add(LanguageLevel level, String message, Int32 line, Int32 column)
    {
        __messages.Add(new LanguageMessage(level, message, line, column));
    }

    private static Int32 LineOf(ParseElement element) => element.IsToken? element.Token.Line : element.Node.Line;

    private static Int32 ColumnOf(ParseElement element) => element.IsToken? element.Token.Column : element.Node.Column;

    ////////// ////////// ////////// ////////// //////////

    // A mark for the text that the language gives: the tokens of the text that follow it are at that place of the code of the block (until the next mark), so
    // an error of C# in them is told there. The text has it as a comment: `Mark(node) + "Sci.Add(" + ...`. A place that is not known (the line 0) gives no mark.
    public String Mark(Int32 line, Int32 column) => line <= 0? "" : "/*@" + line + ":" + column + "*/";

    public String Mark(ParseNode node) => Mark(node.Line, node.Column);

    public String Mark(ParseToken token) => Mark(token.Line, token.Column);

    // The text that is at the place of the node, or of the token.
    public String At(ParseNode node, String text) => Mark(node) + text;

    public String At(ParseToken token, String text) => Mark(token) + text;

    ////////// ////////// ////////// ////////// //////////

    // A name that the code of the file has not got from this method yet: `prefix` and a number (`__t1`, `__t2` ...). The numbers go on in all
    // the blocks of the file, so the names of two blocks of one method are not the same.
    public String NewName(String prefix)
    {
        Int32 number = 0;
        __language.NameCounters.TryGetValue(FilePath, out number);
        number++;
        __language.NameCounters[FilePath] = number;
        return "__" + prefix + number;
    }

    // A place for what the language keeps from a block to the next one (a cache, a table of what it saw): it lives as long as the compile.
    public Dictionary<String, Object> Shared => __language.SharedState;
}

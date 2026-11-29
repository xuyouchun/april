/*
 *  System.dll
 *
 *  The enums, the options, the exception and the naming policies of System.Text.Json.
 */

namespace Text.Json;

using Text.Encodings.Web;

////////// ////////// ////////// ////////// //////////

// The kind of a token that a reader reads (the numbers are those of .NET).
public enum JsonTokenType
{
    None = 0,
    StartObject = 1,
    EndObject = 2,
    StartArray = 3,
    EndArray = 4,
    PropertyName = 5,
    Comment = 6,
    String = 7,
    Number = 8,
    True = 9,
    False = 10,
    Null = 11
}

// The kind of a value of a document.
public enum JsonValueKind
{
    Undefined = 0,
    Object = 1,
    Array = 2,
    String = 3,
    Number = 4,
    True = 5,
    False = 6,
    Null = 7
}

// What a reader does with the comments (/* */ and //): they are an error (the default), they are skipped, or they are tokens.
public enum JsonCommentHandling
{
    Disallow = 0,
    Skip = 1,
    Allow = 2
}

////////// ////////// ////////// ////////// //////////

public class JsonReaderOptions
{
    public JsonReaderOptions() { }

    // A comma before the end of an array or an object is allowed.
    public Boolean AllowTrailingCommas { get; set; }

    public JsonCommentHandling CommentHandling { get; set; }

    // The depth of the arrays and the objects (the default is 64).
    public Int32 MaxDepth { get; set; }

    internal Int32 Depth => MaxDepth == 0 ? 64 : MaxDepth;

    public JsonReaderOptions Clone()
    {
        JsonReaderOptions copy = new JsonReaderOptions();
        copy.AllowTrailingCommas = AllowTrailingCommas;
        copy.CommentHandling = CommentHandling;
        copy.MaxDepth = MaxDepth;
        return copy;
    }
}

public class JsonDocumentOptions
{
    public JsonDocumentOptions() { }

    public Boolean AllowTrailingCommas { get; set; }

    // Allow is not valid for a document: its nodes have no comments.
    public JsonCommentHandling CommentHandling { get; set; }

    public Int32 MaxDepth { get; set; }

    internal JsonReaderOptions ToReaderOptions()
    {
        if (CommentHandling == JsonCommentHandling.Allow)
            throw new ArgumentException("The JsonDocument does not allow the comments as nodes: use Skip or Disallow.");

        JsonReaderOptions options = new JsonReaderOptions();
        options.AllowTrailingCommas = AllowTrailingCommas;
        options.CommentHandling = CommentHandling;
        options.MaxDepth = MaxDepth;
        return options;
    }
}

public class JsonWriterOptions
{
    public JsonWriterOptions() { }

    public Boolean Indented { get; set; }

    // The writer does not check that the document is well formed (a value in an object has a name, the arrays and the objects are closed).
    public Boolean SkipValidation { get; set; }

    // What is escaped: the default encoder escapes the characters that are not ASCII and those that HTML cares about (< > & ' +).
    public JavaScriptEncoder? Encoder { get; set; }

    public Int32 MaxDepth { get; set; }

    public Char IndentCharacter { get; set; } = ' ';

    public Int32 IndentSize { get; set; } = 2;

    public String NewLine { get; set; } = "\n";

    internal Int32 Depth => MaxDepth == 0 ? 1000 : MaxDepth;

    public JsonWriterOptions Clone()
    {
        JsonWriterOptions copy = new JsonWriterOptions();
        copy.Indented = Indented;
        copy.SkipValidation = SkipValidation;
        copy.Encoder = Encoder;
        copy.MaxDepth = MaxDepth;
        copy.IndentCharacter = IndentCharacter;
        copy.IndentSize = IndentSize;
        copy.NewLine = NewLine;
        return copy;
    }
}

////////// ////////// ////////// ////////// //////////

// A text is not valid JSON, or a value cannot be converted. The line and the position are those of the error when they are known, the path
// is the one of the serializer (the names of the properties and the indexes: $.a[2].b).
public class JsonException : SystemException
{
    public JsonException() : base("A JSON error occurred.") { }

    public JsonException(String? message) : base(message) { }

    public JsonException(String? message, String? path, Int64? lineNumber, Int64? bytePositionInLine) : base(message)
    {
        __path = path;
        __lineNumber = lineNumber;
        __bytePositionInLine = bytePositionInLine;
    }

    public String? Path => __path;

    // The line of the error (the first is 0); null when it is not known.
    public Int64? LineNumber => __lineNumber;

    // The position in the line (the first is 0); null when it is not known.
    public Int64? BytePositionInLine => __bytePositionInLine;

    private String? __path;
    private Int64? __lineNumber;
    private Int64? __bytePositionInLine;
}

////////// ////////// ////////// ////////// //////////

// The names of the properties of a type, as the JSON has them.
public abstract class JsonNamingPolicy
{
    public abstract String ConvertName(String name);

    // userName -> userName, UserName -> userName
    public static JsonNamingPolicy CamelCase => new JsonCamelCasePolicy();

    // UserName -> user_name
    public static JsonNamingPolicy SnakeCaseLower => new JsonWordsPolicy('_', false);

    public static JsonNamingPolicy SnakeCaseUpper => new JsonWordsPolicy('_', true);

    // UserName -> user-name
    public static JsonNamingPolicy KebabCaseLower => new JsonWordsPolicy('-', false);

    public static JsonNamingPolicy KebabCaseUpper => new JsonWordsPolicy('-', true);
}

internal class JsonCamelCasePolicy : JsonNamingPolicy
{
    // The upper case letters at the start are lower case, until the one that starts a word (URLPath -> urlPath, ID -> id).
    public override String ConvertName(String name)
    {
        if (name == null || name.Length == 0 || !Char.IsUpper(name[0]))
            return name;

        Char[] chars = name.ToCharArray();

        for (Int32 k = 0; k < chars.Length; k++)
        {
            if (k == 1 && !Char.IsUpper(chars[k]))
                break;

            Boolean hasNext = k + 1 < chars.Length;

            if (k > 0 && hasNext && !Char.IsUpper(chars[k + 1]))
            {
                // The first letter of a word that follows the upper case ones (the P of URLPath is a letter of the next word).
                if (chars[k + 1] == ' ')
                    chars[k] = Char.ToLower(chars[k]);

                break;
            }

            chars[k] = Char.ToLower(chars[k]);
        }

        return String.FromChars(chars);
    }
}

// The words of a name (UserName, userID, user_name) joined by a separator.
internal class JsonWordsPolicy : JsonNamingPolicy
{
    public JsonWordsPolicy(Char separator, Boolean upper)
    {
        __separator = separator;
        __upper = upper;
    }

    public override String ConvertName(String name)
    {
        if (name == null || name.Length == 0)
            return name;

        StringBuilder sb = new StringBuilder();

        for (Int32 k = 0; k < name.Length; k++)
        {
            Char c = name[k];

            if (c == '_' || c == '-' || c == ' ')
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != __separator)
                    sb.Append(__separator);

                continue;
            }

            // A new word starts at an upper case letter that follows a lower case letter or a digit, or that is followed by a lower case
            // letter after other upper case ones (URLPath: URL, Path).
            if (Char.IsUpper(c) && k > 0)
            {
                Char prev = name[k - 1];
                Boolean nextLower = k + 1 < name.Length && Char.IsLower(name[k + 1]);

                if ((Char.IsLower(prev) || Char.IsDigit(prev) || (Char.IsUpper(prev) && nextLower)) && sb.Length > 0 && sb[sb.Length - 1] != __separator)
                    sb.Append(__separator);
            }

            sb.Append(__upper ? Char.ToUpper(c) : Char.ToLower(c));
        }

        return sb.ToString();
    }

    private Char __separator;
    private Boolean __upper;
}

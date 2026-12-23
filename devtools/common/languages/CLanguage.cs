/*
 *  April.DevTools.Languages.dll
 *
 *  CLanguage: the language of the IDE for C and C++: its words, its comments and strings, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class CLanguage : LanguageSupport
{
    public CLanguage() : base("c")
    {
        Extensions = new string[] { ".c", ".h", ".cpp", ".hpp", ".cc" };
        AddKeywords("auto break case const continue default do else enum extern for goto if inline register restrict return sizeof static struct switch typedef union " +
                  "volatile while class namespace new delete template this public private protected virtual override nullptr true false try catch throw using");
        AddTypeNames("char double float int long short signed unsigned void bool size_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t");
        LineComments = new string[] { "//" };
        BlockCommentOpen = "/*";
        BlockCommentClose = "*/";
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        Strings.Add(new StringRule("'", "'", '\\', false));
        PreprocessorPrefix = '#';
        BlockOpen = "{";
        BlockClose = "}";
    }
}

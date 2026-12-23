/*
 *  April.DevTools.Languages.dll
 *
 *  XmlLanguage: the language of the IDE for XML: its words, its comments and strings, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class XmlLanguage : LanguageSupport
{
    public XmlLanguage() : base("xml")
    {
        Extensions = new string[] { ".xml", ".project", ".solution", ".xaml", ".html", ".htm", ".csproj" };
        BlockCommentOpen = "<!--";
        BlockCommentClose = "-->";
        Strings.Add(new StringRule("\"", "\"", '\0', false));
        Strings.Add(new StringRule("'", "'", '\0', false));
        OperatorChars = "=/?";
        PunctuationChars = "<>";
    }
}

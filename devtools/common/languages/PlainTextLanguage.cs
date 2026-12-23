/*
 *  April.DevTools.Languages.dll
 *
 *  PlainTextLanguage: the language of the IDE for plain text: its words, its comments and strings, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class PlainTextLanguage : LanguageSupport
{
    public PlainTextLanguage() : base("text")
    {
        Extensions = new string[] { ".txt", ".md", ".log" };
        OperatorChars = "";
        PunctuationChars = "";
    }
}

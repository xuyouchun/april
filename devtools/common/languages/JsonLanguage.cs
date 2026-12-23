/*
 *  April.DevTools.Languages.dll
 *
 *  JsonLanguage: the language of the IDE for JSON: its words, its comments and strings, and what is different in it when the code is edited.
 */

using System;
using System.Collections;

public class JsonLanguage : LanguageSupport
{
    public JsonLanguage() : base("json")
    {
        Extensions = new string[] { ".json" };
        AddKeywords("true false null");
        Strings.Add(new StringRule("\"", "\"", '\\', false));
        OperatorChars = "-:";
        PunctuationChars = "{}[],";
    }
}

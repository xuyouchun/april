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

    public override string ItemGroupTitle => "General";

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("text-file", "Text File", "An empty text file.", "General", "TextFile1.txt"));
        return list;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        if (request.TemplateId != "text-file")
            return new List<ItemFile>();

        List<ItemFile> files = new List<ItemFile>();
        files.Add(new ItemFile(ItemText.WithoutExtension(request.Name.Trim(), ".txt") + ".txt", ""));
        return files;
    }
}

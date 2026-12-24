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

    public override string ItemGroupTitle => "General";

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("xml-file", "XML File", "An XML file with a root element.", "General", "XmlFile1.xml"));
        return list;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        if (request.TemplateId != "xml-file")
            return new List<ItemFile>();

        List<ItemFile> files = new List<ItemFile>();
        files.Add(new ItemFile(ItemText.WithoutExtension(request.Name.Trim(), ".xml") + ".xml", "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<root>\n</root>\n"));
        return files;
    }
}

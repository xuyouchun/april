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

    public override string ItemGroupTitle => "General";

    public override List<ItemTemplate> GetItemTemplates(ItemContext context)
    {
        List<ItemTemplate> list = new List<ItemTemplate>();
        list.Add(new ItemTemplate("json-file", "JSON File", "A JSON file with an empty object.", "General", "JsonFile1.json"));
        return list;
    }

    public override List<ItemFile> CreateItem(ItemRequest request)
    {
        if (request.TemplateId != "json-file")
            return new List<ItemFile>();

        List<ItemFile> files = new List<ItemFile>();
        files.Add(new ItemFile(ItemText.WithoutExtension(request.Name.Trim(), ".json") + ".json", "{\n}\n"));
        return files;
    }
}

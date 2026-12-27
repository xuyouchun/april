/*
 *  April.DevTools.Processes.dll
 *
 *  ExternalLanguages: the languages that are written in April (class Language of System.Compiler.Languages, LanguageAttribute) tell the IDE what it needs
 *  (LanguageAttribute.Support: a class that derives from LanguageSupport). The compiler lists the languages (april lang list --format json: `support` and `path`);
 *  the assembly is loaded (Assembly.Load) and the class is made and given to Languages.
 */

using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using April.DevTools.Languages;

public static class ExternalLanguages
{
    // The languages that were registered (their names), for the log and the tests.
    public static List<string> Loaded = new List<string>();

    // Asks the compiler for the languages (the ones of the libraries next to it, and the files given: " a.apl b.apl"), and registers the ones that have support.
    // Returns the count of the languages that were registered; what could not be loaded is told in the log of the IDE.
    public static int Load(string files)
    {
        ToolResult result = ToolRunner.Run(AprilTool.Path, "lang list --format json" + files, "", null);
        if (!result.Succeeded)
        {
            IdeLog.Write("languages: the list failed: " + result.Error);
            return 0;
        }

        string text = "";
        for (int i = 0; i < result.Lines.Count; i++)
            text += result.Lines[i] + "\n";

        return Register(text);
    }

    // The same, with the text of the list.
    public static int Register(string json)
    {
        JsonArray? list = JsonNode.Parse(json) as JsonArray;
        if (list == null)
            return 0;

        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            JsonObject? o = list[i] as JsonObject;
            if (o == null)
                continue;

            string support = Str(o, "support");
            string path = Str(o, "path");
            if (support.Length == 0)
                continue;

            // "File.apl:Namespace.Class": the class of another assembly, next to the one of the language.
            string className = support;
            int colon = support.IndexOf(':');
            if (colon > 1)
            {
                string dir = path.Length > 0 ? Path.GetDirectoryName(path) : "";
                string file = support.Substring(0, colon);
                path = (dir.Length > 0 ? dir + "/" : "") + file;
                className = support.Substring(colon + 1);

                // The support of a language of a library is in the assemblies of the IDE (bin/devtools), which are beside the ones of the libraries (bin/lib).
                // (a program that is built with --jit has them in bin/devtools/jit).
                string[] places = new string[] { "/../devtools/", "/../devtools/jit/" };
                for (int k = 0; k < places.Length && !File.Exists(path) && dir.Length > 0; k++)
                    if (File.Exists(dir + places[k] + file))
                        path = dir + places[k] + file;
            }

            try
            {
                Assembly assembly = Assembly.Load(path);
                Type? type = assembly.GetType(className);
                if (type == null)
                {
                    IdeLog.Write("languages: '" + support + "' is not found in " + path);
                    continue;
                }

                LanguageSupport? language = Activator.NewInstance(type.GetDefaultConstructor(), new Object?[0]) as LanguageSupport;
                if (language == null)
                {
                    IdeLog.Write("languages: '" + support + "' is not a LanguageSupport");
                    continue;
                }

                Languages.Register(language);
                Loaded.Add(language.Name);
                count++;
            }
            catch (Exception e)
            {
                IdeLog.Write("languages: '" + support + "' cannot be loaded: " + e.Message);
            }
        }

        return count;
    }

    private static string Str(JsonObject o, string name)
    {
        JsonNode? n = o[name];
        return n == null ? "" : n.ToString();
    }
}

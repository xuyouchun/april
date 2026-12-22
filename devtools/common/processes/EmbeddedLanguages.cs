/*
 *  April.DevTools.Processes.dll
 *
 *  EmbeddedLanguages: the languages that a block of code can be written in (<%lq ... %>): `april lang list --format json` tells them. They are asked once, on another
 *  thread; the editors take what was read (a list is offered after "<%").
 */

using System;
using System.Collections;
using System.Text.Json.Nodes;
using System.Threading;

public class EmbeddedLanguage
{
    public string Name = "";
    public string[] Aliases = new string[0];
    public string Summary = "";
}

public static class EmbeddedLanguages
{
    private static List<EmbeddedLanguage>? __list;
    private static bool __loading;
    private static readonly object __lock = new object();

    // The languages that were read (null while they are not).
    public static List<EmbeddedLanguage>? Cached
    {
        get
        {
            lock (__lock)
                return __list;
        }
    }

    // Sets the languages (the tests, a host that knows them).
    public static void Set(List<EmbeddedLanguage>? list)
    {
        lock (__lock)
            __list = list;
    }

    // Starts reading them on another thread, once.
    public static void Preload()
    {
        lock (__lock)
        {
            if (__list != null || __loading)
                return;

            __loading = true;
        }

        Thread t = new Thread(() =>
        {
            List<EmbeddedLanguage>? list = null;
            try
            {
                ToolResult r = ToolRunner.Run(AprilTool.Path, "lang list --format json", "", null);
                list = Parse(string.Join("\n", r.Lines));
            }
            catch (Exception e)
            {
                IdeLog.Write("languages thread", e);
            }

            lock (__lock)
            {
                __list = list;
                __loading = false;
            }

            IdeLog.Write("languages: " + (list == null ? "not read" : list.Count + " for blocks"));
        });
        t.Start();
    }

    // The languages of the blocks in the JSON of `lang list`: the ones that have `block`.
    public static List<EmbeddedLanguage> Parse(string json)
    {
        List<EmbeddedLanguage> result = new List<EmbeddedLanguage>();
        JsonArray? all = null;
        try
        {
            all = JsonNode.Parse(json) as JsonArray;
        }
        catch (Exception)
        {
        }

        if (all == null)
            return result;

        for (int i = 0; i < all.Count; i++)
        {
            JsonObject? o = all[i] as JsonObject;
            if (o == null || o["block"] == null || o["block"]!.ToString() != "true")
                continue;

            EmbeddedLanguage language = new EmbeddedLanguage();
            language.Name = o["name"] == null ? "" : o["name"]!.ToString();
            language.Summary = o["summary"] == null ? "" : o["summary"]!.ToString();

            JsonArray? aliases = o["aliases"] as JsonArray;
            if (aliases != null)
            {
                language.Aliases = new string[aliases.Count];
                for (int k = 0; k < aliases.Count; k++)
                    language.Aliases[k] = aliases[k]!.ToString();
            }

            if (language.Name.Length > 0)
                result.Add(language);
        }

        return result;
    }
}

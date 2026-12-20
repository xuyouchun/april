/*
 *  April.DevTools.Settings.dll
 *
 *  SettingsStore: the settings of the IDE as one JSON object (a file); values by a dotted key ("editor.fontSize"), with the default that the caller gives.
 *  A file that does not exist or is broken gives the defaults; Save writes it.
 */

import System;

using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

public class SettingsStore
{
    private JsonObject __root = new JsonObject();

    public string Path = "";

    public bool Modified { get; private set; }

    public JsonObject Root => __root;

    // The store of the file; empty when the file is not there or not a JSON object.
    public static SettingsStore Load(string path)
    {
        SettingsStore s = new SettingsStore();
        s.Path = path;
        if (!File.Exists(path))
            return s;

        try
        {
            JsonNode? n = JsonNode.Parse(File.ReadAllText(path));
            if (n != null && n.GetValueKind() == JsonValueKind.Object)
                s.__root = n.AsObject();
        }
        catch (Exception)
        {
            s.__root = new JsonObject();
        }

        return s;
    }

    public void Save()
    {
        Save(Path);
    }

    public void Save(string path)
    {
        string? dir = System.IO.Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        File.WriteAllText(path, __root.ToJsonString());
        Path = path;
        Modified = false;
    }

    // The object that holds the last part of the key; with create it is made on the way.
    private JsonObject? Parent(string key, bool create, out string last)
    {
        string[] parts = key.Split('.');
        last = parts[parts.Length - 1];
        JsonObject o = __root;
        for (int i = 0; i < parts.Length - 1; i++)
        {
            JsonNode? n = o[parts[i]];
            if (n == null || n.GetValueKind() != JsonValueKind.Object)
            {
                if (!create)
                    return null;

                JsonObject made = new JsonObject();
                o[parts[i]] = made;
                n = made;
            }

            o = n.AsObject();
        }

        return o;
    }

    private JsonNode? Get(string key)
    {
        string last;
        JsonObject? o = Parent(key, false, out last);
        return o == null ? null : o[last];
    }

    public bool Has(string key) => Get(key) != null;

    public string GetString(string key, string def)
    {
        JsonNode? n = Get(key);
        if (n == null || n.GetValueKind() != JsonValueKind.String)
            return def;

        return n.GetValue<string>();
    }

    public int GetInt(string key, int def)
    {
        JsonNode? n = Get(key);
        if (n == null || n.GetValueKind() != JsonValueKind.Number)
            return def;

        return n.GetValue<int>();
    }

    public bool GetBool(string key, bool def)
    {
        JsonNode? n = Get(key);
        if (n == null)
            return def;

        JsonValueKind k = n.GetValueKind();
        if (k == JsonValueKind.True)
            return true;

        return k == JsonValueKind.False ? false : def;
    }

    public void SetString(string key, string value)
    {
        Put(key, JsonValue.Create(value));
    }

    public void SetInt(string key, int value)
    {
        Put(key, JsonValue.Create(value));
    }

    public void SetBool(string key, bool value)
    {
        Put(key, JsonValue.Create(value));
    }

    public void Put(string key, JsonNode? value)
    {
        string last;
        JsonObject o = Parent(key, true, out last)!;
        o[last] = value;
        Modified = true;
    }
}

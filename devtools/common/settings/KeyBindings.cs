/*
 *  April.DevTools.Settings.dll
 *
 *  KeyGesture / KeyBindings: a key with its modifiers ("Ctrl+Shift+S") and the table from gestures to the ids of the commands of the IDE.
 */

import System;
import System.Forms;

using System;
using System.Collections;
using System.Forms;
using System.Forms.Platform;
using System.Text.Json.Nodes;

public struct KeyGesture
{
    public Key Code;
    public Modifiers Mods;

    public KeyGesture(Key key, Modifiers modifiers)
    {
        Code = key;
        Mods = modifiers;
    }

    public bool IsEmpty => Code == Key.None;

    // "Ctrl+Shift+S"; "" for an empty gesture. The same text as the menus show.
    public string Text
    {
        get
        {
            if (Code == Key.None)
                return "";

            string s = "";
            if ((Mods & Modifiers.Control) != 0) s += "Ctrl+";
            if ((Mods & Modifiers.Alt) != 0) s += "Alt+";
            if ((Mods & Modifiers.Shift) != 0) s += "Shift+";
            if ((Mods & Modifiers.Meta) != 0) s += "Meta+";
            return s + MenuItem.KeyName(Code);
        }
    }

    // The gesture of the text ("ctrl+shift+s", "F5", "Ctrl+PgDn"); false when the text is not one.
    public static bool TryParse(string text, out KeyGesture gesture)
    {
        gesture = new KeyGesture(Key.None, Modifiers.None);
        string[] parts = text.Split('+');
        Modifiers mods = Modifiers.None;
        Key key = Key.None;

        for (int i = 0; i < parts.Length; i++)
        {
            string part = parts[i].Trim();
            if (part.Length == 0)
            {
                // "Ctrl++" is Ctrl and the plus key ("Add"); there is no other way to have an empty part.
                return false;
            }

            if (i < parts.Length - 1)
            {
                switch (part.ToLower())
                {
                    case "ctrl": case "control": mods = mods | Modifiers.Control; break;
                    case "alt": mods = mods | Modifiers.Alt; break;
                    case "shift": mods = mods | Modifiers.Shift; break;
                    case "meta": case "win": case "cmd": mods = mods | Modifiers.Meta; break;
                    default: return false;
                }
            }
            else
            {
                key = FindKey(part);
                if (key == Key.None)
                    return false;
            }
        }

        gesture = new KeyGesture(key, mods);
        return true;
    }

    private static Key FindKey(string name)
    {
        // The names that the menus show are the names here: letters, digits, F1..F24 and the named keys.
        for (int k = 8; k <= 192; k++)
        {
            string n = MenuItem.KeyName((Key)k);
            if (n.StartsWith("Key"))
                continue;

            if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase))
                return (Key)k;
        }

        switch (name.ToLower())
        {
            case "escape": return Key.Escape;
            case "backspace": return Key.Back;
            case "pageup": return Key.PageUp;
            case "pagedown": return Key.PageDown;
            case "insert": return Key.Insert;
            case "delete": return Key.Delete;
        }

        return Key.None;
    }
}

public class KeyBindings
{
    private List<string> __commands = new List<string>();
    private List<KeyGesture> __gestures = new List<KeyGesture>();

    public int Count => __commands.Count;

    public string CommandAt(int index) => __commands[index];

    public KeyGesture GestureAt(int index) => __gestures[index];

    // Gives the command a gesture (an old gesture of the command, and an old command of the gesture, are dropped).
    public void Bind(string command, KeyGesture gesture)
    {
        Unbind(command);
        if (gesture.IsEmpty)
            return;

        for (int i = 0; i < __commands.Count; i++)
        {
            if (__gestures[i].Code == gesture.Code && __gestures[i].Mods == gesture.Mods)
            {
                __commands.RemoveAt(i);
                __gestures.RemoveAt(i);
                break;
            }
        }

        __commands.Add(command);
        __gestures.Add(gesture);
    }

    // false when the text is no gesture.
    public bool Bind(string command, string gestureText)
    {
        KeyGesture g;
        if (!KeyGesture.TryParse(gestureText, out g))
            return false;

        Bind(command, g);
        return true;
    }

    public bool Unbind(string command)
    {
        for (int i = 0; i < __commands.Count; i++)
        {
            if (__commands[i] == command)
            {
                __commands.RemoveAt(i);
                __gestures.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    // The command of the gesture; null when there is none.
    public string? Find(Key key, Modifiers modifiers)
    {
        for (int i = 0; i < __commands.Count; i++)
            if (__gestures[i].Code == key && __gestures[i].Mods == modifiers)
                return __commands[i];

        return null;
    }

    public KeyGesture GestureOf(string command)
    {
        for (int i = 0; i < __commands.Count; i++)
            if (__commands[i] == command)
                return __gestures[i];

        return new KeyGesture(Key.None, Modifiers.None);
    }

    // { "file.save": "Ctrl+S", ... }
    public JsonObject ToJson()
    {
        JsonObject o = new JsonObject();
        for (int i = 0; i < __commands.Count; i++)
            o.Add(__commands[i], JsonValue.Create(__gestures[i].Text));

        return o;
    }

    // Adds (and replaces) the bindings of the object; the texts that are no gestures are skipped. The number of the bindings that were read.
    public int LoadJson(JsonObject o)
    {
        int n = 0;
        foreach (KeyValuePair<string, JsonNode?> p in o)
        {
            if (p.Value == null)
                continue;

            if (Bind(p.Key, p.Value.GetValue<string>()))
                n++;
        }

        return n;
    }
}

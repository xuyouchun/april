/*
 *  April.Ide.Core.dll
 *
 *  Command / CommandRegistry: what the IDE can do ("file.save"), by an id, with a title, a key and the action. The menus, the keys and the tool bars use the ids.
 *  The keys of the user (the object "keys" of the settings) replace the default ones.
 */

import System;
import System.Forms;
import April.DevTools.Settings;

using System;
using System.Collections;
using System.Forms.Platform;
using System.Text.Json.Nodes;
using April.DevTools.Settings;

public class Command
{
    public string Id = "";
    public string Title = "";
    public string DefaultKey = "";                  // "Ctrl+S"
    public Action Execute;
    public Func<bool> CanExecute;                   // null: always

    public bool Enabled => CanExecute == null || CanExecute();
}

public class CommandRegistry
{
    private List<Command> __commands = new List<Command>();
    private KeyBindings __bindings = new KeyBindings();

    public KeyBindings Bindings => __bindings;

    public int Count => __commands.Count;

    public Command this[int index] => __commands[index];

    public Command Register(string id, string title, string key, Action execute, Func<bool> canExecute)
    {
        if (Find(id) != null)
            throw new ArgumentException("the command exists: " + id);

        Command c = new Command();
        c.Id = id;
        c.Title = title;
        c.DefaultKey = key;
        c.Execute = execute;
        c.CanExecute = canExecute;
        __commands.Add(c);

        if (key.Length > 0)
            __bindings.Bind(id, key);

        return c;
    }

    public Command Register(string id, string title, string key, Action execute)
    {
        return Register(id, title, key, execute, null);
    }

    public Command? Find(string id)
    {
        for (int i = 0; i < __commands.Count; i++)
            if (__commands[i].Id == id)
                return __commands[i];

        return null;
    }

    // false when there is no such command or it is not enabled now.
    public bool Execute(string id)
    {
        Command? c = Find(id);
        if (c == null || !c.Enabled)
            return false;

        c.Execute();
        return true;
    }

    // The key of a command: "Ctrl+S"; "" when it has none.
    public string KeyOf(string id) => __bindings.GestureOf(id).Text;

    // The command of a key press is executed; true when there was one (that was enabled).
    public bool ExecuteKey(Key key, Modifiers modifiers)
    {
        string? id = __bindings.Find(key, modifiers);
        return id != null && Execute(id);
    }

    // The keys of the user over the default ones: { "file.save": "Ctrl+Alt+S", "edit.find": "" } ("" takes the key away). The number of the changes.
    public int ApplyKeys(JsonObject keys)
    {
        int n = 0;
        foreach (KeyValuePair<string, JsonNode?> p in keys)
        {
            if (p.Value == null || Find(p.Key) == null)
                continue;

            string text = p.Value.GetValue<string>();
            if (text.Length == 0)
            {
                if (__bindings.Unbind(p.Key))
                    n++;
            }
            else if (__bindings.Bind(p.Key, text))
                n++;
        }

        return n;
    }

    // Puts the default keys back.
    public void ResetKeys()
    {
        __bindings = new KeyBindings();
        for (int i = 0; i < __commands.Count; i++)
            if (__commands[i].DefaultKey.Length > 0)
                __bindings.Bind(__commands[i].Id, __commands[i].DefaultKey);
    }
}

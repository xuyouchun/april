/* EXPECT
gestures Ctrl+Shift+S/83/3 Ctrl+S/83/2 F5/116/0 Alt+Enter/13/4 Ctrl+PgDn/34/2 Ctrl+Space/32/2
bad no no no no
find file.save - Ctrl+F True
taken file.saveAll True 3
moved 3 Ctrl+Shift+S -
unbind True False 2 False
json {"edit.find":"Ctrl\u002BF","file.saveAll":"Ctrl\u002BShift\u002BS"}
load 2 2 c
color #12ABFF True #0A1B2C False False
schemes light dark light #FFFFFF #1E1E1E
tokens #569CD6 #008000 #D4D4D4
scheme json 3 mine #102030 #ADD6FF #FF0000 #00FF00
round trip True
empty 14 light True False False
set 18 Consolas False True False True
types 7 x True
saved False True
loaded 18 dark False
broken 14
*/

import System;
import System.Forms;
import System.Drawing;
import April.DevTools.Languages;
import April.DevTools.Settings;

using System;
using System.IO;
using System.Drawing;
using System.Forms.Platform;
using System.Text.Json.Nodes;
using April.DevTools.Languages;
using April.DevTools.Settings;

// The key gestures and bindings, the color schemes, the settings store.
class Program
{
    static string G(string text)
    {
        KeyGesture g;
        return KeyGesture.TryParse(text, out g) ? g.Text + "/" + (int)g.Code + "/" + (int)g.Mods : "no";
    }

    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine("gestures " + G("Ctrl+Shift+S") + " " + G("ctrl+s") + " " + G("F5") + " " + G("Alt+Enter") + " " + G("Ctrl+PgDn") + " " + G("Ctrl+Space"));
        Console.WriteLine("bad " + G("") + " " + G("Ctrl+") + " " + G("Foo+S") + " " + G("Ctrl+Nope"));

        KeyBindings b = new KeyBindings();
        b.Bind("file.save", "Ctrl+S");
        b.Bind("file.open", "Ctrl+O");
        b.Bind("edit.find", "Ctrl+F");
        Console.WriteLine("find " + b.Find(Key.S, Modifiers.Control) + " " + (b.Find(Key.S, Modifiers.None) ?? "-") + " " + b.GestureOf("edit.find").Text + " " + b.GestureOf("nothing").IsEmpty);

        b.Bind("file.saveAll", "Ctrl+S");              // takes the gesture of file.save
        Console.WriteLine("taken " + b.Find(Key.S, Modifiers.Control) + " " + b.GestureOf("file.save").IsEmpty + " " + b.Count);
        b.Bind("file.saveAll", "Ctrl+Shift+S");        // a command has one gesture
        Console.WriteLine("moved " + b.Count + " " + b.GestureOf("file.saveAll").Text + " " + (b.Find(Key.S, Modifiers.Control) ?? "-"));
        Console.WriteLine("unbind " + b.Unbind("file.open") + " " + b.Unbind("file.open") + " " + b.Count + " " + b.Bind("x", "bad+"));

        string json = b.ToJson().ToJsonString();
        Console.WriteLine("json " + json);
        KeyBindings c = new KeyBindings();
        Console.WriteLine("load " + c.LoadJson(JsonNode.Parse("{\"a\":\"Ctrl+A\",\"b\":\"nonsense\",\"c\":\"F2\"}")!.AsObject()) + " " + c.Count + " " + c.Find(Key.F2, Modifiers.None));

        Color col;
        Console.WriteLine("color " + ColorScheme.Format(Color.FromArgb(18, 171, 255)) + " " + ColorScheme.TryParse("#0a1B2c", out col) + " " + ColorScheme.Format(col) + " " + ColorScheme.TryParse("12345", out col) + " " + ColorScheme.TryParse("#12345g", out col));

        ColorScheme light = ColorScheme.Light();
        ColorScheme dark = ColorScheme.ByName("dark");
        Console.WriteLine("schemes " + light.Name + " " + dark.Name + " " + ColorScheme.ByName("zzz").Name + " " + ColorScheme.Format(light.Background) + " " + ColorScheme.Format(dark.Background));
        Console.WriteLine("tokens " + ColorScheme.Format(dark.ForToken(TokenKind.Keyword)) + " " + ColorScheme.Format(light.ForToken(TokenKind.Comment)) + " " + ColorScheme.Format(dark.ForToken((TokenKind)99)));

        ColorScheme mine = ColorScheme.Light();
        int n = mine.LoadJson(JsonNode.Parse("{\"name\":\"mine\",\"background\":\"#102030\",\"selection\":\"zz\",\"tokens\":{\"keyword\":\"#FF0000\",\"string\":\"00FF00\"}}")!.AsObject());
        Console.WriteLine("scheme json " + n + " " + mine.Name + " " + ColorScheme.Format(mine.Background) + " " + ColorScheme.Format(mine.Selection) + " " + ColorScheme.Format(mine.ForToken(TokenKind.Keyword)) + " " + ColorScheme.Format(mine.ForToken(TokenKind.String)));
        ColorScheme round = ColorScheme.Dark();
        round.LoadJson(JsonNode.Parse(light.ToJson().ToJsonString())!.AsObject());
        Console.WriteLine("round trip " + (round.ToJson().ToJsonString() == light.ToJson().ToJsonString()));

        string dir = Path.GetFullPath("april_devtools_settings_test");
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);

        string file = dir + "/sub/settings.json";
        SettingsStore s = SettingsStore.Load(file);
        Console.WriteLine("empty " + s.GetInt("editor.fontSize", 14) + " " + s.GetString("theme", "light") + " " + s.GetBool("editor.wrap", true) + " " + s.Has("theme") + " " + s.Modified);
        s.SetInt("editor.fontSize", 18);
        s.SetString("editor.font", "Consolas");
        s.SetBool("editor.wrap", false);
        s.SetString("theme", "dark");
        Console.WriteLine("set " + s.GetInt("editor.fontSize", 14) + " " + s.GetString("editor.font", "") + " " + s.GetBool("editor.wrap", true) + " " + s.Has("editor") + " " + s.Has("editor.nope") + " " + s.Modified);
        Console.WriteLine("types " + s.GetInt("theme", 7) + " " + s.GetString("editor.fontSize", "x") + " " + s.GetBool("theme", true));
        s.Save();
        Console.WriteLine("saved " + s.Modified + " " + File.Exists(file));

        SettingsStore t = SettingsStore.Load(file);
        Console.WriteLine("loaded " + t.GetInt("editor.fontSize", 0) + " " + t.GetString("theme", "") + " " + t.GetBool("editor.wrap", true));

        File.WriteAllText(file, "{ not json");
        SettingsStore u = SettingsStore.Load(file);
        Console.WriteLine("broken " + u.GetInt("editor.fontSize", 14));

        Directory.Delete(dir, true);
    }
}

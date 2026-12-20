/*
 *  April.DevTools.Processes.dll
 *
 *  Diagnostic / DiagnosticParser: the errors and warnings that the april compiler prints:
 *
 *    * error AP0003: expected "class"
 *    C:\work\x\a.cs:8:11
 *        the line of the source
 *        ~~~
 */

import System;

using System;
using System.Collections;
using System.Text.Json.Nodes;

public enum Severity : int
{
    Error = 0,
    Warning = 1,
}

public class Diagnostic
{
    public Severity Severity;
    public string Code = "";
    public string Message = "";
    public string Path = "";            // "" when the message has no place
    public int Line;                    // from 1
    public int Column;                  // from 1
    public int Length;                  // the characters that the error is about (0: not told)

    public bool HasLocation => Path.Length > 0 && Line > 0;

    public string Text => (Severity == Severity.Error ? "error " : "warning ") + Code + ": " + Message;
}

public static class DiagnosticParser
{
    // The output of --diagnostics=json: an object a line. An error is followed by the line of the source and a line of ~ under the place (the length of the place).
    public static List<Diagnostic> ParseJson(string output)
    {
        List<Diagnostic> r = new List<Diagnostic>();
        Diagnostic? last = null;
        int info = 0;
        string[] lines = output.Replace("\r", "").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            string text = lines[i].Trim();
            if (text.Length == 0 || text[0] != '{')
                continue;

            JsonObject? o = null;
            try
            {
                o = JsonNode.Parse(text) as JsonObject;
            }
            catch (Exception)
            {
            }

            if (o == null)
                continue;

            string level = Str(o, "level");
            if (level == "error" || level == "warning")
            {
                Diagnostic d = new Diagnostic();
                d.Severity = level == "error" ? Severity.Error : Severity.Warning;
                d.Code = Str(o, "code");
                d.Message = Str(o, "message");
                d.Path = Str(o, "file");
                d.Line = Int(o, "line");
                d.Column = Int(o, "column");
                r.Add(d);
                last = d;
                info = 0;
            }
            else if (last != null)
            {
                info++;
                string m = Str(o, "message").Trim();
                if (info == 2 && m.Length > 0 && m.Replace("~", "").Length == 0)
                    last.Length = m.Length;
            }
        }

        return r;
    }

    private static string Str(JsonObject o, string name)
    {
        JsonNode? n = o[name];
        return n == null ? "" : n.ToString();
    }

    private static int Int(JsonObject o, string name)
    {
        int v;
        return int.TryParse(Str(o, name), out v) ? v : 0;
    }

    public static List<Diagnostic> Parse(string output)
    {
        List<Diagnostic> r = new List<Diagnostic>();
        string[] lines = output.Replace("\r", "").Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            Diagnostic? d = Header(lines[i]);
            if (d == null)
                continue;

            if (i + 1 < lines.Length)
                Location(lines[i + 1], d);

            r.Add(d);
        }

        return r;
    }

    // "* error AP0003: message" / "* warning AP1234: message"
    private static Diagnostic? Header(string line)
    {
        string text = StripColors(line);
        Severity severity;
        if (text.StartsWith("* error "))
        {
            severity = Severity.Error;
            text = text.Substring(8);
        }
        else if (text.StartsWith("* warning "))
        {
            severity = Severity.Warning;
            text = text.Substring(10);
        }
        else
            return null;

        int colon = text.IndexOf(':');
        if (colon <= 0)
            return null;

        Diagnostic d = new Diagnostic();
        d.Severity = severity;
        d.Code = text.Substring(0, colon).Trim();
        d.Message = text.Substring(colon + 1).Trim();
        return d;
    }

    // "path:line:col" (the path may have a drive: "C:\a.cs:8:11"); the line that is not one leaves the diagnostic as it is.
    private static void Location(string line, Diagnostic d)
    {
        string text = StripColors(line).Trim();
        int c2 = text.LastIndexOf(':');
        if (c2 <= 0)
            return;

        int c1 = text.LastIndexOf(':', c2 - 1);
        if (c1 <= 0)
            return;

        int ln;
        int col;
        if (!int.TryParse(text.Substring(c1 + 1, c2 - c1 - 1), out ln) || !int.TryParse(text.Substring(c2 + 1), out col))
            return;

        d.Path = text.Substring(0, c1);
        d.Line = ln;
        d.Column = col;
    }

    // The escape sequences of the colors ("ESC[31m").
    public static string StripColors(string text)
    {
        if (text.IndexOf('\u001b') < 0)
            return text;

        string r = "";
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\u001b' && i + 1 < text.Length && text[i + 1] == '[')
            {
                i += 2;
                while (i < text.Length && text[i] != 'm')
                    i++;

                i++;
            }
            else
                r += text[i++];
        }

        return r;
    }
}

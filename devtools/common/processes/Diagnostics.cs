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

    public bool HasLocation => Path.Length > 0 && Line > 0;

    public string Text => (Severity == Severity.Error ? "error " : "warning ") + Code + ": " + Message;
}

public static class DiagnosticParser
{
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

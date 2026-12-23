/*
 *  April.DevTools.Controls.dll
 *
 *  MemberDetail: what is shown beside the completion list while a member is chosen (Visual Studio's quick info): the prototype, what the documents say (summary, params,
 *  returns), and how many more overloads the name has. DetailPopup draws it.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using April.DevTools.Languages;
using April.DevTools.Processes;

public class MemberDetail
{
    public string Prototype = "";
    public int HighlightStart = -1;                             // the param that the call is at, in the prototype
    public int HighlightLength;
    public string Summary = "";
    public List<string[]> Params = new List<string[]>();        // {name, text}
    public string Returns = "";
    public int MoreOverloads;                                   // the overloads besides the one that is shown
    public int OverloadIndex;                                   // the help of a call: the overload that is shown (from 0) among OverloadCount (0: not told)
    public int OverloadCount;

    public static SymbolInfo InfoOf(MemberItem m)
    {
        SymbolInfo s = new SymbolInfo();
        s.Kind = m.Kind;
        s.Name = m.Name;
        s.Type = m.Type;
        s.IsStatic = m.IsStatic;
        s.Parameters = m.Parameters;
        return s;
    }

    private static void Fill(MemberDetail d, MemberDoc? doc)
    {
        if (doc == null)
            return;

        d.Summary = doc.Summary;
        d.Params = doc.Params;
        d.Returns = doc.Returns.Length > 0 ? doc.Returns : doc.Value;
    }

    // The detail of a name: its first overload is told (the ones that have a document come first), the others are counted.
    public static MemberDetail Build(List<MemberItem> overloads, LanguageSupport language)
    {
        MemberItem first = overloads[0];
        for (int i = 1; i < overloads.Count; i++)
        {
            if (first.Doc == null && overloads[i].Doc != null)
            {
                first = overloads[i];
                break;
            }
        }

        MemberDetail d = new MemberDetail();
        d.MoreOverloads = overloads.Count - 1;
        int hs, hl;
        d.Prototype = language.DescribeSymbol(InfoOf(first), -1, out hs, out hl);
        Fill(d, first.Doc);
        return d;
    }

    // The help of a call: the overload at `index`, with the param that the arg `arg` is for.
    public static MemberDetail ForCall(List<MemberItem> overloads, int index, int arg, LanguageSupport language)
    {
        MemberItem m = overloads[index];
        MemberDetail d = new MemberDetail();
        d.OverloadIndex = index;
        d.OverloadCount = overloads.Count;
        int hs, hl;
        d.Prototype = language.DescribeSymbol(InfoOf(m), arg, out hs, out hl);
        d.HighlightStart = hs;
        d.HighlightLength = hl;
        if (m.Doc != null)
        {
            d.Summary = m.Doc.Summary;

            // Only the doc of the param that is being written.
            int active = arg;
            if (active >= m.Parameters.Count && m.Parameters.Count > 0 && m.Parameters[m.Parameters.Count - 1][2] == "params")
                active = m.Parameters.Count - 1;

            if (active >= 0 && active < m.Parameters.Count)
            {
                for (int i = 0; i < m.Doc.Params.Count; i++)
                    if (m.Doc.Params[i][0] == m.Parameters[active][0])
                        d.Params.Add(m.Doc.Params[i]);
            }
        }

        return d;
    }

    // The overload that fits the args that are written: the first that has a param for the arg (the ones of a name are in the order that the compiler told).
    public static int BestOverload(List<MemberItem> overloads, int arg)
    {
        for (int i = 0; i < overloads.Count; i++)
        {
            int n = overloads[i].Parameters.Count;
            if (arg < n || (n > 0 && overloads[i].Parameters[n - 1][2] == "params"))
                return i;
        }

        return 0;
    }

    // Whether the last param of the method takes the arg too (params).
    public static bool HasParamsAt(MemberItem m, int arg)
    {
        int n = m.Parameters.Count;
        return n > 0 && m.Parameters[n - 1][2] == "params" && arg >= n - 1;
    }

    public static MemberDetail ForType(TypeEntry entry, LanguageSupport language)
    {
        SymbolInfo s = new SymbolInfo();
        s.Kind = "type";
        s.Name = entry.Name;
        s.Namespace = entry.Namespace;
        s.TypeKind = entry.Kind;
        s.Generics = entry.Generics;

        MemberDetail d = new MemberDetail();
        int hs, hl;
        d.Prototype = language.DescribeSymbol(s, -1, out hs, out hl);
        Fill(d, entry.Doc);
        return d;
    }

    // A keyword, with the languages that have it (their names).
    public static MemberDetail ForKeyword(string word, string[] languageIds, LanguageSupport language)
    {
        string[] titles = new string[languageIds.Length];
        for (int i = 0; i < titles.Length; i++)
            titles[i] = Languages.TitleOf(languageIds[i]);

        string text = language.DescribeKeyword(word, titles);
        int nl = text.IndexOf('\n');
        MemberDetail d = new MemberDetail();
        d.Prototype = nl < 0 ? text : text.Substring(0, nl);
        d.Summary = nl < 0 ? "" : text.Substring(nl + 1);
        return d;
    }

    // The items of the names of a list of members that start with `lower` (sorted, once for each name; the overloads are one item).
    public static void AddItems(MemberList members, string lower, int max, List<CompletionItem> into, LanguageSupport language)
    {
        Dictionary<string, List<MemberItem>> byName = new Dictionary<string, List<MemberItem>>();
        List<string> names = new List<string>();
        for (int i = 0; i < members.Items.Count; i++)
        {
            MemberItem m = members.Items[i];
            if (!m.Name.ToLower().StartsWith(lower))
                continue;

            List<MemberItem>? group;
            if (!byName.TryGetValue(m.Name, out group))
            {
                group = new List<MemberItem>();
                byName[m.Name] = group;
                names.Add(m.Name);
            }

            group.Add(m);
        }

        names.Sort();
        for (int i = 0; i < names.Count && i < max; i++)
        {
            CompletionItem item = new CompletionItem(names[i], CompletionKind.Member);
            item.Detail = Build(byName[names[i]], language);
            into.Add(item);
        }
    }
}

// The box beside the list.
public class DetailPopup : Popup
{
    private struct Line
    {
        public string Text;
        public bool Code;
        public bool Dim;
        public int Indent;
        public int HStart;          // a part of the text that is shown in the accent color
        public int HLength;
    }

    private List<Line> __lines = new List<Line>();
    private Font? __code;

    public DetailPopup()
    {
        AutoClose = false;
    }

    // Lays the text out for a width and a font of the code; returns the size that the box needs.
    public Size Prepare(MemberDetail d, Font code, int width)
    {
        Theme t = Theme;
        Font f = Font;
        __code = code;
        __lines.Clear();
        int inner = width - 2 * t.Px(8);

        if (d.OverloadCount > 1)
            Wrap((d.OverloadIndex + 1) + " of " + d.OverloadCount + " (Up/Down)", f, inner, false, true, 0);

        if (d.HighlightLength > 0)
        {
            // The prototype of a call is not broken: the box is as wide as it needs.
            Add(d.Prototype, true, false, 0);
            Line first = __lines[__lines.Count - 1];
            first.HStart = d.HighlightStart;
            first.HLength = d.HighlightLength;
            __lines[__lines.Count - 1] = first;
            width = Math.Max(width, code.MeasureWidth(d.Prototype) + 2 * t.Px(8));
            inner = width - 2 * t.Px(8);
        }
        else
        {
            Wrap(d.Prototype, code, inner, true, false, 0);
        }

        if (d.Summary.Length > 0)
            Wrap(d.Summary, f, inner, false, false, 0);

        for (int i = 0; i < d.Params.Count; i++)
            Wrap(d.Params[i][0] + ": " + d.Params[i][1], f, inner - t.Px(12), false, false, t.Px(12));

        if (d.Returns.Length > 0)
            Wrap("Returns: " + d.Returns, f, inner, false, false, 0);

        if (d.MoreOverloads > 0)
            Wrap("(+" + d.MoreOverloads + (d.MoreOverloads == 1 ? " overload)" : " overloads)"), f, inner, false, true, 0);

        int h = 2 * t.Px(6);
        for (int i = 0; i < __lines.Count; i++)
            h += (__lines[i].Code ? code.Height : f.Height) + t.Px(1);

        return new Size(width, h);
    }

    private void Wrap(string text, Font f, int width, bool code, bool dim, int indent)
    {
        string[] paragraphs = text.Replace("\r", "").Split('\n');
        for (int p = 0; p < paragraphs.Length; p++)
        {
            string[] words = paragraphs[p].Split(' ');
            string current = "";
            for (int i = 0; i < words.Length; i++)
            {
                string next = current.Length == 0 ? words[i] : current + " " + words[i];
                if (current.Length > 0 && f.MeasureWidth(next) > width)
                {
                    Add(current, code, dim, indent);
                    current = words[i];
                }
                else
                {
                    current = next;
                }
            }

            if (current.Length > 0)
                Add(current, code, dim, indent);
        }
    }

    private void Add(string text, bool code, bool dim, int indent)
    {
        Line line = new Line();
        line.Text = text;
        line.Code = code;
        line.Dim = dim;
        line.Indent = indent;
        __lines.Add(line);
    }

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        g.FillRectangle(t.Panel, 0, 0, Width, Height);
        g.DrawRectangle(new Pen(t.Border, t.BorderWidth), 0, 0, Width, Height);

        Font f = Font;
        int y = t.Px(6);
        for (int i = 0; i < __lines.Count; i++)
        {
            Line line = __lines[i];
            Font use = line.Code && __code != null ? __code : f;
            int x = t.Px(8) + line.Indent;
            if (line.HLength > 0)
            {
                string before = line.Text.Substring(0, line.HStart);
                string mark = line.Text.Substring(line.HStart, line.HLength);
                g.DrawString(before, use, t.Text, x, y);
                x += use.MeasureWidth(before);
                g.DrawString(mark, use, t.Accent, x, y);
                x += use.MeasureWidth(mark);
                g.DrawString(line.Text.Substring(line.HStart + line.HLength), use, t.Text, x, y);
            }
            else
            {
                g.DrawString(line.Text, use, line.Dim ? t.TextDisabled : t.Text, x, y);
            }

            y += use.Height + t.Px(1);
        }
    }
}

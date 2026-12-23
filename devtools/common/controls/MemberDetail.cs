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
    public string Summary = "";
    public List<string[]> Params = new List<string[]>();        // {name, text}
    public string Returns = "";
    public int MoreOverloads;                                   // the overloads besides the one that is shown

    // The detail of a name: its first overload is told (the ones that have a document come first), the others are counted.
    public static MemberDetail Build(List<MemberItem> overloads)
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
        d.Prototype = first.Signature.Length > 0 ? first.Signature : (first.Type.Length > 0 ? first.Type + " " + first.Name : first.Name);
        if (first.Doc != null)
        {
            d.Summary = first.Doc.Summary;
            d.Params = first.Doc.Params;
            d.Returns = first.Doc.Returns.Length > 0 ? first.Doc.Returns : first.Doc.Value;
        }

        return d;
    }

    // The items of the names of a list of members that start with `lower` (sorted, once for each name; the overloads are one item).
    public static void AddItems(MemberList members, string lower, int max, List<CompletionItem> into)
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
            item.Detail = Build(byName[names[i]]);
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

        Wrap(d.Prototype, code, inner, true, false, 0);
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
            g.DrawString(line.Text, use, line.Dim ? t.TextDisabled : t.Text, t.Px(8) + line.Indent, y);
            y += use.Height + t.Px(1);
        }
    }
}

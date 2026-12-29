/*
 *  System.Forms.dll
 *
 *  RichTextBox: a multiline TextBox whose characters can have a style of their own: a color, a background, bold, underline, strikeout. The text is the one of a TextBox (the keys, the
 *  selection, the scrolling are the same); the styles are kept beside it and follow the edits: what is typed has the style of the character before it, or the style that was set
 *  with no selection (the "typing style", until the caret moves).
 *
 *  Bold is drawn by the font of the box with a second stroke one pixel to the right, so the width of the characters is the one of the plain ones and the caret is where it
 *  should be; there is no italic. The styles are not part of the undo: a text that comes back by Undo has the typing style. Text is the plain text (no RTF is read or written).
 *
 *  Use: SelectionTextColor and the like change the selection; Format(start, length, ...) changes a range; AppendText(text, color) adds a colored line (a log).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

// What a character looks like besides its font.
public class TextStyle
{
    public bool HasFore, HasBack, Bold, Underline, Strikeout;
    public Color Fore, Back;

    public bool Same(TextStyle o)
    {
        return HasFore == o.HasFore && HasBack == o.HasBack && Bold == o.Bold && Underline == o.Underline && Strikeout == o.Strikeout
            && (!HasFore || Fore == o.Fore) && (!HasBack || Back == o.Back);
    }

    public TextStyle Copy()
    {
        TextStyle s = new TextStyle();
        s.HasFore = HasFore; s.HasBack = HasBack; s.Bold = Bold; s.Underline = Underline; s.Strikeout = Strikeout;
        s.Fore = Fore; s.Back = Back;
        return s;
    }
}

public class RichTextBox : TextBox
{
    public override IconKind DefaultIcon => IconKind.CtlRichTextBox;

    private List<TextStyle> __styles = new List<TextStyle>();       // the table: 0 is the plain style
    private List<int> __of = new List<int>();                       // for each character, the index in the table
    private int __typing;                                           // the style of what is typed
    private bool __typingSet;

    public RichTextBox()
    {
        __styles.Add(new TextStyle());
        Multiline = true;
        Buffer.Changed += OnBufferChanged;
        CaretMoved += OnCaretMoved;
    }

    // The table of styles is shared by the characters: a style is looked for before it is added.
    private int Intern(TextStyle style)
    {
        for (int i = 0; i < __styles.Count; i++)
            if (__styles[i].Same(style))
                return i;

        __styles.Add(style);
        return __styles.Count - 1;
    }

    private void OnBufferChanged(int position, int removed, int inserted)
    {
        // the styles of the characters that went are taken away; the new ones have the style that is typed (or the one of the character before)
        for (int i = 0; i < removed && position < __of.Count; i++)
            __of.RemoveAt(position);

        int style = __typingSet ? __typing : (position > 0 && position - 1 < __of.Count ? __of[position - 1] : 0);
        for (int i = 0; i < inserted; i++)
            __of.Insert(Math.Min(position + i, __of.Count), style);

        while (__of.Count < Buffer.Length)
            __of.Add(0);

        while (__of.Count > Buffer.Length)
            __of.RemoveAt(__of.Count - 1);
    }

    private void OnCaretMoved()
    {
        // a style that was chosen with no selection is for what is typed there: the caret that goes away ends it
        if (__typingSet && !__keepTyping)
            __typingSet = false;
    }

    private bool __keepTyping;

    public override string Text
    {
        get => base.Text;
        set
        {
            __typingSet = false;
            base.Text = value;
            __of.Clear();
            for (int i = 0; i < Buffer.Length; i++)
                __of.Add(0);
        }
    }

    private TextStyle StyleAt(int index) => index >= 0 && index < __of.Count ? __styles[__of[index]] : __styles[0];

    // The style of the character (a copy: change it and give it to Format).
    public TextStyle GetStyle(int index) => StyleAt(index).Copy();

    // The style of a range is changed by the function that is given the style of each character.
    private void Change(int start, int length, Action<TextStyle> edit)
    {
        int end = Math.Min(Buffer.Length, start + length);
        for (int i = Math.Max(0, start); i < end; i++)
        {
            TextStyle s = StyleAt(i).Copy();
            edit(s);
            __of[i] = Intern(s);
        }

        Invalidate();
    }

    // The range gets the color (and the background) given; a Color of alpha 0 leaves it as it is.
    public void Format(int start, int length, Color fore, Color back, bool bold, bool underline, bool strikeout)
    {
        Change(start, length, (s) =>
        {
            if (fore.A != 0) { s.HasFore = true; s.Fore = fore; }
            if (back.A != 0) { s.HasBack = true; s.Back = back; }
            s.Bold = bold;
            s.Underline = underline;
            s.Strikeout = strikeout;
        });
    }

    // Sets one thing of the selection; with no selection it is the style of what is typed next.
    private void Apply(Action<TextStyle> edit)
    {
        if (HasSelection)
        {
            Change(SelectionStart, SelectionLength, edit);
            return;
        }

        TextStyle s = (__typingSet ? __styles[__typing] : StyleAt(CaretPosition - 1)).Copy();
        edit(s);
        __typing = Intern(s);
        __typingSet = true;
    }

    private TextStyle Current => HasSelection ? StyleAt(SelectionStart) : (__typingSet ? __styles[__typing] : StyleAt(CaretPosition - 1));

    public Color SelectionTextColor
    {
        get => Current.HasFore ? Current.Fore : ForeColor;
        set { Apply((s) => { s.HasFore = true; s.Fore = value; }); }
    }

    public Color SelectionBackColor
    {
        get => Current.HasBack ? Current.Back : BackColor;
        set { Apply((s) => { s.HasBack = true; s.Back = value; }); }
    }

    public bool SelectionBold
    {
        get => Current.Bold;
        set { Apply((s) => { s.Bold = value; }); }
    }

    public bool SelectionUnderline
    {
        get => Current.Underline;
        set { Apply((s) => { s.Underline = value; }); }
    }

    public bool SelectionStrikeout
    {
        get => Current.Strikeout;
        set { Apply((s) => { s.Strikeout = value; }); }
    }

    // Text is added at the end in the color (the plain color when it has alpha 0), without moving the selection of the user; for a log.
    public void AppendText(string text, Color color)
    {
        int at = Buffer.Length;
        __keepTyping = true;
        bool was = __typingSet;
        int before = __typing;
        TextStyle s = new TextStyle();
        if (color.A != 0)
        {
            s.HasFore = true;
            s.Fore = color;
        }

        __typing = Intern(s);
        __typingSet = true;
        Buffer.Insert(at, text);
        __typingSet = was;
        __typing = before;
        __keepTyping = false;
        Invalidate();
    }

    public void AppendText(string text) => AppendText(text, Color.FromArgb(0, 0, 0, 0));

    ////////// ////////// ////////// ////////// //////////
    // Drawing

    // The runs of the line that have the same style: (start, length, style) from the first character of the line.
    private List<int> RunsOf(int line, int length)
    {
        List<int> runs = new List<int>();
        int first = Buffer.LineStart(line);
        int i = 0;
        while (i < length)
        {
            int style = first + i < __of.Count ? __of[first + i] : 0;
            int j = i + 1;
            while (j < length && (first + j < __of.Count ? __of[first + j] : 0) == style)
                j++;

            runs.Add(i);
            runs.Add(j - i);
            runs.Add(style);
            i = j;
        }

        return runs;
    }

    protected override void DrawLineBackground(Graphics g, int line, int x, int y, int lineHeight)
    {
        string text = Buffer.GetLine(line);
        List<int> runs = RunsOf(line, text.Length);
        for (int r = 0; r < runs.Count; r += 3)
        {
            TextStyle s = __styles[runs[r + 2]];
            if (!s.HasBack)
                continue;

            int x1 = ColumnX(text, runs[r]), x2 = ColumnX(text, runs[r] + runs[r + 1]);
            g.FillRectangle(s.Back, x + x1, y, x2 - x1, lineHeight);
        }
    }

    protected override void DrawTextLine(Graphics g, int line, string text, Color color, int x, int y)
    {
        // (a line that has a composition is longer than the buffer's: the styles are of the part that is in the buffer)
        int length = Math.Min(text.Length, Buffer.LineLength(line));
        List<int> runs = RunsOf(line, length);
        int h = LineHeight;
        for (int r = 0; r < runs.Count; r += 3)
        {
            TextStyle s = __styles[runs[r + 2]];
            Color c = s.HasFore ? s.Fore : color;
            DrawRun(g, text, runs[r], runs[r + 1], c, x, y);
            if (s.Bold)
                DrawRun(g, text, runs[r], runs[r + 1], c, x + 1, y);

            int x1 = x + ColumnX(text, runs[r]), x2 = x + ColumnX(text, runs[r] + runs[r + 1]);
            int thick = Math.Max(1, Theme.Px(1));
            if (s.Underline)
                g.FillRectangle(c, x1, y + h - thick - 1, x2 - x1, thick);

            if (s.Strikeout)
                g.FillRectangle(c, x1, y + h / 2, x2 - x1, thick);
        }

        if (length < text.Length)
            DrawRun(g, text, length, text.Length - length, color, x, y);
    }
}

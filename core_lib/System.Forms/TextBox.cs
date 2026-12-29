/*
 *  System.Forms.dll
 *
 *  TextBox: an editor of text for a line (or many lines): caret, selection (keys and mouse, double click selects a word), the clipboard, undo and redo, scrolling,
 *  the composition of an input method drawn at the caret. The text is a TextBuffer. It has no scroll bars (see ScrollView).
 */

using System;
using System.Drawing;
using System.Forms.Platform;
using System.Forms.Text;

public class TextBox : Control
{
    public override IconKind DefaultIcon => IconKind.CtlTextBox;

    private TextBuffer __buffer = new TextBuffer();
    private int __caret, __anchor;
    private int __desiredX = -1;
    private int __scrollX, __scrollY;
    private bool __multiline, __readOnly;
    private bool __dragging;
    private bool __caretOn = true;
    private long __blinkTimer;
    private string __composition = "";
    private int __compositionCursor;
    private int __tabSize = 4;
    private bool __useMono;
    private ScrollBar __vbar = new ScrollBar(Orientation.Vertical);
    private ScrollBar __hbar = new ScrollBar(Orientation.Horizontal);
    private bool __barsAdded, __widthDirty = true;
    private int __maxLineLength;

    public event Action CaretMoved;
    public event Action EnterPressed;

    // Without the frame and the field of the editors, as the values of the list of properties of Visual Studio, until the box has the focus.
    public bool Flat;

    // The caret blinks (the tests turn it off so that the pictures are the same).
    public static bool CaretBlink = true;

    public TextBox()
    {
        Focusable = true;
        Cursor = CursorKind.IBeam;
        __buffer.Changed += BufferChanged;
        __vbar.ValueChanged += BarScrolled;
        __hbar.ValueChanged += BarScrolled;
        MakeContextMenu();
    }

    // A text box that shows a buffer that exists (the buffer of a document: its text and its undo steps stay when the control is made again).
    public TextBox(TextBuffer buffer)
    {
        Focusable = true;
        Cursor = CursorKind.IBeam;
        __buffer = buffer;
        __buffer.Changed += BufferChanged;
        __vbar.ValueChanged += BarScrolled;
        __hbar.ValueChanged += BarScrolled;
        MakeContextMenu();
    }

    public TextBox(string text) : this()
    {
        __buffer.Insert(0, text);
        __buffer.ClearUndo();
    }

    public TextBuffer Buffer => __buffer;

    // The menu of the right button: Undo, Redo, Cut, Copy, Paste, Select All (the code that derives can add its own items to ContextMenu.Items).
    private MenuItem __miUndo, __miRedo, __miCut, __miCopy, __miPaste;

    private void MakeContextMenu()
    {
        ContextMenu menu = new ContextMenu();
        __miUndo = menu.Add("Undo", Undo);
        __miRedo = menu.Add("Redo", Redo);
        menu.AddSeparator();
        __miCut = menu.Add("Cut", Cut);
        __miCopy = menu.Add("Copy", Copy);
        __miPaste = menu.Add("Paste", Paste);
        menu.AddSeparator();
        menu.Add("Select All", SelectAll);
        menu.Opening += UpdateContextMenu;
        ContextMenu = menu;
    }

    private void UpdateContextMenu()
    {
        __miUndo.Enabled = !__readOnly && __buffer.CanUndo;
        __miRedo.Enabled = !__readOnly && __buffer.CanRedo;
        __miCut.Enabled = !__readOnly && HasSelection;
        __miCopy.Enabled = HasSelection;
        __miPaste.Enabled = !__readOnly;
    }

    [Property("Whether the box has more than one line.", Category = "Behavior", Default = false)]
    public bool Multiline
    {
        get => __multiline;
        set
        {
            __multiline = value;

            // The bars of a text of many lines are children of the box (they are shown only when the text is bigger than the box).
            if (value && !__barsAdded)
            {
                __barsAdded = true;
                __vbar.Visible = false;
                __hbar.Visible = false;
                Controls.Add(__vbar);
                Controls.Add(__hbar);
            }

            Invalidate();
            RequestLayout();
        }
    }

    [Property("Whether the text can only be read.", Category = "Behavior", Default = false)]
    public bool ReadOnly
    {
        get => __readOnly;
        set { __readOnly = value; }
    }

    public int TabSize
    {
        get => __tabSize;
        set { __tabSize = Math.Max(1, value); Invalidate(); }
    }

    // The font of code (monospaced) instead of the one of the interface.
    public bool UseMonoFont
    {
        get => __useMono;
        set { __useMono = value; Invalidate(); RequestLayout(); }
    }

    protected Font TextFont => __useMono ? Theme.MonoFont : Font;

    public override bool AcceptsTab => __multiline;
    public override bool AcceptsEnter => __multiline;

    [Property("The text associated with the control.", Category = "Appearance")]
    public override string Text
    {
        get => __buffer.GetText();
        set
        {
            if (__buffer.GetText() != value)
            {
                __buffer.Replace(0, __buffer.Length, value);
                __buffer.ClearUndo();
                __caret = __anchor = 0;
                __scrollX = __scrollY = 0;
                UpdateBars();
            }
        }
    }

    private string __placeholder = "";

    // A text that is shown in gray while the field is empty.
    [Property("The text shown in the box while it is empty.", Category = "Appearance")]
    public string Placeholder
    {
        get => __placeholder;
        set { __placeholder = value; Invalidate(); }
    }

    private void BufferChanged(int start, int removed, int inserted)
    {
        // Edits that the control did not make keep the caret inside the text.
        __caret = Math.Min(__caret, __buffer.Length);
        __anchor = Math.Min(__anchor, __buffer.Length);
        __widthDirty = true;

        UpdateBars();
        OnTextChanged();
    }

    public override Size GetPreferredSize()
    {
        Theme t = Theme;
        int inset = t.Px(4) + t.BorderWidth;
        int w = Width > 0 ? Width : t.Px(150);

        if (__multiline)
            return new Size(w, Height > 0 ? Height : TextFont.Height * 4 + 2 * inset);

        return new Size(w, TextFont.Height + 2 * inset);
    }

    ////////// ////////// ////////// ////////// //////////
    // Selection

    public int CaretPosition
    {
        get => __caret;
        set { MoveCaret(value, false); }
    }

    public int SelectionStart => Math.Min(__anchor, __caret);
    public int SelectionLength => Math.Abs(__anchor - __caret);
    public string SelectedText => __buffer.GetText(SelectionStart, SelectionLength);
    public bool HasSelection => __anchor != __caret;

    public void Select(int start, int length)
    {
        start = Math.Max(0, Math.Min(start, __buffer.Length));
        int end = Math.Max(start, Math.Min(start + length, __buffer.Length));
        __anchor = start;
        __caret = end;
        CaretChanged();
    }

    public void SelectAll() { Select(0, __buffer.Length); }

    private void MoveCaret(int position, bool extend)
    {
        __caret = Math.Max(0, Math.Min(position, __buffer.Length));
        if (!extend)
            __anchor = __caret;

        CaretChanged();
    }

    private void CaretChanged()
    {
        __caretOn = true;
        EnsureCaretVisible();
        Invalidate();
        UpdateImeRect();

        if (CaretMoved != null)
            CaretMoved();
    }

    ////////// ////////// ////////// ////////// //////////
    // Geometry of the text

    private int Inset => Theme.Px(4) + Theme.BorderWidth;

    // The width of a margin at the left of the text (line numbers of the editors of code); the ones that derive give it and draw it in PaintGutter.
    protected virtual int GutterWidth => 0;

    // The area where the text is drawn.
    protected Rectangle TextArea
    {
        get
        {
            int inset = Inset, gutter = GutterWidth;
            int barV = __vbar.Visible ? __vbar.Width : 0, barH = __hbar.Visible ? __hbar.Height : 0;
            return new Rectangle(inset + gutter, inset, Math.Max(0, Width - 2 * inset - gutter - barV), Math.Max(0, Height - 2 * inset - barH));
        }
    }

    protected int ScrollX => __scrollX;
    protected int ScrollY => __scrollY;

    // The top of the first line in the control.
    protected int TopOfText
    {
        get
        {
            Rectangle a = TextArea;
            if (__multiline)
                return a.Y - __scrollY;

            return a.Y + (a.Height - TextFont.Height) / 2;
        }
    }

    private int TabPixels => Math.Max(1, __tabSize * TextFont.SpaceWidth);

    // The x of a column of a line (tabs go to the next stop).
    protected int ColumnX(string line, int column)
    {
        Font f = TextFont;
        int x = 0;
        int tab = TabPixels;

        for (int i = 0; i < column && i < line.Length; i++)
        {
            char c = line[i];
            if (c == '\t')
            {
                x = (x / tab + 1) * tab;
            }
            else if (char.IsHighSurrogate(c) && i + 1 < line.Length)
            {
                x += f.GlyphWidth((uint)char.ConvertToUtf32(c, line[i + 1]));
                i++;
            }
            else
            {
                x += f.GlyphWidth((uint)c);
            }
        }

        return x;
    }

    // The column of a line that is nearest to the x.
    private int ColumnAt(string line, int px)
    {
        Font f = TextFont;
        int tab = TabPixels;
        int x = 0;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            int w;
            int units = 1;

            if (c == '\t')
                w = (x / tab + 1) * tab - x;
            else if (char.IsHighSurrogate(c) && i + 1 < line.Length)
            {
                w = f.GlyphWidth((uint)char.ConvertToUtf32(c, line[i + 1]));
                units = 2;
            }
            else
                w = f.GlyphWidth((uint)c);

            if (px < x + w / 2 + (w % 2))
                return i;

            x += w;
            i += units - 1;
        }

        return line.Length;
    }

    // The place of an offset: x relative to the text, and the line.
    private void Locate(int offset, out int line, out int x)
    {
        line = __buffer.LineOfOffset(offset);
        string text = __buffer.GetLine(line);
        x = ColumnX(text, offset - __buffer.LineStart(line));
    }

    ////////// ////////// ////////// ////////// //////////
    // Scroll bars

    private int ContentWidth
    {
        get
        {
            if (__widthDirty)
            {
                int max = 0;
                for (int i = 0; i < __buffer.LineCount; i++)
                    max = Math.Max(max, __buffer.LineLength(i));

                __maxLineLength = max;
                __widthDirty = false;
            }

            // The width is told by the count of the characters (the glyphs of a line are not measured on each edit).
            return __maxLineLength * TextFont.SpaceWidth + 2 * Theme.Px(2);
        }
    }

    // Shows or hides the bars, and sets their ranges and values from the text and the scroll of the box.
    private void UpdateBars()
    {
        if (!__multiline || !__barsAdded)
            return;

        int bar = Theme.ScrollBarWidth;
        int b = Theme.BorderWidth;
        int inset = Inset, gutter = GutterWidth;
        int lh = TextFont.Height;

        int availW = Math.Max(0, Width - 2 * inset - gutter);
        int availH = Math.Max(0, Height - 2 * inset);
        int contentW = ContentWidth, contentH = __buffer.LineCount * lh;

        bool needV = contentH > availH;
        bool needH = contentW > availW - (needV ? bar : 0);
        if (needH)
            needV = contentH > availH - bar;

        bool changed = needV != __vbar.Visible || needH != __hbar.Visible;
        __vbar.Visible = needV;
        __hbar.Visible = needH;

        int viewW = availW - (needV ? bar : 0), viewH = availH - (needH ? bar : 0);
        __vbar.SetBounds(Width - bar - b, b, bar, Math.Max(0, Height - 2 * b - (needH ? bar : 0)));
        __hbar.SetBounds(b, Height - bar - b, Math.Max(0, Width - 2 * b - (needV ? bar : 0)), bar);
        __vbar.SmallChange = lh;
        __hbar.SmallChange = TextFont.SpaceWidth * 4;

        // The caret can be where the count of the characters does not say (wide glyphs): the range holds the scroll.
        contentW = Math.Max(contentW, __scrollX + viewW);
        __scrollY = Math.Max(0, Math.Min(__scrollY, Math.Max(0, contentH - viewH)));
        __scrollX = Math.Max(0, Math.Min(__scrollX, Math.Max(0, contentW - viewW)));

        __vbar.SetRange(contentH, Math.Max(1, viewH));
        __hbar.SetRange(contentW, Math.Max(1, viewW));
        __vbar.Value = __scrollY;
        __hbar.Value = __scrollX;

        if (changed)
            Invalidate();
    }

    private void BarScrolled()
    {
        if (__vbar.Value != __scrollY || __hbar.Value != __scrollX)
        {
            __scrollY = __vbar.Value;
            __scrollX = __hbar.Value;
            Invalidate();
        }
    }

    public override void LayoutChildren()
    {
        UpdateBars();
    }

    private void EnsureCaretVisible()
    {
        int line, x;
        Locate(__caret, out line, out x);

        if (__composition.Length > 0)
            x += TextFont.MeasureWidth(__composition.Substring(0, Math.Min(__compositionCursor, __composition.Length)));

        Rectangle a = TextArea;
        int margin = Theme.Px(2);

        if (x - __scrollX < 0)
            __scrollX = Math.Max(0, x - margin);
        else if (x - __scrollX > a.Width - margin)
            __scrollX = x - a.Width + margin;

        if (__multiline)
        {
            int lh = TextFont.Height;
            int top = line * lh;

            if (top < __scrollY)
                __scrollY = top;
            else if (top + lh > __scrollY + a.Height)
                __scrollY = top + lh - a.Height;
        }

        UpdateBars();
    }

    private void UpdateImeRect()
    {
        Window? w = Window;
        if (w == null || !Focused)
            return;

        int line, x;
        Locate(__caret, out line, out x);
        Rectangle a = AbsoluteBounds;
        int lh = TextFont.Height;
        w.NativeWindow.SetImeRect(new Rectangle(a.X + TextArea.X + x - __scrollX, a.Y + TopOfText + line * lh, 1, lh));
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    public override void OnPaint(Graphics g)
    {
        Theme t = Theme;
        bool focused = Focused;

        // A flat box (the rows of a list of properties) shows no frame and no field until it has the focus.
        bool flat = Flat && !focused;
        PaintFieldBackground(g, flat ? t.Window : (Enabled && !__readOnly ? t.Field : t.FieldDisabled));

        Rectangle area = TextArea;
        g.Save();
        g.IntersectClip(area);

        Font f = TextFont;
        int lh = f.Height;
        int top = TopOfText;
        Color color = Enabled ? ForeColor : t.TextDisabled;
        bool active = focused && Window != null && Window.IsActive;
        bool composing = __composition.Length > 0;

        int first = __multiline ? Math.Max(0, __scrollY / lh) : 0;
        int last = __multiline ? Math.Min(__buffer.LineCount - 1, (__scrollY + area.Height) / lh) : 0;

        int selStart = SelectionStart, selEnd = selStart + SelectionLength;
        int caretLine = __buffer.LineOfOffset(__caret);

        for (int line = first; line <= last; line++)
        {
            int y = top + line * lh;
            int lineStart = __buffer.LineStart(line);
            string text = __buffer.GetLine(line);
            int caretColumn = __caret - lineStart;

            // The composition of an input method is a part of the line while it is typed.
            string shown = text;
            if (composing && line == caretLine)
                shown = text.Substring(0, caretColumn) + __composition + text.Substring(caretColumn);

            DrawLineBackground(g, line, area.X - __scrollX, y, lh);

            // The selection.
            if (selEnd > selStart && !composing)
            {
                int lineEnd = lineStart + text.Length;
                if (selEnd > lineStart && selStart <= lineEnd)
                {
                    int c1 = Math.Max(selStart, lineStart) - lineStart;
                    int c2 = Math.Min(selEnd, lineEnd) - lineStart;
                    int x1 = ColumnX(text, c1), x2 = ColumnX(text, c2);

                    if (selEnd > lineEnd && __multiline)
                        x2 += f.SpaceWidth;         // the end of the line is selected too

                    g.FillRectangle(SelectionColor(active || focused), area.X - __scrollX + x1, y, x2 - x1, lh);
                }
            }

            DrawTextLine(g, line, shown, color, area.X - __scrollX, y);

            if (composing && line == caretLine)
            {
                int x1 = ColumnX(shown, caretColumn), x2 = ColumnX(shown, caretColumn + __composition.Length);
                g.FillRectangle(t.Composition, area.X - __scrollX + x1, y + lh - Math.Max(1, t.Px(1)), x2 - x1, Math.Max(1, t.Px(1)));
            }

            if (focused && __caretOn && line == caretLine && !__readOnly)
            {
                int col = caretColumn + (composing ? Math.Min(__compositionCursor, __composition.Length) : 0);
                int cx = area.X - __scrollX + ColumnX(shown, col);
                g.FillRectangle(CaretColor, cx, y, t.CaretWidth, lh);
            }
        }

        // The hint of an empty field.
        if (__placeholder.Length > 0 && __buffer.Length == 0 && !composing)
            g.DrawString(__placeholder, f, t.TextDisabled, area.X, top);

        g.Restore();

        if (GutterWidth > 0)
            PaintGutter(g, first, last, top, lh);

        if (!flat)
            g.DrawRoundedRectangle(new Pen(focused ? t.BorderFocus : t.Border, t.BorderWidth), 0.5f, 0.5f, Width - 1, Height - 1, t.Radius);
    }

    // Fills the whole field (the color is the one of the theme); the editors of code have colors of their own.
    protected virtual void PaintFieldBackground(Graphics g, Color color)
    {
        g.FillRoundedRectangle(color, 0, 0, Width, Height, Theme.Radius);
    }

    // The left of the caret and the top of its line, in the control.
    protected Point CaretPoint
    {
        get
        {
            int line, x;
            Locate(__caret, out line, out x);
            return new Point(TextArea.X + x - __scrollX, TopOfText + line * TextFont.Height);
        }
    }

    // The colors of the selection (active: the control has the focus) and of the caret.
    protected virtual Color SelectionColor(bool active) => active ? Theme.Selection : Theme.SelectionInactive;

    protected virtual Color CaretColor => Theme.Caret;

    // The height of a line of the text.
    protected int LineHeight => TextFont.Height;

    // Called for each line before its selection and text are drawn (the background of the current line); x is where the line starts, y its top.
    protected virtual void DrawLineBackground(Graphics g, int line, int x, int y, int lineHeight) { }

    // Draws the text of a line (the composition of an input method is in it); the editors of code draw it in colors.
    protected virtual void DrawTextLine(Graphics g, int line, string text, Color color, int x, int y)
    {
        DrawRun(g, text, 0, text.Length, color, x, y);
    }

    // Draws the margin at the left (GutterWidth); first and last are the lines that are seen, top the y of the line 0.
    protected virtual void PaintGutter(Graphics g, int first, int last, int top, int lineHeight) { }

    // Draws line[start .. start + length) in a color; x is where the line starts. The tabs are the stops of the whole line.
    protected void DrawRun(Graphics g, string line, int start, int length, Color color, int x, int y)
    {
        Font f = TextFont;
        int end = Math.Min(line.Length, start + length);
        int segment = start;

        for (int i = start; i <= end; i++)
        {
            if (i == end || line[i] == '\t')
            {
                if (i > segment)
                    g.DrawString(line.Substring(segment, i - segment), f, color, x + ColumnX(line, segment), y);

                segment = i + 1;
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Focus and caret blink

    public override void OnGotFocus()
    {
        __caretOn = true;
        StartBlink();
        base.OnGotFocus();
        UpdateImeRect();
    }

    public override void OnLostFocus()
    {
        StopBlink();
        __composition = "";
        base.OnLostFocus();
    }

    private void StartBlink()
    {
        StopBlink();

        int ms = Host.IsInitialized ? Host.Info.CaretBlinkMs : 0;
        if (CaretBlink && ms > 0)
            __blinkTimer = Application.StartTimer(ms, true, Blink);
    }

    private void StopBlink()
    {
        if (__blinkTimer != 0)
        {
            Application.StopTimer(__blinkTimer);
            __blinkTimer = 0;
        }
    }

    private void Blink()
    {
        __caretOn = !__caretOn;
        Invalidate();
    }

    ////////// ////////// ////////// ////////// //////////
    // Editing

    private void ReplaceRange(int start, int length, string text)
    {
        if (__readOnly)
            return;

        __buffer.Replace(start, length, text);
        __caret = __anchor = start + text.Length;
        __desiredX = -1;
        CaretChanged();
    }

    // Types text: it replaces the selection.
    public virtual void InsertText(string text)
    {
        if (!__multiline)
            text = text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');

        ReplaceRange(SelectionStart, SelectionLength, text);
    }

    public virtual void Cut()
    {
        if (HasSelection)
        {
            Host.SetClipboardText(SelectedText);
            ReplaceRange(SelectionStart, SelectionLength, "");
        }
    }

    public void Copy()
    {
        if (HasSelection)
            Host.SetClipboardText(SelectedText);
    }

    public void Paste()
    {
        string? text = Host.GetClipboardText();
        if (text != null && text.Length > 0)
        {
            __buffer.BreakUndo();
            InsertText(text);
            __buffer.BreakUndo();
        }
    }

    public virtual void Undo()
    {
        int pos = __buffer.Undo();
        if (pos >= 0)
        {
            __caret = __anchor = pos;
            CaretChanged();
        }
    }

    public virtual void Redo()
    {
        int pos = __buffer.Redo();
        if (pos >= 0)
        {
            __caret = __anchor = pos;
            CaretChanged();
        }
    }

    public override void OnTextInput(string text)
    {
        if (__readOnly)
            return;

        __composition = "";
        InsertText(text);
    }

    public override void OnComposition(string text, int cursor)
    {
        __composition = __readOnly ? "" : text;
        __compositionCursor = cursor;
        __caretOn = true;
        EnsureCaretVisible();
        Invalidate();
    }

    ////////// ////////// ////////// ////////// //////////
    // Words

    private static int CharClass(char c)
    {
        if (char.IsWhiteSpace(c)) return 0;
        if (char.IsLetterOrDigit(c) || c == '_') return 1;
        return 2;
    }

    private int WordLeft(int pos)
    {
        while (pos > 0 && CharClass(__buffer[pos - 1]) == 0)
            pos--;

        if (pos > 0)
        {
            int k = CharClass(__buffer[pos - 1]);
            while (pos > 0 && CharClass(__buffer[pos - 1]) == k)
                pos--;
        }

        return pos;
    }

    private int WordRight(int pos)
    {
        int n = __buffer.Length;
        if (pos < n)
        {
            int k = CharClass(__buffer[pos]);
            if (k != 0)
            {
                while (pos < n && CharClass(__buffer[pos]) == k)
                    pos++;
            }
        }

        while (pos < n && CharClass(__buffer[pos]) == 0 && __buffer[pos] != '\n')
            pos++;

        return pos;
    }

    private int Step(int pos, int direction)
    {
        int p = pos + direction;
        if (p > 0 && p < __buffer.Length && char.IsLowSurrogate(__buffer[p]))
            p += direction;

        return Math.Max(0, Math.Min(p, __buffer.Length));
    }

    ////////// ////////// ////////// ////////// //////////
    // Keys

    public override void OnKeyDown(KeyEvent e)
    {
        bool shift = e.Shift;
        bool ctrl = e.Control;
        bool handled = true;

        switch (e.Key)
        {
            case Key.Left:
                if (HasSelection && !shift && !ctrl)
                    MoveCaret(SelectionStart, false);
                else
                    MoveCaret(ctrl ? WordLeft(__caret) : Step(__caret, -1), shift);
                __desiredX = -1;
                break;

            case Key.Right:
                if (HasSelection && !shift && !ctrl)
                    MoveCaret(SelectionStart + SelectionLength, false);
                else
                    MoveCaret(ctrl ? WordRight(__caret) : Step(__caret, 1), shift);
                __desiredX = -1;
                break;

            case Key.Up:
            case Key.Down:
                if (__multiline)
                    MoveVertical(e.Key == Key.Up ? -1 : 1, shift);
                else
                    handled = false;
                break;

            case Key.PageUp:
            case Key.PageDown:
                if (__multiline)
                    MoveVertical((e.Key == Key.PageUp ? -1 : 1) * Math.Max(1, TextArea.Height / TextFont.Height - 1), shift);
                else
                    handled = false;
                break;

            case Key.Home:
                if (ctrl)
                    MoveCaret(0, shift);
                else
                    MoveCaret(__buffer.LineStart(__buffer.LineOfOffset(__caret)), shift);
                __desiredX = -1;
                break;

            case Key.End:
                if (ctrl)
                {
                    MoveCaret(__buffer.Length, shift);
                }
                else
                {
                    int line = __buffer.LineOfOffset(__caret);
                    MoveCaret(__buffer.LineStart(line) + __buffer.LineLength(line), shift);
                }
                __desiredX = -1;
                break;

            case Key.Back:
                if (HasSelection)
                    ReplaceRange(SelectionStart, SelectionLength, "");
                else if (__caret > 0)
                {
                    int begin = ctrl ? WordLeft(__caret) : Step(__caret, -1);
                    ReplaceRange(begin, __caret - begin, "");
                }
                break;

            case Key.Delete:
                if (shift && HasSelection)
                    Cut();
                else if (HasSelection)
                    ReplaceRange(SelectionStart, SelectionLength, "");
                else if (__caret < __buffer.Length)
                {
                    int to = ctrl ? WordRight(__caret) : Step(__caret, 1);
                    ReplaceRange(__caret, to - __caret, "");
                }
                break;

            case Key.Enter:
                if (__multiline)
                {
                    __buffer.BreakUndo();
                    InsertText("\n");
                    __buffer.BreakUndo();
                }
                else if (EnterPressed != null)
                {
                    EnterPressed();
                }
                else
                {
                    handled = false;
                }
                break;

            case Key.Tab:
                if (__multiline && !ctrl && !shift)
                    InsertText("\t");
                else
                    handled = false;
                break;

            case Key.A:
                if (ctrl) SelectAll(); else handled = false;
                break;

            case Key.C:
                if (ctrl) Copy(); else handled = false;
                break;

            case Key.X:
                if (ctrl) Cut(); else handled = false;
                break;

            case Key.V:
                if (ctrl) Paste(); else handled = false;
                break;

            case Key.Insert:
                if (ctrl) Copy(); else if (shift) Paste(); else handled = false;
                break;

            case Key.Z:
                if (ctrl)
                {
                    if (shift) Redo(); else Undo();
                }
                else
                {
                    handled = false;
                }
                break;

            case Key.Y:
                if (ctrl) Redo(); else handled = false;
                break;

            default:
                handled = false;
                break;
        }

        // The keys that make text (letters, digits) are not handled here: the text comes as OnTextInput. The keys of the shortcuts of the window go on.
        if (handled)
            e.Handled = true;
    }

    private void MoveVertical(int lines, bool extend)
    {
        int line, x;
        Locate(__caret, out line, out x);

        if (__desiredX < 0)
            __desiredX = x;

        int target = Math.Max(0, Math.Min(line + lines, __buffer.LineCount - 1));
        string text = __buffer.GetLine(target);
        MoveCaret(__buffer.LineStart(target) + ColumnAt(text, __desiredX), extend);
    }

    ////////// ////////// ////////// ////////// //////////
    // Mouse

    protected int OffsetAt(int mx, int my)
    {
        Rectangle a = TextArea;
        int lh = TextFont.Height;
        int line = __multiline ? Math.Max(0, Math.Min((my - a.Y + __scrollY) / lh, __buffer.LineCount - 1)) : 0;
        if (my < a.Y && __multiline)
            line = Math.Max(0, (my - a.Y + __scrollY) / lh);

        line = Math.Max(0, Math.Min(line, __buffer.LineCount - 1));
        string text = __buffer.GetLine(line);
        return __buffer.LineStart(line) + ColumnAt(text, mx - a.X + __scrollX);
    }

    public override void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        int pos = OffsetAt(e.X, e.Y);
        __desiredX = -1;

        if (e.Clicks >= 2)
        {
            int start = pos, end = pos;
            if (pos < __buffer.Length && CharClass(__buffer[pos]) != 0)
            {
                int k = CharClass(__buffer[pos]);
                while (start > 0 && CharClass(__buffer[start - 1]) == k) start--;
                while (end < __buffer.Length && CharClass(__buffer[end]) == k) end++;
            }
            else if (pos > 0 && CharClass(__buffer[pos - 1]) != 0)
            {
                int k = CharClass(__buffer[pos - 1]);
                while (start > 0 && CharClass(__buffer[start - 1]) == k) start--;
            }

            Select(start, end - start);
            __dragging = false;
            return;
        }

        __dragging = true;
        MoveCaret(pos, (e.Modifiers & Modifiers.Shift) != 0);
    }

    public override void OnMouseMove(MouseEvent e)
    {
        if (__dragging)
            MoveCaret(OffsetAt(e.X, e.Y), true);
    }

    public override void OnMouseUp(MouseEvent e)
    {
        __dragging = false;
    }

    public override void OnMouseWheel(MouseEvent e)
    {
        if (!__multiline)
            return;

        int lines = Host.Info.ScrollLines > 0 ? Host.Info.ScrollLines : 3;
        int max = Math.Max(0, __buffer.LineCount * TextFont.Height - TextArea.Height);
        __scrollY = Math.Max(0, Math.Min(__scrollY - e.DeltaY * lines * TextFont.Height / 120, max));
        e.Handled = true;
        UpdateBars();
        Invalidate();
    }
}

/*
 *  System.Forms.dll
 *
 *  TextBox: an editor of text for a line (or many lines): caret, selection (keys and mouse, double click selects a word), the clipboard, undo and redo, scrolling,
 *  the composition of an input method drawn at the caret. The text is a TextBuffer. It has no scroll bars (see ScrollView).
 */

import System;
import System.Drawing;

using System;
using System.Drawing;
using System.Forms.Platform;
using System.Forms.Text;

public class TextBox : Control
{
    private TextBuffer __buffer = new TextBuffer();
    private Int32 __caret, __anchor;
    private Int32 __desiredX = -1;
    private Int32 __scrollX, __scrollY;
    private Boolean __multiline, __readOnly;
    private Boolean __dragging;
    private Boolean __caretOn = true;
    private Int64 __blinkTimer;
    private String __composition = "";
    private Int32 __compositionCursor;
    private Int32 __tabSize = 4;
    private Boolean __useMono;

    public event Action CaretMoved;
    public event Action EnterPressed;

    // The caret blinks (the tests turn it off so that the pictures are the same).
    public static Boolean CaretBlink = true;

    public TextBox()
    {
        Focusable = true;
        Cursor = CursorKind.IBeam;
        __buffer.Changed += BufferChanged;
    }

    public TextBox(String text) : this()
    {
        __buffer.Insert(0, text);
        __buffer.ClearUndo();
    }

    public TextBuffer Buffer => __buffer;

    public Boolean Multiline
    {
        get => __multiline;
        set { __multiline = value; Invalidate(); RequestLayout(); }
    }

    public Boolean ReadOnly
    {
        get => __readOnly;
        set { __readOnly = value; }
    }

    public Int32 TabSize
    {
        get => __tabSize;
        set { __tabSize = Math.Max(1, value); Invalidate(); }
    }

    // The font of code (monospaced) instead of the one of the interface.
    public Boolean UseMonoFont
    {
        get => __useMono;
        set { __useMono = value; Invalidate(); RequestLayout(); }
    }

    private Font TextFont => __useMono ? Theme.MonoFont : Font;

    public override Boolean AcceptsTab => __multiline;
    public override Boolean AcceptsEnter => __multiline;

    public override String Text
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
            }
        }
    }

    private Void BufferChanged(Int32 start, Int32 removed, Int32 inserted)
    {
        // Edits that the control did not make keep the caret inside the text.
        __caret = Math.Min(__caret, __buffer.Length);
        __anchor = Math.Min(__anchor, __buffer.Length);

        OnTextChanged();
    }

    public override Size GetPreferredSize()
    {
        Theme t = Theme;
        Int32 inset = t.Px(4) + t.BorderWidth;
        Int32 w = Width > 0 ? Width : t.Px(150);

        if (__multiline)
            return new Size(w, Height > 0 ? Height : TextFont.Height * 4 + 2 * inset);

        return new Size(w, TextFont.Height + 2 * inset);
    }

    ////////// ////////// ////////// ////////// //////////
    // Selection

    public Int32 CaretPosition
    {
        get => __caret;
        set { MoveCaret(value, false); }
    }

    public Int32 SelectionStart => Math.Min(__anchor, __caret);
    public Int32 SelectionLength => Math.Abs(__anchor - __caret);
    public String SelectedText => __buffer.GetText(SelectionStart, SelectionLength);
    public Boolean HasSelection => __anchor != __caret;

    public Void Select(Int32 start, Int32 length)
    {
        start = Math.Max(0, Math.Min(start, __buffer.Length));
        Int32 end = Math.Max(start, Math.Min(start + length, __buffer.Length));
        __anchor = start;
        __caret = end;
        CaretChanged();
    }

    public Void SelectAll() { Select(0, __buffer.Length); }

    private Void MoveCaret(Int32 position, Boolean extend)
    {
        __caret = Math.Max(0, Math.Min(position, __buffer.Length));
        if (!extend)
            __anchor = __caret;

        CaretChanged();
    }

    private Void CaretChanged()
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

    private Int32 Inset => Theme.Px(4) + Theme.BorderWidth;

    // The area where the text is drawn.
    private Rectangle TextArea
    {
        get
        {
            Int32 inset = Inset;
            return new Rectangle(inset, inset, Math.Max(0, Width - 2 * inset), Math.Max(0, Height - 2 * inset));
        }
    }

    // The top of the first line in the control.
    private Int32 TopOfText
    {
        get
        {
            Rectangle a = TextArea;
            if (__multiline)
                return a.Y - __scrollY;

            return a.Y + (a.Height - TextFont.Height) / 2;
        }
    }

    private Int32 TabPixels => Math.Max(1, __tabSize * TextFont.SpaceWidth);

    // The x of a column of a line (tabs go to the next stop).
    private Int32 ColumnX(String line, Int32 column)
    {
        Font f = TextFont;
        Int32 x = 0;
        Int32 tab = TabPixels;

        for (Int32 i = 0; i < column && i < line.Length; i++)
        {
            Char c = line[i];
            if (c == '\t')
            {
                x = (x / tab + 1) * tab;
            }
            else if (Char.IsHighSurrogate(c) && i + 1 < line.Length)
            {
                x += f.GlyphWidth((UInt32)Char.ConvertToUtf32(c, line[i + 1]));
                i++;
            }
            else
            {
                x += f.GlyphWidth((UInt32)c);
            }
        }

        return x;
    }

    // The column of a line that is nearest to the x.
    private Int32 ColumnAt(String line, Int32 px)
    {
        Font f = TextFont;
        Int32 tab = TabPixels;
        Int32 x = 0;

        for (Int32 i = 0; i < line.Length; i++)
        {
            Char c = line[i];
            Int32 w;
            Int32 units = 1;

            if (c == '\t')
                w = (x / tab + 1) * tab - x;
            else if (Char.IsHighSurrogate(c) && i + 1 < line.Length)
            {
                w = f.GlyphWidth((UInt32)Char.ConvertToUtf32(c, line[i + 1]));
                units = 2;
            }
            else
                w = f.GlyphWidth((UInt32)c);

            if (px < x + w / 2 + (w % 2))
                return i;

            x += w;
            i += units - 1;
        }

        return line.Length;
    }

    // The place of an offset: x relative to the text, and the line.
    private Void Locate(Int32 offset, out Int32 line, out Int32 x)
    {
        line = __buffer.LineOfOffset(offset);
        String text = __buffer.GetLine(line);
        x = ColumnX(text, offset - __buffer.LineStart(line));
    }

    private Void EnsureCaretVisible()
    {
        Int32 line, x;
        Locate(__caret, out line, out x);

        if (__composition.Length > 0)
            x += TextFont.MeasureWidth(__composition.Substring(0, Math.Min(__compositionCursor, __composition.Length)));

        Rectangle a = TextArea;
        Int32 margin = Theme.Px(2);

        if (x - __scrollX < 0)
            __scrollX = Math.Max(0, x - margin);
        else if (x - __scrollX > a.Width - margin)
            __scrollX = x - a.Width + margin;

        if (__multiline)
        {
            Int32 lh = TextFont.Height;
            Int32 top = line * lh;

            if (top < __scrollY)
                __scrollY = top;
            else if (top + lh > __scrollY + a.Height)
                __scrollY = top + lh - a.Height;
        }
    }

    private Void UpdateImeRect()
    {
        Window? w = Window;
        if (w == null || !Focused)
            return;

        Int32 line, x;
        Locate(__caret, out line, out x);
        Rectangle a = AbsoluteBounds;
        Int32 lh = TextFont.Height;
        w.NativeWindow.SetImeRect(new Rectangle(a.X + TextArea.X + x - __scrollX, a.Y + TopOfText + line * lh, 1, lh));
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    public override Void OnPaint(Graphics g)
    {
        Theme t = Theme;
        Boolean focused = Focused;

        g.FillRoundedRectangle(Enabled && !__readOnly ? t.Field : t.FieldDisabled, 0, 0, Width, Height, t.Radius);

        Rectangle area = TextArea;
        g.Save();
        g.IntersectClip(area);

        Font f = TextFont;
        Int32 lh = f.Height;
        Int32 top = TopOfText;
        Color color = Enabled ? ForeColor : t.TextDisabled;
        Boolean active = focused && Window != null && Window.IsActive;
        Boolean composing = __composition.Length > 0;

        Int32 first = __multiline ? Math.Max(0, __scrollY / lh) : 0;
        Int32 last = __multiline ? Math.Min(__buffer.LineCount - 1, (__scrollY + area.Height) / lh) : 0;

        Int32 selStart = SelectionStart, selEnd = selStart + SelectionLength;
        Int32 caretLine = __buffer.LineOfOffset(__caret);

        for (Int32 line = first; line <= last; line++)
        {
            Int32 y = top + line * lh;
            Int32 lineStart = __buffer.LineStart(line);
            String text = __buffer.GetLine(line);
            Int32 caretColumn = __caret - lineStart;

            // The composition of an input method is a part of the line while it is typed.
            String shown = text;
            if (composing && line == caretLine)
                shown = text.Substring(0, caretColumn) + __composition + text.Substring(caretColumn);

            // The selection.
            if (selEnd > selStart && !composing)
            {
                Int32 lineEnd = lineStart + text.Length;
                if (selEnd > lineStart && selStart <= lineEnd)
                {
                    Int32 c1 = Math.Max(selStart, lineStart) - lineStart;
                    Int32 c2 = Math.Min(selEnd, lineEnd) - lineStart;
                    Int32 x1 = ColumnX(text, c1), x2 = ColumnX(text, c2);

                    if (selEnd > lineEnd && __multiline)
                        x2 += f.SpaceWidth;         // the end of the line is selected too

                    g.FillRectangle(active || focused ? t.Selection : t.SelectionInactive, area.X - __scrollX + x1, y, x2 - x1, lh);
                }
            }

            DrawLine(g, shown, color, area.X - __scrollX, y);

            if (composing && line == caretLine)
            {
                Int32 x1 = ColumnX(shown, caretColumn), x2 = ColumnX(shown, caretColumn + __composition.Length);
                g.FillRectangle(t.Composition, area.X - __scrollX + x1, y + lh - Math.Max(1, t.Px(1)), x2 - x1, Math.Max(1, t.Px(1)));
            }

            if (focused && __caretOn && line == caretLine && !__readOnly)
            {
                Int32 col = caretColumn + (composing ? Math.Min(__compositionCursor, __composition.Length) : 0);
                Int32 cx = area.X - __scrollX + ColumnX(shown, col);
                g.FillRectangle(t.Caret, cx, y, t.CaretWidth, lh);
            }
        }

        g.Restore();

        g.DrawRoundedRectangle(new Pen(focused ? t.BorderFocus : t.Border, t.BorderWidth), 0.5f, 0.5f, Width - 1, Height - 1, t.Radius);
    }

    // A line of text; the tabs are the stops.
    private Void DrawLine(Graphics g, String text, Color color, Int32 x, Int32 y)
    {
        Font f = TextFont;

        if (text.IndexOf('\t') < 0)
        {
            g.DrawString(text, f, color, x, y);
            return;
        }

        Int32 start = 0;
        for (Int32 i = 0; i <= text.Length; i++)
        {
            if (i == text.Length || text[i] == '\t')
            {
                if (i > start)
                    g.DrawString(text.Substring(start, i - start), f, color, x + ColumnX(text, start), y);

                start = i + 1;
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Focus and caret blink

    public override Void OnGotFocus()
    {
        __caretOn = true;
        StartBlink();
        base.OnGotFocus();
        UpdateImeRect();
    }

    public override Void OnLostFocus()
    {
        StopBlink();
        __composition = "";
        base.OnLostFocus();
    }

    private Void StartBlink()
    {
        StopBlink();

        Int32 ms = Host.IsInitialized ? Host.Info.CaretBlinkMs : 0;
        if (CaretBlink && ms > 0)
            __blinkTimer = Application.StartTimer(ms, true, Blink);
    }

    private Void StopBlink()
    {
        if (__blinkTimer != 0)
        {
            Application.StopTimer(__blinkTimer);
            __blinkTimer = 0;
        }
    }

    private Void Blink()
    {
        __caretOn = !__caretOn;
        Invalidate();
    }

    ////////// ////////// ////////// ////////// //////////
    // Editing

    private Void ReplaceRange(Int32 start, Int32 length, String text)
    {
        if (__readOnly)
            return;

        __buffer.Replace(start, length, text);
        __caret = __anchor = start + text.Length;
        __desiredX = -1;
        CaretChanged();
    }

    // Types text: it replaces the selection.
    public Void InsertText(String text)
    {
        if (!__multiline)
            text = text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');

        ReplaceRange(SelectionStart, SelectionLength, text);
    }

    public Void Cut()
    {
        if (HasSelection)
        {
            Host.SetClipboardText(SelectedText);
            ReplaceRange(SelectionStart, SelectionLength, "");
        }
    }

    public Void Copy()
    {
        if (HasSelection)
            Host.SetClipboardText(SelectedText);
    }

    public Void Paste()
    {
        String? text = Host.GetClipboardText();
        if (text != null && text.Length > 0)
        {
            __buffer.BreakUndo();
            InsertText(text);
            __buffer.BreakUndo();
        }
    }

    public Void Undo()
    {
        Int32 pos = __buffer.Undo();
        if (pos >= 0)
        {
            __caret = __anchor = pos;
            CaretChanged();
        }
    }

    public Void Redo()
    {
        Int32 pos = __buffer.Redo();
        if (pos >= 0)
        {
            __caret = __anchor = pos;
            CaretChanged();
        }
    }

    public override Void OnTextInput(String text)
    {
        if (__readOnly)
            return;

        __composition = "";
        InsertText(text);
    }

    public override Void OnComposition(String text, Int32 cursor)
    {
        __composition = __readOnly ? "" : text;
        __compositionCursor = cursor;
        __caretOn = true;
        EnsureCaretVisible();
        Invalidate();
    }

    ////////// ////////// ////////// ////////// //////////
    // Words

    private static Int32 CharClass(Char c)
    {
        if (Char.IsWhiteSpace(c)) return 0;
        if (Char.IsLetterOrDigit(c) || c == '_') return 1;
        return 2;
    }

    private Int32 WordLeft(Int32 pos)
    {
        while (pos > 0 && CharClass(__buffer[pos - 1]) == 0)
            pos--;

        if (pos > 0)
        {
            Int32 k = CharClass(__buffer[pos - 1]);
            while (pos > 0 && CharClass(__buffer[pos - 1]) == k)
                pos--;
        }

        return pos;
    }

    private Int32 WordRight(Int32 pos)
    {
        Int32 n = __buffer.Length;
        if (pos < n)
        {
            Int32 k = CharClass(__buffer[pos]);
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

    private Int32 Step(Int32 pos, Int32 direction)
    {
        Int32 p = pos + direction;
        if (p > 0 && p < __buffer.Length && Char.IsLowSurrogate(__buffer[p]))
            p += direction;

        return Math.Max(0, Math.Min(p, __buffer.Length));
    }

    ////////// ////////// ////////// ////////// //////////
    // Keys

    public override Void OnKeyDown(KeyEvent e)
    {
        Boolean shift = e.Shift;
        Boolean ctrl = e.Control;
        Boolean handled = true;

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
                    Int32 line = __buffer.LineOfOffset(__caret);
                    MoveCaret(__buffer.LineStart(line) + __buffer.LineLength(line), shift);
                }
                __desiredX = -1;
                break;

            case Key.Back:
                if (HasSelection)
                    ReplaceRange(SelectionStart, SelectionLength, "");
                else if (__caret > 0)
                {
                    Int32 begin = ctrl ? WordLeft(__caret) : Step(__caret, -1);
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
                    Int32 to = ctrl ? WordRight(__caret) : Step(__caret, 1);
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

    private Void MoveVertical(Int32 lines, Boolean extend)
    {
        Int32 line, x;
        Locate(__caret, out line, out x);

        if (__desiredX < 0)
            __desiredX = x;

        Int32 target = Math.Max(0, Math.Min(line + lines, __buffer.LineCount - 1));
        String text = __buffer.GetLine(target);
        MoveCaret(__buffer.LineStart(target) + ColumnAt(text, __desiredX), extend);
    }

    ////////// ////////// ////////// ////////// //////////
    // Mouse

    private Int32 OffsetAt(Int32 mx, Int32 my)
    {
        Rectangle a = TextArea;
        Int32 lh = TextFont.Height;
        Int32 line = __multiline ? Math.Max(0, Math.Min((my - a.Y + __scrollY) / lh, __buffer.LineCount - 1)) : 0;
        if (my < a.Y && __multiline)
            line = Math.Max(0, (my - a.Y + __scrollY) / lh);

        line = Math.Max(0, Math.Min(line, __buffer.LineCount - 1));
        String text = __buffer.GetLine(line);
        return __buffer.LineStart(line) + ColumnAt(text, mx - a.X + __scrollX);
    }

    public override Void OnMouseDown(MouseEvent e)
    {
        if (e.Button != MouseButton.Left)
            return;

        Int32 pos = OffsetAt(e.X, e.Y);
        __desiredX = -1;

        if (e.Clicks >= 2)
        {
            Int32 start = pos, end = pos;
            if (pos < __buffer.Length && CharClass(__buffer[pos]) != 0)
            {
                Int32 k = CharClass(__buffer[pos]);
                while (start > 0 && CharClass(__buffer[start - 1]) == k) start--;
                while (end < __buffer.Length && CharClass(__buffer[end]) == k) end++;
            }
            else if (pos > 0 && CharClass(__buffer[pos - 1]) != 0)
            {
                Int32 k = CharClass(__buffer[pos - 1]);
                while (start > 0 && CharClass(__buffer[start - 1]) == k) start--;
            }

            Select(start, end - start);
            __dragging = false;
            return;
        }

        __dragging = true;
        MoveCaret(pos, (e.Modifiers & Modifiers.Shift) != 0);
    }

    public override Void OnMouseMove(MouseEvent e)
    {
        if (__dragging)
            MoveCaret(OffsetAt(e.X, e.Y), true);
    }

    public override Void OnMouseUp(MouseEvent e)
    {
        __dragging = false;
    }

    public override Void OnMouseWheel(MouseEvent e)
    {
        if (!__multiline)
            return;

        Int32 lines = Host.Info.ScrollLines > 0 ? Host.Info.ScrollLines : 3;
        Int32 max = Math.Max(0, __buffer.LineCount * TextFont.Height - TextArea.Height);
        __scrollY = Math.Max(0, Math.Min(__scrollY - e.DeltaY * lines * TextFont.Height / 120, max));
        e.Handled = true;
        Invalidate();
    }
}

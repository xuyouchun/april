/*
 *  April.DevTools.Controls.dll
 *
 *  CodeEditor: a TextBox for source code: colors by the lexer of a language, line numbers, the line of the caret, auto indent, Tab as spaces and the
 *  completion (Ctrl+Space; a list that is a popup, Up/Down choose, Enter or Tab take, Esc closes).
 */

import System;
import System.Drawing;
import System.Forms;
import April.DevTools.Languages;
import April.DevTools.Settings;

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Forms.Text;
using April.DevTools.Languages;
using April.DevTools.Settings;

public class CodeEditor : TextBox
{
    private LanguageDefinition __language = Languages.PlainText;
    private ColorScheme __scheme = ColorScheme.Light();
    private List<int> __states = new List<int>();               // the state of the lexer at the start of each line (the first __valid are right)
    private int __valid;
    private List<Token> __scratch = new List<Token>();
    private bool __lineNumbers = true;
    private bool __highlightLine = true;
    private bool __useSpaces = true;
    private int __indentSize = 4;
    private bool __autoComplete;

    private ListBox __list;
    private Popup __popup;
    private CompletionResult? __completion;

    public CodeEditor()
    {
        Init();
    }

    // An editor of a buffer that exists (the one of a document).
    public CodeEditor(TextBuffer buffer) : base(buffer)
    {
        Init();
    }

    private void Init()
    {
        Multiline = true;
        UseMonoFont = true;

        Buffer.Changed += OnBufferChanged;

        __list = new ListBox();
        __list.Border = false;
        __list.HotTrack = true;
        __list.Focusable = false;
        __list.ItemActivated += AcceptCompletion;

        __popup = new Popup();
        __popup.Controls.Add(__list);
    }

    public LanguageDefinition Language
    {
        get => __language;
        set
        {
            __language = value;
            __valid = 0;
            CloseCompletion();
            Invalidate();
        }
    }

    public ColorScheme Scheme
    {
        get => __scheme;
        set { __scheme = value; Invalidate(); }
    }

    public bool ShowLineNumbers
    {
        get => __lineNumbers;
        set { __lineNumbers = value; Invalidate(); }
    }

    public bool HighlightCurrentLine
    {
        get => __highlightLine;
        set { __highlightLine = value; Invalidate(); }
    }

    // Tab and the indent are spaces (IndentSize of them), else a tab character.
    public bool UseSpaces
    {
        get => __useSpaces;
        set { __useSpaces = value; }
    }

    public int IndentSize
    {
        get => __indentSize;
        set { __indentSize = Math.Max(1, value); }
    }

    // The completion shows by itself when a word of 2 letters is typed (else only with Ctrl+Space).
    public bool AutoComplete
    {
        get => __autoComplete;
        set { __autoComplete = value; }
    }

    // The line and the column of the caret, both from 1.
    public int CurrentLine => Buffer.LineOfOffset(CaretPosition) + 1;

    public int CurrentColumn => CaretPosition - Buffer.LineStart(Buffer.LineOfOffset(CaretPosition)) + 1;

    // Puts the caret to the line (from 1) and column (from 1); too big numbers go to the end.
    public void GoTo(int line, int column)
    {
        int l = Math.Max(0, Math.Min(line - 1, Buffer.LineCount - 1));
        int c = Math.Max(0, Math.Min(column - 1, Buffer.LineLength(l)));
        CaretPosition = Buffer.LineStart(l) + c;
    }

    ////////// ////////// ////////// ////////// //////////
    // The lexer states of the lines

    private void OnBufferChanged(int position, int removed, int inserted)
    {
        int line = Buffer.LineOfOffset(Math.Min(position, Buffer.Length));
        __valid = Math.Min(__valid, line + 1);
    }

    // The state of the lexer at the start of the line.
    private int StateAt(int line)
    {
        if (__valid == 0)
        {
            if (__states.Count == 0)
                __states.Add(0);

            __states[0] = 0;
            __valid = 1;
        }

        while (__valid <= line)
        {
            __scratch.Clear();
            int next = Lexer.TokenizeLine(__language, Buffer.GetLine(__valid - 1), __states[__valid - 1], __scratch);
            if (__valid < __states.Count)
                __states[__valid] = next;
            else
                __states.Add(next);

            __valid++;
        }

        return __states[line];
    }

    // The tokens of a line of the text.
    public List<Token> TokensOfLine(int line)
    {
        List<Token> tokens = new List<Token>();
        Lexer.TokenizeLine(__language, Buffer.GetLine(line), StateAt(line), tokens);
        return tokens;
    }

    ////////// ////////// ////////// ////////// //////////
    // Painting

    protected override int GutterWidth
    {
        get
        {
            if (!__lineNumbers)
                return 0;

            int digits = Math.Max(3, Buffer.LineCount.ToString().Length);
            return digits * TextFont.SpaceWidth + 2 * Theme.Px(6);
        }
    }

    protected override void PaintFieldBackground(Graphics g, Color color)
    {
        g.FillRoundedRectangle(Enabled && !ReadOnly ? __scheme.Background : color, 0, 0, Width, Height, Theme.Radius);
    }

    protected override Color SelectionColor(bool active) => active ? __scheme.Selection : Theme.SelectionInactive;

    protected override Color CaretColor => __scheme.Caret;

    protected override void DrawLineBackground(Graphics g, int line, int x, int y, int lineHeight)
    {
        if (__highlightLine && line == Buffer.LineOfOffset(CaretPosition) && !HasSelection)
        {
            Rectangle a = TextArea;
            g.FillRectangle(__scheme.CurrentLine, a.X, y, a.Width, lineHeight);
        }
    }

    protected override void DrawTextLine(Graphics g, int line, string text, Color color, int x, int y)
    {
        Color plain = Enabled ? __scheme.Foreground : color;

        // The text that is shown can have a composition of an input method: the tokens are of the line of the buffer then; cut at the end of the text.
        List<Token> tokens = TokensOfLine(line);
        int covered = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            Token t = tokens[i];
            if (t.Start >= text.Length)
                break;

            int len = Math.Min(t.Length, text.Length - t.Start);
            if (t.Kind != TokenKind.Text || !IsBlank(text, t.Start, len))
                DrawRun(g, text, t.Start, len, Enabled ? __scheme.ForToken(t.Kind) : color, x, y);

            covered = t.Start + len;
        }

        if (covered < text.Length)
            DrawRun(g, text, covered, text.Length - covered, plain, x, y);
    }

    private static bool IsBlank(string text, int start, int length)
    {
        for (int i = start; i < start + length; i++)
            if (text[i] != ' ' && text[i] != '\t')
                return false;

        return true;
    }

    protected override void PaintGutter(Graphics g, int first, int last, int top, int lineHeight)
    {
        Rectangle a = TextArea;
        int w = GutterWidth;
        int left = a.X - w;
        Font f = TextFont;
        int current = Buffer.LineOfOffset(CaretPosition);

        g.Save();
        g.IntersectClip(new Rectangle(left, a.Y, w, a.Height));
        g.FillRectangle(__scheme.LineNumberBackground, left, a.Y, w, a.Height);

        for (int line = first; line <= last; line++)
        {
            string s = (line + 1).ToString();
            g.DrawString(s, f, line == current ? __scheme.Foreground : __scheme.LineNumber, left + w - Theme.Px(6) - f.MeasureWidth(s), top + line * lineHeight);
        }

        g.Restore();
    }

    ////////// ////////// ////////// ////////// //////////
    // Keys

    public override void OnKeyDown(KeyEvent e)
    {
        if (__popup.IsOpen)
        {
            switch (e.Key)
            {
                case Key.Up:
                case Key.Down:
                case Key.PageUp:
                case Key.PageDown:
                    __list.OnKeyDown(e);
                    e.Handled = true;
                    return;

                case Key.Enter:
                case Key.Tab:
                    AcceptCompletion();
                    e.Handled = true;
                    return;

                case Key.Escape:
                    CloseCompletion();
                    e.Handled = true;
                    return;

                case Key.Left:
                case Key.Right:
                case Key.Home:
                case Key.End:
                    CloseCompletion();
                    break;
            }
        }

        if (e.Key == Key.Space && e.Control && !ReadOnly)
        {
            ShowCompletion();
            e.Handled = true;
            return;
        }

        if (!ReadOnly && !e.Control && (e.Modifiers & Modifiers.Alt) == 0)
        {
            if (e.Key == Key.Enter)
            {
                InsertNewLine();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Tab && !e.Shift && !HasSelection && __useSpaces)
            {
                int column = CaretPosition - Buffer.LineStart(Buffer.LineOfOffset(CaretPosition));
                InsertText("".PadLeft(__indentSize - column % __indentSize));
                e.Handled = true;
                return;
            }
        }

        base.OnKeyDown(e);

        if (__popup.IsOpen && (e.Key == Key.Back || e.Key == Key.Delete))
            RefreshCompletion();
    }

    public override void OnTextInput(string text)
    {
        base.OnTextInput(text);

        if (ReadOnly)
            return;

        if (__popup.IsOpen)
            RefreshCompletion();
        else if (__autoComplete && text.Length == 1 && __language.IsIdentifierPart(text[0]))
        {
            CompletionResult r = CompletionProvider.Complete(__language, Text, CaretPosition);
            if (r.Length >= 2)
                ShowCompletion();
        }
    }

    public override void OnLostFocus()
    {
        base.OnLostFocus();
        CloseCompletion();
    }

    // Enter: the new line has the indent of this one, one more after "{" (and the "}" that follows goes to its own line).
    private void InsertNewLine()
    {
        int line = Buffer.LineOfOffset(SelectionStart);
        string text = Buffer.GetLine(line);
        int lineStart = Buffer.LineStart(line);
        int column = SelectionStart - lineStart;

        int n = 0;
        while (n < text.Length && n < column && (text[n] == ' ' || text[n] == '\t'))
            n++;

        string indent = text.Substring(0, n);
        string before = text.Substring(0, column).TrimEnd();
        string unit = __useSpaces ? "".PadLeft(__indentSize) : "\t";

        int endOfSelection = SelectionStart + SelectionLength;
        bool closing = before.EndsWith("{") && endOfSelection < Buffer.Length && Buffer[endOfSelection] == '}';

        if (before.EndsWith("{"))
        {
            if (closing)
            {
                int caret = SelectionStart + 1 + indent.Length + unit.Length;
                InsertText("\n" + indent + unit + "\n" + indent);
                CaretPosition = caret;
            }
            else
                InsertText("\n" + indent + unit);
        }
        else
            InsertText("\n" + indent);
    }

    ////////// ////////// ////////// ////////// //////////
    // Completion

    public bool IsCompletionOpen => __popup.IsOpen;

    public void ShowCompletion()
    {
        if (Window == null)
            return;

        CompletionResult r = CompletionProvider.Complete(__language, Text, CaretPosition);
        if (r.Items.Count == 0)
        {
            CloseCompletion();
            return;
        }

        __completion = r;
        FillList(r);

        Theme t = Theme;
        Font f = TextFont;
        int rowHeight = f.Height + 2 * t.Px(2);
        int rows = Math.Min(r.Items.Count, 8);
        int w = t.Px(60);
        for (int i = 0; i < r.Items.Count; i++)
            w = Math.Max(w, f.MeasureWidth(r.Items[i].Text) + 2 * t.Px(8) + t.ScrollBarWidth);

        int h = rows * rowHeight + 2 * t.BorderWidth;
        __list.RowHeight = rowHeight;
        __list.Font = f;

        Rectangle a = AbsoluteBounds;
        Point p = CaretPoint;
        __popup.Show(Window, a.X + p.X, a.Y + p.Y + f.Height, w, h);
        __list.SetBounds(t.BorderWidth, t.BorderWidth, __popup.Width - 2 * t.BorderWidth, __popup.Height - 2 * t.BorderWidth);
        __list.SelectedIndex = 0;
    }

    private void FillList(CompletionResult r)
    {
        __list.Clear();
        for (int i = 0; i < r.Items.Count; i++)
            __list.Add(r.Items[i].Text);
    }

    // The word changed while the list is open: the list of the new word, or it closes.
    private void RefreshCompletion()
    {
        CompletionResult r = CompletionProvider.Complete(__language, Text, CaretPosition);
        if (r.Items.Count == 0 || r.Length == 0)
        {
            CloseCompletion();
            return;
        }

        __completion = r;
        FillList(r);
        __list.SelectedIndex = 0;
    }

    public void CloseCompletion()
    {
        if (__popup.IsOpen)
            __popup.Close();

        __completion = null;
    }

    // The chosen item takes the place of the word that is typed.
    public void AcceptCompletion()
    {
        CompletionResult? r = __completion;
        int index = __list.SelectedIndex;
        CloseCompletion();
        if (r == null || index < 0 || index >= r.Items.Count)
            return;

        string text = r.Items[index].Text;
        Buffer.Replace(r.Start, r.Length, text);
        CaretPosition = r.Start + text.Length;
    }

    // The words that the completion would offer now (the tests and the IDE ask for them).
    public string[] CompletionWords
    {
        get
        {
            string[] words = new string[__list.Count];
            for (int i = 0; i < words.Length; i++)
                words[i] = __list[i];

            return words;
        }
    }

    public int CompletionIndex => __list.SelectedIndex;
}

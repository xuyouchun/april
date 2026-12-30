/*
 *  April.DevTools.Controls.dll
 *
 *  CodeEditor: a TextBox for source code: colors by the lexer of a language, line numbers, the line of the caret, auto indent, Tab as spaces and the
 *  completion (Ctrl+Space; a list that is a popup, Up/Down choose, Enter or Tab take, Esc closes).
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms;
using System.Forms.Platform;
using System.Forms.Text;
using April.DevTools.Languages;
using April.DevTools.Processes;
using April.DevTools.Settings;

public class CodeEditor : TextBox
{
    private LanguageSupport __language = Languages.PlainText;
    private ColorScheme __scheme = ColorScheme.Light();
    private List<int> __states = new List<int>();               // the state of the lexer at the start of each line (the first __valid are right)
    private int __valid;
    private List<Token> __scratch = new List<Token>();
    private bool __lineNumbers = true;
    private bool __highlightLine = true;
    private bool __useSpaces = true;
    private int __indentSize = 4;
    private bool __autoComplete;

    private List<Diagnostic> __marks = new List<Diagnostic>();      // the errors and warnings that are drawn with a wavy line
    private int __bracketA = -1, __bracketB = -1;               // the offsets of the bracket at the caret and of the one that goes with it

    private ListBox __list;
    private Popup __popup;
    private DetailPopup __detail;          // beside the list: what the documents say of the chosen member
    private DetailPopup __sigPopup;        // above the line: the help of the call that is being written (the params, the doc of the one at the caret)
    private List<MemberItem>? __sigOverloads;
    private string __sigNameText = "";
    private int __sigName = -1;            // where the name of the call starts (-1: no help)
    private int __sigPending = -1;
    private int __sigIndex;                // the overload that is shown
    private int __sigArg;                  // the arg that the caret is at
    private MemberDetail? __sigDetail;
    private CompletionResult? __completion;
    private QuickFix? __quickFix;          // the list that is open is the ways to fix a mistake (Ctrl+.), not words
    private MemberList? __members;
    private int __membersDot = -1;
    private int __hoverLogged;
    private int __lastHoverLine = -1;
    private bool __lastMembers;

    // What the compiler said about the names of the text (it can be older than the text: a tip is shown only where the text is still the name).
    private SemanticMap? __semantic;
    public SemanticMap? Semantic
    {
        get { return __semantic; }
        set { __semantic = value; LoadKeywords(); }
    }
    private string __semanticPath = "";
    public string SemanticPath
    {
        get { return __semanticPath; }
        set { __semanticPath = value; LoadKeywords(); }
    }

    // Asks for the members that can follow the point at the offset: {the editor, the start of the word after the point}. The IDE runs the compiler.
    public Func<MemberList?, CodeEditor, int> MemberQuery;

    // The same, without waiting: the IDE starts the compiler on another thread and gives the answer to ProvideMembers when it has it. When it is set it is used
    // instead of MemberQuery.
    public Action<CodeEditor, int> MemberRequest;
    private int __membersPending = -1;

    // Asks what can be written at the place where the word that is completed starts (the compiler: what the grammar of the languages that have the place takes). The IDE runs it
    // on another thread and gives the answer to ProvideContext.
    public Action<CodeEditor, int> ContextRequest;
    private CompletionContext? __context;
    private int __contextPending = -1;
    private Dictionary<int, string> __pending = new Dictionary<int, string>();     // by offset: the words that are keywords of a language that the file needs
    private Dictionary<int, KeywordVerdict> __verdicts = new Dictionary<int, KeywordVerdict>();   // by offset: what the compiler said of a contextual word there
    private int __contextTimer;

    // The characters after which the list is asked for without being asked: a space, an opening, a separator or an operator that goes before a thing.
    public const string ContextTriggers = " (,<:=";

    // The delay after the last trigger, before the compiler is asked (in milliseconds).
    public int ContextDelay = 200;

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
        this.CaretMoved += UpdateBracketMatch;

        __list = new ListBox();
        __list.Border = false;
        __list.HotTrack = true;
        __list.Focusable = false;
        __list.ItemActivated += AcceptCompletion;
        __list.SelectionChanged += ShowDetail;

        __detail = new DetailPopup();
        __sigPopup = new DetailPopup();
        this.CaretMoved += UpdateSignature;

        __popup = new Popup();
        __popup.Controls.Add(__list);
    }

    public LanguageSupport Language
    {
        get => __language;
        set
        {
            __language = value;
            __valid = 0;
            CloseCompletion();
            CloseSignature();
            Invalidate();
        }
    }

    public ColorScheme Scheme
    {
        get => __scheme;
        set { __scheme = value; Invalidate(); }
    }

    // The lines (from 0) that have a breakpoint: a red dot in the margin.
    private List<DebugMark> __breakpointMarks = new List<DebugMark>();
    private int __executionLine = -1;
    private int __execColumn, __execEndLine = -1, __execEndColumn;
    private string __executionHint = "";

    // The width of the margin of the breakpoints, at the left of the line numbers.
    private int DebugMarginWidth => Theme.Px(16);

    // A click in the margin of the breakpoints (the line, from 0).
    public event Action<int> BreakpointToggled;

    public void SetBreakpointLines(List<int> lines)
    {
        List<DebugMark> marks = new List<DebugMark>();
        for (int i = 0; i < lines.Count; i++)
            marks.Add(new DebugMark(lines[i], 0, lines[i], 0, false));

        SetBreakpointMarks(marks);
    }

    // The breakpoints with the range of the statement that they stop at (lines from 0, columns from 1; column 0 is the text of the line); hollow ones are not bound.
    public void SetBreakpointMarks(List<DebugMark> marks)
    {
        __breakpointMarks = marks;
        Invalidate();
    }

    // The line (from 0) that the debugger stopped at: it has an arrow and a color; -1 when there is none.
    public int ExecutionLine
    {
        get => __executionLine;
        set { __executionLine = value; __execColumn = 0; __execEndLine = value; __execEndColumn = 0; Invalidate(); }
    }

    // The statement that the debugger stopped at: lines from 0, columns from 1 (the end is exclusive).
    public void SetExecutionRange(int line, int column, int endLine, int endColumn)
    {
        __executionLine = line;
        __execColumn = column;
        __execEndLine = endLine;
        __execEndColumn = endColumn;
        Invalidate();
    }

    // A text at the end of the line of execution: the values of the variables, the time of the step.
    public string ExecutionHint
    {
        get => __executionHint;
        set { __executionHint = value; Invalidate(); }
    }

    private bool IsDarkScheme => __scheme.Background.GetBrightness() < 0.5f;

    // The columns (from 0, the end exclusive) that a range has on a line; false when it has nothing there. Column 0 is the text of the line.
    private static bool RangeOnLine(string text, int at, int line, int column, int endLine, int endColumn, out int first, out int next)
    {
        first = 0;
        next = 0;
        if (at < line || at > endLine)
            return false;

        int lead = 0;
        while (lead < text.Length && (text[lead] == ' ' || text[lead] == '\t'))
            lead++;

        int tail = text.Length;
        while (tail > lead && (text[tail - 1] == ' ' || text[tail - 1] == '\t'))
            tail--;

        first = (at == line && column > 0) ? column - 1 : lead;
        next = (at == endLine && endColumn > 0) ? endColumn - 1 : (column == 0 ? tail : text.Length);
        first = Math.Min(first, text.Length);
        next = Math.Min(next, text.Length);
        return next > first;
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
        ShiftVerdicts(position, removed, inserted);
    }

    ////////// ////////// ////////// ////////// //////////
    // Contextual keywords: a word like where or get is a keyword only where the grammar takes it

    private class KeywordVerdict
    {
        public string Word = "";
        public bool IsType;                 // a type name (of the list of the words), not a keyword
        public int Instant;                 // told by the list of the words while typing: it stays for this many answers of the compiler, which then say it
    }

    private bool __keywordsKnown;       // the compiler has told the keywords of the file: only they are painted as keywords

    // The words that the compiler says are keywords (the grammars of the languages of the file took them so): kept by offset, they move with the edits; the text of
    // the word is kept to see that it is still the same.
    private void LoadKeywords()
    {
        // What the list of the words said while typing stays until the compiler has answered twice (the first answer can be of a text before the word was typed).
        Dictionary<int, KeywordVerdict> instant = new Dictionary<int, KeywordVerdict>();
        foreach (KeyValuePair<int, KeywordVerdict> p in __verdicts)
            if (p.Value.Instant > 1)
            {
                p.Value.Instant--;
                instant[p.Key] = p.Value;
            }

        __verdicts = new Dictionary<int, KeywordVerdict>();
        __pending = new Dictionary<int, string>();
        FileKeywords? keywords = Semantic != null ? Semantic.KeywordsOf(SemanticPath) : null;
        // An answer without any keyword is the one of a compile that stopped early (a mistake in the file): the lexer's words stay, else the text would lose its colors.
        __keywordsKnown = keywords != null && (keywords.Items.Count > 0 || keywords.Pending.Count > 0);
        if (keywords == null)
            return;

        for (int i = 0; i < keywords.Pending.Count; i++)
        {
            int line = keywords.Pending[i][0] - 1, column = keywords.Pending[i][1] - 1, length = keywords.Pending[i][2];
            if (line < 0 || line >= Buffer.LineCount)
                continue;

            int offset = Buffer.LineStart(line) + column;
            if (column >= 0 && offset + length <= Buffer.Length)
                __pending[offset] = Buffer.GetText(offset, length);
        }

        for (int i = 0; i < keywords.Items.Count; i++)
        {
            int line = keywords.Items[i][0] - 1, column = keywords.Items[i][1] - 1, length = keywords.Items[i][2];
            if (line < 0 || line >= Buffer.LineCount)
                continue;

            int offset = Buffer.LineStart(line) + column;
            if (column < 0 || offset + length > Buffer.Length)
                continue;

            KeywordVerdict v = new KeywordVerdict();
            v.Word = Buffer.GetText(offset, length);
            __verdicts[offset] = v;
        }

        foreach (KeyValuePair<int, KeywordVerdict> p in instant)
            if (!__verdicts.ContainsKey(p.Key))
                __verdicts[p.Key] = p.Value;
    }

    // The word that was just typed (a sign follows it now): the list of the words that was offered for it tells at once what it is: a keyword, a type name, or a name. The
    // compiler's answer comes later and says it for the whole file.
    private void NoteWordBefore(int end)
    {
        int start = end;
        while (start > 0 && IsWordChar(Buffer[start - 1]))
            start--;

        if (end <= start || (start > 0 && Buffer[start - 1] == '.') || !__language.IsIdentifierStart(Buffer[start]))
            return;

        // (The list of a word does not have the word itself: it is the list of the word without its last letter, the one that was shown a moment ago.)
        string word = Buffer.GetText(start, end - start);
        int kind = -1;
        bool listed = __context != null && __context.Start == start;
        if (!listed || __context!.Known)
        {
            CompletionResult r = listed ? ContextCompletion.Build(__language, Text, end - 1, __context!) : CompletionProvider.Complete(__language, Text, end - 1);
            for (int i = 0; i < r.Items.Count && kind < 0; i++)
                if ((r.Items[i].Text == word || (__language.CaseInsensitive && r.Items[i].Text.ToLower() == word.ToLower())) && (r.Items[i].Kind == CompletionKind.Keyword || r.Items[i].Kind == CompletionKind.TypeName))
                    kind = (int)r.Items[i].Kind;
        }

        if (kind < 0)
        {
            __verdicts.Remove(start);
            return;
        }

        KeywordVerdict v = new KeywordVerdict();
        v.Word = word;
        v.IsType = kind == (int)CompletionKind.TypeName;
        v.Instant = 2;
        __verdicts[start] = v;
    }

    // The edits move what the compiler said; what the edit touches is dropped (the next check tells it).
    private void ShiftVerdicts(int position, int removed, int inserted)
    {
        if (__pending.Count > 0)
        {
            Dictionary<int, string> movedPending = new Dictionary<int, string>();
            foreach (KeyValuePair<int, string> p in __pending)
            {
                int end = p.Key + p.Value.Length;
                if (end <= position)
                    movedPending[p.Key] = p.Value;
                else if (p.Key >= position + removed)
                    movedPending[p.Key + inserted - removed] = p.Value;
            }

            __pending = movedPending;
        }

        if (__verdicts.Count == 0)
            return;

        Dictionary<int, KeywordVerdict> moved = new Dictionary<int, KeywordVerdict>();
        foreach (KeyValuePair<int, KeywordVerdict> p in __verdicts)
        {
            int end = p.Key + p.Value.Word.Length;
            if (end <= position)
                moved[p.Key] = p.Value;
            else if (p.Key >= position + removed)
                moved[p.Key + inserted - removed] = p.Value;
        }

        __verdicts = moved;
    }

    // Whether the compiler said that the word that is at the offset is a keyword of a language that the file does not say yet.
    public bool IsPendingAt(int offset)
    {
        string? word;
        return __pending.TryGetValue(offset, out word) && offset + word.Length <= Buffer.Length && Buffer.GetText(offset, word.Length) == word;
    }

    // Whether the compiler said that the word that is at the offset is a keyword.
    public bool IsKeywordAt(int offset)
    {
        KeywordVerdict? v;
        return __verdicts.TryGetValue(offset, out v) && !v.IsType && offset + v.Word.Length <= Buffer.Length && Buffer.GetText(offset, v.Word.Length) == v.Word;
    }

    // Whether the word at `offset` is painted as a keyword: the compiler said so.
    private bool IsKeywordHere(string text, int start, int length, int offset)
    {
        KeywordVerdict? v;
        return __verdicts.TryGetValue(offset, out v) && !v.IsType && v.Word.Length == length && v.Word == text.Substring(start, length);
    }

    private bool IsTypeHere(string text, int start, int length, int offset)
    {
        KeywordVerdict? v;
        return __verdicts.TryGetValue(offset, out v) && v.IsType && v.Word.Length == length && v.Word == text.Substring(start, length);
    }

    // The word at the caret (letters, digits and _), or "" when the caret is not in or at the end of one.
    public string WordAtCaret
    {
        get
        {
            int caret = CaretPosition;
            int start = caret, end = caret;
            while (start > 0 && IsWordChar(Buffer[start - 1]))
                start--;

            while (end < Buffer.Length && IsWordChar(Buffer[end]))
                end++;

            return end > start ? Buffer.GetText(start, end - start) : "";
        }
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    ////////// ////////// ////////// ////////// //////////
    // Errors and warnings

    public int MarkCount => __marks.Count;

    // The places that are underlined (the diagnostics that have a line); a hover tip tells the message.
    public void SetDiagnostics(List<Diagnostic> diagnostics)
    {
        __marks = new List<Diagnostic>();
        for (int i = 0; i < diagnostics.Count; i++)
            if (diagnostics[i].Line > 0)
                __marks.Add(diagnostics[i]);

        ToolTipText = null;
        Invalidate();
    }

    public void ClearDiagnostics()
    {
        SetDiagnostics(new List<Diagnostic>());
    }

    // The first column (0 based) after the place of a diagnostic on the text of its line: its Length, or the word that is at the column.
    // Where the mark of a diagnostic starts: its column; a mistake that is at the end of the line (something is missing after the last word) is marked on that word.
    private int MarkStart(Diagnostic d, int line)
    {
        int start = d.Column - 1;
        string text = Buffer.GetLine(line);
        if (d.Length == 0 && start >= text.Length && start >= 0)
        {
            int last = text.TrimEnd().Length - 1;
            if (last >= 0)
                return last;
        }

        return start;
    }

    private int MarkEnd(Diagnostic d, int line)
    {
        int start = MarkStart(d, line);
        string text = Buffer.GetLine(line);
        if (start < 0 || start > text.Length)
            return start;

        if (d.Length > 0)
            return Math.Min(text.Length, start + d.Length);

        List<Token> tokens = TokensOfLine(line);
        for (int i = 0; i < tokens.Count; i++)
            if (start >= tokens[i].Start && start < tokens[i].End)
                return Math.Max(start + 1, Math.Min(text.Length, tokens[i].End));

        return Math.Min(text.Length, start + 1);
    }

    // The diagnostic that has the place (the line and the column are 0 based), or null; an error is told before a warning.
    public Diagnostic? DiagnosticAt(int line, int column)
    {
        Diagnostic? found = null;
        for (int i = 0; i < __marks.Count; i++)
        {
            Diagnostic d = __marks[i];
            if (d.Line - 1 != line || line >= Buffer.LineCount)
                continue;

            int start = MarkStart(d, line);
            if (column >= start && column < MarkEnd(d, line) && (found == null || (found.Severity != Severity.Error && d.Severity == Severity.Error)))
                found = d;
        }

        return found;
    }

    // The value of an expression for a tip when the program is stopped (the shell evaluates it): the callback gets the text, or null.
    public Action<string, Action<string>> DebugHover;
    public Func<bool> DebugHoverActive;
    private string __hoverExpression = "";

    // The expression under a place: the name, with the names and the indexes before it that go with it (a.b[2].c).
    public string ExpressionAt(int line, int column)
    {
        string text = Buffer.GetLine(line);
        if (column < 0 || column > text.Length)
            return "";

        int end = column;
        while (end < text.Length && (char.IsLetterOrDigit(text[end]) || text[end] == '_'))
            end++;

        int start = column;
        while (start > 0 && (char.IsLetterOrDigit(text[start - 1]) || text[start - 1] == '_'))
            start--;

        if (end == start || char.IsDigit(text[start]))
            return "";

        // Before the name: `x.` or `x[...]` ... that go with it.
        while (start > 0)
        {
            int p = start;
            if (text[p - 1] == '.')
                p--;
            else
                break;

            // The part before the dot: a name or an index.
            int q = p;
            if (q > 0 && text[q - 1] == ']')
            {
                int depth = 0;
                while (q > 0)
                {
                    q--;
                    if (text[q] == ']')
                        depth++;
                    else if (text[q] == '[')
                    {
                        depth--;
                        if (depth == 0)
                            break;
                    }
                }
            }

            while (q > 0 && (char.IsLetterOrDigit(text[q - 1]) || text[q - 1] == '_'))
                q--;

            if (q == p)
                break;

            start = q;
        }

        return text.Substring(start, end - start);
    }

    private int __marginHover = -1;

    private void SetMarginHover(int line)
    {
        if (line != __marginHover)
        {
            __marginHover = line;
            Invalidate();
        }
    }

    public override void OnMouseLeave()
    {
        SetMarginHover(-1);
        base.OnMouseLeave();
    }

    public override void OnMouseMove(MouseEvent e)
    {
        // The gutter: the normal arrow; over the margin of the breakpoints a pale dot shows where a click puts one.
        int margin = TextArea.X - GutterWidth;
        bool inGutter = GutterWidth > 0 && e.X >= margin && e.X < TextArea.X;
        Cursor = inGutter ? CursorKind.Arrow : CursorKind.IBeam;
        SetMarginHover(inGutter && e.X < margin + DebugMarginWidth ? Buffer.LineOfOffset(OffsetAt(TextArea.X, e.Y)) : -1);

        base.OnMouseMove(e);

        // The value of a variable when the program is stopped.
        if (DebugHover != null && DebugHoverActive != null && DebugHoverActive() && e.X >= TextArea.X)
        {
            int at = OffsetAt(e.X, e.Y);
            int ln = Buffer.LineOfOffset(at);
            string expression = ExpressionAt(ln, at - Buffer.LineStart(ln));
            if (expression.Length == 0)
            {
                __hoverExpression = "";
                if (ToolTipText != null)
                    ToolTipText = null;
            }
            else if (expression != __hoverExpression)
            {
                __hoverExpression = expression;
                string asked = expression;
                ToolTipText = null;
                DebugHover(expression, (string value) =>
                {
                    if (asked == __hoverExpression)
                    {
                        ToolTipText = value;
                        if (value != null && Window != null)
                            Window.RestartToolTip(this);
                    }
                });
            }

            return;
        }

        __hoverExpression = "";

        if (__marks.Count == 0 && Semantic == null)
        {
            if (ToolTipText != null)
                ToolTipText = null;

            return;
        }

        int offset = OffsetAt(e.X, e.Y);
        int line = Buffer.LineOfOffset(offset);
        int column = offset - Buffer.LineStart(line);
        Diagnostic? d = DiagnosticAt(line, column);
        if (d != null)
        {
            ToolTipText = (d.Code.Length > 0 ? d.Code + ": " : "") + d.Message;
            return;
        }

        SemanticUse? u = UseAt(line, column);
        ToolTipText = u == null ? null : u.Text;

        if (__hoverLogged < 30 && Semantic != null && (u != null || __lastHoverLine != line))
        {
            __hoverLogged++;
            __lastHoverLine = line;
            IdeLog.Write("hover: " + SemanticPath + " " + (line + 1) + ":" + (column + 1) + " -> " + (u == null ? "nothing (map has " + Semantic.Uses.Count + " uses)" : u.Text));
        }
    }

    // What the compiler said about the name at the place (the line and the column are 0 based), or null: also when the text there is not that name any more.
    public SemanticUse? UseAt(int line, int column)
    {
        if (Semantic == null || line < 0 || line >= Buffer.LineCount)
            return null;

        SemanticUse? u = Semantic.UseAt(SemanticPath, line + 1, column + 1);
        if (u == null)
            return null;

        string text = Buffer.GetLine(line);
        int start = u.Column - 1;
        if (start < 0 || start + u.Name.Length > text.Length || text.Substring(start, u.Name.Length) != u.Name)
            return null;

        // A name of a type can be written with a prefix: it is the length of the place that counts.
        return u;
    }

    // The name at the caret, as the compiler told it.
    public SemanticUse? UseAtCaret()
    {
        int line = Buffer.LineOfOffset(CaretPosition);
        return UseAt(line, CaretPosition - Buffer.LineStart(line));
    }

    private void DrawMarks(Graphics g, int line, string text, int x, int y, int lineHeight)
    {
        for (int i = 0; i < __marks.Count; i++)
        {
            Diagnostic d = __marks[i];
            if (d.Line - 1 != line)
                continue;

            int c0 = MarkStart(d, line);
            int c1 = MarkEnd(d, line);
            if (c0 < 0 || c0 >= text.Length + 1 || c1 <= c0)
                continue;

            int x1 = x + ColumnX(text, c0), x2 = x + ColumnX(text, Math.Min(c1, text.Length));
            if (x2 <= x1)
                x2 = x1 + TextFont.SpaceWidth;

            Pen pen = new Pen(d.Severity == Severity.Error ? Color.FromArgb(229, 20, 0) : Color.FromArgb(191, 135, 0), 1);
            int step = Math.Max(2, Theme.Px(2));
            int baseY = y + lineHeight - step - 1;
            int up = 0;
            for (int px = x1; px < x2; px += step)
            {
                int nx = Math.Min(px + step, x2);
                g.DrawLine(pen, px, baseY + (up == 0 ? step : 0), nx, baseY + (up == 0 ? 0 : step));
                up = 1 - up;
            }
        }
    }

    ////////// ////////// ////////// ////////// //////////
    // Matching brackets

    // The offsets of the brackets that go together at the caret ((, [, { and their ends; the one before the caret is the first to be tried), or -1 and -1.
    public int MatchedBracket => __bracketB;
    public int BracketAtCaret => __bracketA;

    private static int OpenIndex(char c) => "([{".IndexOf(c);
    private static int CloseIndex(char c) => ")]}".IndexOf(c);

    // The scan goes this far from the caret (characters).
    public static int MaxBracketScan = 20000;

    private void UpdateBracketMatch()
    {
        __bracketA = -1;
        __bracketB = -1;

        int caret = CaretPosition;
        int at = -1;
        if (caret > 0 && (OpenIndex(Buffer[caret - 1]) >= 0 || CloseIndex(Buffer[caret - 1]) >= 0))
            at = caret - 1;
        else if (caret < Buffer.Length && (OpenIndex(Buffer[caret]) >= 0 || CloseIndex(Buffer[caret]) >= 0))
            at = caret;

        if (at < 0 || !IsCodeAt(at))
        {
            Invalidate();
            return;
        }

        char c = Buffer[at];
        int open = OpenIndex(c);
        int step = open >= 0 ? 1 : -1;
        int kind = open >= 0 ? open : CloseIndex(c);
        char same = step > 0 ? c : "([{"[kind];
        char other = step > 0 ? ")]}"[kind] : c;
        int depth = 0;
        int limit = 0;

        for (int i = at; i >= 0 && i < Buffer.Length && limit < MaxBracketScan; i += step, limit++)
        {
            char x = Buffer[i];
            if (x != same && x != other)
                continue;

            if (!IsCodeAt(i))
                continue;

            depth += x == same ? 1 : -1;
            if (depth == 0)
            {
                __bracketA = at;
                __bracketB = i;
                break;
            }
        }

        Invalidate();
    }

    // false when the character is in a string or a comment.
    private bool IsCodeAt(int offset)
    {
        int line = Buffer.LineOfOffset(offset);
        int column = offset - Buffer.LineStart(line);
        List<Token> tokens = TokensOfLine(line);
        for (int i = 0; i < tokens.Count; i++)
        {
            Token t = tokens[i];
            if (column >= t.Start && column < t.End)
                return t.Kind != TokenKind.String && t.Kind != TokenKind.Comment;
        }

        return true;
    }

    // true when what is typed at the caret is in a string or a comment: nothing is offered there. The caret at the end of a string or a comment that is not closed (the
    // one that is being typed, a comment up to the end of the line) is in it, after the closing quote or "*/" it is not.
    public bool IsInStringOrComment(int caret)
    {
        int line = Buffer.LineOfOffset(caret);
        int column = caret - Buffer.LineStart(line);
        string text = Buffer.GetLine(line);
        List<Token> tokens = TokensOfLine(line);
        for (int i = 0; i < tokens.Count; i++)
        {
            Token t = tokens[i];
            if (t.Kind != TokenKind.String && t.Kind != TokenKind.Comment)
                continue;

            if (column > t.Start && column < t.End)
                return true;

            if (column != t.End || t.End != text.Length)
                continue;

            // The token goes up to the end of the line and the caret is there: it is in it when it goes on or is not closed.
            if (StateAt(line + 1) != Lexer.StateNormal)
                return true;

            string word = text.Substring(t.Start, t.End - t.Start);
            if (t.Kind == TokenKind.Comment)
            {
                string close = __language.BlockCommentClose;
                bool closed = close != null && close.Length > 0 && word.Length >= close.Length + 1 && word.EndsWith(close) && __language.BlockCommentOpen != null
                    && word.StartsWith(__language.BlockCommentOpen);
                if (!closed)
                    return true;
            }
            else
            {
                // The quote is the first one (a prefix such as @ or $ may come before it).
                int open = 0;
                while (open < word.Length && word[open] != '"' && word[open] != '\'' && word[open] != '`')
                    open++;

                char q = open < word.Length ? word[open] : '\0';
                bool closed = q != '\0' && word.Length >= open + 2 && word[word.Length - 1] == q;
                if (closed)
                {
                    // A quote that is escaped does not close it.
                    int slashes = 0;
                    for (int k = word.Length - 2; k > 0 && word[k] == '\\'; k--)
                        slashes++;

                    closed = slashes % 2 == 0;
                }

                if (!closed)
                    return true;
            }
        }

        return false;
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
            return digits * TextFont.SpaceWidth + 2 * Theme.Px(6) + DebugMarginWidth;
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

        if (__breakpointMarks.Count > 0)
        {
            string t = Buffer.GetLine(line);
            Color fill = IsDarkScheme ? Color.FromArgb(110, 36, 36) : Color.FromArgb(255, 205, 205);
            for (int i = 0; i < __breakpointMarks.Count; i++)
            {
                DebugMark m = __breakpointMarks[i];
                int a, b;
                if (!m.Hollow && RangeOnLine(t, line, m.Line, m.Column, m.EndLine, m.EndColumn, out a, out b))
                    g.FillRectangle(fill, x + ColumnX(t, a), y, ColumnX(t, b) - ColumnX(t, a), lineHeight);
            }
        }

        if (line >= __executionLine && line <= __execEndLine && __executionLine >= 0)
        {
            Rectangle area = TextArea;
            string t = Buffer.GetLine(line);
            int a, b;
            if (__execColumn == 0)
                g.FillRectangle(Color.FromArgb(90, 255, 220, 0), area.X, y, area.Width, lineHeight);
            else if (RangeOnLine(t, line, __executionLine, __execColumn, __execEndLine, __execEndColumn, out a, out b))
                g.FillRectangle(Color.FromArgb(255, 238, 98), x + ColumnX(t, a), y, ColumnX(t, b) - ColumnX(t, a), lineHeight);
        }

        // The two brackets that go together.
        if (__bracketB >= 0)
        {
            string text = Buffer.GetLine(line);
            int start = Buffer.LineStart(line);
            DrawBracketBox(g, __bracketA, line, text, start, x, y, lineHeight);
            DrawBracketBox(g, __bracketB, line, text, start, x, y, lineHeight);
        }
    }

    private void DrawBracketBox(Graphics g, int offset, int line, string text, int lineStart, int x, int y, int lineHeight)
    {
        if (offset < lineStart || offset >= lineStart + text.Length)
            return;

        int column = offset - lineStart;
        int x1 = x + ColumnX(text, column), x2 = x + ColumnX(text, column + 1);
        g.DrawRectangle(new Pen(__scheme.Caret, Math.Max(1, Theme.Px(1))), x1, y, x2 - x1, lineHeight - 1);
    }

    protected override void DrawTextLine(Graphics g, int line, string text, Color color, int x, int y)
    {
        Color plain = Enabled ? __scheme.Foreground : color;

        // The text that is shown can have a composition of an input method: the tokens are of the line of the buffer then; cut at the end of the text.
        List<Token> tokens = TokensOfLine(line);
        List<SemanticUse>? types = Semantic != null ? Semantic.TypeUsesOfLine(SemanticPath, line + 1) : null;
        int covered = 0;
        for (int i = 0; i < tokens.Count; i++)
        {
            Token t = tokens[i];
            if (t.Start >= text.Length)
                break;

            int len = Math.Min(t.Length, text.Length - t.Start);
            TokenKind kind = t.Kind;

            // A name that the compiler says is a type (List, Console) is painted as one, where the text is still what it said.
            if (kind == TokenKind.Identifier && types != null && IsTypeUse(types, text, t.Start, len))
                kind = TokenKind.TypeName;

            // Where the compiler has told the keywords of the file, they and only they are keywords (a word like where or get is a name where the grammar takes it so).
            if (__keywordsKnown && !__language.TrustLexer && (kind == TokenKind.Keyword || kind == TokenKind.Identifier) && len > 0 && char.IsLetter(text[t.Start]))
                kind = IsKeywordHere(text, t.Start, len, Buffer.LineStart(line) + t.Start) ? TokenKind.Keyword
                       : (t.Kind == TokenKind.TypeName || IsTypeHere(text, t.Start, len, Buffer.LineStart(line) + t.Start)) ? TokenKind.TypeName : TokenKind.Identifier;

            // A word that the compiler says a language that the file does not say yet reads as a keyword: the color of a keyword, dimmer.
            Color wordColor = Enabled ? __scheme.ForToken(kind) : color;
            string? pendingWord;
            if (Enabled && __pending.Count > 0 && len > 0 && kind != TokenKind.Keyword && __pending.TryGetValue(Buffer.LineStart(line) + t.Start, out pendingWord)
                && pendingWord.Length == len && pendingWord == text.Substring(t.Start, len))
                wordColor = __scheme.PendingKeyword;

            if (t.Kind != TokenKind.Text || !IsBlank(text, t.Start, len))
                DrawStatementRun(g, line, text, t.Start, len, wordColor, x, y);

            covered = t.Start + len;
        }

        if (covered < text.Length)
            DrawStatementRun(g, line, text, covered, text.Length - covered, plain, x, y);

        if (__marks.Count > 0)
            DrawMarks(g, line, text, x, y, LineHeight);

        if (line == __executionLine && __executionHint.Length > 0)
        {
            Color hint = IsDarkScheme ? Color.FromArgb(150, 150, 150) : Color.FromArgb(120, 120, 120);
            g.DrawString(__executionHint, TextFont, hint, x + ColumnX(text, text.Length) + Theme.Px(28), y);
        }
    }

    // A run of text: the part that is in the statement of execution (yellow) is dark, split at the edges of the range.
    private void DrawStatementRun(Graphics g, int line, string text, int start, int length, Color color, int x, int y)
    {
        int a, b;
        if (__executionLine < 0 || __execColumn == 0 || !RangeOnLine(text, line, __executionLine, __execColumn, __execEndLine, __execEndColumn, out a, out b)
            || b <= start || a >= start + length)
        {
            DrawRun(g, text, start, length, color, x, y);
            return;
        }

        int s1 = Math.Max(a, start), s2 = Math.Min(b, start + length);
        if (s1 > start)
            DrawRun(g, text, start, s1 - start, color, x, y);

        DrawRun(g, text, s1, s2 - s1, Color.FromArgb(30, 30, 30), x, y);
        if (s2 < start + length)
            DrawRun(g, text, s2, start + length - s2, color, x, y);
    }

    private static bool IsTypeUse(List<SemanticUse> types, string text, int start, int length)
    {
        for (int i = 0; i < types.Count; i++)
        {
            SemanticUse u = types[i];
            if (u.Column - 1 == start && u.Name.Length == length && text.Substring(start, length) == u.Name)
                return true;
        }

        return false;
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

        // The breakpoints, and the line that the debugger is at.
        int dot = Math.Min(Theme.Px(12), Math.Max(Theme.Px(10), lineHeight - Theme.Px(5)));
        for (int i = 0; i < __breakpointMarks.Count; i++)
        {
            DebugMark m = __breakpointMarks[i];
            // A breakpoint shows at the line that it is bound to (the statement can be below the line that was clicked).
            int line = m.Line;
            if (line < first || line > last)
                continue;

            int cx = left + Theme.Px(3), cy = top + line * lineHeight + (lineHeight - dot) / 2;
            if (m.Hollow)
                g.DrawEllipse(new Pen(Color.FromArgb(205, 49, 49), Math.Max(1, Theme.Px(1))), cx + 1, cy + 1, dot - 2, dot - 2);
            else
                g.FillEllipse(Color.FromArgb(205, 49, 49), cx, cy, dot, dot);
        }

        // The pale dot under the mouse, where there is no breakpoint yet.
        if (__marginHover >= first && __marginHover <= last)
        {
            bool has = false;
            for (int i = 0; i < __breakpointMarks.Count; i++)
                if (__breakpointMarks[i].Line == __marginHover || (__breakpointMarks[i].Column == 0 && __breakpointMarks[i].Line == __marginHover))
                    has = true;

            if (!has)
                g.FillEllipse(Color.FromArgb(110, 205, 49, 49), left + Theme.Px(3), top + __marginHover * lineHeight + (lineHeight - dot) / 2, dot, dot);
        }

        if (__executionLine >= first && __executionLine <= last)
        {
            // An arrow with a shaft: a polygon pointing right.
            int y = top + __executionLine * lineHeight + lineHeight / 2;
            float x0 = left + Theme.Px(2), x1 = left + Theme.Px(8), x2 = left + Theme.Px(13);
            float sh = Theme.Px(3), hh = Math.Max(Theme.Px(6), lineHeight / 2 - Theme.Px(2));
            GraphicsPath arrow = new GraphicsPath();
            arrow.MoveTo(x0, y - sh);
            arrow.LineTo(x1, y - sh);
            arrow.LineTo(x1, y - hh);
            arrow.LineTo(x2, y);
            arrow.LineTo(x1, y + hh);
            arrow.LineTo(x1, y + sh);
            arrow.LineTo(x0, y + sh);
            arrow.Close();
            g.FillPath(Color.FromArgb(255, 238, 98), arrow);
            g.DrawPath(new Pen(Color.FromArgb(120, 100, 0), 1), arrow);
        }

        // The bulb: there is a fix for the mistake at the caret.
        if (!ReadOnly && Semantic != null && current >= 0 && QuickFixAt(CaretPosition) != null)
        {
            int size = Math.Max(Theme.Px(8), lineHeight - Theme.Px(8));
            g.FillEllipse(Color.FromArgb(255, 200, 0), left + DebugMarginWidth + Theme.Px(2), top + current * lineHeight + (lineHeight - size) / 2, size, size);
        }

        g.Restore();
    }

    ////////// ////////// ////////// ////////// //////////
    // Keys

    public override void OnKeyDown(KeyEvent e)
    {
        // The help of a call: Esc closes it, Up and Down choose among the overloads (when no list is open).
        if (!__popup.IsOpen && __sigPopup.IsOpen)
        {
            if (e.Key == Key.Escape)
            {
                CloseSignature();
                e.Handled = true;
                return;
            }

            if ((e.Key == Key.Up || e.Key == Key.Down) && !e.Control && __sigOverloads != null && __sigOverloads.Count > 1)
            {
                int n = __sigOverloads.Count;
                __sigIndex = (__sigIndex + (e.Key == Key.Down ? 1 : n - 1)) % n;
                ShowSignature();
                e.Handled = true;
                return;
            }
        }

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

        // Ctrl+. and Alt+Enter (Visual Studio's quick actions): the ways to fix the mistake that is at the caret.
        if (((e.Key == Key.Period && e.Control) || (e.Key == Key.Enter && (e.Modifiers & Modifiers.Alt) != 0 && !e.Control)) && !ReadOnly)
        {
            ShowQuickFixes();
            e.Handled = true;
            return;
        }

        // Ctrl+Space, and Alt+Right (Visual Studio's "complete word") for the machines where an input method keeps Ctrl+Space for itself.
        if (((e.Key == Key.Space && e.Control) || (e.Key == Key.Right && (e.Modifiers & Modifiers.Alt) != 0 && !e.Control)) && !ReadOnly)
        {
            IdeLog.Write("completion: asked by the keyboard at " + CaretPosition);
            if (!IsInStringOrComment(CaretPosition))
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

        if (__sigName >= 0)
            UpdateSignature();
    }

    public override void OnTextInput(string text)
    {
        // The list of the fixes is not a list of words: what is typed closes it.
        if (__quickFix != null)
            CloseCompletion();

        base.OnTextInput(text);

        if (ReadOnly)
            return;

        // The language may have something to do with what was typed (a "}" goes to the indent of its "{").
        if (text.Length == 1 && !IsInStringOrComment(CaretPosition - 1))
        {
            EditRequest typed = MakeRequest(CaretPosition);
            typed.Argument = text;
            ApplyEdits(__language.Edit(EditKind.CharTyped, typed));
        }

        // The help of the params: it opens with the sign that opens the args of a call, and follows the caret.
        if (text == __language.SignatureOpen && __language.SignatureOpen.Length > 0 && !IsInStringOrComment(CaretPosition - 1))
            StartSignature();
        else if (__sigName >= 0)
            UpdateSignature();

        // A sign after a word: the word is done, and the list that was offered for it says what it is.
        if (text.Length == 1 && !IsWordChar(text[0]) && CaretPosition >= 2 && !IsInStringOrComment(CaretPosition - 1))
            NoteWordBefore(CaretPosition - 1);

        // Nothing is offered in a string or a comment (a list that is open when the string starts closes).
        if (IsInStringOrComment(CaretPosition))
            CloseCompletion();
        else if (__popup.IsOpen)
            RefreshCompletion();
        else if (__autoComplete && IsAtLanguageSite() && (text == "%" || text == "`" || text == " " || text == "=" || text == "."))
        {
            // "<%", two backticks, `using language `: the languages that the file can name.
            OpenCompletion(false);
        }
        else if (__autoComplete && text == "." && (MemberQuery != null || MemberRequest != null))
        {
            IdeLog.Write("members: '.' typed at " + CaretPosition);
            ShowCompletion();
        }
        else if (__autoComplete && ContextRequest != null && text.Length == 1 && ContextTriggers.IndexOf(text[0]) >= 0)
        {
            ScheduleContext();
        }
        else if (__autoComplete && text.Length == 1 && __language.IsIdentifierPart(text[0]))
        {
            CompletionResult r = CompletionProvider.Complete(__language, Text, CaretPosition);
            // The first letter of a word already offers (the compiler is asked then, and its list replaces this one when it comes).
            if (r.Length >= 1)
            {
                if (r.Length == 1 && ContextRequest != null)
                    RequestContext();

                OpenCompletion(false);
            }
        }
    }

    // The compiler is asked a moment after the last trigger (a word that goes on being typed asks once).
    private void ScheduleContext()
    {
        if (__contextTimer != 0)
            Application.StopTimer(__contextTimer);

        __contextTimer = Application.StartTimer(ContextDelay, false, OnContextTimer);
    }

    private void OnContextTimer()
    {
        __contextTimer = 0;
        RequestContext();
    }

    private void RequestContext()
    {
        if (ContextRequest == null || Window == null)
            return;

        int start = CompletionProvider.WordStart(__language, Text, CaretPosition);
        if (__contextPending == start)
            return;

        __contextPending = start;
        IdeLog.Write("context: asked for offset " + start);
        ContextRequest(this, start);
    }

    // The answer of ContextRequest: what can be written where the word starts at `start`. The list is opened when the caret is still in that word.
    public void ProvideContext(CompletionContext? context, int start)
    {
        if (__contextPending == start)
            __contextPending = -1;

        int caret = CaretPosition;
        bool same = start <= caret && CompletionProvider.WordStart(__language, Text, caret) == start;
        IdeLog.Write("context: answer for offset " + start + ": " + (context == null ? "none" : context.Expected.Count + " languages") + (same ? ", shown" : ", the caret has moved: dropped"));
        if (!same || context == null)
            return;

        __context = context;
        OpenCompletion(false);
    }

    public override void OnLostFocus()
    {
        base.OnLostFocus();
        CloseCompletion();
    }

    // Enter: the language says what the new line is (its indent, where a block opens or closes).
    private void InsertNewLine()
    {
        ApplyEdits(__language.Edit(EditKind.NewLine, MakeRequest(SelectionStart)));
    }

    ////////// ////////// ////////// ////////// //////////
    // Completion

    public bool IsCompletionOpen => __popup.IsOpen;

    // The members that can follow a point: when the word that is completed is after a point and the IDE can ask the compiler. Null: it is not that case.
    private CompletionResult? CompleteMembers(bool fresh)
    {
        if (MemberQuery == null && MemberRequest == null)
            return null;

        int caret = CaretPosition;
        int start = CompletionProvider.WordStart(__language, Text, caret);
        if (start == 0 || Buffer[start - 1] != '.' || (start > 1 && Buffer[start - 2] == '.'))
            return null;

        CompletionResult r = new CompletionResult();
        if ((fresh || __membersDot != start - 1 || __members == null) && MemberRequest != null)
        {
            // Asked: the list is opened when the answer comes (a second ask for the same point waits for the first).
            if (__membersPending != start)
            {
                __membersPending = start;
                IdeLog.Write("members: asked for the point before offset " + start);
                MemberRequest(this, start);
            }

            r.Start = start;
            r.Length = caret - start;
            return r;
        }

        if (fresh || __membersDot != start - 1 || __members == null)
        {
            __members = MemberQuery(this, start);
            __membersDot = start - 1;
        }

        r.Start = start;
        r.Length = caret - start;
        if (__members == null)
            return r;

        string prefix = Buffer.GetText(start, caret - start).ToLower();
        MemberDetail.AddItems(__members, prefix, CompletionProvider.MaxItems, r.Items, __language);
        return r;
    }

    // The answer of MemberRequest: `start` is where the word after the point starts. The list is shown when the caret is still in that word.
    public void ProvideMembers(MemberList? list, int start)
    {
        // The answer to the help of a call.
        if (__sigPending == start)
        {
            __sigPending = -1;
            if (list != null && __sigName == start)
            {
                __members = list;
                __membersDot = start - 1;
            }

            ApplySignature(list);
            if (__membersPending == start)
                __membersPending = -1;

            return;
        }

        if (__membersPending == start)
            __membersPending = -1;

        int count = list == null ? -1 : list.Items.Count;
        int caret = CaretPosition;
        bool same = start <= caret && CompletionProvider.WordStart(__language, Text, caret) == start && start > 0 && Buffer[start - 1] == '.';
        IdeLog.Write("members: answer for offset " + start + ": " + count + " items, caret " + caret + (same ? ", shown" : ", the caret has moved: dropped"));
        if (!same)
            return;

        __members = list != null ? list : new MemberList();
        __membersDot = start - 1;
        OpenCompletion(false);
    }

    // The places where a language is named: "<%x" (a block, that ends with "%>"), "``x" (an expression of a language) and `using language x` (the languages of the file).
    private const int SiteBlock = (int)LanguageSite.Block;
    private const int SiteFlag = (int)LanguageSite.Flag;
    private const int SiteUsing = (int)LanguageSite.Using;
    private const int SiteNamespace = (int)LanguageSite.Namespace;        // `using x`: language, static and the namespaces
    private const int SiteNamespaceOnly = (int)LanguageSite.NamespaceOnly;    // `using static x`, `using a = x`: the namespaces

    // Where the language is named at the caret: the site, and where the name starts (the name is the text up to the caret). 0: it is not a place of a language.
    private int LanguageSiteAt(int caret, out int start)
    {
        return (int)__language.FindSite(MakeRequest(caret), out start);
    }

    private bool IsAtLanguageSite()
    {
        int start;
        return Semantic != null && LanguageSiteAt(CaretPosition, out start) != 0;
    }

    // The languages that the file can name, where one is named. Null: it is not such a place, or the compiler has not told the languages of the file yet.
    private CompletionResult? CompleteLanguages()
    {
        int caret = CaretPosition;
        int start;
        int site = LanguageSiteAt(caret, out start);
        if (site == 0 || Semantic == null)
            return null;

        bool namespaces = site == SiteNamespace || site == SiteNamespaceOnly;
        FileLanguages? languages = Semantic.LanguagesOf(SemanticPath);
        if (languages == null && !namespaces)
            return null;

        List<LanguageName> names;
        if (namespaces)
        {
            List<LanguageName>? known = Semantic.NamespacesOf(SemanticPath);
            names = known != null ? known : new List<LanguageName>();
        }
        else
        {
            names = site == SiteUsing ? languages!.UsingNames() : languages!.BlockNames(Text);
        }

        string typed = Text.Substring(start, caret - start);
        string prefix = typed.ToLower();

        CompletionResult r = new CompletionResult();
        r.Start = start;
        r.Length = caret - start;

        // After a point (`using language System.`): what is in the namespace, one part of the name at a time.
        int dot = typed.LastIndexOf('.');
        if (dot >= 0 || namespaces)
        {
            string ns = prefix.Substring(0, dot + 1);
            string partial = prefix.Substring(dot + 1);
            r.Start = start + dot + 1;
            r.Length = typed.Length - dot - 1;

            HashSet<string> seen = new HashSet<string>();

            // `using |`: the words of the statement come first.
            if (site == SiteNamespace && dot < 0)
            {
                string[] words = new string[] { "language", "static" };
                for (int i = 0; i < words.Length; i++)
                {
                    if (!words[i].StartsWith(partial))
                        continue;

                    CompletionItem word = new CompletionItem(words[i], CompletionKind.Keyword);
                    word.Insert = words[i] + " ";
                    word.Continues = true;
                    r.Items.Add(word);
                }
            }

            for (int i = 0; i < names.Count; i++)
            {
                LanguageName n = names[i];
                string lower = n.Text.ToLower();
                if (n.Kind == LanguageName.Package || !lower.StartsWith(ns) || !lower.Substring(ns.Length).StartsWith(partial))
                    continue;

                string remainder = n.Text.Substring(ns.Length);
                int next = remainder.IndexOf('.');
                string part = next < 0 ? remainder : remainder.Substring(0, next);
                if (!seen.Add(part + (next < 0 || namespaces ? "" : ".")))
                    continue;

                CompletionItem item = new CompletionItem(part, namespaces || next >= 0 ? CompletionKind.Namespace : CompletionKind.TypeName);
                if (namespaces)
                {
                    // Every part is a namespace that can end the statement: the point goes on by itself.
                }
                else if (next >= 0)
                {
                    item.Insert = part + ".";
                    item.Continues = true;
                }
                else if (site == SiteFlag)
                {
                    item.Insert = part + " ";
                }

                r.Items.Add(item);
            }

            return r;
        }

        // After a block's name the end is written, when it is not there: <%lq | %> (the caret is where the code goes).
        string rest = Text.Substring(caret);
        int lineEnd = rest.IndexOf('\n');
        string tail = (lineEnd < 0 ? rest : rest.Substring(0, lineEnd)).TrimStart();
        bool closed = tail.StartsWith("%>");

        for (int i = 0; i < names.Count; i++)
        {
            LanguageName n = names[i];
            if (!n.Text.ToLower().StartsWith(prefix))
                continue;

            CompletionKind kind = n.Kind == LanguageName.Alias ? CompletionKind.Keyword : n.Kind == LanguageName.Full ? CompletionKind.Word : CompletionKind.TypeName;
            CompletionItem item = new CompletionItem(n.Text, kind);
            if (site == SiteBlock && n.Kind != LanguageName.Package)
            {
                bool spaceFollows = caret < Text.Length && Text[caret] == ' ';
                item.Insert = closed ? (spaceFollows ? n.Text : n.Text + " ") : n.Text + "  %>";
                item.CaretOffset = n.Text.Length + 1;
            }
            else if (site == SiteFlag)
            {
                item.Insert = n.Text + " ";
            }

            r.Items.Add(item);
        }

        return r;
    }

    private CompletionResult CompleteNow(bool fresh)
    {
        CompletionResult? r = CompleteLanguages();
        if (r == null)
            r = CompleteMembers(fresh);

        if (r == null && __context != null && __context.Start == CompletionProvider.WordStart(__language, Text, CaretPosition))
            r = ContextCompletion.Build(__language, Text, CaretPosition, __context);

        __lastMembers = r != null;
        return r != null ? r : CompletionProvider.Complete(__language, Text, CaretPosition);
    }

    public void ShowCompletion()
    {
        // The list that the user asks for is the lexical one at once, and the one of the grammar when the compiler answers.
        int wordStart = CompletionProvider.WordStart(__language, Text, CaretPosition);
        int languageStart;
        bool afterBlockStart = LanguageSiteAt(CaretPosition, out languageStart) != 0;
        if (ContextRequest != null && (__context == null || __context.Start != wordStart) && !(wordStart > 0 && Buffer[wordStart - 1] == '.') && !afterBlockStart)
            RequestContext();

        OpenCompletion(true);
    }

    private void OpenCompletion(bool fresh)
    {
        if (Window == null)
            return;

        CompletionResult r = CompleteNow(fresh);
        if (r.Items.Count == 0)
        {
            CloseCompletion();
            return;
        }

        ShowPopup(r);
    }

    // The list is shown under the caret, as big as its words need (up to 8 rows).
    private void ShowPopup(CompletionResult r)
    {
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
        ShowDetail();
    }

    ////////// ////////// ////////// ////////// //////////
    // The help of a call: `Console.Write(` shows the overloads, with the param that the caret is at (the language says what a call is and how its params are written)

    // What the help shows now (null: nothing).
    public MemberDetail? CurrentSignature => __sigPopup.IsOpen ? __sigDetail : null;

    private void StartSignature()
    {
        int ns, ne, arg;
        if (Window == null || !__language.FindCall(Text, CaretPosition, out ns, out ne, out arg) || ns == 0 || Buffer[ns - 1] != '.')
            return;

        __sigName = ns;
        __sigNameText = Text.Substring(ns, ne - ns);
        __sigArg = arg;
        __sigOverloads = null;

        if (__members != null && __membersDot == ns - 1)
        {
            ApplySignature(__members);
        }
        else if (MemberRequest != null)
        {
            __sigPending = ns;
            MemberRequest(this, ns);
        }
        else if (MemberQuery != null)
        {
            ApplySignature(MemberQuery(this, ns));
        }
    }

    // The members of the object of the call are known: the overloads of the name are the help.
    private void ApplySignature(MemberList? list)
    {
        if (__sigName < 0)
            return;

        List<MemberItem> overloads = new List<MemberItem>();
        for (int i = 0; list != null && i < list.Items.Count; i++)
            if (list.Items[i].Name == __sigNameText && list.Items[i].Kind == "method")
                overloads.Add(list.Items[i]);

        if (overloads.Count == 0)
        {
            CloseSignature();
            return;
        }

        __sigOverloads = overloads;
        __sigIndex = MemberDetail.BestOverload(overloads, __sigArg);
        ShowSignature();
    }

    // The caret or the text changed: the call is the same one (the arg changes) or the help closes.
    private void UpdateSignature()
    {
        if (__sigName < 0)
            return;

        int ns, ne, arg;
        if (!__language.FindCall(Text, CaretPosition, out ns, out ne, out arg) || ns != __sigName)
        {
            CloseSignature();
            return;
        }

        if (arg != __sigArg)
        {
            __sigArg = arg;
            if (__sigOverloads != null && __sigArg >= __sigOverloads[__sigIndex].Parameters.Count && !MemberDetail.HasParamsAt(__sigOverloads[__sigIndex], __sigArg))
                __sigIndex = MemberDetail.BestOverload(__sigOverloads, __sigArg);
        }

        ShowSignature();
    }

    private void ShowSignature()
    {
        if (__sigOverloads == null || Window == null)
            return;

        MemberDetail d = MemberDetail.ForCall(__sigOverloads, __sigIndex, __sigArg, __language);
        __sigDetail = d;
        Theme t = Theme;
        Font f = TextFont;
        Size size = __sigPopup.Prepare(d, f, Math.Min(t.Px(420), Math.Max(t.Px(200), Window.Width / 3)));
        Rectangle a = AbsoluteBounds;
        Point p = CaretPoint;
        int y = a.Y + p.Y - size.Height - t.Px(2);
        if (y < 0)
            y = a.Y + p.Y + f.Height + t.Px(2);

        __sigPopup.Show(Window, a.X + p.X, y, size.Width, size.Height);
    }

    public void CloseSignature()
    {
        __sigName = -1;
        __sigPending = -1;
        __sigOverloads = null;
        if (__sigPopup.IsOpen)
            __sigPopup.Close();
    }

    // What is shown beside the list now (null: nothing).
    public MemberDetail? CurrentDetail => __detail.IsOpen ? __shownDetail : null;
    private MemberDetail? __shownDetail;

    // The detail of the chosen item beside the list (on its right, on its left when the window has no room).
    private void ShowDetail()
    {
        CompletionResult? r = __completion;
        int index = __list.SelectedIndex;
        MemberDetail? d = r != null && __quickFix == null && index >= 0 && index < r.Items.Count ? r.Items[index].Detail as MemberDetail : null;
        if (d == null || Window == null || !__popup.IsOpen)
        {
            if (__detail.IsOpen)
                __detail.Close();

            return;
        }

        __shownDetail = d;
        Theme t = Theme;
        Size size = __detail.Prepare(d, TextFont, Math.Min(t.Px(420), Math.Max(t.Px(200), Window.Width / 3)));
        int x = __popup.X + __popup.Width + t.Px(2);
        if (x + size.Width > Window.Width)
            x = Math.Max(0, __popup.X - size.Width - t.Px(2));

        __detail.Show(Window, x, __popup.Y, size.Width, size.Height);
    }

    private void FillList(CompletionResult r)
    {
        __list.Clear();
        for (int i = 0; i < r.Items.Count; i++)
            __list.Add(r.Items[i].Text, KindIcon(r.Items[i].Kind));
    }

    private static IconKind KindIcon(CompletionKind kind)
    {
        switch (kind)
        {
            case CompletionKind.Keyword: return IconKind.Keyword;
            case CompletionKind.TypeName: return IconKind.Class;
            case CompletionKind.Member: return IconKind.Method;
            case CompletionKind.Namespace: return IconKind.Namespace;
            default: return IconKind.Variable;
        }
    }

    // The word changed while the list is open: the list of the new word, or it closes.
    private void RefreshCompletion()
    {
        // (The list of the fixes is not of words: it stays as it is, or it closes.)
        if (__quickFix != null)
        {
            CloseCompletion();
            return;
        }

        CompletionResult r = CompleteNow(false);
        if (r.Items.Count == 0 || (r.Length == 0 && !__lastMembers))
        {
            CloseCompletion();
            return;
        }

        // (The words changed with the place, not only with the prefix: the list may be bigger than the one that was shown.)
        ShowPopup(r);
    }

    public void CloseCompletion()
    {
        if (__popup.IsOpen)
            __popup.Close();

        if (__detail.IsOpen)
            __detail.Close();

        __completion = null;
        __quickFix = null;
    }

    // The chosen item takes the place of the word that is typed.
    public void AcceptCompletion()
    {
        CompletionResult? r = __completion;
        QuickFix? fix = __quickFix;
        int index = __list.SelectedIndex;
        CloseCompletion();
        if (r == null || index < 0 || index >= r.Items.Count)
            return;

        if (fix != null)
        {
            ApplyQuickFix(fix, index);
            return;
        }

        CompletionItem chosen = r.Items[index];
        string text = chosen.Insert != null ? chosen.Insert : chosen.Text;
        Buffer.Replace(r.Start, r.Length, text);
        CaretPosition = r.Start + (chosen.CaretOffset >= 0 ? chosen.CaretOffset : text.Length);

        // A type of a namespace that the file does not use: its using is written with it (Visual Studio does the same).
        if (chosen.UsingNamespace != null && chosen.UsingNamespace.Length > 0)
            AddUsing(chosen.UsingNamespace);

        if (chosen.Continues)
            OpenCompletion(false);
    }

    ////////// ////////// ////////// ////////// //////////
    // Quick fixes: what the compiler says the code needs (`using language lq;`), as Visual Studio's quick actions

    // The fix of the mistake at the offset: the one that has the offset in its word, or else one on its line (null: none).
    public QuickFix? QuickFixAt(int offset)
    {
        FileFixes? fixes = Semantic != null ? Semantic.FixesOf(SemanticPath) : null;
        if (fixes == null)
            return null;

        int line = Buffer.LineOfOffset(offset);
        QuickFix? onLine = null;
        for (int i = 0; i < fixes.Items.Count; i++)
        {
            QuickFix f = fixes.Items[i];
            if (f.Line - 1 != line)
                continue;

            int start = Buffer.LineStart(line) + f.Column - 1;
            if (offset >= start && offset <= start + f.Length)
                return f;

            if (onLine == null)
                onLine = f;
        }

        return onLine;
    }

    // Whether there is a fix where the caret is (the bulb is painted).
    public bool HasQuickFix => !ReadOnly && QuickFixAt(CaretPosition) != null;

    // The ways to fix the mistake at the caret are listed under it.
    public void ShowQuickFixes()
    {
        QuickFix? fix = QuickFixAt(CaretPosition);
        if (fix == null || Window == null)
            return;

        CompletionResult r = new CompletionResult();
        r.Start = CaretPosition;
        r.Length = 0;
        for (int i = 0; i < fix.Titles.Count; i++)
            r.Items.Add(new CompletionItem("Add " + fix.Titles[i], CompletionKind.Keyword));

        ShowPopup(r);
        __quickFix = fix;
    }

    // The code is written before the line that the compiler said (after the imports and the usings that the file has).
    public void ApplyQuickFix(QuickFix fix, int option)
    {
        if (option < 0 || option >= fix.Texts.Count)
            return;

        int line = Math.Max(0, Math.Min(fix.InsertLine - 1, Buffer.LineCount));
        string text = fix.Texts[option];
        if (line >= Buffer.LineCount)
        {
            int end = Buffer.Length;
            Buffer.Replace(end, 0, (end > 0 && Buffer.GetText(end - 1, 1) != "\n" ? "\n" : "") + text + "\n");
        }
        else
        {
            Buffer.Replace(Buffer.LineStart(line), 0, text + "\n");
        }
    }

    // The bulb in the margin: a click on it shows the fixes of the line.
    public override void OnMouseDown(MouseEvent e)
    {
        // The margin of the breakpoints.
        if (e.Button == MouseButton.Left && GutterWidth > 0 && e.X >= TextArea.X - GutterWidth && e.X < TextArea.X - GutterWidth + DebugMarginWidth)
        {
            int clicked = Buffer.LineOfOffset(OffsetAt(TextArea.X, e.Y));
            if (BreakpointToggled != null)
                BreakpointToggled(clicked);

            e.Handled = true;
            return;
        }

        // The line numbers: a click selects the whole line.
        if (e.Button == MouseButton.Left && GutterWidth > 0 && e.X >= TextArea.X - GutterWidth + DebugMarginWidth && e.X < TextArea.X)
        {
            int row = Buffer.LineOfOffset(OffsetAt(TextArea.X, e.Y));
            int first = Buffer.LineStart(row);
            int next = row + 1 < Buffer.LineCount ? Buffer.LineStart(row + 1) : first + Buffer.LineLength(row);
            Select(first, next - first);
            Focus();
            e.Handled = true;
            return;
        }

        if (e.Button == MouseButton.Left && e.X < TextArea.X && !ReadOnly)
        {
            int offset = OffsetAt(e.X, e.Y);
            int line = Buffer.LineOfOffset(offset);
            if (QuickFixAt(Buffer.LineStart(line)) != null)
            {
                CaretPosition = Buffer.LineStart(line) + Math.Max(0, QuickFixAt(Buffer.LineStart(line))!.Column - 1);
                ShowQuickFixes();
                e.Handled = true;
                return;
            }
        }

        base.OnMouseDown(e);
    }

    // Writes the using of a namespace after the imports and the usings at the head of the file (nothing when the file has it); the caret stays where it was in the text.
    public void AddUsing(string ns)
    {
        // The language says what to write and where (its words for an import, its comments); the editor does it and keeps the caret in the text.
        EditRequest request = MakeRequest(CaretPosition);
        request.Argument = ns;
        EditResult result = __language.Edit(EditKind.AddImport, request);
        int caret = CaretPosition;
        for (int i = result.Edits.Count - 1; i >= 0; i--)
        {
            SourceEdit edit = result.Edits[i];
            Buffer.Replace(edit.Offset, edit.Length, edit.Text);
            if (edit.Offset <= caret)
                caret += edit.Text.Length - edit.Length;
        }

        CaretPosition = caret;
    }

    // What the language is asked for an edit at the caret: the text, the selection, the indent, and which offsets are code.
    private EditRequest MakeRequest(int position)
    {
        EditRequest request = new EditRequest(Text, position);
        request.SelectionLength = SelectionLength;
        request.IndentUnit = __useSpaces ? "".PadLeft(__indentSize) : "\t";
        request.IsCode = (int offset) => IsCodeAt(offset);
        return request;
    }

    // Does what the language says: the changes are made (from the last), the caret goes where it says.
    private void ApplyEdits(EditResult result)
    {
        for (int i = result.Edits.Count - 1; i >= 0; i--)
            Buffer.Replace(result.Edits[i].Offset, result.Edits[i].Length, result.Edits[i].Text);

        if (result.Caret >= 0)
            CaretPosition = result.Caret;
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

// A breakpoint of the margin: the range of its statement (lines from 0, columns from 1, the end exclusive; column 0 is the text of the line), hollow when the debugger could not bind it.
public class DebugMark
{
    public int Line, Column, EndLine, EndColumn;
    public bool Hollow;

    public DebugMark(int line, int column, int endLine, int endColumn, bool hollow)
    {
        Line = line;
        Column = column;
        EndLine = endLine;
        EndColumn = endColumn;
        Hollow = hollow;
    }
}

/*
 *  System.Forms.dll
 *
 *  MaskedTextBox: a TextBox whose text has a form that the Mask tells, as a phone number `(000) 000-0000` or a date `00/00/0000`. The places that take a character show the
 *  PromptChar ("_") while they are empty; the other characters of the mask are fixed, the caret jumps over them.
 *
 *  The characters of a mask:   0 a digit (needed)      9 a digit (not needed)     # a digit, a space or a sign (not needed)
 *                              L a letter (needed)     ? a letter (not needed)    A a letter or a digit (needed)     a a letter or a digit (not needed)
 *                              & any character (needed)    C any character (not needed)    \ makes the next character a fixed one.
 *
 *  Text is what is shown (with the fixed characters and the prompts); Value is what the user typed (only the characters of the places). MaskCompleted is true when every place that
 *  is needed has its character.
 */

using System;
using System.Collections;
using System.Drawing;
using System.Forms.Platform;

public class MaskedTextBox : TextBox
{
    private string __mask = "";
    private string __prompt = "_";
    private List<char> __slots = new List<char>();          // one for each character of the display: 0 when empty or fixed
    private List<int> __kinds = new List<int>();            // of each place of the display: 0 fixed, 1 needed place, 2 optional place
    private List<char> __rules = new List<char>();          // the character of the mask that makes the place (or the fixed character)
    private bool __building;

    public event Action MaskCompletedChanged;

    public MaskedTextBox()
    {
        Rebuild();
    }

    [Property("The form of the text: 0 digit, 9 optional digit, L letter, ? optional letter, A letter or digit, & any character; \\ makes the next one fixed.", Category = "Behavior")]
    public string Mask
    {
        get => __mask;
        set
        {
            __mask = value == null ? "" : value;
            Rebuild();
        }
    }

    [Property("The character shown in a place that is empty (the first character of the text).", Category = "Behavior", Default = "_")]
    public string PromptChar
    {
        get => __prompt;
        set
        {
            __prompt = value == null || value.Length == 0 ? "_" : value.Substring(0, 1);
            Show(CaretPosition);
        }
    }

    // The mask is read into the places.
    private void Rebuild()
    {
        __slots.Clear();
        __kinds.Clear();
        __rules.Clear();
        int i = 0;
        while (i < __mask.Length)
        {
            char c = __mask[i];
            if (c == '\\' && i + 1 < __mask.Length)
            {
                __slots.Add('\0');
                __kinds.Add(0);
                __rules.Add(__mask[i + 1]);
                i += 2;
                continue;
            }

            bool needed = c == '0' || c == 'L' || c == 'A' || c == '&';
            bool optional = c == '9' || c == '#' || c == '?' || c == 'a' || c == 'C';
            __slots.Add('\0');
            __kinds.Add(needed ? 1 : (optional ? 2 : 0));
            __rules.Add(c);
            i++;
        }

        Show(0);
    }

    // What the user typed: the characters of the places, one after another.
    public string Value
    {
        get
        {
            string text = "";
            for (int i = 0; i < __slots.Count; i++)
                if (__kinds[i] != 0 && __slots[i] != '\0')
                    text += __slots[i].ToString();

            return text;
        }
    }

    // Whether every place that is needed has its character.
    public bool MaskCompleted
    {
        get
        {
            for (int i = 0; i < __slots.Count; i++)
                if (__kinds[i] == 1 && __slots[i] == '\0')
                    return false;

            return true;
        }
    }

    private bool Accepts(int place, char c)
    {
        switch (__rules[place])
        {
            case '0':
            case '9': return c >= '0' && c <= '9';
            case '#': return (c >= '0' && c <= '9') || c == ' ' || c == '+' || c == '-';
            case 'L':
            case '?': return char.IsLetter(c);
            case 'A':
            case 'a': return char.IsLetterOrDigit(c);
            default: return c >= ' ';
        }
    }

    private string Display()
    {
        string text = "";
        for (int i = 0; i < __slots.Count; i++)
        {
            if (__kinds[i] == 0)
                text += __rules[i].ToString();
            else
                text += __slots[i] == '\0' ? __prompt : __slots[i].ToString();
        }

        return text;
    }

    private bool __completed;

    // The text is shown again; the caret is at the place.
    private void Show(int caret)
    {
        __building = true;
        base.Text = Display();
        __building = false;
        CaretPosition = Math.Max(0, Math.Min(caret, __slots.Count));
        bool now = MaskCompleted;
        if (now != __completed)
        {
            __completed = now;
            if (MaskCompletedChanged != null)
                MaskCompletedChanged();
        }
    }

    // The first place that takes a character at or after the position (-1: none).
    private int NextPlace(int first)
    {
        for (int i = Math.Max(0, first); i < __slots.Count; i++)
            if (__kinds[i] != 0)
                return i;

        return -1;
    }

    private int PreviousPlace(int last)
    {
        for (int i = Math.Min(last, __slots.Count) - 1; i >= 0; i--)
            if (__kinds[i] != 0)
                return i;

        return -1;
    }

    // The text is what the user would have typed: the display of a mask (the same length) gives the characters of its places, other text is typed from the first place.
    public override string Text
    {
        get => base.Text;
        set
        {
            if (__building)
            {
                base.Text = value;
                return;
            }

            for (int i = 0; i < __slots.Count; i++)
                __slots[i] = '\0';

            string text = value == null ? "" : value;
            if (text.Length == __slots.Count)
            {
                for (int i = 0; i < __slots.Count; i++)
                    if (__kinds[i] != 0 && text[i] != __prompt[0] && Accepts(i, text[i]))
                        __slots[i] = text[i];

                Show(0);
                return;
            }

            Show(0);
            TypeChars(text, 0);
        }
    }

    // The characters are put in the places from the one at the position; gives the position after the last one.
    private int TypeChars(string text, int start)
    {
        int at = start;
        for (int i = 0; i < text.Length; i++)
        {
            int place = NextPlace(at);
            if (place < 0)
                break;

            if (!Accepts(place, text[i]))
                continue;

            __slots[place] = text[i];
            at = place + 1;
        }

        Show(at);
        return at;
    }

    private void ClearRange(int start, int end)
    {
        for (int i = start; i < end && i < __slots.Count; i++)
            if (__kinds[i] != 0)
                __slots[i] = '\0';
    }

    public override void OnTextInput(string text)
    {
        if (!ReadOnly)
            InsertText(text);
    }

    // Typing, pasting: the characters go to the places from the selection (the selection is emptied).
    public override void InsertText(string text)
    {
        int start = SelectionStart;
        if (HasSelection)
            ClearRange(start, start + SelectionLength);

        TypeChars(text, start);
    }

    public override void Cut()
    {
        if (HasSelection)
        {
            Copy();
            int s = SelectionStart;
            ClearRange(s, s + SelectionLength);
            Show(s);
        }
    }

    // The history of the buffer has the displays, not what the user typed: there is none.
    public override void Undo() { }

    public override void Redo() { }

    public override void OnKeyDown(KeyEvent e)
    {
        if (ReadOnly)
        {
            base.OnKeyDown(e);
            return;
        }

        if (e.Key == Key.Back || e.Key == Key.Delete)
        {
            if (HasSelection)
            {
                int s = SelectionStart;
                ClearRange(s, s + SelectionLength);
                Show(s);
            }
            else if (e.Key == Key.Back)
            {
                int place = PreviousPlace(CaretPosition);
                if (place >= 0)
                {
                    __slots[place] = '\0';
                    Show(place);
                }
            }
            else
            {
                int place = NextPlace(CaretPosition);
                if (place >= 0)
                {
                    __slots[place] = '\0';
                    Show(place);
                }
            }

            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}

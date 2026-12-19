/*
 *  System.Forms.dll
 *
 *  TextBuffer: the text of an editor. A gap buffer (inserts and deletes near the last one are cheap) with an index of the lines, and an undo list. The lines end with
 *  \n: \r\n and \r are changed to it when text comes in. Offsets are UTF-16 units.
 */

import System;

using System;
using System.Collections;

namespace Text;

public class TextBuffer
{
    private Char[] __data = new Char[64];
    private Int32 __gapStart = 0, __gapEnd = 64;
    private List<Int32> __lines = new List<Int32>();        // the offset where each line starts (the first is 0)

    private List<TextEdit> __undo = new List<TextEdit>();
    private List<TextEdit> __redo = new List<TextEdit>();
    private Boolean __recording = true;
    private Boolean __sealed = true;                        // the next edit does not merge with the last one

    // start, the length that was removed there, the length that was put there
    public event Action<Int32, Int32, Int32> Changed;

    public TextBuffer()
    {
        __lines.Add(0);
    }

    public TextBuffer(String text) : this()
    {
        Insert(0, text);
        ClearUndo();
    }

    public Int32 Length => __data.Length - (__gapEnd - __gapStart);

    public Char this[Int32 index]
    {
        get
        {
            if (index < 0 || index >= Length)
                throw new ArgumentException("index out of the text");

            return index < __gapStart ? __data[index] : __data[index + (__gapEnd - __gapStart)];
        }
    }

    public String GetText() => GetText(0, Length);

    public String GetText(Int32 start, Int32 length)
    {
        if (start < 0 || length < 0 || start + length > Length)
            throw new ArgumentException("range out of the text");

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (Int32 i = 0; i < length; i++)
            sb.Append(this[start + i]);

        return sb.ToString();
    }

    ////////// ////////// ////////// ////////// //////////
    // Lines

    public Int32 LineCount => __lines.Count;

    public Int32 LineStart(Int32 line) => __lines[line];

    // The length of a line without its \n.
    public Int32 LineLength(Int32 line)
    {
        Int32 end = line + 1 < __lines.Count ? __lines[line + 1] - 1 : Length;
        return end - __lines[line];
    }

    public String GetLine(Int32 line) => GetText(__lines[line], LineLength(line));

    // The line that has the offset (the offset of the end of the text is in the last line).
    public Int32 LineOfOffset(Int32 offset)
    {
        Int32 lo = 0, hi = __lines.Count - 1;
        while (lo < hi)
        {
            Int32 mid = (lo + hi + 1) / 2;
            if (__lines[mid] <= offset)
                lo = mid;
            else
                hi = mid - 1;
        }

        return lo;
    }

    ////////// ////////// ////////// ////////// //////////
    // Edits

    private static String Normalize(String text)
    {
        if (text.IndexOf('\r') < 0)
            return text;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        for (Int32 i = 0; i < text.Length; i++)
        {
            Char c = text[i];
            if (c == '\r')
            {
                sb.Append('\n');
                if (i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    private Void MoveGap(Int32 position)
    {
        Int32 gap = __gapEnd - __gapStart;

        if (position < __gapStart)
        {
            Int32 n = __gapStart - position;
            for (Int32 i = n - 1; i >= 0; i--)
                __data[__gapEnd - n + i] = __data[position + i];

            __gapStart = position;
            __gapEnd = position + gap;
        }
        else if (position > __gapStart)
        {
            Int32 n = position - __gapStart;
            for (Int32 i = 0; i < n; i++)
                __data[__gapStart + i] = __data[__gapEnd + i];

            __gapStart = position;
            __gapEnd = position + gap;
        }
    }

    private Void EnsureGap(Int32 needed)
    {
        Int32 gap = __gapEnd - __gapStart;
        if (gap >= needed)
            return;

        Int32 size = Math.Max(__data.Length * 2, __data.Length - gap + needed + 64);
        Char[] data = new Char[size];
        Int32 tail = __data.Length - __gapEnd;

        for (Int32 i = 0; i < __gapStart; i++)
            data[i] = __data[i];

        for (Int32 i = 0; i < tail; i++)
            data[size - tail + i] = __data[__gapEnd + i];

        __data = data;
        __gapEnd = size - tail;
    }

    // Puts text at the offset.
    public Void Insert(Int32 position, String text)
    {
        Replace(position, 0, text);
    }

    // Removes length characters from the offset.
    public Void Delete(Int32 position, Int32 length)
    {
        Replace(position, length, "");
    }

    // Removes length characters from the offset and puts text there: one edit (one undo step, one Changed).
    public Void Replace(Int32 position, Int32 length, String text)
    {
        text = Normalize(text);
        if (position < 0 || length < 0 || position + length > Length)
            throw new ArgumentException("range out of the text");

        if (length == 0 && text.Length == 0)
            return;

        String removed = length > 0 ? GetText(position, length) : "";

        if (__recording)
            Record(position, removed, text);

        Apply(position, length, text);
    }

    private Void Apply(Int32 position, Int32 length, String text)
    {
        Int32 line = LineOfOffset(position);

        if (length > 0)
        {
            Int32 end = position + length;

            // The lines that start inside the removed part go, the ones after it move.
            Int32 i = line + 1;
            while (i < __lines.Count)
            {
                if (__lines[i] <= end)
                {
                    __lines.RemoveAt(i);
                }
                else
                {
                    __lines[i] = __lines[i] - length;
                    i++;
                }
            }

            MoveGap(position);
            __gapEnd += length;
        }

        if (text.Length > 0)
        {
            for (Int32 i = line + 1; i < __lines.Count; i++)
                __lines[i] = __lines[i] + text.Length;

            Int32 at = line + 1;
            for (Int32 k = 0; k < text.Length; k++)
            {
                if (text[k] == '\n')
                {
                    __lines.Insert(at, position + k + 1);
                    at++;
                }
            }

            EnsureGap(text.Length);
            MoveGap(position);

            for (Int32 k = 0; k < text.Length; k++)
                __data[__gapStart + k] = text[k];

            __gapStart += text.Length;
        }

        if (Changed != null)
            Changed(position, length, text.Length);
    }

    ////////// ////////// ////////// ////////// //////////
    // Undo

    private Void Record(Int32 position, String removed, String inserted)
    {
        __redo.Clear();

        // Typing characters one after another is one step.
        if (!__sealed && __undo.Count > 0 && removed.Length == 0 && inserted.Length == 1 && inserted[0] != '\n')
        {
            TextEdit last = __undo[__undo.Count - 1];
            if (last.Removed.Length == 0 && last.Position + last.Inserted.Length == position && last.Inserted[last.Inserted.Length - 1] != '\n')
            {
                last.Inserted = last.Inserted + inserted;
                return;
            }
        }

        __undo.Add(new TextEdit(position, removed, inserted));
        __sealed = false;
    }

    // The next edit is a step of its own.
    public Void BreakUndo()
    {
        __sealed = true;
    }

    public Void ClearUndo()
    {
        __undo.Clear();
        __redo.Clear();
        __sealed = true;
    }

    public Boolean CanUndo => __undo.Count > 0;
    public Boolean CanRedo => __redo.Count > 0;

    // Takes back the last step; returns the offset where the caret goes, or -1 if there is none.
    public Int32 Undo()
    {
        if (__undo.Count == 0)
            return -1;

        TextEdit e = __undo[__undo.Count - 1];
        __undo.RemoveAt(__undo.Count - 1);
        __redo.Add(e);
        __sealed = true;

        __recording = false;
        Apply(e.Position, e.Inserted.Length, e.Removed);
        __recording = true;

        return e.Position + e.Removed.Length;
    }

    public Int32 Redo()
    {
        if (__redo.Count == 0)
            return -1;

        TextEdit e = __redo[__redo.Count - 1];
        __redo.RemoveAt(__redo.Count - 1);
        __undo.Add(e);
        __sealed = true;

        __recording = false;
        Apply(e.Position, e.Removed.Length, e.Inserted);
        __recording = true;

        return e.Position + e.Inserted.Length;
    }
}

internal class TextEdit
{
    public Int32 Position;
    public String Removed, Inserted;

    public TextEdit(Int32 position, String removed, String inserted)
    {
        Position = position;
        Removed = removed;
        Inserted = inserted;
    }
}

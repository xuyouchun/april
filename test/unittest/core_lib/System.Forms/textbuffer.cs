/* EXPECT
len 14 lines 3
line1 [ab]
line of 5 = 1 (0,1,2)
insert -> [heXllo||world]
lines 3 starts 0 7 11
delete -> [heXllld] lines 1
gap far [A heXllld B] 
undo typing [] redo [abc]
undo typing 2 -1
crlf [a|b|c] lines 3
replace [x|yz] changed 1 2 22
*/

import System;
import System.Forms;

using System;
using System.Forms.Text;

class Program
{
    static String Show(TextBuffer b) => b.GetText().Replace("\n", "|");

    [EntryPoint]
    public static void Main()
    {
        TextBuffer b = new TextBuffer("ab\nhello\nworld");
        Console.WriteLine("len " + b.Length + " lines " + b.LineCount);
        Console.WriteLine("line1 [" + b.GetLine(0) + "]");
        Console.WriteLine("line of 5 = " + b.LineOfOffset(5) + " (" + b.LineOfOffset(0) + "," + b.LineOfOffset(3) + "," + b.LineOfOffset(b.Length) + ")");

        b = new TextBuffer("hello\nworld");
        b.Insert(2, "X");
        b.Insert(7, "\n");
        b.Replace(9, 0, "");
        Console.WriteLine("insert -> [" + Show(b) + "]");
        b = new TextBuffer("heXllo\nwor\nld");
        Console.WriteLine("lines " + b.LineCount + " starts " + b.LineStart(0) + " " + b.LineStart(1) + " " + b.LineStart(2));
        b.Delete(5, 6);
        Console.WriteLine("delete -> [" + Show(b) + "] lines " + b.LineCount);

        b.Insert(0, "A ");
        b.Insert(b.Length, " B");
        Console.WriteLine("gap far [" + b.GetText() + "] ");

        TextBuffer t = new TextBuffer();
        t.Insert(0, "a");
        t.Insert(1, "b");
        t.Insert(2, "c");
        Int32 caret = t.Undo();
        Console.WriteLine("undo typing [" + t.GetText() + "] redo [" + (t.Redo() >= 0 ? t.GetText() : "") + "]");
        t.Undo();
        Console.WriteLine("undo typing 2 " + t.Undo());

        TextBuffer c = new TextBuffer("a\r\nb\rc");
        Console.WriteLine("crlf [" + Show(c) + "] lines " + c.LineCount);

        TextBuffer r = new TextBuffer("x\nab");
        Int32 s = 0, rem = 0, ins = 0, n = 0;
        r.Changed += (Int32 start, Int32 removed, Int32 inserted) => { s = start; rem = removed; ins = inserted; n++; };
        r.Replace(2, 2, "yz");
        Console.WriteLine("replace [" + Show(r) + "] changed " + n + " " + s + " " + rem + ins);
    }
}

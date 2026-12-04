// The threads allocate objects, arrays and strings at the same time, each from its own run of cells (no lock for most of the objects), while the
// collections stop them: what each thread keeps (a list of objects that hold references, arrays of references, strings) is intact after
// the collections, and the results are the same as those of a single thread.
// The sizes are small on purpose: test_jit runs every program again with APRIL_GC_STRESS=1 (a collection at each allocation, no runs of cells).
// For many collections run it with APRIL_GC_THRESHOLD=64K, or with larger counts by hand.

/* EXPECT

sequential 4501512
threads True
shared True
churn True

*/

import System;

using System;
using System.Threading;
using System.Threading.Loom;

class Node
{
    public Node Next;
    public Int64 Value;
    public String Text;
    public Node[] Kids;
}

class Program
{
    // Builds a list that holds references of the kinds the collector scans (an object, a string, an array of objects), garbage between the nodes;
    // the sum of what the list holds is the result.
    static Int64 Work(Int32 seed, Int32 count)
    {
        Node head = null;
        Int64 expected = 0;

        for (Int32 k = 0; k < count; k++)
        {
            Node node = new Node();
            node.Value = k * 7 + seed;
            node.Text = "n" + k + "/" + seed;
            node.Kids = new Node[k % 3];
            for (Int32 j = 0; j < node.Kids.Length; j++)
            {
                node.Kids[j] = new Node();
                node.Kids[j].Value = j + 1;
            }

            node.Next = head;
            head = node;
            expected += node.Value + node.Text.Length + node.Kids.Length;

            // Garbage.
            Node garbage = new Node();
            garbage.Text = "garbage " + k;
            garbage.Kids = new Node[4];
        }

        Int64 total = 0;
        for (Node n = head; n != null; n = n.Next)
        {
            Int64 kids = 0;
            for (Int32 j = 0; j < n.Kids.Length; j++)
                kids += n.Kids[j].Value;

            total += n.Value + n.Text.Length + n.Kids.Length + (kids - kids);
        }

        return total == expected? total : -1;
    }

    [EntryPoint]
    public static void Main()
    {
        Int64 expected = 0;
        for (Int32 part = 0; part < 8; part++)
            expected += Work(part, 400);

        Console.WriteLine("sequential " + expected);

        Int64[] sums = new Int64[8];
        <%lm for part in 0 .. 8 par
        {
            sums[part] = Work(part, 400);
        } %>;

        Int64 total = 0;
        for (Int32 part = 0; part < 8; part++)
            total += sums[part];

        Console.WriteLine("threads " + (total == expected));

        // An object that all the threads read while they allocate.
        Node shared = new Node();
        shared.Text = "shared";
        shared.Kids = new Node[100];
        for (Int32 k = 0; k < 100; k++)
        {
            shared.Kids[k] = new Node();
            shared.Kids[k].Value = k;
        }

        Boolean[] ok = new Boolean[8];
        <%lm for part in 0 .. 8 par
        {
            Boolean same = true;
            for (Int32 round = 0; round < 150; round++)
            {
                Int64 sum = 0;
                for (Int32 k = 0; k < shared.Kids.Length; k++)
                    sum += shared.Kids[k].Value;

                Node[] garbage = new Node[16];
                garbage[round % 16] = new Node();
                same = same && sum == 4950 && shared.Text == "shared";
            }

            ok[part] = same;
        } %>;

        Boolean all = true;
        for (Int32 part = 0; part < 8; part++)
            all = all && ok[part];

        Console.WriteLine("shared " + all);

        // Arrays of different sizes (small ones from the runs, larger ones by the lock) and strings that nothing keeps.
        Boolean[] churn = new Boolean[8];
        <%lm for part in 0 .. 8 par
        {
            Boolean fine = true;
            for (Int32 round = 0; round < 100; round++)
            {
                Int32 length = 1 + (round * 37 + part) % 600;
                Int32[] numbers = new Int32[length];
                numbers[length - 1] = round;
                String text = "x" + length + "-" + round;
                fine = fine && numbers[length - 1] == round && numbers[0] == (length == 1? round : 0) && text.Length >= 4;
            }

            churn[part] = fine;
        } %>;

        Boolean everything = true;
        for (Int32 part = 0; part < 8; part++)
            everything = everything && churn[part];

        Console.WriteLine("churn " + everything);
    }
}

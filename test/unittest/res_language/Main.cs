using System;
using System.Drawing;

public partial class Holder
{
    [EntryPoint]
    public static void Main()
    {
        Bitmap a = Holder.Resources.logo;
        Bitmap b = Holder.Resources.dot;
        Console.WriteLine(a.Width + "x" + a.Height + " " + (a == Holder.Resources.logo) + " " + b.Width);
        byte[] blob = Holder.Resources.blob;
        Console.WriteLine(blob.Length + " " + blob[3]);
        Console.WriteLine(Holder.Resources.big.Length);
        Console.WriteLine(Holder.Resources.hello);
    }
}

using System;
using System.Drawing;

public partial class Holder
{
    [EntryPoint]
    public static void Main()
    {
        Bitmap a = Holder.Resources.Logo;
        Bitmap b = Holder.Resources.Dot;
        Console.WriteLine(a.Width + "x" + a.Height + " " + (a == Holder.Resources.Logo) + " " + b.Width);
        byte[] blob = Holder.Resources.Blob;
        Console.WriteLine(blob.Length + " " + blob[3]);
        Console.WriteLine(Holder.Resources.Big.Length);
        Console.WriteLine(Holder.Resources.Hello);
    }
}

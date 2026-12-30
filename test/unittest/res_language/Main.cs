using System;
using System.Collections;
using System.Drawing;
using System.Resources;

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
        ResourceItem? item = Holder.Resources.Get("logo");
        Console.WriteLine(item.Kind + " " + item.Variable + " " + (item.Value == (Object)a) + " " + (Holder.Resources.Get("nothing") == null));
        Int32 count = 0;
        foreach (ResourceItem r in Holder.Resources.GetAll())
            count++;

        Console.WriteLine(count + " " + Holder.Resources.Get("image").Variable + " " + Holder.Resources.image);
    }
}

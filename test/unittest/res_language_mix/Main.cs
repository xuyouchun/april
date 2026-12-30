using System;
using System.Drawing;
using System.Linq;
public partial class Holder
{
    [EntryPoint]
    public static void Main()
    {
        Console.WriteLine(Holder.Resources.hello + " " + Holder.FromVb(3) + Holder.Resources.Twice() + " " + Holder.Resources.GetAll().Count());
        Holder h = new Holder();
        Console.WriteLine(h.Name + " " + Holder.Resources.Get("hello").Kind);
    }
}

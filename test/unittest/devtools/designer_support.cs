/* EXPECT
form form .form True False
form-cs 2 Form1.form Form1.form.cs imports System.Forms
form-vb 2 Form1.form Form1.form.vb
form-file 1 Layout1.form
text form Form1 : Window|{|    title: "Form1"|    size: 640 x 480|}
res res .res True
res-file 1 Data.form.res resources Data|{|}
res imports System.Resources
*/

import System;
import April.DevTools.Languages;
import April.Ide.Designer;

using System;
using System.Collections;
using April.DevTools.Languages;
using April.Ide.Designer;

// What the IDE knows of the languages form and res (the support classes of the designer): the words and the templates of "Add New Item".
class Program
{
    static String Flat(String text) => text.Replace("\r", "").TrimEnd('\n').Replace("\n", "|");

    [EntryPoint]
    public static void Main()
    {
        ItemContext context = new ItemContext("P", "/p", "/p");
        FormSupport form = new FormSupport();
        Console.WriteLine("form " + form.Name + " " + form.Extensions[0] + " " + form.IsKeyword("form") + " " + form.IsKeyword("Window"));

        List<ItemFile> a = form.CreateItem(new ItemRequest("form-cs", "Form1", context));
        Console.WriteLine("form-cs " + a.Count + " " + a[0].Path + " " + a[1].Path + " imports " + form.GetItemImports("form-cs")[0]);
        List<ItemFile> b = form.CreateItem(new ItemRequest("form-vb", "Form1.form", context));
        Console.WriteLine("form-vb " + b.Count + " " + b[0].Path + " " + b[1].Path);
        List<ItemFile> c = form.CreateItem(new ItemRequest("form-file", "Layout1", context));
        Console.WriteLine("form-file " + c.Count + " " + c[0].Path);
        Console.WriteLine("text " + Flat(a[0].Content));

        ResSupport res = new ResSupport();
        Console.WriteLine("res " + res.Name + " " + res.Extensions[0] + " " + res.IsKeyword("image"));
        List<ItemFile> r = res.CreateItem(new ItemRequest("res-file", "Data.form", context));
        Console.WriteLine("res-file " + r.Count + " " + r[0].Path + " " + Flat(r[0].Content));
        Console.WriteLine("res imports " + res.GetItemImports("res-file")[0]);
    }
}

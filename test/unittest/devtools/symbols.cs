/* EXPECT
count 15
Namespace Demo.Core 2:11 []
Class Shape 4:18 [Demo.Core]
Field Name 6:24 [Shape]
Property Area 7:23 [Shape]
Constructor Shape 8:16 [Shape]
Method Scale 9:25 [Shape]
Method Draw 14:21 [Shape]
Enum Color 18:10 [Demo.Core]
EnumMember Red 20:9 [Color]
EnumMember Green 21:9 [Color]
EnumMember Blue 22:9 [Color]
Interface IThing 25:15 [Demo.Core]
Method Run 27:14 [IThing]
Struct Point 30:12 [Demo.Core]
Field X 30:31 [Point]
calls skipped True strings skipped True
c: Struct node 1:8 [] Method main 6:1 []
*/

import System;
import April.DevTools.Languages;

using System;
using System.Collections;
using April.DevTools.Languages;

// The declarations that the scanner finds in a source.
class Program
{
    static string Show(Symbol s) => s.Kind + " " + s.Name + " " + s.Line + ":" + s.Column + " [" + s.Container + "]";

    [EntryPoint]
    public static void Main()
    {
        string src = "using System;\n";
        src += "namespace Demo.Core\n";
        src += "{\n";
        src += "    public class Shape : Base\n";
        src += "    {\n";
        src += "        private string Name;\n";
        src += "        public double Area { get; set; }\n";
        src += "        public Shape(string name) { Name = name; Log(\"made Name2\"); }\n";
        src += "        public Shape<T> Scale(double f, int k = 2)\n";
        src += "        {\n";
        src += "            int local = Area; Run(local);\n";
        src += "            return new Shape(Name);\n";
        src += "        }\n";
        src += "        public void Draw() => Area = 0;\n";
        src += "        // void Hidden() {}\n";
        src += "    }\n";
        src += "\n";
        src += "    enum Color\n";
        src += "    {\n";
        src += "        Red = 1,\n";
        src += "        Green,\n";
        src += "        Blue\n";
        src += "    }\n";
        src += "\n";
        src += "    interface IThing\n";
        src += "    {\n";
        src += "        void Run(int x);\n";
        src += "    }\n";
        src += "\n";
        src += "    struct Point { public int X; }\n";
        src += "}\n";

        List<Symbol> list = SymbolScanner.Scan(Languages.ForName("csharp")!, src);
        Console.WriteLine("count " + list.Count);
        for (int i = 0; i < list.Count; i++)
            Console.WriteLine(Show(list[i]));

        bool calls = true, strings = true;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Name == "Log" || list[i].Name == "Run" && list[i].Container == "Shape" || list[i].Name == "local" || list[i].Name == "Hidden")
                calls = false;

            if (list[i].Name == "Name2")
                strings = false;
        }

        Console.WriteLine("calls skipped " + calls + " strings skipped " + strings);

        List<Symbol> c = SymbolScanner.Scan(Languages.ForName("c")!, "struct node {\n int v;\n};\n\nint\nmain(void)\n{ return 0; }\n");
        Console.WriteLine("c: " + Show(c[0]) + " " + Show(c[c.Count - 1]));
    }
}

import System;
using System;
using System.Threading.Loom;
/* EXPECT_ERROR par \{ \} has two to four branches */
class Program
{
    static Void A() { }
    [EntryPoint] public static void Main() { <%lm par { A(); } %>; }
}

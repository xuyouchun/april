/* EXPECT
live steps 2
*/

import System;
import System.Forms;

using System;
using System.Forms;
using System.Forms.Platform;

// The native side runs the live step (the loop of the system for a size) through a callback of C: the managed step runs.
class Program
{
    [EntryPoint]
    public static void Main()
    {
        Application.Initialize("live", "null");
        Int32 n = 0;
        Host.LiveStep = () => { n++; };
        Host.TestRunLive();
        Host.TestRunLive();
        Console.WriteLine("live steps " + n);
    }
}

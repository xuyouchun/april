/* EXPECT_ERROR \[BitField\] needs */

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

struct Bad { Byte x : 9; }

class Program { [EntryPoint] public static void Main() { } }

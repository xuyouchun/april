/* EXPECT_ERROR \[BitField\] needs */

import System;

using System;
using System.Runtime.InteropServices;
using language csharp; using language layout;

struct Bad { Single x : 3; }

class Program { [EntryPoint] public static void Main() { } }

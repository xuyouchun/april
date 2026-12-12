/* EXPECT_ERROR FieldOnlyAttribute" is not valid on an assembly: it is valid on fields */

import System;

using System;

[assembly: FieldOnly]

[AttributeUsage(AttributeTargets.Field)]
class FieldOnlyAttribute : Attribute { }

class Program
{
    [EntryPoint]
    public static void Main() { }
}

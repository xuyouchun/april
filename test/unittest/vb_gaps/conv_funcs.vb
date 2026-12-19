' EXPECT: 13.5|5|True
Imports System

Module M

    Sub Main()
        Console.WriteLine(CInt("12") + CDbl("1.5"))
        Console.WriteLine(CStr(5))
        Console.WriteLine(CBool(1))
    End Sub
End Module

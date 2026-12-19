' EXPECT: 1|2
Imports System

Module M
    Function Cnt() As Integer
        Static n As Integer
        n += 1
        Return n
    End Function
    Sub Main()
        Console.WriteLine(Cnt())
        Console.WriteLine(Cnt())
    End Sub
End Module

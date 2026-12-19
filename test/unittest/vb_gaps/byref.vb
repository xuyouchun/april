' EXPECT: 2
Imports System

Module M
    Sub Inc(ByRef x As Integer)
        x += 1
    End Sub
    Sub Main()
        Dim a As Integer = 1
        Inc(a)
        Console.WriteLine(a)
    End Sub
End Module

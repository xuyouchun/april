' EXPECT: 5|7
Imports System

Module M

    Sub Main()
        Dim a(2) As Integer
        ReDim a(4)
        Console.WriteLine(a.Length)
        ReDim Preserve a(6)
        Console.WriteLine(a.Length)
    End Sub
End Module

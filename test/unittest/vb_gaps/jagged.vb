' EXPECT: 1
Imports System

Module M

    Sub Main()
        Dim a(1)() As Integer
        a(0) = New Integer() {1}
        Console.WriteLine(a(0)(0))
    End Sub
End Module

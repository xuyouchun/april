' EXPECT: 3|5
Imports System

Module M

    Sub Main()
        Dim a() As Integer = {1, 2, 3}
        Console.WriteLine(a.Length)
        Dim b As Integer() = New Integer() {4, 5}
        Console.WriteLine(b(1))
    End Sub
End Module

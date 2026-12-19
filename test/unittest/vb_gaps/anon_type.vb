' EXPECT: 1
Imports System

Module M

    Sub Main()
        Dim a = New With {.X = 1}
        Console.WriteLine(a.X)
    End Sub
End Module

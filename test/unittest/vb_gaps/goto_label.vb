' EXPECT: 3
Imports System

Module M

    Sub Main()
        Dim i As Integer = 0
Top:
        i += 1
        If i < 3 Then GoTo Top
        Console.WriteLine(i)
    End Sub
End Module

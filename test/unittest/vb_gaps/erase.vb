' EXPECT: True
Imports System

Module M

    Sub Main()
        Dim a(2) As Integer
        Erase a
        Console.WriteLine(a Is Nothing)
    End Sub
End Module

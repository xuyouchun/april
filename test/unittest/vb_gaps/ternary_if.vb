' EXPECT: 5|d
Imports System

Module M

    Sub Main()
        Dim x As Integer = If(1 > 0, 5, 6)
        Console.WriteLine(x)
        Dim t As String = Nothing
        Dim s As String = If(t, "d")
        Console.WriteLine(s)
    End Sub
End Module

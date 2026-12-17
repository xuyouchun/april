Imports System

Module Program
    <EntryPoint>
    Sub Main()
        Dim x As Double = 2 ^ 3
        Dim n As Integer = 3
        Console.WriteLine(x & "," & (n ^ 2) & "," & (-2 ^ 2) & "," & (2 ^ 3 ^ 2) & "," & (2 ^ 3 + 1))
    End Sub
End Module

Import System
Imports System
Imports Language literals

Module Program
    <EntryPoint>
    Sub Main()
        Dim n As Integer = 7
        Console.WriteLine($"n is {n}")
        Dim b = "abc"u8
        Console.WriteLine(b.Length)
    End Sub
End Module

Imports System
Module Program
    <EntryPoint>
    Sub Main()
        Dim t = (1, "two")
        Console.WriteLine(t.Item1 & "," & t.Item2)
        Dim n = (3 + 4) * 2
        Console.WriteLine(n)
    End Sub
End Module

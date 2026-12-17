Imports System
Imports System.Collections
Module Program
    <EntryPoint>
    Sub Main()
        Dim l As List(Of Integer) = New List(Of Integer)()
        l.Add(7)
        l(0) = 5
        Console.WriteLine(l.Count)
    End Sub
End Module

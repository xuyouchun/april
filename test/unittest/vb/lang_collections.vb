Imports System
Imports System.Collections
Imports Language Collections

Module Program
    <EntryPoint>
    Sub Main()
        Dim a As List(Of Integer) = {1, 2, 3}
        Dim b As List(Of Integer) = {0, ..a, 9}
        Dim d As Dictionary(Of String, Integer) = {"x": 1, "y": 2}
        Dim n As Integer = (1 + 2) * 3
        Dim arr As Integer() = New Integer() {5, 6, 7}
        Console.WriteLine(a.Count & "," & b.Count & "," & d.Count & "," & n & "," & arr(1))
    End Sub
End Module

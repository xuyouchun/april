Imports System
Imports System.Collections

Class Point
    Public X As Integer
    Public Y As Integer
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim l As List(Of Integer) = New List(Of Integer) From {1, 2, 3}
        Dim d As Dictionary(Of String, Integer) = New Dictionary(Of String, Integer) From {{"a", 1}, {"b", 2}}
        Dim p As Point = New Point With {.X = 3, .Y = 4}
        Dim q As New Point With {.X = 5}
        Dim m As New List(Of String) From {"x", "y"}
        Console.WriteLine(l.Count & "," & l(2) & "," & d("b") & "," & p.X & p.Y & "," & q.X & "," & m(1))
    End Sub
End Module

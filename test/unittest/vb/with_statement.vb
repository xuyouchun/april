Imports System
Imports System.Collections

Class Node
    Public Name As String = "n"
    Public Count As Integer = 0
    Public Items As List(Of Integer) = New List(Of Integer)()
End Class

Module Program
    Sub Main()
        Dim a As New Node()
        With a
            .Name = "bob"
            .Count += 2
            .Items.Add(7)
            .Items.Add(8)
        End With
        Dim b As New Node()
        With b
            .Name = "inner"
            With a
                .Count = 10
            End With
            .Count = .Count + 1
        End With
        Console.WriteLine(a.Name & "," & a.Count & "," & a.Items.Count & "," & b.Name & "," & b.Count)
    End Sub
End Module

Import System
Imports System
Imports System.Collections

Class Counter
    Public Total As Integer
    Public Sub New(start As Integer)
        Me.Total = start
    End Sub
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim c As New Counter(5)
        c.Total += 2
        Dim list As New List(Of Integer)()
        list.Add(c.Total)
        Console.WriteLine(c.Total & "," & list.Count)
    End Sub
End Module

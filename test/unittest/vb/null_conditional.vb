Imports System
Imports System.Collections

Class Node
    Public Name As String = "n"
    Public Items As List(Of Integer) = New List(Of Integer)()
    Public Function Hello() As String
        Return "hi"
    End Function
End Class

Module Program
    Sub Main()
        Dim a As Node = New Node()
        Dim b As Node = Nothing
        a.Items.Add(5)
        Dim s As String = b?.Name
        Console.WriteLine(a?.Name & "," & a?.Hello() & "," & (s Is Nothing) & "," & a?.Items(0) & "," & b?.Items(0))
    End Sub
End Module

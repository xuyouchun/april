Imports System
Imports System.Collections

Namespace Shapes
    Class Pt
        Public X As Integer = 3
    End Class
End Namespace

Class Holder
    Public P As New Shapes.Pt()
    Private Items As New List(Of Integer) From {1, 2}
    Public Function Count() As Integer
        Return Items.Count
    End Function
End Class

Module Program
    Sub Main()
        Dim a As Shapes.Pt = New Shapes.Pt()
        Dim h As New Holder()
        Console.WriteLine(a.X & "," & h.P.X & "," & h.Count())
    End Sub
End Module

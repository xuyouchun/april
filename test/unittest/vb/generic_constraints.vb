Imports System

Class Box(Of T As IComparable(Of T))
    Public Value As T
    Public Function Bigger(other As T) As Boolean
        Return Value.CompareTo(other) > 0
    End Function
End Class

Class Maker(Of T As {Class, New})
    Public Function Make() As T
        Return New T()
    End Function
End Class

Class Item
    Public N As Integer = 4
End Class

Module Program
    Function Biggest(Of T As IComparable(Of T))(a As T, b As T) As T
        If a.CompareTo(b) > 0 Then
            Return a
        End If
        Return b
    End Function

    Sub Main()
        Dim b As New Box(Of Integer)()
        b.Value = 5
        Dim m As New Maker(Of Item)()
        Console.WriteLine(b.Bigger(3) & "," & m.Make().N & "," & Biggest(Of Integer)(2, 9))
    End Sub
End Module

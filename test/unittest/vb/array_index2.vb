Import System
Imports System

Class Box
    Public Items As Integer() = New Integer(2) {}
    Public Function Fill() As Integer
        Me.Items(1) = 4
        Me.Items(2) += 6
        Return Me.Items(1) + Me.Items(2)
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Box = New Box()
        Console.WriteLine(b.Fill())
        b.Items(0) = 3
        Console.WriteLine(b.Items(0) & "," & b.Items(1))
    End Sub
End Module

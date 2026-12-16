Import System
Imports System


Class Box
    Public Side As Integer
    Sub New(side As Integer)
        Me.Side = side
    End Sub
    Function Area() As Integer
        Return Side * Side
    End Function
    Property Doubled As Integer
        Get
            Return Side * 2
        End Get
    End Property
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Box = New Box(4)
        Console.WriteLine(b.Area() & "," & b.Doubled)
    End Sub
End Module

' EXPECT: 6
Imports System
Class A
    Public ReadOnly Property Twice(i As Integer) As Integer
        Get
            Return i * 2
        End Get
    End Property
End Class
Module M
    Sub Main()
        Console.WriteLine(New A().Twice(3))
    End Sub
End Module

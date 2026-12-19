' EXPECT: 4
Imports System
Class A
    Private d(2) As Integer
    Default Public Property Item(i As Integer) As Integer
        Get
            Return d(i)
        End Get
        Set(v As Integer)
            d(i) = v
        End Set
    End Property
End Class
Module M
    Sub Main()
        Dim a As New A()
        a(1) = 4
        Console.WriteLine(a(1))
    End Sub
End Module

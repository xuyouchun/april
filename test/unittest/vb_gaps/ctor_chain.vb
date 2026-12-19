' EXPECT: 5
Imports System
Class A
    Public X As Integer
    Sub New()
        Me.New(5)
    End Sub
    Sub New(v As Integer)
        X = v
    End Sub
End Class
Module M
    Sub Main()
        Console.WriteLine(New A().X)
    End Sub
End Module

' EXPECT: 1
Imports System
Interface I
    Property P As Integer
    Sub M()
End Interface
Class A
    Implements I
    Public Property P As Integer Implements I.P
    Public Sub M() Implements I.M
        Console.WriteLine(1)
    End Sub
End Class
Module M
    Sub Main()
        Dim i As I = New A()
        i.M()
    End Sub
End Module

' EXPECT: 2
Imports System
Class A
    Public Function F() As Integer
        Return 1
    End Function
End Class
Class B
    Inherits A
    Public Shadows Function F() As Integer
        Return 2
    End Function
    Public Overloads Function F(x As Integer) As Integer
        Return x
    End Function
End Class
Module M
    Sub Main()
        Console.WriteLine(New B().F())
    End Sub
End Module

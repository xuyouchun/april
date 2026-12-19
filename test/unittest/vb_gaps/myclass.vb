' EXPECT: 1
Imports System
Class A
    Public Overridable Function F() As Integer
        Return 1
    End Function
    Public Function G() As Integer
        Return MyClass.F()
    End Function
End Class
Module M
    Sub Main()
        Console.WriteLine(New A().G())
    End Sub
End Module

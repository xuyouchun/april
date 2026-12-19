' EXPECT: 22
Imports System
MustInherit Class A
    Public MustOverride Function F() As Integer
    Public Overridable Function G() As Integer
        Return 1
    End Function
End Class
NotInheritable Class B
    Inherits A
    Public Overrides Function F() As Integer
        Return 2
    End Function
    Public Overrides Function G() As Integer
        Return MyBase.G() + 1
    End Function
End Class
Module M
    Sub Main()
        Dim b As New B()
        Console.WriteLine(b.F() & b.G())
    End Sub
End Module

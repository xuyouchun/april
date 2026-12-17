Imports System

Interface IShape
    Function Area() As Integer
End Interface

Class Base
    Public Function Name() As String
        Return "base"
    End Function
End Class

Class Box
    Inherits Base
    Implements IShape
    Public Side As Integer
    Public Function Area() As Integer Implements IShape.Area
        Return Side * Side
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Box = New Box()
        b.Side = 4
        Dim s As IShape = b
        Console.WriteLine(s.Area() & "," & b.Name())
    End Sub
End Module

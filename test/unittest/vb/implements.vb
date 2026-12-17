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

Class Circle
    Implements IShape
    Public R As Integer
    Public Function GetArea() As Integer Implements IShape.Area
        Return R * R * 3
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Box = New Box()
        b.Side = 4
        Dim s As IShape = b
        Console.WriteLine(s.Area() & "," & b.Name())
        Dim c As Circle = New Circle()
        c.R = 2
        Dim t As IShape = c
        Console.WriteLine(t.Area() & "," & c.GetArea())
    End Sub
End Module

Imports System

Interface IShape
    Function Area() As Integer
End Interface

Interface IDrawable
    Function Draw() As String
End Interface

Class Box
    Implements IShape, IDrawable
    Public Side As Integer
    ' One method that implements the members of two interfaces.
    Public Function Both() As Integer Implements IShape.Area
        Return Side * Side
    End Function
    Public Function Render() As String Implements IDrawable.Draw
        Return "box" & Side
    End Function
End Class

Interface IA
    Function Value() As Integer
End Interface

Interface IB
    Function Value() As Integer
End Interface

Class Both
    Implements IA, IB
    Public Function Get1() As Integer Implements IA.Value, IB.Value
        Return 7
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Box = New Box()
        b.Side = 3
        Dim s As IShape = b
        Dim d As IDrawable = b
        Console.WriteLine(s.Area() & "," & d.Draw())
        Dim x As Both = New Both()
        Dim a As IA = x
        Dim c As IB = x
        Console.WriteLine(a.Value() & "," & c.Value())
    End Sub
End Module

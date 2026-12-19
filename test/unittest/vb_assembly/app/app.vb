Imports Package System
Imports Package shapes
Imports System
Imports shapes.Calc

' The base type is in the library: its methods are bound by the clause Implements there.
Class Big
    Inherits Circle
    Public Function Twice() As Integer
        Return GetArea() * 2
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Big = New Big()
        b.R = 2
        Dim s As IShape = b
        Dim d As IDrawable = b
        Console.WriteLine(s.Area() & "," & d.Draw() & "," & b.Twice())
    End Sub
End Module

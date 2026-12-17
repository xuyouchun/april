Imports Package System
Imports System

Namespace Calc
    Public Interface IShape
        Function Area() As Integer
    End Interface

    Public Interface IDrawable
        Function Draw() As String
    End Interface

    Public Class Circle
        Implements IShape, IDrawable
        Public R As Integer
        ' The names differ from the ones of the interfaces: the binding is in the library.
        Public Function GetArea() As Integer Implements IShape.Area
            Return R * R * 3
        End Function
        Public Function Render() As String Implements IDrawable.Draw
            Return "circle" & R
        End Function
    End Class
End Namespace

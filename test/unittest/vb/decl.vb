Import System
Imports System

Public Enum Color
    Red
    Green = 5
    Blue
End Enum

Public Interface IShape
    Function Sides() As Integer
End Interface

Public Structure Point
    Public X As Integer
    Public Y As Integer
End Structure

Public Class Box(Of T)
    Public Item As T
    Public Const Max As Integer = 10
    Private Name As String = "box"

    Public ReadOnly Property Label As String
        Get
            Return Name
        End Get
    End Property

    Public Function Get2(ByVal a As Integer, b As String) As String
        Return b
    End Function

    Public Shared Function Twice(x As Integer) As Integer
        Return x
    End Function
End Class

Public Class Square
    Inherits Object
    Implements IShape

    Public Function Sides() As Integer
        Return 4
    End Function
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Console.WriteLine(Box(Of Integer).Max)
        Console.WriteLine(Box(Of Integer).Twice(7))
        Console.WriteLine(New Box(Of Integer)().Label)
        Console.WriteLine(New Box(Of Integer)().Get2(1, "two"))
        Console.WriteLine(New Square().Sides())
        Console.WriteLine(Color.Green)
        Console.WriteLine(New Counter().Get1())
    End Sub
End Module

Public Class Counter
    Public Value As Integer = 3
    Sub New()
        Console.WriteLine("made")
    End Sub
    Public Function Get1() As Integer
        Return Value
    End Function
End Class

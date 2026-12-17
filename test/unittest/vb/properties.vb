Imports System

Class Person
    Private _name As String = "x"
    Public Property Name As String
        Get
            Return _name
        End Get
        Set(value As String)
            _name = value
        End Set
    End Property

    Public Property Age As Integer
    Public ReadOnly Property Id As Integer = 7
    Public Property Tag As String = "t"
End Class

Module Program
    Sub Main()
        Dim p As New Person()
        p.Name = "bob"
        p.Age = 5
        p.Age += 2
        Console.WriteLine(p.Name & "," & p.Age & "," & p.Id & "," & p.Tag)
    End Sub
End Module

Import System
Imports System
Imports Language records

Record Point(X As Integer, Y As Integer)

Record Named(Name As String, Age As Integer)
    Public Function Describe() As String
        Return Name & ":" & Age
    End Function
End Record

Module Program
    <EntryPoint>
    Sub Main()
        Dim p = New Point(3, 4)
        Console.WriteLine(p.X + p.Y)
        Dim n = New Named("ann", 30)
        Console.WriteLine(n.Describe())
        Console.WriteLine(p.Equals(New Point(3, 4)))
    End Sub
End Module

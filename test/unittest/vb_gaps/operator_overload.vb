' EXPECT: 2
Imports System
Structure V
    Public X As Integer
    Public Shared Operator +(a As V, b As V) As V
        Dim r As V
        r.X = a.X + b.X
        Return r
    End Operator
End Structure
Module M
    Sub Main()
        Dim a As V
        a.X = 1
        Dim b As V = a + a
        Console.WriteLine(b.X)
    End Sub
End Module

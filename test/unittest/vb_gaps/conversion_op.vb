' EXPECT: 5
Imports System
Structure V
    Public X As Integer
    Public Shared Widening Operator CType(i As Integer) As V
        Dim r As V
        r.X = i
        Return r
    End Operator
End Structure
Module M
    Sub Main()
        Dim a As V = 5
        Console.WriteLine(a.X)
    End Sub
End Module

' EXPECT: 6
Imports System

Module M
    Function S(ParamArray v() As Integer) As Integer
        Dim t As Integer = 0
        For Each x In v
            t += x
        Next
        Return t
    End Function
    Sub Main()
        Console.WriteLine(S(1, 2, 3))
    End Sub
End Module

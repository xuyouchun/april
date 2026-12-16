Import System
Imports System

Module Program
    Function Fact(n As Integer) As Integer
        If n <= 1 Then
            Return 1
        End If
        Return n * Fact(n - 1)
    End Function

    Function Sign(n As Integer) As String
        If n < 0 Then
            Return "neg"
        ElseIf n = 0 Then
            Return "zero"
        Else
            Return "pos"
        End If
    End Function

    <EntryPoint>
    Sub Main()
        Dim s As Integer = 0
        Dim i As Integer = 1
        While i <= 10
            s += i
            i = i + 1
        End While
        Console.WriteLine(s)
        Console.WriteLine(Fact(5))
        Console.WriteLine(Sign(-3) & Sign(0) & Sign(9))
        Dim x = 7 Mod 3
        Console.WriteLine(x)
        Console.WriteLine(-x + 10)
        Console.WriteLine(Not (x = 1) Or x = 1)
        Dim t As Integer = 0
        While True
            t += 1
            If t > 3 Then
                Exit While
            End If
        End While
        Console.WriteLine(t)
    End Sub
End Module

Imports System
Imports Language rg = Ranges

Module Program
    <EntryPoint>
    Sub Main()
        Dim a As Integer() = New Integer() {10, 20, 30, 40, 50}
        Dim s As Integer() = a(1..3)
        Dim t As Integer() = a(2..)
        Dim last As Integer = a(^1)
        Dim u As Integer() = a(..^1)
        Console.WriteLine(s.Length & "," & s(0) & "," & t.Length & "," & last & "," & u.Length)
    End Sub
End Module

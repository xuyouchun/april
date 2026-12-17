Imports System
Imports System.Threading
Imports System.Threading.Loom
Imports Language Ranges
Imports Language Collections
Imports Language lm

Module Program
    <EntryPoint>
    Sub Main()
        Dim a As Integer() = New Integer() {10, 20, 30, 40, 50}
        Dim squares As Integer() = New Integer() {0, 0, 0, 0}
        For i In 0 .. 4 Par
            squares(i) = i * i
        Next
        Dim s As Integer() = a(1..3)
        Dim r As Range = (..2)
        Dim extra As Integer() = {0, ..s, 9}
        Console.WriteLine(squares.GetValue(3) & "," & s.Length & "," & a(^1) & "," & a(r).Length & "," & extra.Length)
    End Sub
End Module

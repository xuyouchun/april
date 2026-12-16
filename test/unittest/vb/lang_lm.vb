Import System
Imports System
Imports System.Threading
Imports System.Threading.Loom
Imports Language lm

Module Program
    <EntryPoint>
    Sub Main()
        Dim xs As Integer() = New Integer() {1, 2, 3, 4}
        Dim total As Integer = par xs | map(Function(x) x * 2) | sum
        Console.WriteLine(total)

        Dim squares As Integer() = New Integer() {0, 0, 0, 0}
        For i In 0 .. 4 Par
            squares(i) = i * i
        Next
        Console.WriteLine(squares.GetValue(3))

        Par
            squares.SetValue(7, 0)
            squares.SetValue(8, 1)
        End Par
        Console.WriteLine(squares.GetValue(0) & "," & squares.GetValue(1))
    End Sub
End Module

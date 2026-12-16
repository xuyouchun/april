Import System
Imports System
Imports System.Linq
Imports Language lq

Module Program
    <EntryPoint>
    Sub Main()
        Dim xs As Integer() = New Integer() {1, 2, 3, 4}
        Dim q = From x In xs Where x > 1 Select x * 2
        Dim total As Integer = 0
        For Each v In q
            total += v
        Next
        Console.WriteLine(total)
    End Sub
End Module

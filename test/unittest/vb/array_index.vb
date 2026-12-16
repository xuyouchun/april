Import System
Imports System

Module Program
    <EntryPoint>
    Sub Main()
        Dim a As Integer() = New Integer() {0, 0, 0, 0}
        For i As Integer = 0 To 3
            a(i) = i * i
        Next
        a(1) += 5
        Console.WriteLine(a(3) + a(1))

        Dim b As Integer() = New Integer(4) {}
        b(4) = 8
        Console.WriteLine(b.Length & "," & b(4))

        Dim m As Integer(,) = New Integer(,) {{1, 2, 3}, {4, 5, 6}}
        m(1, 2) = m(1, 2) + 7
        Console.WriteLine(m(0, 1) & "," & m(1, 2))

        Dim g As Integer(,) = New Integer(1, 2) {}
        g(1, 2) = 9
        Console.WriteLine(g.Length & "," & g(1, 2))
    End Sub
End Module

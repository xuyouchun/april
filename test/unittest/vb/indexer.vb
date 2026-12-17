Imports System
Imports System.Collections

Module Program
    <EntryPoint>
    Sub Main()
        Dim d As Dictionary(Of String, Integer) = New Dictionary(Of String, Integer)()
        d("a") = 1
        d("b") = d("a") + 4
        Dim l As List(Of Integer) = New List(Of Integer)()
        l.Add(7)
        l.Add(8)
        l(0) = l(1) * 2
        Dim f As Func(Of Integer) = Function() d("b") + l(1)
        Console.WriteLine(f())
        Console.WriteLine(d("b") & "," & l(0) & "," & l(1))
        Dim k As String = "a"
        d(k) += 10
        l(1) -= 3
        d("b") *= 2
        Dim g As Action = Sub() d(k) += 1
        g()
        Console.WriteLine(d("a") & "," & l(1) & "," & d("b"))
    End Sub
End Module

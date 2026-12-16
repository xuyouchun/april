Import System
Imports System

Module Program
    <EntryPoint>
    Sub Main()
        Dim twice As Func(Of Integer, Integer) = Function(x As Integer)
            Dim y As Integer = x * 2
            Return y + 1
        End Function
        Console.WriteLine(twice(5))

        Dim say As Action = Sub()
            Console.WriteLine("hi")
            Console.WriteLine("there")
        End Sub
        say()
    End Sub
End Module

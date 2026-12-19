' EXPECT: after|b1|handled|end
Imports System
Module M
    Sub A()
        Dim z As Integer = 0
        On Error Resume Next
        Console.WriteLine(10 \ z)
        Console.WriteLine("after")
        On Error GoTo 0
    End Sub
    Sub B()
        On Error GoTo Handler
        Console.WriteLine("b1")
        Dim q As Integer = 5
        Console.WriteLine(q \ (q - 5))
        Console.WriteLine("not")
        Exit Sub
Handler:
        Console.WriteLine("handled")
    End Sub
    Sub Main()
        A()
        B()
        Console.WriteLine("end")
    End Sub
End Module

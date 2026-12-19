' EXPECT: 3
Imports System
Delegate Function Op(a As Integer, b As Integer) As Integer
Module M
    Sub Main()
        Dim f As Op = Function(a, b) a + b
        Console.WriteLine(f(1, 2))
    End Sub
End Module

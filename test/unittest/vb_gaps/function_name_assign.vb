' EXPECT: 7
Imports System

Module M
    Function F() As Integer
        F = 7
    End Function
    Sub Main()
        Console.WriteLine(F())
    End Sub
End Module

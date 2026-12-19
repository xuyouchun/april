' EXPECT: 0
Imports System

Module M
    Function F() As Integer
        Exit Function
    End Function
    Sub Main()
        Console.WriteLine(F())
    End Sub
End Module

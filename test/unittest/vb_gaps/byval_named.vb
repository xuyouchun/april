' EXPECT: -1
Imports System

Module M
    Function F(ByVal a As Integer, ByVal b As Integer) As Integer
        Return a - b
    End Function
    Sub Main()
        Console.WriteLine(F(b:=2, a:=1))
    End Sub
End Module

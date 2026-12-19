' EXPECT: 1
Imports System
Interface I(Of Out T)
    Function Get1() As T
End Interface
Module M
    Sub Main()
        Console.WriteLine(1)
    End Sub
End Module

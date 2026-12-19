' EXPECT: Green|2
Imports System
Enum Color As Integer
    Red = 1
    Green = 2
End Enum
Module M
    Sub Main()
        Console.WriteLine(Color.Green)
        Console.WriteLine(CInt(Color.Green))
    End Sub
End Module

' EXPECT: 21
Imports System

Module M

    Sub Main()
        Dim a As UInteger = 3
        Dim b As Long = 4L
        Dim c As Byte = 5
        Dim d As Short = 6S
        Dim e As Double = 1.5R
        Dim f As Double = 1.5R
        Console.WriteLine(a + b + c + d + e + f)
    End Sub
End Module

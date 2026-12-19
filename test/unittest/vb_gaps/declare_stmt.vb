' EXPECT: True
Imports System
Imports System.Runtime.InteropServices
Module M
    Declare Function GetTickCount Lib "kernel32" () As Integer
    Sub Main()
        Console.WriteLine(GetTickCount() > 0)
    End Sub
End Module

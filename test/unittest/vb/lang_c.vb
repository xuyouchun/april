Import System
Imports System
Imports Language c

Module Program
    <EntryPoint>
    Sub Main()
        Dim x As Integer = 5
        Dim p As Integer* = &x
        *p = *p + 2
        Console.WriteLine(x)
        Console.WriteLine(SizeOf(Integer))
    End Sub
End Module

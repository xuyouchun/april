' EXPECT: False|3
Imports System

Module M

    Sub Main()
        Dim x As Integer? = Nothing
        Console.WriteLine(x.HasValue)
        x = 3
        Console.WriteLine(x.Value)
    End Sub
End Module

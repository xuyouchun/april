' EXPECT: 3|ABC|bcd|ab
Imports System

Module M

    Sub Main()
        Console.WriteLine(Len("abc"))
        Console.WriteLine(UCase("abc"))
        Console.WriteLine(Mid("abcdef", 2, 3))
        Console.WriteLine(Left("abc", 2))
    End Sub
End Module

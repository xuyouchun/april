' EXPECT: 1
Imports System
<Obsolete("c")>
Class A
End Class
Module M
    <Obsolete("x")>
    Sub Old()
    End Sub
    Sub Main()
        Console.WriteLine(1)
    End Sub
End Module

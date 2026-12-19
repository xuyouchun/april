' EXPECT: 1|2
Imports System
Imports System.Collections
Module M
    Iterator Function Gen() As IEnumerable(Of Integer)
        Yield 1
        Yield 2
    End Function
    Sub Main()
        For Each x In Gen()
            Console.WriteLine(x)
        Next
    End Sub
End Module

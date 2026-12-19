' EXPECT: 4|6|10|5|3|2|1|9|1|4|25
Imports System
Imports System.Collections
Imports System.Linq
Imports Language lq
Module M
    Sub Main()
        Dim xs As Integer() = {3, 1, 2, 5}
        Dim a = From x In xs Where x > 1 OrderBy x Select x * 2
        For Each v In a
            Console.WriteLine(v)
        Next
        Dim b = From x In xs OrderBy x Descending Select x
        For Each v In b
            Console.WriteLine(v)
        Next
        Dim c = From x In xs Let y = x * x Select y
        For Each v In c
            Console.WriteLine(v)
        Next
    End Sub
End Module

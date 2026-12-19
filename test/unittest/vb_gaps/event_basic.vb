' EXPECT: 5
Imports System
Class C
    Public Event Changed(x As Integer)
    Sub Fire()
        RaiseEvent Changed(5)
    End Sub
End Class
Module M
    Sub OnC(x As Integer)
        Console.WriteLine(x)
    End Sub
    Sub Main()
        Dim c As New C()
        AddHandler c.Changed, AddressOf OnC
        c.Fire()
        RemoveHandler c.Changed, AddressOf OnC
    End Sub
End Module

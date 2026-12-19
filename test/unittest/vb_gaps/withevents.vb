' EXPECT: h
Imports System
Class C
    Public Event Changed()
    Sub Fire()
        RaiseEvent Changed()
    End Sub
End Class
Class H
    Dim WithEvents src As New C()
    Sub OnChanged() Handles src.Changed
        Console.WriteLine("h")
    End Sub
    Sub Go()
        src.Fire()
    End Sub
End Class
Module M
    Sub Main()
        Dim h As New H()
        h.Go()
    End Sub
End Module

' EXPECT: 1
Imports System
Class C
    Private h As Action
    Public Custom Event E As Action
        AddHandler(v As Action)
            h = v
        End AddHandler
        RemoveHandler(v As Action)
            h = Nothing
        End RemoveHandler
        RaiseEvent()
        End RaiseEvent
    End Event
End Class
Module M
    Sub Main()
        Console.WriteLine(1)
    End Sub
End Module

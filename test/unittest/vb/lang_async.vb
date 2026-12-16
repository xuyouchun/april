Import System
Imports System
Imports System.Threading.Tasks
Imports Language async

Module Program
    Function Twice(n As Integer) As Task(Of Integer)
        Await Task.Delay(1)
        Return n * 2
    End Function

    <EntryPoint>
    Sub Main()
        Dim t = Twice(21)
        Console.WriteLine(t.Result)
    End Sub
End Module

' EXPECT: 1
Imports System
Imports Language async
Imports System.Threading.Tasks
Module M
    Async Function F() As Task(Of Integer)
        Return Await Task.FromResult(1)
    End Function
    Sub Main()
        Console.WriteLine(F().Result)
    End Sub
End Module

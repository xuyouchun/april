Import System
Imports System
Imports Language patterns

Module Program
    Function Kind(n As Integer) As String
        Return n Switch { 1 => "one", > 5 And < 10 => "mid", >= 10 => "big", _ => "other" }
    End Function

    <EntryPoint>
    Sub Main()
        Dim n As Integer = 7
        Dim o As Object = "hello"
        Dim s As String = "abcd"
        Dim none As Object = Nothing
        Console.WriteLine(n Is > 3 And < 10)
        Console.WriteLine(n Is Not 5)
        Console.WriteLine(o Is String And Not Nothing)
        Console.WriteLine(o Is Integer Or Nothing)
        Console.WriteLine(none Is Not Nothing)
        Console.WriteLine(s Is { Length: > 3 })
        Console.WriteLine(Kind(1) & "," & Kind(7) & "," & Kind(12) & "," & Kind(3))
        Select Case n
            Case > 5 And < 9
                Console.WriteLine("case mid")
            Case Else
                Console.WriteLine("else")
        End Select
    End Sub
End Module

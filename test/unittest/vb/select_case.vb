Import System
Imports System

Module Program
    Function Classify(n As Integer) As String
        Select Case n
            Case 0
                Return "zero"
            Case 1 To 5
                Return "low"
            Case 6, 7, 10 To 20
                Return "mid"
            Case Is >= 100
                Return "huge"
            Case Is < 0
                Return "negative"
            Case Else
                Return "other"
        End Select
    End Function

    <EntryPoint>
    Sub Main()
        Console.WriteLine(Classify(0) & "," & Classify(3) & "," & Classify(7) & "," & Classify(15))
        Console.WriteLine(Classify(100) & "," & Classify(-4) & "," & Classify(50) & "," & Classify(5))
    End Sub
End Module

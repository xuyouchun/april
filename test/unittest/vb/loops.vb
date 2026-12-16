Import System
Imports System

Module Program
    Function Name(n As Integer) As String
        Select Case n
            Case 1
                Return "one"
            Case 2, 3
                Return "few"
            Case Else
                Return "many"
        End Select
    End Function

    <EntryPoint>
    Sub Main()
        Dim total As Integer = 0
        For i As Integer = 1 To 5
            total += i
        Next
        Console.WriteLine(total)

        For j = 10 To 1 Step -3
            Console.Write(j)
            Console.Write(" ")
        Next
        Console.WriteLine()

        Dim k As Integer = 0
        Do While k < 3
            k += 1
        Loop
        Do
            k += 10
        Loop Until k > 30
        Console.WriteLine(k)

        For Each w As String In "a b c".Split(" ")
            Console.Write(w)
        Next
        Console.WriteLine()

        Console.WriteLine(Name(1) & Name(3) & Name(9))

        Try
            Throw New Exception("boom")
        Catch ex As Exception
            Console.WriteLine(ex.Message)
        Finally
            Console.WriteLine("done")
        End Try

        For m As Integer = 1 To 10
            If m = 2 Then
                Continue For
            End If
            If m > 4 Then
                Exit For
            End If
            Console.Write(m)
        Next
        Console.WriteLine()
    End Sub
End Module

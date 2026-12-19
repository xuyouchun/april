' EXPECT: big
Imports System

Module M

    Sub Main()
        Dim x As Integer = 5
        Select Case True
            Case x > 3
                Console.WriteLine("big")
            Case Else
                Console.WriteLine("small")
        End Select
    End Sub
End Module

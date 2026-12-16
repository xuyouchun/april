Import System
Imports System

Public Class Res
    Implements IDisposable
    Public Sub Dispose()
        Console.WriteLine("disposed")
    End Sub
End Class

Module Program
    Function Check(a As Integer, b As Integer) As String
        If a = b Then Return "eq"
        Return "ne"
    End Function

    Sub Early(n As Integer)
        If n > 0 Then
            Console.WriteLine("positive")
            Exit Sub
        End If
        Console.WriteLine("not positive")
    End Sub

    <EntryPoint>
    Sub Main()
        Console.WriteLine(7 \ 2)
        Console.WriteLine(7 Mod 2)
        Console.WriteLine("a" & "b" & 1)
        Console.WriteLine(1 <> 2)
        Console.WriteLine(True And False)
        Console.WriteLine(True Or False)
        Console.WriteLine(True Xor True)
        Console.WriteLine(1 = 1 AndAlso 2 > 1)
        Console.WriteLine(1 = 2 OrElse 3 >= 3)
        Console.WriteLine(2 + 3 * 4 - 1)
        Console.WriteLine((2 + 3) * 4)
        Dim o As Object = Nothing
        Console.WriteLine(o Is Nothing)
        Console.WriteLine(o IsNot Nothing)
        Dim n As Integer = 5
        n -= 2
        n *= 3
        n \= 2
        Console.WriteLine(n)
        Early(1)
        Early(0)
        Using r As Res = New Res()
            Console.WriteLine("inside")
        End Using
        Dim lk As Object = New Object()
        SyncLock lk
            Console.WriteLine("locked")
        End SyncLock
        Const Limit As Integer = 3
        Console.WriteLine(Limit)
    End Sub
End Module

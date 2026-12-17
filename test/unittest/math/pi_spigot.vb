' The first 1000 decimal digits of pi, by the spigot algorithm of Rabinowitz and Wagon.
'
' pi = 2 + 1/3 * (2 + 2/5 * (2 + 3/7 * (2 + ...))): the digits are the carries of a mixed radix number, whose
' digit i has the base 2i + 1. The array holds the digits of that number; every turn multiplies it by 10 and
' normalizes it from the right, and the carry that is left at the leftmost digit is the next digit of pi.
' A carry of 9 or 10 can still be changed by the next ones, so a digit is held back (predigit) until it is sure.
'
' The output: "3.", the digits in lines of 50, "done". The program uses no library of big numbers.

Imports Package System
Imports System

Module Program
    Const Digits As Integer = 1000
    Const PerLine As Integer = 50

    ' The digits of pi: the first one is the 3, then Count digits of the fraction.
    Function ComputePi(count As Integer) As Integer()
        ' 10 / 3 turns more than digits are needed, the extra ones make the last digit sure.
        Dim turns As Integer = count + 6
        Dim size As Integer = turns * 10 \ 3 + 1
        Dim a(size) As Integer
        For i As Integer = 1 To size
            a(i) = 2
        Next

        Dim result(count) As Integer
        Dim made As Integer = 0
        Dim predigit As Integer = 0
        Dim nines As Integer = 0
        Dim first As Boolean = True

        For turn As Integer = 1 To turns
            Dim q As Integer = 0
            For i As Integer = size To 1 Step -1
                Dim x As Integer = 10 * a(i) + q * i
                a(i) = x Mod (2 * i - 1)
                q = x \ (2 * i - 1)
            Next
            a(1) = q Mod 10
            q = q \ 10

            If q = 9 Then
                nines += 1
            Else
                Dim carry As Integer = 0
                If q = 10 Then carry = 1

                ' Put the held back digit (increased by the carry), then the nines (zeros if the carry went through them).
                If Not first AndAlso made <= count Then
                    result(made) = predigit + carry
                    made += 1
                End If
                first = False

                For k As Integer = 1 To nines
                    If made <= count Then
                        result(made) = (9 + carry) Mod 10
                        made += 1
                    End If
                Next
                nines = 0

                If carry = 1 Then predigit = 0 Else predigit = q
            End If
        Next

        Return result
    End Function

    <EntryPoint>
    Sub Main()
        Dim d As Integer() = ComputePi(Digits)
        Console.WriteLine(d(0) & ".")

        Dim line As String = ""
        For i As Integer = 1 To Digits
            line &= d(i)
            If i Mod PerLine = 0 Then
                Console.WriteLine(line)
                line = ""
            End If
        Next
        If line <> "" Then Console.WriteLine(line)
        Console.WriteLine("done")
    End Sub
End Module

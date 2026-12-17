' The first 1000 decimal digits of pi, by the series of Ramanujan:
'
'   1 / pi = (2 * sqrt(2) / 9801) * sum(k >= 0) (4k)! (1103 + 26390 k) / ((k!)^4 * 396^(4k))
'
' Each term gives about 8 digits, so 135 terms are more than enough. The numbers are fixed point
' numbers with limbs of base 10000 (an array of Long, the first limbs are the fraction), so the
' program does not need a library of big numbers: the terms are made one from the other with small
' multiplications and divisions, the square root of 2 and the division at the end are made by the
' method of Newton, with the multiplication of two numbers.

Imports System

Module Pi
    ' The base of the limbs, and the count of the limbs of the fraction: 4 digits for a limb,
    ' 260 limbs are 1040 digits, 40 digits more than the digits that are printed.
    Const Base As Long = 10000
    Const Frac As Integer = 260
    Const Size As Integer = Frac + 2

    ' The number of an integer, that is less than Base * Base.
    Function Make(value As Long) As Long()
        Dim a(Size - 1) As Long
        a(Frac) = value Mod Base
        a(Frac + 1) = value \ Base
        Return a
    End Function

    ' The number of a Double, it is about 15 digits.
    Function FromDouble(value As Double) As Long()
        Dim a(Size - 1) As Long

        Dim whole As Long = CType(value, Long)
        a(Frac) = whole Mod Base
        a(Frac + 1) = whole \ Base

        Dim fraction As Double = value - CType(whole, Double)
        For k As Integer = Frac - 1 To Frac - 5 Step -1
            fraction = fraction * 10000.0
            Dim limb As Long = CType(fraction, Long)
            a(k) = limb
            fraction = fraction - CType(limb, Double)
        Next

        Return a
    End Function

    Function ToDouble(a As Long()) As Double
        Dim value As Double = 0.0
        For k As Integer = Size - 1 To Frac - 5 Step -1
            value = value * 10000.0 + CType(a(k), Double)
        Next

        For k As Integer = 0 To 4
            value = value / 10000.0
        Next

        Return value
    End Function

    Function AddNumbers(a As Long(), b As Long()) As Long()
        Dim r(Size - 1) As Long
        Dim carry As Long = 0

        For k As Integer = 0 To Size - 1
            Dim v As Long = a(k) + b(k) + carry
            r(k) = v Mod Base
            carry = v \ Base
        Next

        Return r
    End Function

    ' a - b, a is not less than b.
    Function SubNumbers(a As Long(), b As Long()) As Long()
        Dim r(Size - 1) As Long
        Dim borrow As Long = 0

        For k As Integer = 0 To Size - 1
            Dim v As Long = a(k) - b(k) - borrow
            If v < 0 Then
                v = v + Base
                borrow = 1
            Else
                borrow = 0
            End If

            r(k) = v
        Next

        Return r
    End Function

    Function MulSmall(a As Long(), m As Long) As Long()
        Dim r(Size - 1) As Long
        Dim carry As Long = 0

        For k As Integer = 0 To Size - 1
            Dim v As Long = a(k) * m + carry
            r(k) = v Mod Base
            carry = v \ Base
        Next

        Return r
    End Function

    Function DivSmall(a As Long(), d As Long) As Long()
        Dim r(Size - 1) As Long
        Dim rest As Long = 0

        For k As Integer = Size - 1 To 0 Step -1
            Dim v As Long = rest * Base + a(k)
            r(k) = v \ d
            rest = v Mod d
        Next

        Return r
    End Function

    ' a * b: the product has twice the limbs of the fraction, the lower ones are cut.
    Function MulNumbers(a As Long(), b As Long()) As Long()
        Dim wide(Size * 2 - 1) As Long

        For i As Integer = 0 To Size - 1
            If a(i) = 0 Then Continue For

            For j As Integer = 0 To Size - 1
                wide(i + j) = wide(i + j) + a(i) * b(j)
            Next
        Next

        Dim carry As Long = 0
        For k As Integer = 0 To Size * 2 - 1
            Dim v As Long = wide(k) + carry
            wide(k) = v Mod Base
            carry = v \ Base
        Next

        Dim r(Size - 1) As Long
        For k As Integer = 0 To Size - 1
            r(k) = wide(k + Frac)
        Next

        Return r
    End Function

    ' The sum of the series: sum of (4k)! (1103 + 26390 k) / ((k!)^4 396^(4k)), each term is made
    ' from the one before.
    Function Series(terms As Integer) As Long()
        Dim term As Long() = Make(1)
        Dim sum As Long() = Make(1103)

        For k As Integer = 1 To terms
            Dim n As Long = 4 * k
            term = MulSmall(term, n)
            term = MulSmall(term, n - 1)
            term = MulSmall(term, n - 2)
            term = MulSmall(term, n - 3)

            For i As Integer = 0 To 3
                term = DivSmall(term, k)
                term = DivSmall(term, 396)
            Next

            sum = AddNumbers(sum, MulSmall(term, 1103 + 26390 * k))
        Next

        Return sum
    End Function

    ' 1 / sqrt(2), by the iteration y = y * (3 - 2 y y) / 2: the digits are twice at each step.
    Function InverseSqrt2() As Long()
        Dim y As Long() = FromDouble(0.70710678118654752440)

        For round As Integer = 0 To 9
            Dim y2 As Long() = MulSmall(MulNumbers(y, y), 2)
            y = DivSmall(MulNumbers(y, SubNumbers(Make(3), y2)), 2)
        Next

        Return y
    End Function

    ' 1 / x, by the iteration y = y * (2 - x y).
    Function Reciprocal(x As Long()) As Long()
        Dim y As Long() = FromDouble(1.0 / ToDouble(x))

        For round As Integer = 0 To 9
            y = MulNumbers(y, SubNumbers(Make(2), MulNumbers(x, y)))
        Next

        Return y
    End Function

    ' The digits of the fraction as text, 4 for a limb.
    Function Digits(a As Long()) As String
        Dim text As String = ""

        For k As Integer = Frac - 1 To 0 Step -1
            Dim limb As String = a(k).ToString()
            While limb.Length < 4
                limb = "0" & limb
            End While

            text = text & limb
        Next

        Return text
    End Function

    Sub Main()
        Dim sum As Long() = Series(135)

        ' pi = 9801 / (2 sqrt(2) sum) = 9801 * (1 / (2 * 2 * (1 / sqrt(2)) * sum)).
        Dim divisor As Long() = MulSmall(MulNumbers(InverseSqrt2(), sum), 4)
        Dim pi As Long() = MulSmall(Reciprocal(divisor), 9801)

        ' 1 / sqrt(2) * 4 is 2 sqrt(2): the divisor is 2 sqrt(2) * sum.
        Console.WriteLine(pi(Frac).ToString() & ".")

        Dim text As String = Digits(pi)
        For line As Integer = 0 To 19
            Console.WriteLine(text.Substring(line * 50, 50))
        Next

        Console.WriteLine("done")
    End Sub
End Module

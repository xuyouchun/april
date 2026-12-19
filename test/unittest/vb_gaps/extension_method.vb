' EXPECT: 6
Imports System
Imports System.Runtime.CompilerServices
Module E
    <Extension()>
    Function Dbl(x As Integer) As Integer
        Return x * 2
    End Function
End Module
Module M
    Sub Main()
        Console.WriteLine(3.Dbl())
    End Sub
End Module

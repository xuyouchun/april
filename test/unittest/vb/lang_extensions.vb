Import System
Imports System
Imports Language extensions

Module Program
    Extension(s As String)
        Public Function Twice() As String
            Return s & s
        End Function
        Public ReadOnly Property Len As Integer
            Get
                Return s.Length
            End Get
        End Property
    End Extension

    <EntryPoint>
    Sub Main()
        Console.WriteLine("ab".Twice())
        Console.WriteLine("abc".Len)
    End Sub
End Module

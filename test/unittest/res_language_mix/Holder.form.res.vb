Imports System
Imports System.Resources

Partial Public Class Holder
    Public Name As String = "vb part"

    Public Shared Function FromVb(n As Integer) As String
        Return Resources.hello & n.ToString()
    End Function

    Partial Public NotInheritable Class Resources
        Public Shared Function Twice() As String
            Return hello & hello
        End Function
    End Class
End Class

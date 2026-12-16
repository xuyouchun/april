Import System
Imports System

Module Program
    Function Twice(x As Integer) As Integer
        Return x * 2
    End Function

    <EntryPoint>
    Sub Main()
        Dim o As Object = "text"
        Dim s As String = CType(o, String)
        Console.WriteLine(s)
        Dim t As String = TryCast(o, String)
        Console.WriteLine(t)
        Dim n As Object = TryCast(o, Exception)
        Console.WriteLine(n Is Nothing)
        Console.WriteLine(TypeOf o Is String)
        Console.WriteLine(TypeOf o IsNot String)
        Console.WriteLine(GetType(String).Name)
        Console.WriteLine(If(1 > 2, "yes", "no"))
        Dim z As String = Nothing
        Console.WriteLine(If(z, "default"))
        Dim f As Func(Of Integer, Integer) = Function(x) x + 1
        Console.WriteLine(f(41))
        Dim g As Func(Of Integer, Integer) = AddressOf Twice
        Console.WriteLine(g(4))
        Dim a As Integer() = New Integer() {5, 6, 7}
        Console.WriteLine(a.Length)
        Console.WriteLine(DirectCast(o, String).Length)
    End Sub
End Module

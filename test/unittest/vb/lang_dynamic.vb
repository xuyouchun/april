Import System
Imports System
Imports System.Runtime.Dynamic
Imports Language dynamic

Module Program
    <EntryPoint>
    Sub Main()
        Dim d As dynamic = New ExpandoObject()
        d.Name = "ann"
        d.Age = 30
        Dim n As Integer = d.Age
        Console.WriteLine(d.Name & ":" & n)
    End Sub
End Module

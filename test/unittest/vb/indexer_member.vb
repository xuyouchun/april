Imports System
Imports System.Collections

Class Bag
    Public Items As List(Of Integer) = New List(Of Integer)()
    Public Names As Dictionary(Of String, Integer) = New Dictionary(Of String, Integer)()

    Sub Fill()
        Items.Add(4)
        Items.Add(6)
        Me.Names("x") = 2
        Me.Names("x") += 5
        Me.Items(0) = Me.Items(1) + 1
    End Sub
End Class

Module Program
    <EntryPoint>
    Sub Main()
        Dim b As Bag = New Bag()
        b.Fill()
        b.Items(1) += 10
        b.Names("y") = b.Items(0) * 2
        Console.WriteLine(b.Items(0) & "," & b.Items(1) & "," & b.Names("x") & "," & b.Names("y"))
        Dim f As Func(Of Integer) = Function() b.Items(1) + b.Names("x")
        Console.WriteLine(f())
    End Sub
End Module

' EXPECT: xy
Imports System

Module M

    Sub Main()
        Using a As New IO.StringReader("x"), b As New IO.StringReader("y")
            Console.WriteLine(a.ReadToEnd() & b.ReadToEnd())
        End Using
    End Sub
End Module

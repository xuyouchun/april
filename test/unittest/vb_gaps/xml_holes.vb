' EXPECT: <item id="5">|  <name>box</name>|</item>|Ann|lt
Imports System
Imports System.Text.Xml.Linq
Module M
    Class P
        Public Name As String = "Ann"
    End Class
    Function Make(n As Integer, t As String) As XElement
        Return <item id="<%= n %>"><name><%= t %></name></item>
    End Function
    Sub Main()
        Dim p As New P()
        Dim x = Make(5, "box")
        Console.WriteLine(x.ToString())
        Dim y = <person><%= p.Name %></person>
        Console.WriteLine(y.Value)
        If 1 < 2 Then Console.WriteLine("lt")
    End Sub
End Module

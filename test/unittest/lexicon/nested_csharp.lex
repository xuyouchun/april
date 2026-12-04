# literals: code
name  = [a-z]+ ;
space skip = [ \t\r\n]+ ;
body  = nested("{", "}", csharp) when prev in ("code") ;

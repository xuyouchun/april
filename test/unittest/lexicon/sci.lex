# literals: + - * / .* ./ .^ ^ ( ) [ ] , ; = == <= >= < > ' : for end
digit    fragment = [0-9] ;
space    skip     = [ \t\r\n]+ ;
comment  skip     = "%" [^\n]* ;
block    skip     = nested("/*", "*/") ;
number            = digit+ ("." digit+)? ([eE] [+\-]? digit+)? ;
name              = [A-Za-z_] [A-Za-z0-9_]* ;
string            = "\"" ([^"\\] | "\\" .)* "\"" ;
transpose         = "'" when prev in (name, number, ")", "]", "'") and not space_before ;

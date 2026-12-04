# literals: tokens
name  = [a-z]+ ;
space skip = [ \t\r\n]+ ;
body  = nested("{", "}", lexicon) when prev in ("tokens") ;

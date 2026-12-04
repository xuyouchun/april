# literals: if else <= < =
space skip = [ \n]+ ;
name = [a-z] [a-z0-9]* ;
hex = "0x" [0-9a-f]{2,4} ;
bin = "0b" [01]{3} ;
word = "ab" | "abc" | "abcd" ;

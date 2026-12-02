# String

`System.String` is a reference type, a class derived from `Object` (as in C#). It was a struct whose value was a pointer to the
characters; now a string is an object of the heap.

## Semantics

* A string is not boxed: `Object o = s` is the same reference, `o is String`, `o as String` and `(String)o` check the type of the object
  (the head of the string holds it), `T : class` accepts it, `T : struct` does not, `"s" is Struct` is false.
* `null` is not the empty string. A member of a null string (`s.Length`, `s.ToUpper()`) raises `NullReferenceException`, in the
  interpreter, in the JIT and in the native programs. `new String[n]` has nulls.
* What takes a null string as an argument takes it as nothing: `+`, `String.Concat`, `String.Format("{0}", s)` and the interpolated
  strings; `s == ""` is false for a null `s`, `String.IsNullOrEmpty(s)` is true.

## Memory

```
[type of the object 8][length 4][reserved 4][UTF-16 characters][0]
                       ^ the reference (the value of a String) points here
```

* The type is at `reference - 8`, as the type of any object (`mm::get_object_type`). The characters are at `reference + 8` (`rt.h`:
  `rt_string_object_of`, `rt_string_chars_of`). The functions of C++ of the library work with the pointer to the first character
  (`const rt_char_t *`); the boundary is `rt_arg_t<const rt_char_t *>` (`rtlib.h`): a string argument is read as the characters, a
  result is written as the object.
* The type slot (`rt_string_type_slot`) and the empty string are in `rt.cpp` (one for all the libraries). The interpreter sets the
  type when it starts (`rt_set_string_type`, and the strings of the pool of the context: `rt_spool_t::set_string_type`); a native
  program gets it from its `main` (`april_native_set_string_type`, the descriptor of `System.String`). The literals of a native
  module are globals `<{ ptr type, [i16 x n] }>` that refer to that descriptor.
* The strings are atomic cells of the collector (no references inside); an interior pointer keeps the cell alive.
* The tables of reflection of the native programs keep the names as pointers to the characters (the library reads them as texts);
  `Reflection_GetInfoName` gives the object, and the names of the types and the values of the attributes are objects.

## What changed in the compiler and the runtime

No box or unbox of a string anywhere (a generic param of a string is a reference, the reflection value kind of a string field is
`reference`, an attribute argument that is a string is the string, `Tuple.Get` of a string item is the item). The conversion of an
`xil_type_t::string` to an `object` is the same value. The size of a generic value that a call returns and is dropped is the size
of the variable (a reference is a pointer, not the object).

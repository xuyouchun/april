# ref returns and ref locals

A method (the getter of a property, an indexer) can return a reference to a variable, and a local variable can be a reference to
one: the variable is read, assigned and changed through it.

```csharp
static ref Int32 At(Int32[] a, Int32 i) => ref a[i];

At(arr, 1) = 5;                  // arr[1] = 5
At(arr, 1) += 10;                // arr[1] += 10
At(arr, 2)++;
Add(ref At(arr, 0), 7);          // passed as a ref argument
Int32 v = At(arr, 1);            // read

ref Int32 r = ref arr[2];        // r is arr[2]
r = 9;  r++;
ref P p = ref holder.Pt;         // a struct: p.X = 3 changes holder.Pt
```

```csharp
class Buf
{
    Int32[] items = new Int32[5];
    public ref Int32 this[Int32 i] => ref items[i];        // b[1] = 5, b[1] += 1, Bump(ref b[1])
    public ref Int32 Single => ref single;                  // ref property
}
```

`Math.Max(ref a, ref b)` and `Math.Min(ref a, ref b)` give the larger (smaller) of two variables: `Math.Max(ref a, ref b) = 0;`.
The indexer of `Span<T>` is a ref one: `span[i].X = 1` changes the item of a span of structs.

## What can be returned, what it is

`return ref x;` (or `=> ref x`) returns the address of a variable that lives after the method: a field, an element of an array, a
ref param, a static field, the result of another method that returns ref (and `ref this[...]`). A local variable, or a param that
is not a ref, or a field of a struct that is one of them, is an error (the compiler tells it). A method that returns ref T has to
return with `ref`, and the others cannot (AP5327).

`ref T` is the type `System.Ref<T>` (`[Internal]`, a pointer of the machine); the compiler makes it, the programs do not write it.
The call is a `T` for the program: it is a variable that can be read, assigned (`M() = v`), changed (`M() += 1`, `M()++`), passed as
a `ref` argument (`F(ref M())`) and its members are used (`M().X = 1`, `M().Inc()` of a struct).

## How it is made

* The call returns the address (an 8 bytes pointer, in the three ways to run the code). The one who uses the value reads the
  content of the address (`push ptr_content`), a struct is used by its address.
* `M() = v`, `M() += v`, `M()++`: the address is kept in a temp local variable of the method (`System.Ptr`), the expression is
  compiled again for the read with the temp (the method is called once), and the value is stored through the address
  (`pop ptr_content`). The same for `o[i]` and `o.P` of a getter that returns ref.
* `ref T r = ref x;` where `x` is a variable (a local, a param, a field of this) is another name of `x` (no code). Where `x` is an
  element, a field of an object, a call or an indexer, `r` keeps the address in a temp local variable of the method and the uses
  of `r` read and write through it (the variable is made each time that the statement runs: a loop gives a new `r` each time).
* The type of the getter of a ref property is made when the types of the program are known (`post_confirm` is not needed: the
  name of the type is a `general_type_name_ast_node_t` with `is_ref_wrapper`, that is resolved in the step `confirm`).

## Limits

* A ref local variable (another name of a variable, or one that keeps an address) cannot be used by a lambda: the compiler tells it
  (AP5202, it made a wrong value or a body that is not valid). In an iterator it works; an async method is not checked.
* `return ref F(ref x);` where `x` is a local variable, a param that is not a ref, or a field of a struct that is one of them is an error
  too: the call can return the reference that it gets.
* The temp local that has the address is a `Ptr`: the collector does not see it as a reference. The object that has the variable
  (the array, the object of the field) is alive while the method has a name for it (a local or a param), not when only the temp
  has it (`At(MakeArray(), 1) += 1` can lose the array to a collection between the call and the store).
* A ref property or indexer has no setter (the getter is the way to assign).
* Public fields of the types of another assembly are not accessible (the writer of the assemblies has no field references): this
  is not a limit of ref, it is how the assemblies are now (the types of the library have properties).

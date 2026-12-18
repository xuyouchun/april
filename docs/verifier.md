# The verifier of method bodies

`modules/exec/verifier.{h,cpp}` checks the body of a method (the xils, the variable table, the switch tables, the protected blocks)
before the interpreter makes commands of it, so that a body of a wrong format is refused with a message, and does not crash the runtime.
It is called once for each body, by `method_parser_t` (`parser.cpp`, `__initialize_ex`), when the method is first parsed (not for
the whole library: the methods that are never run are never checked).

```
APRIL_VERIFY=full   april run prog.apl      # check every body before it is run
APRIL_VERIFY=none   april run prog.apl      # no check
```

The default is `full`. `april dump verify x.apl` checks all the methods of an assembly, without running it (the exit code is 1 when one is not valid):

```
april dump verify bin/lib/System.apl        # 10035 methods checked, 0 not valid
```

A body that is not valid stops the run with `the method 'X' is not valid: xil N: <what>`.

## What is checked

| Check | Rule |
|---|---|
| Structure | every xil is complete and has a known command (a body that is cut short or has a wrong command is refused, it is not read past its end) |
| Jumps | a jump, a row of a switch table and its default go to a xil of the method (or to its end); the table of a switch exists |
| Blocks | a protected block lies inside the method, and its entry point is a xil of it |
| Variables | the variable of a xil is in the table of the method |
| Stack | where the depth of the stack is known, a xil does not take more values than there are; the paths that meet at a xil have the same depth |
| Assignment | a local variable has a value on every path before it is read (see below) |

### The stack

The depth is followed through the xils whose effect is known: push of a constant, a variable, an address, a field or an item of an array; pop to a
variable, a field, an address or an item; the arithmetic, the compare, the logic and the bit commands; the jumps; `ret` and `throw`; `box`, the casts; `stack_alloc`;
`new` of a class and `new array` (a length for each dimension); and the calls of a method that is not generic (static, instance and virtual
calls: the arguments and the object are taken, a value is put unless the method returns void). The effect of a call, of an array item and of a `new` is read from the
types (`make_call_effect`, it is given by the parser, with the analyzer of the method); a generic caller has none of these, because its types are those of an instance.

What is *not* known on purpose, because the xil does not tell it: the copy of an object (the destination stays when it is the place that `stack_alloc` made, and does not when it
is an address), the constructor of a struct (the same), the `new` of a struct, the generic copy, a generic or internal call. They make the depth *unknown*, and the check goes on
without it until the flow meets a path that knows it. So the check never refuses a body because of a xil that it does not model; each effect that was added had to give no
report on System.apl, System.ScientificComputing.apl and the test programs (the copy and the constructor of a struct were taken back because they did).

How much is known: `april dump verify bin/lib/System.apl` ends with the count of the xils, and the ones that the depth is known at (60% of the 222693 of the
library, 22% of System.ScientificComputing); `APRIL_VERIFY_STATS=1` adds the kinds of the xils that stopped the depth most often. `APRIL_VERIFY_TRACE=1`
prints the depth at each xil that is walked. A library that is not a program is checked with `april dump verify bin/lib/System.ScientificComputing.apl`.

### The assignment of the variables

A flow analysis over the xils: the set of the variables that have a value on all the paths, joined (intersection) where the paths meet.
The parameters have their values from the start; the address of a variable (`push local_addr`) is a write (the callee, `out`, the struct that is
made in place). A handler of a protected block starts with what its protected code had at its begin.

A pointer is not asked to have a value (unsafe code): a variable of the xil type `arch_uint` (`Ptr`, and `NUInt` too).

The compilers make flows that a plain analysis cannot follow: the value of `x is T t && t > 3` is a constant false on the paths where `t`
has no value, and a `switch` on a local that the cases set. So the analysis keeps apart the flows that differ by the constants that they know
(the value at the top of the stack, the local variables that were set to a constant; up to 24 for a xil, then they are joined), and a
`jmp true/false` or a `switch` that tests a known value goes the one way. `!c` of a constant is a constant, and the value that is left by
`duplicate; jmp` is known on each of the two edges.

## What is not checked yet

- the types of the values of fields and arrays, and of the arguments of a struct (the primitive values, the arguments of a call and the value that `ret` returns are checked: see "Types of the stack");
- the effect of a generic call, an internal call, the xils of a struct (copy, constructor, new): they need to know how the place of the struct was made;
- the metadata of the assembly (the tables, the references, the hierarchy of the types);
- the stamp for a body that was verified (see "To do"), and the generic bodies once for all of their instances.

## To do

1. to follow what a slot of the stack is (a value, the place of a struct, an address) to model the copy and the constructor of a struct; then the rest of the types of the stack;
2. the default `APRIL_VERIFY=full` for an assembly that april did not make, after the corpus runs with no false report;
3. the metadata checks of the assembly (when it is loaded);
4. a stamp in the cache (the hash of the file and the version of the verifier) to not verify the same file again.


## Types of the stack

Where the depth is known, each slot also has an xil type (or "not known": calls, fields, arrays and the mixed arithmetic leave it so).
`push` of a constant, local or argument gives its type, `convert` the target type, `duplicate` the type of the value, an arithmetic
command of two equal types that type. The values that `pop local/argument`, `convert`, `al` and `cmp` take must be of the type that the xil
names. The types are compared by what a slot is: integers of up to 32 bits are one class (they are widened), the 64-bit and the pointer-wide
integers (`int64`, `uint64`, `arch_int`, `arch_uint`) another (the compiler adds a pointer to an `int64`), `float`, `double` and `object` each
one. Two paths that bring different types to a xil make the slot "not known".

The arguments of a call are checked against the parameters of the method (a `ref` or `out` parameter is an address: `arch_uint`; a struct, a
generic param, `params` and a generic callee are not checked), and `ret` against the return type of the method (not for a generic method or a
method of a generic type). A call leaves the value of the return type.

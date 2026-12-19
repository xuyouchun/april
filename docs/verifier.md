# The verifier of method bodies

`modules/verify` (the library `april_verify`, header `include/modules/verify.h`) checks the body of a method (the xils, the variable table, the switch tables, the protected blocks)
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
`new` of a class and `new array` (a length for each dimension); and the calls (static, instance, virtual and internal calls, with `params`: the arguments and the object are taken, a value is put unless the method returns void; a struct that is returned is written at an address that is one more argument, and nothing is put). The effect of a call, of an array item and of a `new` is read from the
types (`make_call_effect`, it is given by the parser, with the analyzer of the method); a generic caller (the body of a generic method, or of a method of a generic type) has its own reading (`make_generic_call_effect`): its types are those of an instance, so they are not resolved; the counts come from the metadata of the method that is called (`rt_assembly_t::get_method_shape`: the params, the return type ref, the generic instance), and the return type ref is told by what it is (void, a class or a primitive value, a struct; a generic param is not known). A callee that is a generic method, or a method of a generic type, has the count of the params of its template, and its return type with the arguments of the call (its params are not typed).

A struct that is made on the stack is two slots: `stack_alloc` puts the region of the struct, and the address of the region above it. The copy of an object
(default and reverse) takes the two addresses and puts nothing, and the constructor of a struct takes its `this` (the address): so the region stays on the stack when it was
made by `stack_alloc`, and when the destination was the address of a variable nothing stays. (This was found after the first attempts, that counted `stack_alloc` as one
slot, had to be taken back: they made false reports on System.apl.)

What is *not* known on purpose: the `new` of a struct, the generic copy (and the other kinds of copy: store, ret, call_ret, receiver, box), the calls of a generic caller that return a generic param or a struct of a generic method, `extends` calls, the constrained calls and the commands, the
generic call that returns a struct. They make the depth *unknown*, and the check goes on without it until the flow meets a path that knows it. So the check never refuses a body because of a xil that it
does not model; each effect that was added had to give no report on System.apl, System.ScientificComputing.apl and the test programs.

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
- the effect of a call of a generic caller that returns a generic param, of an `extends` call, the `new` of a struct, the other kinds of copy;
- the layout of the fields, the bytes of the number constants, the meaning of the nodes of the generic constraints (only their ranges and operands are checked);

## To do

1. the `new` of a struct, the generic copy and the returns of a generic param; then the types of the params of a generic callee, the return type of a generic method;
2. the default `APRIL_VERIFY=full` for an assembly that april did not make, after the corpus runs with no false report;
3. a stamp in the cache (the hash of the file and the version of the verifier) was thought of and not made: the verifier of a program is lazy (a method is verified when it is first parsed), and the cost of all the 10035 methods of System.apl is about 100 ms, less than the stamp would cost (the hash of the file) and it would be a place to bypass the check.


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

## The metadata of the assembly

`__verify_metadata` (modules/rt/assembly_loader.cpp) runs when an assembly is loaded (APRIL_VERIFY=none turns it off), before the
loader builds the runtime types from the tables. It checks:

- the strings (names, namespaces) and the blocks (method bodies, resources) are inside the heap;
- the ranges of the members of a type (generic params, super types, impls, methods, properties, fields, events, typedefs, nest types) and of
  a method (generic params, params) are rows of their tables; an indirect range is a row of `range`;
- the type refs of the fields, params, super types, method refs, field refs, generic types and arguments, arrays, properties, events, typedefs, attributes
  and nest types are rows of the table that their `extra` tells (the type of a field, a param, an array, a property or an event is given), the method refs
  of the interface impls, the accessors, the attribute constructors likewise, the attribute ranges of the types, methods, fields and params are rows of `attribute`,
  and the assembly of a type ref is an assembly ref;
- the types of the assembly have no cycle of base types.

The strings are checked to end inside the heap (they are read up to a 0), the string constants too, the ranges of the conditions and constraints of the generic params, the
types of the constants that are generic arguments, the operands of the nodes of a condition. The reader of the tables refuses a table of more than 2^20 rows (the index of a ref has 20 bits; the rows were on the stack).

The verifier asks of a xil that its refs are rows of their tables (`make_ref_check`: the method of a call, the type of a new or a cast, the
field of a field access, the type of an array item or a box), that a constant has a type, that a method has xils and a body, and that no
flow goes out of the end of the method.

`test_a_broken_assembly_does_not_crash` changes four bytes of a built assembly to 0, 1 and -1 (at each 16 bytes) and runs it: it ends with an
error or runs, with no assertion or crash. The same check on every byte position of a small assembly found, and fixed, a stack overflow
(the rows of a table), three assertions of the runtime that are errors now (a method ref that has no host or no method, an assembly ref
that is not there), and a method without a body.

## The stack at the return

A method that returns a value has one value at the top at `ret` (of the type that it returns), a method that returns nothing, or a struct
(written at the address that the caller gives), has none. This is checked where the depth is known: it was an observation first (on the 20
thousand returns of System.apl and System.ScientificComputing.apl the depth was 0 or 1, and only so), then a rule.

A generic body is verified once: the verifier keeps the bodies that it has seen (by their address), and the instances of a generic method share
the body of the template.

`begin init array` and `end init array` leave the stack as it is (the array stays), `init array element` takes the value; `unbox` replaces the object by
its value. About 94% of the xils of System.apl have a known depth.

`test_the_test_programs_are_valid` verifies each 5th program of the tests (all with `APRIL_VERIFY_ALL=1`): the libraries were not enough, a wrong effect of a
generic call that returns a struct was found by a test program only.

A copy of a generic param has a known effect for the kinds that take and put the same count for each argument (box, unbox, receiver, zero, default, reverse);
`ret`, `store` and `call_ret` are a value for a reference or a number and an address for a struct, so the depth is not the same for each argument: they, and the calls
that return a generic param, are not known on purpose. A generic method has the type that it returns checked as well (from the metadata: not for a generic param),
and the arguments of the calls in its body are checked against the params of the method that is called (not for an instance of a generic method).


## Where the code is

- `modules/verify` (`april_verify.dll`, over `april_compiler`): the checks of the xils (structure, stack, variables). It knows the xils only, not the runtime: `verify_method(verify_body_t)`.
- `modules/exec/verifier.*`: what needs the runtime — the effect of a call from the signature of the method (`make_call_effect`, `make_generic_call_effect`), the checks of the refs (`make_ref_check`), the return types, and `verify_method_body` (bytes of a body).

## Generic instances and constraints

`dump verify` (and the self-check of `april build`) also checks the closed instances of generic types and generic methods (the rows of the tables `generic_type` and `generic_method`) against the declarations of their templates (`verify_generic_instances`, `modules/exec/verify_generics.cpp`):

- the count of the arguments (a `params` pack takes the rest);
- the kind of each argument: a type for a type param, a constant for a param that is a constant (`Int32 N`), and the value fits the type of the param (`Byte N` and 300);
- the condition on the values (`where N % 2 == 0`, `where A < B`) with the values of the arguments;
- the constraints on the types: `class`, `struct`, `new()` (a value type, or a class that is not abstract and has a public constructor without params), `unmanaged` (no references in the type, the fields of structs too), and the base types and interfaces (looked for in the super types of the argument, the interfaces of the interfaces too, and by the variance of the generic params).

Not checked: an instance that has generic params, an open one (`typeof(List<>)`), and the super type constraints of the numbers of the runtime (Int32, Double have no interfaces in the metadata). The compiler checks the source code the same way; this check is for assemblies that were made against another version of a library, or by other tools.

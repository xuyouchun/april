# The checks of the compiler that keep a wrong assembly from being made

The verifier ([verifier.md](verifier.md)) refuses a wrong body when it is loaded. The compiler tells the same mistakes earlier, with the place in the
source code, so that the assembly that it makes is one that the verifier accepts. Errors are told with the code `AP5xxx`, the warning with `AP4xxx`.

| Code | What | Kind |
|---|---|---|
| AP5107 | a local variable is read before a value is assigned to it | error |
| AP5108 | an `out` param is not assigned on a path that returns | error |
| AP5109 | `break` is not in a loop or a switch | error |
| AP5110 | `continue` is not in a loop | error |
| AP5111 | the statements of a case reach the next case (end it with `break`, `return`, `throw`, `goto case`) | error |
| AP5112 | a `readonly` field is assigned outside a constructor of its type | error |
| AP0902 | `return ref x` (or `return ref F(ref x)`) of a variable that does not live after the method | error |
| AP5202 | a lambda uses a ref local variable | error |
| AP4015 | the code cannot be reached | warning |
| AP5100 | not all code paths return a value | error (older check, `exit_type`) |
| AP6101-6115 | a generic argument does not satisfy a constraint (class, struct, new(), base types, unmanaged) | error |
| AP2204, AP2205 | an abstract or interface member is not implemented | error |

The flow checks (AP5107-5112, AP4015) are in `modules/compile/flow_check.cpp`, run by `method_t::compile` before the body is compiled
(`core::flow_analyzer`). A method that has an error is not compiled.

- Definite assignment: the sets of the assigned locals are joined at the ends of the branches (intersection); `&&`, `||`, `!` give a state for true and for false
  (`if (a && TryGet(out x)) use(x)`); `while (true)` has no exit but its `break`; the catch starts at the state of the try; what the finally assigns is assigned after
  the statement. Not asked: a pointer, a struct (it is zeroed where it is declared), a generic param, an inline array, a variable that a lambda shares (a cell), the
  locals that the compiler makes. `v.f = 1` counts as an assignment of `v`.
- A method that is a state machine (yield, await) is not checked: its body is what the compiler made.
- The fall through: the language says it (`lang_t::switch_fall_through()`, true for `c`); `goto case` is the way to go on to the next case in the others.
- Unreachable code is told once for a list of statements, not for a `break` (the languages without the fall through write one after each case), not for a local
  function, not for code that a language made (it has no place in the source), and not in a method that has a `goto`.

`april build` also verifies the assembly that it made (the verifier of the bodies, `APRIL_SELF_CHECK=0` or `APRIL_VERIFY=none` does not): what the compiler
does not tell yet is told there, as "the built assembly ... is not valid".

A constructor is not inherited: `new D()` does not call the constructor of the base type when `D` has none without params
(`AP3210`, and `where T : new()` is `AP6108`).

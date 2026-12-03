# Local functions

A function that is declared in a method, with the syntax of a method and no `static`:

```csharp
static void Main()
{
    Int32 Square(Int32 x) => x * x;
    Int32 Add(Int32 a, Int32 b) { return a + b; }
    void Log(String message) { Console.WriteLine("log " + message); }

    Int32 total = 0;
    void Count(Int32 n) { total += n; }        // it uses (and changes) a variable of the method

    Int32 Factorial(Int32 n) => n <= 1 ? 1 : n * Factorial(n - 1);    // it calls itself

    Count(Square(3));
    Log("" + (total + Add(1, 2) + Factorial(5)));
}
```

## What it is

A local function is the definition of a variable that holds a lambda. The compiler (the builder of the rule `local_function_st`,
`modules/lang_cs/ast_builder.cpp`) writes

```csharp
Int32 Square(Int32 x) => x * x;
```

as

```csharp
System.Delegate<Int32, Int32> Square = (Int32 x) => x * x;
```

so everything of the lambdas is the one of the functions:

* The function sees the variables and the params of the method, in the code before it, and shares them: it can change them, and the method
  sees the changes (see `lambda_capture_modified.cs`). In an iterator and in a method that awaits, the variables are the ones of the state
  machine (see `lambda_state_machine.cs`).
* It sees the members of the object (`this`), also when it uses variables of the method.
* It can call itself, and the functions that are declared before it. The variable of the function is defined before its lambda is
  walked, and it is shared with it (`defination_st_ast_node_t::is_local_function`).
* A generic method can have local functions that use its type params (`T Keep(T x) => x;`).
* There is no `static`: the lambda is a static method when it uses no variable of the method and no member of the object (also in an
  instance method: it is decided when the body is analyzed, `lambda_ast_node_t::__decide_static`); it is a method of the object when it uses
  a member (or `this`, or has a lambda in it).
* The function is a delegate: it can be passed (`Apply(Square, 3)`) and returned.

## Limits

* It has to be declared before it is called, as the variables are (the use of a variable before its definition is not told by the
  compiler: a call of a function that is declared later runs what is not there).
* The params are those of a delegate: no `ref`, `out`, `params`, no default value.
* The function has no type params of its own (`T F<T>(T x)`), no overloads (the name is a variable).
* The calls are the calls of a delegate, except for a function that is a static method (the method is static and the lambda uses nothing
  of it, and it is not in a generic method or type, nor in a state machine): its calls are direct calls of the method
  (`variable_t::direct_method_of`, `function_expression_t::__compile_delegate`). The function is still a delegate when it is passed.
* The arguments of a call of a delegate are not checked against its params (`F("a")` of `Int32 F(Int32 x)`): it is so for the lambdas.

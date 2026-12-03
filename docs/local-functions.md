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
  sees the changes (see `lambda_capture_modified.cs`). In an iterator and in a method that awaits a function can be called before its declaration too
  (`local_function_forward_state.cs`); in a lambda of a state machine it has to be declared before the lambda (error AP5209).
* A function that calls itself does not capture itself: the call is a call of its method on its own environment.
* Attributes can be written before the function, like the ones of a method (`[Tag("x")] Int32 F(Int32 a) => a;`): they are the attributes of
  the method of its lambda (`local_function_attributes.cs`; the JIT of that test hangs, see the note in the test).
* The params are those of a delegate: no `ref`, `out`, `params`, no default value.
* The function has no type params of its own (`T F<T>(T x)`), no overloads (the name is a variable).
* The calls are the calls of a delegate, except for a function that is a static method (the method is static and the lambda uses nothing
  of it, and it is not in a generic method or type, nor in a state machine): its calls are direct calls of the method
  (`variable_t::direct_method_of`, `function_expression_t::__compile_delegate`). The function is still a delegate when it is passed.
* The arguments of a call of a delegate are not checked against its params (`F("a")` of `Int32 F(Int32 x)`): it is so for the lambdas.

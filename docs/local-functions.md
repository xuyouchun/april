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
`modules/lang_cs/cs_ast_builder.cpp`) writes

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
* No overloads (the name is a variable). A function that has type params is another thing, see below.
* The calls are the calls of a delegate, except for a function that is a static method (the method is static and the lambda uses nothing
  of it, and it is not in a generic method or type, nor in a state machine): its calls are direct calls of the method
  (`variable_t::direct_method_of`, `function_expression_t::__compile_delegate`). The function is still a delegate when it is passed.
* The arguments of a call of a delegate are not checked against its params (`F("a")` of `Int32 F(Int32 x)`): it is so for the lambdas.

## Type params

```csharp
T Id<T>(T x) => x;
List<T> Repeat<T>(T item, Int32 n) where T : IComparable<T> { ... }

Console.WriteLine(Id(5));              // the type args are inferred
Console.WriteLine(Id<String>("a"));    // or written
```

A delegate cannot be generic, so a function that has type params is not a variable that holds a lambda: it is a **static generic method of the type that
has the method** (`type_ast_node_t::__lower_generic_local_functions`, `modules/compile/ast.cpp`, before the iterators are made). The builder
(`local_function_st` in `modules/lang_cs/cs_ast_builder.cpp`) makes the node of the method and leaves an empty statement in the block
(`defination_st_ast_node_t::generic_local_method`); the type takes the method with a name of its own (`__ap_local_function_<name>_<n>_<hash>`, private
and static), and the names of the calls (in the block that has the function, in the functions of that block, and in its own body: a function can call
itself) are changed to it. So:

* The function can be called before its declaration, can be in a block, in a lambda, in an iterator, in a generic type (it has the type params of the
  type), can have `where` constraints and attributes, and calls itself and the other functions of its blocks.
* **It cannot use the variables and the params of its method** (it is a method of the type, not a lambda): the error is AP5210 for a variable of a
  block (or a param) of the method that has it. It cannot use the object of the method either (the members of the type that are not static): AP0902.
* A function that has type params, inside a function that has type params, cannot use the type params of the outer one (`T` of the outer function is not
  defined in the inner one).
* The function is only called: `Func<Int32, Int32> f = Id<Int32>;` does not compile (the compiler does not make
  delegates of generic method groups yet, for any generic method).
* Test: `test/unittest/lambda/local_function_generic.cs`, `errors/local_function_generic_variable.cs`, `errors/local_function_generic_member.cs`.

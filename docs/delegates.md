# Delegates

A delegate type is `System.Delegate<TReturn, TArgs ...>` (the return type is the first argument); `Action<..>`, `Func<..>`, `Comparison<T>`,
`Predicate<T>` are typedefs of it (`core_lib/System/Delegates.cs`). Two names of the same `Delegate<..>` are the same type.

## Variance

`Delegate<out TReturn, in TArgs ...>`: the return type is out, the types of the params are in.

```csharp
Func<Dog> dogs = MakeDog;
Func<Animal> animals = dogs;                   // out: it returns a Dog, so it returns an Animal

Func<String, Animal> describe = Describe;
Func<String, Dog> describe_dog = describe;     // in: it takes any Animal, so it takes a Dog
```

* Only references (classes, interfaces, strings) vary: `Func<Int32>` is not a `Func<Object>` (AP5302). The same rule as the interfaces.
* The layout is the same for every delegate (the object and the method), so the conversion copies the value.
* `ref` / `out` args of a delegate are not references (they are `Ref<T>` structs), so they do not vary.
* A pack can have a variance: `struct D<out R, in TArgs ...>` (`generic_param_t::pack_variance`, metadata field `pack_variance`; `param_type` is `params`
  for a pack). The check is `__is_variant_of` in `core.cpp` (and `rt_generic_type_t::is_variant_of` for the interfaces at run time): the args of
  a pack are those of its param, the last one.
* `MulticastDelegate<..>` is not variant.
* Only the interfaces and `Delegate` vary: a struct of the user that has `in` / `out` is not converted (AP0902).

Tests: `class/delegate_variance*.cs`, `errors/delegate_variance_*.cs`.

## Names and default values of the params

The generic arguments of a `Delegate<..>` can have names, like the items of a tuple type: the first argument is the return type (a name
is allowed and not used), the others are the params. A param can have a default value, a constant expression.

```csharp
typedef Add = Delegate<Int32 result, Int32 a, Int32 b = 10, Int32 c = 100>;

Add add = (Int32 a, Int32 b, Int32 c) => a + b + c;
add(1);              // 111: the params after the last argument take their defaults
add(1, c: 5);        // 16: named arguments, a param that is skipped takes its default
add(c: 3, a: 1);     // 14

Func<Int32 result, Int32 a, Int32 b = 7> mul = (Int32 a, Int32 b) => a * b;   // Func and Action are typedefs of it: the same
Action<Int32 a, String s = "x"> act = (Int32 a, String s) => { };
```

* The names and the defaults are not part of the type (the same rule as the names of a tuple type): `Func<Int32, Int32, Int32>` and `Sub`
  (`Delegate<Int32 result, Int32 a, Int32 b>`) are the same type, a value of one is a value of the other. A call uses the names and the
  defaults of the **static type of what is called** (the variable, the field, the param).
* The names: `type_name_t::item_names` (the positions are those of the generic arguments, the first one is the return type); the defaults:
  `type_name_t::item_defaults` (expressions, null for a param that has none; `generic_arg_t::default_value`). The grammar is
  `$base_generic_arg` (`type name = expression`). A typedef that has no names gives the use of it the names that are written at the use,
  at the places of the arguments of the type that it names (`__map_names_of_use` in `ast_utils.cpp`: `Action<Int32 a>` is
  `Delegate<Void, Int32 a>`, the name is at the slot 1).
* A call: `__arrange_delegate_arguments` (`ast_utils.cpp`, the calls of a local, a param, and a field) puts the named arguments in the order
  of the params and adds the defaults (their constant values). Errors: AP3238 (a default value of a type that is not a delegate, of the
  return type, not a constant), AP3239 (names that do not match, or a type that has no names: a call of `Func<Int32, Int32>` with `f(a: 1)`
  was silently positional before).
* The System typedefs have names: `Action<TArgs ...>` and `Func<TRet, TArgs ...>` name the pack with `TArgs arg ...` (the arguments are `arg1`, `arg2`, ...
  as many as the use has: `f(arg2: 1, arg1: 10)`; `__name_pack_items` in `ast_utils.cpp`), `Comparison<T>` has `x`, `y` and `Predicate<T>` has `obj`.
  Names written at the use (`Func<Int32 result, Int32 a, Int32 b = 7>`) replace them. A typedef declared with `TArgs name ...` is the way to give names to
  your own pack typedefs. The names and the defaults of a namespace-level typedef are in the metadata too (`item_names`, `attributes` of `mt_type_def_t`).
* The metadata: the names are in the `item_names` of the member (field, property, method, param, typedef); the defaults are attributes
  `System.DelegateDefaultAttribute(Int32 slot, Object value)` that the compiler writes on the member (`__with_default_attributes` in
  `assembly_writer.cpp`) and reads back (`__apply_default_attributes` in `assembly_reader.cpp`). The type of the member can have the delegate type in
  its generic arguments or as the element of an array (`List<Delegate<.. = 2>>`, `Delegate<..>[]`): like the names of a tuple, which are in the
  names of the generic arguments, the attribute has the path of the type (`Path`: the indexes of the generic arguments, "" for the type
  of the member, "0" for its first argument, "1.0" ...).
* Not done: calls of a delegate that is a property or a method result (`obj.Prop(1)` is an error anyway, read it into a variable),
  `f.Invoke(b: 1)`.

Tests: `class/delegate_names_defaults.cs`, `errors/delegate_names_*.cs`, `errors/delegate_default_*.cs`, `test_delegate.py`
(`delegate_assembly/`: a library and a program).

## ref, out, params and ref returns

The generic arguments of `Delegate` keep the keyword of the param (`typex_t`: the type and the `atype`, `generic_arg_type_t::ref/out/params`).

```csharp
Action<ref Int32> inc = (ref Int32 x) => { x++; };      // Delegate<Void, ref Int32>
Delegate<Boolean, String, out Int32> tp = (String s, out Int32 o) => { o = s.Length; return true; };
Delegate<Int32, params Int32[]> sum = Sum;               // sum(), sum(1, 2, 3) and sum(new Int32[] { 4, 5 })
Delegate<ref Int32, Int32[]> get = Get;                  // the delegate returns the address of a variable
get(arr) = 7;  get(arr) += 1;  ref Int32 r = ref get(arr);
Delegate<ref String, String[]> gs = (String[] a) => ref a[1];       // or { return ref a[1]; }
```

* The keyword is part of the type: `Action<ref Int32>` is not an `Action<Int32>` (AP5302; the message writes `Delegate<Void,ref Int32>`).
  `Action`, `Func` and the other typedefs keep the keywords of their arguments (`Func<Int32, params Int32[]>`).
* `ref T` as a type argument is `System.Ref<T>` for the calls (the wrapper of the argument of a call); as the return type (the first
  argument) it is `Ref<T>` too: a call of such a delegate is a `T` that is a variable (`function_expression_t::get_type` unwraps it for a
  delegate that is a variable or an expression, as it does for a method). It is compiled as the call of a method that returns `ref T`:
  `__call_raw_type` (`expression.cpp`) is the declared return type of a call, `__append_delegate_result` reads the value from the address unless
  the address is wanted (assignment, `+=`, `++`, `ref r = ref f()`); the address that was kept by a compound assignment is not called again.
* A lambda that is converted to a delegate that returns `ref T` is written `=> ref expression` or has `return ref x;`; one that is not
  written with `ref` (or the opposite) is an error (AP5327). A lambda whose type is not known (no target delegate) cannot return `ref`.
* `params`: the call of a delegate whose last argument is `params T[]` takes the arguments one by one or an array; `__compare_argument`
  (`core.cpp`) does not take the keyword `params` as a difference of the types of a lambda or a method that is converted.
* Tests: `class/delegate_ref_params.cs`, `errors/delegate_ref_*.cs`, `errors/delegate_params_mismatch.cs`.

## Operators, null and events

* Every delegate (not only an `event`) has `+`, `-`, `+=`, `-=`, `==`, `!=`: `Delegate<..>` (core_lib/System/Delegate.cs) has the operators, a
  combined delegate is a delegate whose object is a `MulticastDelegate` list and whose method is its `Invoke`. A delegate is null when it
  has no method; `d = null`, `d == null` and `d?.Invoke(...)` work (`is_delegate_value`, `insert_user_conversion`, `__compile_null_conditional`).
* The `add` / `remove` of an event that is written by hand use the same operators (`__handlers += value`).
* `params ReadOnlySpan<T>` / `Span<T>` / `List<T>`: the arguments after the fixed ones are the items of a collection expression
  (`convert_arguments`, `core.cpp __compare_in_order`); an array or a span of the type is the normal form. A generic one (`params ReadOnlySpan<T>`)
  and a call without any item work. Tests: `class/delegate_operators.cs`, `class/params_span.cs`.
* A generic method that returns the call of a delegate of its own `T` (`T Run<T>(Func<T> f) { return f(); }`) with a struct `T`: the call writes the
  struct at the destination of the caller, as a call of a method does (`__is_generic_value_call`).

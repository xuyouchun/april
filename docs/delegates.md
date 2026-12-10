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
  `$cs_generic_arg` (`type name = expression`). A typedef that has no names gives the use of it the names that are written at the use,
  at the places of the arguments of the type that it names (`__map_names_of_use` in `ast_utils.cpp`: `Action<Int32 a>` is
  `Delegate<Void, Int32 a>`, the name is at the slot 1).
* A call: `__arrange_delegate_arguments` (`ast_utils.cpp`, the calls of a local, a param, and a field) puts the named arguments in the order
  of the params and adds the defaults (their constant values). Errors: AP3238 (a default value of a type that is not a delegate, of the
  return type, not a constant), AP3239 (names that do not match, or a type that has no names: a call of `Func<Int32, Int32>` with `f(a: 1)`
  was silently positional before).
* The metadata: the names are in the `item_names` of the member (field, property, method, param, typedef); the defaults are attributes
  `System.DelegateDefaultAttribute(Int32 slot, Object value)` that the compiler writes on the member (`__with_default_attributes` in
  `assembly_writer.cpp`) and reads back (`__apply_default_attributes` in `assembly_reader.cpp`). Only the type of the member itself has them:
  not a `List<Delegate<.. = 2>>` (its argument).
* Not done: `ref` / `out` / `params` params with names (see below), calls of a delegate that is a property or a method result
  (`obj.Prop(1)` is an error anyway, read it into a variable), `f.Invoke(b: 1)`.

Tests: `class/delegate_names_defaults.cs`, `errors/delegate_names_*.cs`, `errors/delegate_default_*.cs`, `test_delegate.py`
(`delegate_assembly/`: a library and a program).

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

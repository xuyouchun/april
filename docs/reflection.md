# Reflection: performance notes

`System.Reflection` reads the tables of members that the runtime builds once for each type (`rt_reflect_type_t`,
`include/modules/rt.h`; the native back end writes the same tables into its programs). This page is about how the
searches and the calls of reflection are made fast.

## Constructors

A constructor is a method whose **trait** is `constructor` (`method_trait_t`, bits 16..23 of the flags of the member).
It is not known by its name: the rule "the name is the name of the class" is only the default of the C family when the
trait is not set; VB sets the trait itself. `Method.IsConstructor`, the compiler and the runtime all read the trait.

## Making objects

* `Activator.CreateInstance<T>()` (it is also `new T()` of a param that has `new()`): the constructor without parameters is
  found by `Type.GetDefaultConstructor()`, then `Activator.NewInstance` runs it.
* `Activator.NewInstance(constructor, args)` makes an object of the class of a constructor and runs the constructor
  (it was `Method.NewInstance`).

## Calling

`Method.Invoke` asks the runtime once (`Reflection_CheckMethod`) whether the call can be made: a static constructor or a
generic method cannot, the count of the arguments must be that of the parameters, no parameter may be `ref`, `out` or
`params`. The interpreter and the native runtime (`april_native_reflect_check_method`) answer the same.

## The indexes of members

`GetField(name)`, `GetProperty(name)`, `GetEvent(name)`, `GetMethods(name)` and `GetDefaultConstructor()` call the runtime
(`Reflection_FindMember`, `Reflection_FindMemberCount`, `Reflection_FindDefaultConstructor`), which searches the list of
the members of the type. A type that has many members gets an **index** (`include/modules/reflect_index.h`, shared by the
interpreter and `native_rt.cpp`):

* a kind of members that has less than 10 members is searched linearly (no index);
* the index of a kind of a type is built at the third search; the index of the constructors, at the first one;
* at most 256 indexes and 8 MB live; a new index that does not fit drops the one that was used the longest ago (its
  count of searches starts again);
* an index that was not used for 30 seconds is dropped. There is no thread: the check runs inside the searches (each 256
  searches, and at most once in a second), so a program that stops using reflection keeps its indexes (they are bounded
  by the limits above).

The members that a search returns are the tables of the type, not the index, so dropping an index never invalidates a
result. The cache has a lock (the native programs have threads).

The settings are read from the environment: `APRIL_REFLECT_INDEX_MIN_MEMBERS`, `_BUILD_AFTER`, `_MAX`, `_BYTES`,
`_IDLE_MS`, `_SWEEP_MS`, `_SWEEP_EVERY`. `APRIL_REFLECT_INDEX_STATS=1` prints the counters when the program ends:

    reflect index: linear 9, indexed 41, built 5, dropped 0 (full) 0 (idle), sweeps 0, living 5 (at most 5), 5496 bytes

## Not done yet

* The search of a method by name and parameter types (`GetMethod(name, parameterTypes)`) is still linear (an index of
  signatures is the next step).

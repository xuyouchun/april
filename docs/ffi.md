# Calling C: `[DllImport]`

A method that is `static extern` and has `System.Runtime.InteropServices.DllImportAttribute` is a function of a dynamic library of C (the
library of C of the system, OpenBLAS ...). The interpreter, the JIT and the native programs make the call the same way (libffi, `modules/rtlib/native_call.cpp`).

```csharp
using System.Runtime.InteropServices;

class Native
{
    [DllImport("ucrtbase|libc.so.6|libSystem.dylib")]
    public static extern Int64 strlen(String s);

    [DllImport("libm", EntryPoint = "cbrt")]
    public static extern Double Cbrt(Double x);

    [DllImport("kernel32", EntryPoint = "GetEnvironmentVariableW", CharSet = CharSet.Utf16)]
    public static extern UInt32 GetEnv(String name, Ptr buffer, UInt32 size);
}
```

## The library

* The name is a path, or a name: the extension of the system is added when there is none (`.dll`, `.so`, `.dylib`), and the prefix `lib` on the
  systems that have it. Several names can be written, separated by `|`: the first library that can be loaded is the one.
* Where it is searched (Windows): the directories of `APRIL_LIB_PATH` (`;` on Windows, `:` elsewhere), the directory of the program, the directory of
  the system, the `PATH`. The current directory is not searched. On the other systems it is `dlopen`, after the directories of `APRIL_LIB_PATH`.
* The library is loaded when the function is called the first time, and it is never unloaded. A library that cannot be loaded is a
  `DllNotFoundException`, a function that is not in it an `EntryPointNotFoundException`, a type that cannot be passed (below) a
  `NotSupportedException`; the message of the exception tells the library or the function.
* The name of the function is the name of the method, or `EntryPoint`.
* **A library that is inside the assembly** (the native part of a library of April): the resources named `<Assembly>.native.<platform>.<file of the library>` (platform:
  `windows-x64`, `linux-x64`, `linux-arm64`, `macos-arm64` ...) are searched **first**, in the assembly that declares the method (in the resources of the program for a native
  executable). The bytes are written once to `<cache>/native/<hash of the bytes>/<file>` (`APRIL_CACHE`, or the cache folder of the user) and loaded from there. One assembly can
  carry the files of several platforms; the one of the platform that runs is used. An assembly that has files only for other platforms gives a `DllNotFoundException` that says
  `the assembly has no native part for <platform>`. In the project: `<resources><resource><path>native</path></resource></resources>` (a directory takes all its files, the ones of its
  subdirectories too) with the files in `native/<platform>/`. See docs/forms-design.md.
* A function that **waits** does not stop the other threads: the interpreter gives back the lock of the runtime while the function runs (the JIT and the native programs do not hold it).
* `CharSet.Utf16`: the strings that are given are 16 bit characters, and so is a `String` that the function returns (`const uint16_t *`, to the 0).

## The types

| april | C |
|---|---|
| `Int8` ... `Int64`, `UInt8` ... `UInt64`, `Single`, `Double` | the same numbers |
| `NInt`, `NUInt` | `intptr_t`, `uintptr_t`: the integer of the width of the pointer (`Ptr` is the pointer itself) |
| `Boolean` | one byte (`bool` of C99; a `BOOL` of Windows is an `Int32`) |
| `Char` | 16 bits |
| an enum | the number that it is |
| `Ptr`, `Ptr<T>` | `void *`, `T *` |
| `String` | `const char *` (UTF-8, 0 at the end) or `const wchar_t *` on Windows with `CharSet = CharSet.Utf16`; a null string is a null pointer |

* A string that is an argument is copied to memory that lives while the call lasts: the function does not get the memory of the string, and the
  copy is not kept. A string that is the result is made of the characters of UTF-8 that the function returns (copied; its memory is not freed).
* An array is passed by its address: `Ptr.AddressOf(a)` (`ToPtr()` for a `Ptr`), valid while the method that has it runs.
  A function that keeps the pointer after it returns needs memory of `NativeMemory.Alloc`.
* `ref` and `out` params of a number, a `Boolean`, a `Char` or a `Ptr` are the address of the variable (`out Int32 q` is `int32_t *`).
* An array of strings (`String[]`) is `char **` (`wchar_t **` / `uint16_t **` with `CharSet.Utf16`): the strings are copied, and the array ends with a null
  pointer. A null array is a null pointer.
* Not yet: structs by value (as a parameter or as a result), a result that must be freed by the caller, `ref` / `out` of a string.

## Structs

A struct that has `[StructLayout(LayoutKind.Sequential)]` (or `Explicit` with `[FieldOffset]`; `Pack` and `Size` are used) has the layout of C: the
fields in the order of the declaration, aligned as the compiler of C does. Without the attribute the order is the one of april (by size), and the
struct must not be given to C. Such a struct is given to C by its address:

```
[StructLayout(LayoutKind.Sequential)]
struct Point { public Int32 X, Y; public Double Weight; }

[DllImport("lib")] static extern void fill(out Point p);          // void fill(point_t * p)
[DllImport("lib")] static extern void scale(ref Point p, Int32 k);
[DllImport("lib")] static extern void draw(Ptr<Point> p);         // memory of NativeMemory.Alloc<Point>(n), p.Value, p[i]
```

`Ptr.AddressOf(ref s)` is the address of a variable, `Marshal.SizeOf<T>()` the size. The fields are read as the fields of any struct: no
`Marshal.ReadInt32(p, 4)` with offsets is needed.

## Callbacks

A delegate (a method) becomes a function pointer of C, for the functions that take a callback (`qsort`, the procedures of the window system, ...):

```
static Int32 Compare(Ptr a, Ptr b) => ...;

Ptr f = Marshal.GetFunctionPointerForDelegate(Compare);   // any delegate: Func, Action, a method group
qsort(array, count, 4, f);                                                  // [DllImport] static extern void qsort(Ptr b, Int64 n, Int64 size, Ptr cmp)
Marshal.FreeFunctionPointer(f);
```

* One method takes any delegate (`Delegate<TReturn, TArgs ...>`: `Func`, `Action`, a method group, a lambda); it calls the `Invoke` of the delegate through the reflection. The parameters and the result are the numbers, `Boolean`, `Char`,
  `Ptr` (no strings, no structs by value; give a struct by `Ptr<T>`).
* The delegate is kept alive until `FreeFunctionPointer`. The function pointer is a libffi closure (`Callback_Create` of the runtime).
* The callback runs on the thread that called C, inside that call (the interpreter takes the lock of the runtime again while the callback runs).
  A callback that C calls from a thread that it made itself is not supported.
* An exception that the callback does not catch must not go through the frames of C: catch it in the callback.
* How it runs: the thunk packs the arguments into 8 byte slots and the engine runs `System.Runtime.InteropServices.Callbacks.Dispatch(id, slots)`
  (the interpreter in a nested execution, the JIT and the native programs through `april_native_set_callback`).

## The moving of the objects (the collector does not move them today)

Nothing of the managed heap is given to C: a string is copied, an array is given by the pointer that `Ptr.AddressOf` makes (the one place where
the objects are pinned, when a collector that moves them is made). The thread is in the call while it runs: the memory that it uses must not move.

## The programs that are made as native executables

`april build --native` links the static `libffi.a` (it is next to the other libraries of the programs, `bin/native/lib`); a program that has `[DllImport]`
finds its libraries when it runs, as the interpreter does (`APRIL_LIB_PATH`, the directory of the program ...).

## BLAS and LAPACK

`System.ScientificComputing` calls OpenBLAS by this when it is there (`Native/Blas.cs`): `Linalg.MatMul` of `Double` and `Single` (`cblas_dgemm`,
`cblas_sgemm`), `Linalg.Dot` of `Double` (`cblas_ddot`), `Linalg.Solve` of `Double` (`LAPACKE_dgesv`). The library is found when it is first needed
(`libopenblas`, `openblas` ...: its directory is in the `PATH` or in `APRIL_LIB_PATH`); without it, or with `APRIL_NO_BLAS` set, or with
`NativeBlas.Enabled = false`, the library does the work itself (the results can differ in the last digits).

## Tests

`test/unittest/core_lib/System/Runtime/ffi_libc.cs` (the library of C of the system); `test/unittest/test_ffi.py` makes a library of C with clang (`test/unittest/ffi/ffi_helper.c`) for the
`ref` / `out`, the arrays of strings and the messages of the exceptions; `core_lib/System.ScientificComputing/blas.cs` for BLAS.

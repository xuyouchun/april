# Packaging April for Windows

`tools/package.py` makes the install packages from a finished build.

## Steps

1. Configure the build directory for a portable binary (no build path inside the binaries):

   ```
   cmake -DAPRIL_PORTABLE=ON ../april
   ```

   `APRIL_PORTABLE=OFF` (the default) embeds the build directory so `native` builds find the
   clang libraries of the dev machine. Packages must come from a `ON` build.
2. Build: `PATH=/c/msys64/clang64/bin:$PATH ninja`.
3. Make sure `bin/lib/System.apl` and `System.ScientificComputing.apl` are rebuilt.
4. Run `python tools/package.py --out C:/Temp/dist`.

## Output

| File | Content |
|---|---|
| `april-<ver>-win-x64.zip` | full: interpreter, JIT, native builds with the bundled lld |
| `april-<ver>-win-x64-lite.zip` | interpreter only (about 8 MB) |
| `SHA256SUMS.txt` | checksums |

Each package has `README.txt`, `THIRD-PARTY-NOTICES.txt`, `licenses/`, `examples/`, `docs/`
(HTML language docs) and `add-to-path.ps1` / `remove-from-path.ps1`. The full edition also has `install.cmd`, which runs
`april precompile`: it compiles System once on the machine of the user (the code is made for its processor, so it is not shipped) and keeps it in
the cache (`units/`); the builds that follow compile only the code of the program. It is optional: without it a program compiles what it uses of System itself.

## Checks the script makes

- No binary contains the build directory, a user name or a temp path.
- The DLL closure is complete (objdump).
- Smoke test in a folder with a non-ASCII name and a minimal environment: env, run, check
  (exit code), lang list/document/eval, help, JIT, native run and `build --native`.

## The layout of bin/ (Windows)

```
bin/april.exe          the launcher (os/windows/launcher.cpp): it has no C++ library, it sets the DLL directory and calls april_cli.dll
bin/april_launcher.exe, april_launcher_w.exe   the templates of `april build --jit` (os/windows/tools/program_launcher.cpp): a copy has the name of the program,
                       reads <name>.april\launch.txt and calls april_cli.dll with `run --jit`; _w has windows and no console (project type forms)
bin/april_cli.dll      the program (modules/april): the command line
bin/april_*.dll        the modules of april (base, compiler, runtime, exec, native), april_jit.dll
bin/languages/         the packages of the languages
bin/deps/              the DLLs that are not april's (libc++, libffi, libLLVM, zlib ...) and ld.lld.exe, that needs them next to it
bin/lib/, bin/native/  System.apl, the sysroot of the native executables
```

A process finds the DLLs that it imports when it starts next to its program only, so the DLLs of `deps` cannot be found by `april.exe` if it were the
program itself (it would import libc++): the launcher sets the directory (`SetDllDirectory`) before it loads `april_cli.dll`. A new DLL that is not april's goes to
`bin/deps` (CMake copies them there, `tools/package.py` follows the imports of the files of both directories). Other programs that link april's libraries
(`test_default`) are not started from the launcher: they need the DLLs next to them, or `bin/deps` in the PATH.

## Notes

- Windows 10 1903 or later: `os/windows/april.manifest` sets the UTF-8 code page, so
  non-ASCII install paths work.
- The repository has no LICENSE file; the packages say nothing about April's own license
  until one is added (the script warns).
- Signing: set `APRIL_SIGN_COMMAND` (it gets the file path as the last argument).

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
(HTML language docs) and `add-to-path.ps1` / `remove-from-path.ps1`.

## Checks the script makes

- No binary contains the build directory, a user name or a temp path.
- The DLL closure is complete (objdump).
- Smoke test in a folder with a non-ASCII name and a minimal environment: env, run, check
  (exit code), lang list/document/eval, help, JIT, native run and `build --native`.

## Notes

- Windows 10 1903 or later: `os/windows/april.manifest` sets the UTF-8 code page, so
  non-ASCII install paths work.
- The repository has no LICENSE file; the packages say nothing about April's own license
  until one is added (the script warns).
- Signing: set `APRIL_SIGN_COMMAND` (it gets the file path as the last argument).

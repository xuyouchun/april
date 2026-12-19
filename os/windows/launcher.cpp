// The launcher of april (Windows). It is the program that is started (april.exe), and it has no C++ library: the DLLs that april does not make (the C++ library,
// LLVM, libffi ...) are in the directory deps next to it, and a program that imports them is not able to find them there, because that is told when the
// process starts. The launcher sets the directory, then loads april_cli.dll (the program: modules/april) and calls its main.
#include <windows.h>
#include <stdio.h>

typedef int (*cli_main_t)(int, char **);

int main(int argc, char ** argv)
{
    static wchar_t path[32768];
    DWORD length = GetModuleFileNameW(nullptr, path, 32768);
    if (length == 0 || length >= 32768)
    {
        fprintf(stderr, "april: the path of the program is not known (error %lu)\n", (unsigned long)GetLastError());
        return 1;
    }

    // The directory of the program.
    size_t slash = length;
    while (slash > 0 && path[slash - 1] != L'\\' && path[slash - 1] != L'/')
        slash--;

    static wchar_t deps[32768 + 16], cli[32768 + 32];
    for (size_t k = 0; k < slash; k++)
        deps[k] = cli[k] = path[k];

    const wchar_t * deps_name = L"deps", * cli_name = L"april_cli.dll";
    size_t n = slash;
    for (const wchar_t * p = deps_name; *p != 0; p++)
        deps[n++] = *p;

    deps[n] = 0;

    n = slash;
    for (const wchar_t * p = cli_name; *p != 0; p++)
        cli[n++] = *p;

    cli[n] = 0;

    // The libraries that are not april's are searched there too (after the directory of the program, before the system ones: PATH and the current directory
    // are still searched, the programs that load libraries by their names need them).
    SetDllDirectoryW(deps);

    HMODULE module = LoadLibraryW(cli);
    if (module == nullptr)
    {
        fprintf(stderr, "april: april_cli.dll cannot be loaded (error %lu): the libraries of the directory deps next to april.exe are needed\n",
                (unsigned long)GetLastError());
        return 1;
    }

    cli_main_t entry = (cli_main_t)(void *)GetProcAddress(module, "april_cli_main");
    if (entry == nullptr)
    {
        fprintf(stderr, "april: april_cli.dll has no april_cli_main\n");
        return 1;
    }

    return entry(argc, argv);
}

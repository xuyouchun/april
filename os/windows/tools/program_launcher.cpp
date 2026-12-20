// The launcher of a program of april that was built with `april build --jit` (Windows). It is a copy of this program that has the name of the program (app.exe), so the
// process has the name of the program, not april.exe. Like april.exe it has no C++ library: it reads app.april\launch.txt (next to it), sets the directory of the
// libraries of april, loads april_cli.dll of the april that made the program, and calls its main with `run --jit <the assemblies> -- <the arguments of the program>`.
//
// launch.txt, a line each: april=<the directory of april.exe>, arg=<an argument of run>, file=<an assembly: @name is in the directory of launch.txt, else a path>.
// The environment variable APRIL_LAUNCHER=<directory of april.exe> tells another april: for a program that was moved to a machine that has april somewhere else.
//
// APRIL_LAUNCHER_GUI: the program has windows and no console (project type forms).
#include <windows.h>
#include <shellapi.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <wchar.h>

typedef int (*cli_main_t)(int, char **);

static int __fail(const wchar_t * text, const wchar_t * detail)
{
    wchar_t message[4096];
    _snwprintf(message, 4096, L"%ls\n%ls", text, detail);

#ifdef APRIL_LAUNCHER_GUI
    MessageBoxW(nullptr, message, L"april", MB_OK | MB_ICONERROR);
#else
    fwprintf(stderr, L"%ls\n", message);
#endif
    return 1;
}

static char * __utf8(const wchar_t * text)
{
    int n = WideCharToMultiByte(CP_UTF8, 0, text, -1, nullptr, 0, nullptr, nullptr);
    char * result = (char *)malloc((size_t)n + 1);
    WideCharToMultiByte(CP_UTF8, 0, text, -1, result, n, nullptr, nullptr);
    result[n] = 0;
    return result;
}

static wchar_t * __wide(const char * text, size_t length)
{
    int n = MultiByteToWideChar(CP_UTF8, 0, text, (int)length, nullptr, 0);
    wchar_t * result = (wchar_t *)malloc(((size_t)n + 1) * sizeof(wchar_t));
    MultiByteToWideChar(CP_UTF8, 0, text, (int)length, result, n);
    result[n] = 0;
    return result;
}

static char * __copy(const char * text, size_t length)
{
    char * result = (char *)malloc(length + 1);
    memcpy(result, text, length);
    result[length] = 0;
    return result;
}

static bool __absolute(const char * path)
{
    return (path[0] != 0 && path[1] == ':') || path[0] == '\\' || path[0] == '/';
}

// argv: the arguments of the program (UTF-8), without its name.
static int __launch(int argc, char ** argv)
{
    static wchar_t path[32768];
    DWORD length = GetModuleFileNameW(nullptr, path, 32768);
    if (length == 0 || length >= 32768)
        return __fail(L"The path of the program is not known.", L"");

    // <the program without .exe>.april\launch.txt
    static wchar_t directory[32768 + 16], launch[32768 + 32];
    size_t stem = length;
    if (stem > 4 && _wcsicmp(path + stem - 4, L".exe") == 0)
        stem -= 4;

    memcpy(directory, path, stem * sizeof(wchar_t));
    directory[stem] = 0;
    wcscat(directory, L".april");

    wcscpy(launch, directory);
    wcscat(launch, L"\\launch.txt");

    HANDLE file = CreateFileW(launch, GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (file == INVALID_HANDLE_VALUE)
        return __fail(L"The file that tells what to run is missing:", launch);

    DWORD size = GetFileSize(file, nullptr);
    char * text = (char *)malloc((size_t)size + 1);
    DWORD read = 0;
    ReadFile(file, text, size, &read, nullptr);
    CloseHandle(file);
    text[read] = 0;

    char * directory8 = __utf8(directory);

    // The command line of april: run, its arguments, the assemblies, --, the arguments of the program.
    char ** args = (char **)malloc(sizeof(char *) * (size_t)(argc + 4100));
    int count = 0;
    args[count++] = __utf8(path);
    args[count++] = __copy("run", 3);

    char * april = nullptr;
    for (char * line = text; *line != 0; )
    {
        char * end = line;
        while (*end != 0 && *end != '\n')
            end++;

        char * next = *end == 0? end : end + 1;
        if (end > line && end[-1] == '\r')
            end--;

        size_t n = (size_t)(end - line);
        if (n > 6 && strncmp(line, "april=", 6) == 0)
        {
            april = __copy(line + 6, n - 6);
        }
        else if (n > 4 && strncmp(line, "arg=", 4) == 0 && count < 4000)
        {
            args[count++] = __copy(line + 4, n - 4);
        }
        else if (n > 5 && strncmp(line, "file=", 5) == 0 && count < 4000)
        {
            const char * value = line + 5;
            size_t m = n - 5;
            if (value[0] == '@')
            {
                size_t d = strlen(directory8);
                char * full = (char *)malloc(d + m + 2);
                memcpy(full, directory8, d);
                full[d] = '\\';
                memcpy(full + d + 1, value + 1, m - 1);
                full[d + m] = 0;
                args[count++] = full;
            }
            else
            {
                args[count++] = __copy(value, m);
            }
        }

        line = next;
    }

    args[count++] = __copy("--", 2);
    for (int k = 0; k < argc; k++)
        args[count++] = argv[k];

    // The april that runs it.
    wchar_t * home = nullptr;
    static wchar_t environment[32768];
    DWORD e = GetEnvironmentVariableW(L"APRIL_LAUNCHER", environment, 32768);
    if (e > 0 && e < 32768)
        home = environment;
    else if (april != nullptr)
        home = __wide(april, strlen(april));

    if (home == nullptr)
        return __fail(L"The directory of april is not known:", launch);

    static wchar_t deps[32768 + 16], cli[32768 + 32];
    size_t h = wcslen(home);
    while (h > 0 && (home[h - 1] == L'\\' || home[h - 1] == L'/'))
        h--;

    memcpy(deps, home, h * sizeof(wchar_t));
    deps[h] = 0;
    wcscpy(cli, deps);
    wcscat(deps, L"\\deps");
    wcscat(cli, L"\\april_cli.dll");

    SetDllDirectoryW(deps);

    HMODULE module = LoadLibraryW(cli);
    if (module == nullptr)
        return __fail(L"april_cli.dll cannot be loaded (is april at the place that the program was built with?):", cli);

    cli_main_t entry = (cli_main_t)(void *)GetProcAddress(module, "april_cli_main");
    if (entry == nullptr)
        return __fail(L"april_cli.dll has no april_cli_main:", cli);

    return entry(count, args);
}

#ifdef APRIL_LAUNCHER_GUI

int WINAPI WinMain(HINSTANCE, HINSTANCE, LPSTR, int)
{
    int argc = 0;
    wchar_t ** wide = CommandLineToArgvW(GetCommandLineW(), &argc);

    char ** argv = (char **)malloc(sizeof(char *) * (size_t)(argc + 1));
    for (int k = 1; k < argc; k++)
        argv[k - 1] = __utf8(wide[k]);

    return __launch(argc > 0? argc - 1 : 0, argv);
}

#else

int main(int argc, char ** argv)
{
    return __launch(argc - 1, argv + 1);
}

#endif

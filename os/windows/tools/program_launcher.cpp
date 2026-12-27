// The launcher of a program of april that was built with `april build --jit` (Windows). It is a copy of this program that has the name of the program (app.exe), so the
// process has the name of the program, not april.exe. Like april.exe it has no C++ library. What it runs is in its own resources:
//   LAUNCH: the text that tells what to start, a line each: april=<the directory of april.exe>, arg=<an argument of run>, pack=<the hash of the files that it carries>,
//           file=<an assembly: @name is next to the program (or, when the program carries its files, in the directory where they are taken out), else a path>.
//   PACK:   the assemblies that the program carries (april build --jit --whole), compressed. At the first start they are taken out to
//           %LOCALAPPDATA%\april\whole\<the name of the program>-<the hash>, and they are used from there at every start.
// It sets the directory of the libraries of april, loads april_cli.dll, and calls its main with `run --jit <the assemblies> -- <the arguments of the program>`.
//
// The april that runs it: the directory that the environment variable APRIL_LAUNCHER says (for a program that was moved to a machine that has april somewhere else), else
// the one that the program was built with, else the one of april.exe that is found in PATH. The assemblies of the program are built over a version of System: an april whose
// System is older than that one tells it (the check is the loader's).
//
// APRIL_LAUNCHER_GUI: the program has windows and no console (project type forms). Its start can be long (the first start makes native code), so when no window of the
// program is seen after 3 seconds, a small window of its own shows that it is loading: a ring of dots that goes round, not a bar that fills. It closes itself when
// the program has a window of its own (any visible top level window of the process), or when the launcher fails. The environment variable APRIL_NO_SPLASH=1 turns it off.
#include <windows.h>
#include <shellapi.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <wchar.h>
#include <math.h>

typedef int (*cli_main_t)(int, char **);

#ifdef APRIL_LAUNCHER_GUI
static void __splash_close();
#endif

static int __fail(const wchar_t * text, const wchar_t * detail)
{
    wchar_t message[4096];
    _snwprintf(message, 4096, L"%ls\n%ls", text, detail);

#ifdef APRIL_LAUNCHER_GUI
    __splash_close();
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

// The resource of the program: its bytes. Null: there is none.
static const unsigned char * __resource(const wchar_t * name, DWORD * size)
{
    HRSRC found = FindResourceW(nullptr, name, MAKEINTRESOURCEW(10));
    if (found == nullptr)
        return nullptr;

    HGLOBAL loaded = LoadResource(nullptr, found);
    if (loaded == nullptr)
        return nullptr;

    *size = SizeofResource(nullptr, found);
    return (const unsigned char *)LockResource(loaded);
}

static unsigned int __get32(const unsigned char * p)
{
    return (unsigned int)p[0] | ((unsigned int)p[1] << 8) | ((unsigned int)p[2] << 16) | ((unsigned int)p[3] << 24);
}

static unsigned long long __get64(const unsigned char * p)
{
    return (unsigned long long)__get32(p) | ((unsigned long long)__get32(p + 4) << 32);
}

typedef BOOL (WINAPI * __create_decompressor_t)(DWORD, void *, void **);
typedef BOOL (WINAPI * __decompress_t)(void *, const void *, SIZE_T, void *, SIZE_T, SIZE_T *);
typedef BOOL (WINAPI * __close_decompressor_t)(void *);

// Unpacks the data of a file (XPRESS with Huffman coding, the compression of Windows).
static bool __decompress(const unsigned char * data, unsigned int packed, unsigned char * out, unsigned int size)
{
    HMODULE cabinet = LoadLibraryW(L"cabinet.dll");
    if (cabinet == nullptr)
        return false;

    auto create = (__create_decompressor_t)(void *)GetProcAddress(cabinet, "CreateDecompressor");
    auto decompress = (__decompress_t)(void *)GetProcAddress(cabinet, "Decompress");
    auto close = (__close_decompressor_t)(void *)GetProcAddress(cabinet, "CloseDecompressor");
    if (create == nullptr || decompress == nullptr || close == nullptr)
        return false;

    void * handle = nullptr;
    if (!create(4, nullptr, &handle))
        return false;

    SIZE_T used = 0;
    bool ok = decompress(handle, data, packed, out, size, &used) != FALSE && used == size;
    close(handle);
    return ok;
}

static bool __exists(const wchar_t * path)
{
    return GetFileAttributesW(path) != INVALID_FILE_ATTRIBUTES;
}

// Makes a directory and the ones before it.
static void __make_directories(const wchar_t * path)
{
    wchar_t buffer[32768];
    size_t n = wcslen(path);
    if (n == 0 || n >= 32768)
        return;

    memcpy(buffer, path, (n + 1) * sizeof(wchar_t));
    for (size_t k = 3; k < n; k++)
    {
        if (buffer[k] == L'\\')
        {
            buffer[k] = 0;
            CreateDirectoryW(buffer, nullptr);
            buffer[k] = L'\\';
        }
    }

    CreateDirectoryW(buffer, nullptr);
}

// Takes the files that the program carries out to a directory (once: what is there is used).
static int __take_out(const unsigned char * pack, DWORD pack_size, const wchar_t * name, const char * hash, wchar_t * directory, size_t capacity)
{
    static wchar_t base[32768];
    DWORD n = GetEnvironmentVariableW(L"LOCALAPPDATA", base, 32768);
    if (n == 0 || n >= 32768)
        n = GetTempPathW(32768, base);

    while (n > 0 && (base[n - 1] == L'\\' || base[n - 1] == L'/'))
        base[--n] = 0;

    wchar_t * hash16 = __wide(hash, strlen(hash));
    _snwprintf(directory, capacity, L"%ls\\april\\whole\\%ls-%ls", base, name, hash16);

    static wchar_t ready[32768 + 16];
    _snwprintf(ready, 32768 + 16, L"%ls\\.ready", directory);
    if (__exists(ready))
        return 0;

    if (pack == nullptr || pack_size < 8 || memcmp(pack, "APLW", 4) != 0)
        return __fail(L"The files of the program are missing in it.", L"");

    // Taken out to a directory of its own, then renamed: another start at the same time does the same, and the one that is renamed first is used.
    static wchar_t temp[32768 + 32];
    _snwprintf(temp, 32768 + 32, L"%ls.%lu", directory, (unsigned long)GetCurrentProcessId());
    __make_directories(temp);

    unsigned int count = __get32(pack + 4);
    const unsigned char * p = pack + 8, * end = pack + pack_size;
    for (unsigned int k = 0; k < count; k++)
    {
        if (end - p < 4)
            return __fail(L"The files of the program are damaged.", L"");

        unsigned int name_size = __get32(p);
        p += 4;
        if ((size_t)(end - p) < (size_t)name_size + 16)
            return __fail(L"The files of the program are damaged.", L"");

        wchar_t * file_name = __wide((const char *)p, name_size);
        p += name_size;
        unsigned long long time = __get64(p);
        unsigned int size = __get32(p + 8), packed = __get32(p + 12);
        p += 16;
        if ((size_t)(end - p) < packed)
            return __fail(L"The files of the program are damaged.", L"");

        // The name is a name of a file, no path.
        if (wcschr(file_name, L'\\') != nullptr || wcschr(file_name, L'/') != nullptr || wcschr(file_name, L':') != nullptr || wcscmp(file_name, L"..") == 0)
            return __fail(L"The files of the program are damaged:", file_name);

        unsigned char * data = (unsigned char *)malloc((size_t)size + 1);
        if (packed == size)
            memcpy(data, p, size);
        else if (!__decompress(p, packed, data, size))
            return __fail(L"The files of the program cannot be unpacked:", file_name);

        p += packed;

        static wchar_t path[32768 + 64];
        _snwprintf(path, 32768 + 64, L"%ls\\%ls", temp, file_name);
        HANDLE out = CreateFileW(path, GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
        if (out == INVALID_HANDLE_VALUE)
            return __fail(L"The file cannot be written:", path);

        DWORD written = 0;
        bool ok = WriteFile(out, data, size, &written, nullptr) && written == size;
        FILETIME stamp;
        stamp.dwLowDateTime = (DWORD)(time & 0xFFFFFFFFu);
        stamp.dwHighDateTime = (DWORD)(time >> 32);
        if (time != 0)
            SetFileTime(out, nullptr, nullptr, &stamp);

        CloseHandle(out);
        free(data);
        if (!ok)
            return __fail(L"The file cannot be written:", path);
    }

    static wchar_t mark[32768 + 64];
    _snwprintf(mark, 32768 + 64, L"%ls\\.ready", temp);
    HANDLE done = CreateFileW(mark, GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (done != INVALID_HANDLE_VALUE)
        CloseHandle(done);

    if (!MoveFileExW(temp, directory, 0))
    {
        // Another start was first: its directory is used, this one is removed.
        if (!__exists(ready))
            return __fail(L"The files of the program cannot be put in:", directory);

        WIN32_FIND_DATAW found;
        static wchar_t pattern[32768 + 64], victim[32768 + 512];
        _snwprintf(pattern, 32768 + 64, L"%ls\\*", temp);
        HANDLE find = FindFirstFileW(pattern, &found);
        if (find != INVALID_HANDLE_VALUE)
        {
            do
            {
                _snwprintf(victim, 32768 + 512, L"%ls\\%ls", temp, found.cFileName);
                DeleteFileW(victim);
            }
            while (FindNextFileW(find, &found));

            FindClose(find);
        }

        RemoveDirectoryW(temp);
    }

    return 0;
}

// The directory of the april that runs the program: the environment, the one that built it, PATH.
static const wchar_t * __find_april(const char * recorded, wchar_t * buffer, size_t capacity)
{
    static wchar_t candidate[32768 + 32];

    auto usable = [&](const wchar_t * home) {
        size_t h = wcslen(home);
        while (h > 0 && (home[h - 1] == L'\\' || home[h - 1] == L'/'))
            h--;

        if (h == 0 || h + 20 >= capacity)
            return false;

        memcpy(buffer, home, h * sizeof(wchar_t));
        buffer[h] = 0;
        _snwprintf(candidate, 32768 + 32, L"%ls\\april_cli.dll", buffer);
        return __exists(candidate);
    };

    static wchar_t environment[32768];
    DWORD e = GetEnvironmentVariableW(L"APRIL_LAUNCHER", environment, 32768);
    if (e > 0 && e < 32768)
        return usable(environment) ? buffer : nullptr;

    if (recorded != nullptr && usable(__wide(recorded, strlen(recorded))))
        return buffer;

    static wchar_t found[32768];
    wchar_t * file = nullptr;
    DWORD f = SearchPathW(nullptr, L"april.exe", nullptr, 32768, found, &file);
    if (f > 0 && f < 32768 && file != nullptr)
    {
        *file = 0;
        if (usable(found))
            return buffer;
    }

    return nullptr;
}

#ifdef APRIL_LAUNCHER_GUI

static HANDLE __splash_stop = nullptr;
static HANDLE __splash_thread_handle = nullptr;
static wchar_t __splash_text[1200];
static HWND __splash_window = nullptr;
static int __splash_tick = 0;
static bool __splash_dark = false;
static int __splash_dpi = 96;

static int __scaled(int value)
{
    return MulDiv(value, __splash_dpi, 96);
}

// Whether the apps of the user are in the dark theme (the setting of Windows).
static bool __apps_dark()
{
    DWORD value = 1, size = sizeof(value);
    if (RegGetValueW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", L"AppsUseLightTheme", RRF_RT_REG_DWORD, nullptr, &value, &size) == ERROR_SUCCESS)
        return value == 0;

    return false;
}

struct __seek_t
{
    DWORD process;
    HWND ignore;
    bool found;
};

static BOOL CALLBACK __seek_window(HWND window, LPARAM param)
{
    __seek_t * seek = (__seek_t *)param;
    DWORD process = 0;
    GetWindowThreadProcessId(window, &process);
    if (process == seek->process && window != seek->ignore && IsWindowVisible(window) && GetWindow(window, GW_OWNER) == nullptr)
    {
        RECT r;
        if (GetWindowRect(window, &r) && r.right - r.left > 1 && r.bottom - r.top > 1)
        {
            seek->found = true;
            return FALSE;
        }
    }

    return TRUE;
}

// The program has a window that is seen.
static bool __program_has_window(HWND ignore)
{
    __seek_t seek = { GetCurrentProcessId(), ignore, false };
    EnumWindows(__seek_window, (LPARAM)&seek);
    return seek.found;
}

static COLORREF __mix(COLORREF a, COLORREF b, int percent)
{
    int r = GetRValue(a) + (GetRValue(b) - GetRValue(a)) * percent / 100;
    int g = GetGValue(a) + (GetGValue(b) - GetGValue(a)) * percent / 100;
    int bl = GetBValue(a) + (GetBValue(b) - GetBValue(a)) * percent / 100;
    return RGB(r, g, bl);
}

static void __splash_paint(HWND window)
{
    PAINTSTRUCT ps;
    HDC dc = BeginPaint(window, &ps);
    RECT area;
    GetClientRect(window, &area);
    HDC mem = CreateCompatibleDC(dc);
    HBITMAP bitmap = CreateCompatibleBitmap(dc, area.right, area.bottom);
    HGDIOBJ old_bitmap = SelectObject(mem, bitmap);

    COLORREF back = __splash_dark ? RGB(32, 32, 32) : RGB(250, 250, 250);
    COLORREF text = __splash_dark ? RGB(235, 235, 235) : RGB(30, 30, 30);
    COLORREF accent = RGB(0, 120, 212);
    HBRUSH brush = CreateSolidBrush(back);
    FillRect(mem, &area, brush);
    DeleteObject(brush);

    // the ring: eight dots, the head is the biggest and the ones behind it fade
    int cx = __scaled(40), cy = area.bottom / 2, radius = __scaled(15);
    const double pi = 3.14159265358979;
    for (int k = 0; k < 8; k++)
    {
        int behind = (__splash_tick - k + 80) % 8;
        int percent = 100 - behind * 12;
        COLORREF color = __mix(back, accent, percent);
        int dot = __scaled(behind == 0 ? 5 : 4);
        double angle = k * pi / 4 - pi / 2;
        int x = cx + (int)(radius * cos(angle)), y = cy + (int)(radius * sin(angle));
        HBRUSH dot_brush = CreateSolidBrush(color);
        HGDIOBJ old_brush = SelectObject(mem, dot_brush);
        HGDIOBJ old_pen = SelectObject(mem, GetStockObject(NULL_PEN));
        Ellipse(mem, x - dot, y - dot, x + dot + 1, y + dot + 1);
        SelectObject(mem, old_pen);
        SelectObject(mem, old_brush);
        DeleteObject(dot_brush);
    }

    HFONT font = CreateFontW(-__scaled(15), 0, 0, 0, FW_NORMAL, FALSE, FALSE, FALSE, DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
    HGDIOBJ old_font = SelectObject(mem, font);
    SetBkMode(mem, TRANSPARENT);
    SetTextColor(mem, text);
    RECT label = { __scaled(76), 0, area.right - __scaled(12), area.bottom };
    DrawTextW(mem, __splash_text, -1, &label, DT_SINGLELINE | DT_VCENTER | DT_LEFT | DT_END_ELLIPSIS);
    SelectObject(mem, old_font);
    DeleteObject(font);

    BitBlt(dc, 0, 0, area.right, area.bottom, mem, 0, 0, SRCCOPY);
    SelectObject(mem, old_bitmap);
    DeleteObject(bitmap);
    DeleteDC(mem);
    EndPaint(window, &ps);
}

static LRESULT CALLBACK __splash_proc(HWND window, UINT message, WPARAM wparam, LPARAM lparam)
{
    switch (message)
    {
        case WM_TIMER:
            if (WaitForSingleObject(__splash_stop, 0) == WAIT_OBJECT_0 || __program_has_window(window))
            {
                DestroyWindow(window);
                return 0;
            }

            __splash_tick = (__splash_tick + 1) % 8;
            InvalidateRect(window, nullptr, FALSE);
            return 0;
        case WM_PAINT:
            __splash_paint(window);
            return 0;
        case WM_ERASEBKGND:
            return 1;
        case WM_DESTROY:
            PostQuitMessage(0);
            return 0;
    }

    return DefWindowProcW(window, message, wparam, lparam);
}

// The thread of the splash: it waits three seconds for a window of the program, then shows its own until the program has one.
static DWORD WINAPI __splash_thread(void *)
{
    for (int waited = 0; waited < 3000; waited += 100)
    {
        if (WaitForSingleObject(__splash_stop, 100) == WAIT_OBJECT_0)
            return 0;

        if (__program_has_window(nullptr))
            return 0;
    }

    HDC screen = GetDC(nullptr);
    __splash_dpi = GetDeviceCaps(screen, LOGPIXELSX);
    ReleaseDC(nullptr, screen);
    if (__splash_dpi < 96)
        __splash_dpi = 96;

    __splash_dark = __apps_dark();

    WNDCLASSW cls;
    memset(&cls, 0, sizeof(cls));
    cls.lpfnWndProc = __splash_proc;
    cls.hInstance = GetModuleHandleW(nullptr);
    cls.hCursor = LoadCursorW(nullptr, (LPCWSTR)IDC_APPSTARTING);
    cls.lpszClassName = L"AprilLauncherSplash";
    RegisterClassW(&cls);

    int w = __scaled(340), h = __scaled(92);
    int x = (GetSystemMetrics(SM_CXSCREEN) - w) / 2, y = (GetSystemMetrics(SM_CYSCREEN) - h) / 3;
    HWND window = CreateWindowExW(WS_EX_TOOLWINDOW | WS_EX_TOPMOST, cls.lpszClassName, L"", WS_POPUP | WS_BORDER, x, y, w, h, nullptr, nullptr, cls.hInstance, nullptr);
    if (window == nullptr)
        return 0;

    __splash_window = window;
    ShowWindow(window, SW_SHOWNOACTIVATE);
    UpdateWindow(window);
    SetTimer(window, 1, 90, nullptr);

    MSG message;
    while (GetMessageW(&message, nullptr, 0, 0) > 0)
    {
        TranslateMessage(&message);
        DispatchMessageW(&message);
    }

    __splash_window = nullptr;
    return 0;
}

// Starts the splash for the program with the name.
static void __splash_start(const wchar_t * name)
{
    wchar_t off[8];
    if (GetEnvironmentVariableW(L"APRIL_NO_SPLASH", off, 8) > 0)
        return;

    _snwprintf(__splash_text, 1200, L"Loading %ls...", name);
    __splash_stop = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    __splash_thread_handle = CreateThread(nullptr, 0, __splash_thread, nullptr, 0, nullptr);
}

// Closes it (the program failed to start): waits a little for the window to go.
static void __splash_close()
{
    if (__splash_stop != nullptr)
    {
        SetEvent(__splash_stop);
        if (__splash_thread_handle != nullptr)
            WaitForSingleObject(__splash_thread_handle, 500);
    }
}

#endif

// argv: the arguments of the program (UTF-8), without its name.
static int __launch(int argc, char ** argv)
{
    static wchar_t path[32768];
    DWORD length = GetModuleFileNameW(nullptr, path, 32768);
    if (length == 0 || length >= 32768)
        return __fail(L"The path of the program is not known.", L"");

    // The directory of the program, and its name without .exe.
    static wchar_t directory[32768 + 16], stem[1024];
    size_t slash = length;
    while (slash > 0 && path[slash - 1] != L'\\' && path[slash - 1] != L'/')
        slash--;

    size_t dot = length;
    if (dot > 4 && _wcsicmp(path + dot - 4, L".exe") == 0)
        dot -= 4;

    memcpy(directory, path, (slash > 0 ? slash - 1 : 0) * sizeof(wchar_t));
    directory[slash > 0 ? slash - 1 : 0] = 0;
    size_t stem_length = dot > slash ? dot - slash : 0;
    if (stem_length >= 1023)
        stem_length = 1023;

    memcpy(stem, path + slash, stem_length * sizeof(wchar_t));
    stem[stem_length] = 0;

#ifdef APRIL_LAUNCHER_GUI
    __splash_start(stem);
#endif

    DWORD resource_size = 0;
    const unsigned char * resource = __resource(L"LAUNCH", &resource_size);
    if (resource == nullptr)
        return __fail(L"The program has no information of what to start (it was not made by april build --jit):", path);

    char * text = (char *)malloc((size_t)resource_size + 1);
    memcpy(text, resource, resource_size);
    text[resource_size] = 0;

    // The files that the program carries are taken out at the first start, and its assemblies are there.
    char * pack_hash = nullptr;
    for (char * line = text; *line != 0; )
    {
        char * end = line;
        while (*end != 0 && *end != '\n')
            end++;

        if (end - line > 5 && strncmp(line, "pack=", 5) == 0)
        {
            size_t m = (size_t)(end - line) - 5;
            if (m > 0 && line[5 + m - 1] == '\r')
                m--;

            pack_hash = __copy(line + 5, m);
        }

        line = *end == 0 ? end : end + 1;
    }

    if (pack_hash != nullptr)
    {
        DWORD pack_size = 0;
        const unsigned char * pack = __resource(L"PACK", &pack_size);
        static wchar_t taken[32768];
        int failed = __take_out(pack, pack_size, stem, pack_hash, taken, 32768);
        if (failed != 0)
            return failed;

        wcscpy(directory, taken);
    }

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
    static wchar_t home_buffer[32768];
    const wchar_t * home = __find_april(april, home_buffer, 32768);
    if (home == nullptr)
        return __fail(L"The april that runs the program is not found: set APRIL_LAUNCHER to its directory (the one that has april.exe), or put it in PATH.", L"");

    static wchar_t deps[32768 + 16], cli[32768 + 32];
    size_t h = wcslen(home);
    memcpy(deps, home, h * sizeof(wchar_t));
    deps[h] = 0;
    wcscpy(cli, deps);
    wcscat(deps, L"\\deps");
    wcscat(cli, L"\\april_cli.dll");

    SetDllDirectoryW(deps);

    HMODULE module = LoadLibraryW(cli);
    if (module == nullptr)
        return __fail(L"april_cli.dll cannot be loaded (the libraries of april are needed):", cli);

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

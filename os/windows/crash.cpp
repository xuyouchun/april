
#include <os_crash.h>

#include <algorithm>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <csignal>
#include <ctime>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>

namespace X_ROOT_NS::os {

    namespace
    {
        // The dump of a process is made by the thread that crashed, or a thread of its own: a stack that overflowed has no room for the calls of the writer.
        typedef BOOL (WINAPI * minidump_write_t)(HANDLE, DWORD, HANDLE, int, void *, void *, void *);

        // (As MINIDUMP_EXCEPTION_INFORMATION: dbghelp packs it by 4.)
        #pragma pack(push, 4)
        struct __minidump_exception_t
        {
            DWORD                   thread_id;
            EXCEPTION_POINTERS *    pointers;
            BOOL                    client_pointers;
        };
        #pragma pack(pop)

        // The state is made when the handler is installed: the handler does not allocate.
        wchar_t     __directory[MAX_PATH];
        wchar_t     __program[128];
        char        __info[512];
        bool        __full = false;
        bool        __installed = false;
        LONG        __crashing = 0;
        const int   __keep = 20;

        struct __job_t
        {
            EXCEPTION_POINTERS *    pointers;
            DWORD                   thread_id;
            const char *            reason;
        };

        std::wstring __widen(const std::string & s)
        {
            if (s.empty())
                return std::wstring();

            int n = MultiByteToWideChar(CP_UTF8, 0, s.c_str(), (int)s.size(), nullptr, 0);
            std::wstring w(n, L'\0');
            MultiByteToWideChar(CP_UTF8, 0, s.c_str(), (int)s.size(), &w[0], n);
            return w;
        }

        std::string __narrow(const std::wstring & w)
        {
            if (w.empty())
                return std::string();

            int n = WideCharToMultiByte(CP_UTF8, 0, w.c_str(), (int)w.size(), nullptr, 0, nullptr, nullptr);
            std::string s(n, '\0');
            WideCharToMultiByte(CP_UTF8, 0, w.c_str(), (int)w.size(), &s[0], n, nullptr, nullptr);
            return s;
        }

        void __write(HANDLE file, const char * text)
        {
            DWORD written;
            WriteFile(file, text, (DWORD)std::strlen(text), &written, nullptr);
        }

        // The module of an address, and the offset in it.
        void __describe_address(const void * address, char * out, size_t size)
        {
            HMODULE module = nullptr;
            if (address != nullptr && GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT, (LPCWSTR)address, &module))
            {
                wchar_t name[MAX_PATH];
                DWORD n = GetModuleFileNameW(module, name, MAX_PATH);
                std::string narrow = __narrow(std::wstring(name, n));
                std::snprintf(out, size, "%s+0x%llx", narrow.c_str(), (unsigned long long)((const char *)address - (const char *)module));
            }
            else
            {
                std::snprintf(out, size, "0x%p (no module: generated code or heap)", address);
            }
        }

        void __write_text(const wchar_t * path, const __job_t & job, const wchar_t * dump_name)
        {
            HANDLE file = CreateFileW(path, GENERIC_WRITE, FILE_SHARE_READ, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
            if (file == INVALID_HANDLE_VALUE)
                return;

            char line[1024], where[MAX_PATH * 3 + 64];
            SYSTEMTIME st;
            GetLocalTime(&st);

            std::snprintf(line, sizeof(line), "April crash report\r\ntime: %04d-%02d-%02d %02d:%02d:%02d\r\n", st.wYear, st.wMonth, st.wDay, st.wHour, st.wMinute, st.wSecond);
            __write(file, line);

            std::snprintf(line, sizeof(line), "info: %s\r\npid: %lu, crashed thread: %lu\r\nreason: %s\r\n", __info, GetCurrentProcessId(), job.thread_id, job.reason);
            __write(file, line);

            if (job.pointers != nullptr && job.pointers->ExceptionRecord != nullptr)
            {
                EXCEPTION_RECORD * r = job.pointers->ExceptionRecord;
                __describe_address(r->ExceptionAddress, where, sizeof(where));
                std::snprintf(line, sizeof(line), "exception code: 0x%08lx, flags 0x%lx\r\naddress: %s\r\n", r->ExceptionCode, r->ExceptionFlags, where);
                __write(file, line);

                if (r->ExceptionCode == EXCEPTION_ACCESS_VIOLATION && r->NumberParameters >= 2)
                {
                    const char * kind = r->ExceptionInformation[0] == 0 ? "reading" : (r->ExceptionInformation[0] == 8 ? "executing" : "writing");
                    std::snprintf(line, sizeof(line), "access violation %s 0x%llx\r\n", kind, (unsigned long long)r->ExceptionInformation[1]);
                    __write(file, line);
                }
            }

            const wchar_t * command = GetCommandLineW();
            std::string utf8 = __narrow(command == nullptr ? L"" : command);
            __write(file, "command line: ");
            __write(file, utf8.c_str());
            __write(file, "\r\ndump: ");
            __write(file, __narrow(dump_name).c_str());
            __write(file, "\r\n\r\nModules:\r\n");

            HMODULE modules[512];
            DWORD needed = 0;
            typedef BOOL (WINAPI * enum_t)(HANDLE, HMODULE *, DWORD, LPDWORD);
            HMODULE psapi = LoadLibraryW(L"kernel32.dll");
            enum_t enumerate = psapi == nullptr ? nullptr : (enum_t)(void *)GetProcAddress(psapi, "K32EnumProcessModules");
            if (enumerate != nullptr && enumerate(GetCurrentProcess(), modules, sizeof(modules), &needed))
            {
                for (DWORD i = 0; i < needed / sizeof(HMODULE) && i < 512; i++)
                {
                    wchar_t name[MAX_PATH];
                    DWORD n = GetModuleFileNameW(modules[i], name, MAX_PATH);
                    name[n] = 0;
                    std::snprintf(line, sizeof(line), "%p  ", (void *)modules[i]);
                    __write(file, line);
                    __write(file, __narrow(name).c_str());
                    __write(file, "\r\n");
                }
            }

            CloseHandle(file);
        }

        // Keeps the newest dumps: the older ones go with their texts.
        void __prune()
        {
            std::vector<crash_entry_t> all = list_crashes();
            for (size_t i = __keep; i < all.size(); i++)
            {
                DeleteFileW(__widen(all[i].dump).c_str());
                DeleteFileW(__widen(all[i].text).c_str());
            }
        }

        DWORD WINAPI __job_thread(void * data)
        {
            __job_t * job = (__job_t *)data;

            if (!CreateDirectoryW(__directory, nullptr) && GetLastError() != ERROR_ALREADY_EXISTS)
            {
                // Not the parent: the local data folder exists, the directory april in it is made first.
                wchar_t parent[MAX_PATH];
                wcsncpy(parent, __directory, MAX_PATH - 1);
                parent[MAX_PATH - 1] = 0;
                wchar_t * slash = wcsrchr(parent, L'\\');
                if (slash != nullptr)
                {
                    *slash = 0;
                    CreateDirectoryW(parent, nullptr);
                    CreateDirectoryW(__directory, nullptr);
                }
            }

            SYSTEMTIME st;
            GetLocalTime(&st);

            wchar_t name[256], dump[MAX_PATH], text[MAX_PATH];
            swprintf(name, 256, L"%ls-%04d%02d%02d-%02d%02d%02d-%lu", __program, st.wYear, st.wMonth, st.wDay, st.wHour, st.wMinute, st.wSecond, GetCurrentProcessId());
            swprintf(dump, MAX_PATH, L"%ls\\%ls.dmp", __directory, name);
            swprintf(text, MAX_PATH, L"%ls\\%ls.txt", __directory, name);

            __write_text(text, *job, dump);

            HMODULE dbghelp = LoadLibraryW(L"dbghelp.dll");
            minidump_write_t write = dbghelp == nullptr ? nullptr : (minidump_write_t)(void *)GetProcAddress(dbghelp, "MiniDumpWriteDump");
            bool done = false;

            if (write != nullptr)
            {
                HANDLE file = CreateFileW(dump, GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
                if (file != INVALID_HANDLE_VALUE)
                {
                    // MiniDumpWithDataSegs 0x1, FullMemory 0x2, HandleData 0x4, ThreadInfo 0x1000, IndirectlyReferencedMemory 0x40, ProcessThreadData 0x100, UnloadedModules 0x20
                    int type = __full ? (0x2 | 0x4 | 0x20 | 0x100 | 0x1000) : (0x1 | 0x20 | 0x40 | 0x100 | 0x1000);

                    __minidump_exception_t info = { job->thread_id, job->pointers, FALSE };
                    done = write(GetCurrentProcess(), GetCurrentProcessId(), file, type, job->pointers != nullptr ? &info : nullptr, nullptr, nullptr) != FALSE;
                    CloseHandle(file);
                }
            }

            std::fprintf(stderr, "\napril: the process crashed (%s). Dump: %s%s\n", job->reason, __narrow(dump).c_str(), done ? "" : " (not written)");
            std::fflush(stderr);

            __prune();
            return 0;
        }

        // Runs the writer in a thread of its own and waits for it (the crashed thread may have no stack left).
        void __report(EXCEPTION_POINTERS * pointers, const char * reason)
        {
            if (InterlockedExchange(&__crashing, 1) != 0)
            {
                // A crash while the dump is written: nothing more is done.
                Sleep(INFINITE);
            }

            __job_t job = { pointers, GetCurrentThreadId(), reason };
            HANDLE thread = CreateThread(nullptr, 1024 * 1024, __job_thread, &job, 0, nullptr);
            if (thread != nullptr)
            {
                WaitForSingleObject(thread, 120000);
                CloseHandle(thread);
            }
        }

        LONG WINAPI __filter(EXCEPTION_POINTERS * pointers)
        {
            __report(pointers, pointers != nullptr && pointers->ExceptionRecord != nullptr && pointers->ExceptionRecord->ExceptionCode == EXCEPTION_STACK_OVERFLOW ? "stack overflow" : "unhandled exception");
            return EXCEPTION_EXECUTE_HANDLER;
        }

        // abort() (the failure of a check, a C++ exception that nothing catches): no exception, the dump has no thread context but the stacks are there.
        void __on_abort(int)
        {
            __report(nullptr, "abort");
            TerminateProcess(GetCurrentProcess(), 3);
        }

        std::string __local_data()
        {
            wchar_t buffer[MAX_PATH];
            DWORD n = GetEnvironmentVariableW(L"LOCALAPPDATA", buffer, MAX_PATH);
            if (n == 0 || n >= MAX_PATH)
                return std::string();

            return __narrow(std::wstring(buffer, n));
        }
    }

    std::string crash_directory()
    {
        wchar_t buffer[MAX_PATH];
        DWORD n = GetEnvironmentVariableW(L"APRIL_CRASH_DIR", buffer, MAX_PATH);
        if (n > 0 && n < MAX_PATH)
        {
            std::string d = __narrow(std::wstring(buffer, n));
            for (char & c : d)
                if (c == '/')
                    c = '\\';

            return d;
        }

        std::string local = __local_data();
        return local.empty() ? std::string() : local + "\\april\\crashes";
    }

    void install_crash_handler(const std::string & program, const std::string & info)
    {
        if (__installed)
            return;

        wchar_t mode[16];
        DWORD n = GetEnvironmentVariableW(L"APRIL_CRASH_DUMP", mode, 16);
        if (n > 0 && n < 16)
        {
            if (!wcscmp(mode, L"off"))
                return;

            __full = !wcscmp(mode, L"full");
        }

        std::string directory = crash_directory();
        if (directory.empty() || directory.size() >= MAX_PATH - 80)
            return;

        std::wstring wd = __widen(directory);
        for (wchar_t & c : wd)
            if (c == L'/')
                c = L'\\';

        wcsncpy(__directory, wd.c_str(), MAX_PATH - 1);
        __directory[MAX_PATH - 1] = 0;

        std::wstring wp = __widen(program);
        wcsncpy(__program, wp.c_str(), 127);
        __program[127] = 0;

        std::snprintf(__info, sizeof(__info), "%s", info.c_str());

        // The system dialog of the crash does not stop the process: the dump is written, the process ends.
        SetErrorMode(SetErrorMode(0) | SEM_NOGPFAULTERRORBOX);
        SetUnhandledExceptionFilter(__filter);
        std::signal(SIGABRT, __on_abort);
        _set_abort_behavior(0, _WRITE_ABORT_MSG | _CALL_REPORTFAULT);

        __installed = true;
    }

    std::vector<crash_entry_t> list_crashes()
    {
        std::vector<crash_entry_t> result;
        std::string directory = crash_directory();
        if (directory.empty())
            return result;

        std::wstring pattern = __widen(directory) + L"\\*.dmp";
        WIN32_FIND_DATAW data;
        HANDLE find = FindFirstFileW(pattern.c_str(), &data);
        if (find == INVALID_HANDLE_VALUE)
            return result;

        do
        {
            crash_entry_t e;
            std::wstring base = __widen(directory) + L"\\" + data.cFileName;
            e.dump = __narrow(base);
            e.text = __narrow(base.substr(0, base.size() - 4) + L".txt");
            e.size = ((long long)data.nFileSizeHigh << 32) | data.nFileSizeLow;

            ULARGE_INTEGER t;
            t.LowPart = data.ftLastWriteTime.dwLowDateTime;
            t.HighPart = data.ftLastWriteTime.dwHighDateTime;
            e.time = (long long)(t.QuadPart / 10000000ULL) - 11644473600LL;
            result.push_back(e);
        }
        while (FindNextFileW(find, &data));

        FindClose(find);
        std::sort(result.begin(), result.end(), [](const crash_entry_t & a, const crash_entry_t & b) { return a.time > b.time; });
        return result;
    }

}

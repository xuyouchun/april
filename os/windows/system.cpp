
#define _CRT_RAND_S
#include <stdlib.h>

#include <os_system.h>

#include <cstdlib>
#include <iostream>
#include <mutex>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <shellapi.h>
#include <io.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The process and the environment.

    // The number of the running process.
    int process_id()
    {
        return (int)GetCurrentProcessId();
    }

    // Sets a variable of the environment (a null value removes it).
    bool set_env(const std::string & name, const char * value)
    {
        return _putenv_s(name.c_str(), value == nullptr? "" : value) == 0;
    }

    // Whether the stream is a terminal.
    bool is_terminal(FILE * file)
    {
        return _isatty(_fileno(file)) != 0;
    }

    // The arguments of the command line as UTF-8.
    std::vector<std::string> command_line_arguments(int argc, char ** argv)
    {
        std::vector<std::string> args;

        int wargc = 0;
        LPWSTR * wargv = CommandLineToArgvW(GetCommandLineW(), &wargc);

        if (wargv == nullptr || wargc != argc)
        {
            if (wargv != nullptr)
                LocalFree(wargv);

            for (int k = 0; k < argc; k++)
                args.push_back(argv[k]);

            return args;
        }

        for (int k = 0; k < wargc; k++)
        {
            int n = WideCharToMultiByte(CP_UTF8, 0, wargv[k], -1, nullptr, 0, nullptr, nullptr);
            std::string arg(n > 0? n - 1 : 0, '\0');

            if (n > 1)
                WideCharToMultiByte(CP_UTF8, 0, wargv[k], -1, &arg[0], n, nullptr, nullptr);

            args.push_back(std::move(arg));
        }

        LocalFree(wargv);
        return args;
    }

    // The name of the locale of the user.
    std::string user_locale_name()
    {
        wchar_t buffer[96];
        std::string name;

        if (GetUserDefaultLocaleName(buffer, 96) > 0)
        {
            for (const wchar_t * p = buffer; *p != 0; p++)
                name.push_back((char)*p);
        }

        return name;
    }

    // The directory where the caches of the user are kept.
    std::filesystem::path user_cache_directory()
    {
        if (const char * env = std::getenv("LOCALAPPDATA"))
        {
            if (*env != 0)
                return std::filesystem::path(env) / "april" / "cache";
        }

        return std::filesystem::path();
    }

    // The id of the time zone of the system: the key of Windows.
    std::wstring time_zone_id()
    {
        std::wstring name;

        // DYNAMIC_TIME_ZONE_INFORMATION: the key name is at the byte 172 (128 wide characters).
        alignas(8) unsigned char information[512] = { 0 };
        GetDynamicTimeZoneInformation((DYNAMIC_TIME_ZONE_INFORMATION *)information);

        const wchar_t * key = (const wchar_t *)(information + 172);
        for (size_t i = 0; i < 128 && key[i] != 0; i++)
            name.push_back(key[i]);

        return name;
    }

    ////////// ////////// ////////// ////////// //////////
    // Text and paths.

    // The narrow strings are in the code page of the system.
    bool narrow_text_is_ansi()
    {
        return true;
    }

    // Makes the console write UTF-8.
    void set_console_utf8()
    {
        SetConsoleOutputCP(65001);
    }

    // Whether a character separates the parts of a path.
    bool is_path_separator(int c)
    {
        return c == '/' || c == '\\';
    }

    // The character that separates the paths of a list.
    char path_list_separator()
    {
        return ';';
    }

    // The path of a text.
    std::filesystem::path path_of_text(const std::wstring & text)
    {
        return std::filesystem::path(text);     // The path is not in the code page.
    }

    // Opens a file with the program of the system.
    bool open_with_default_app(const std::filesystem::path & path)
    {
        HINSTANCE result = ShellExecuteW(nullptr, L"open", path.wstring().c_str(), nullptr, nullptr, SW_SHOWNORMAL);
        return (INT_PTR)result > 32;
    }

    ////////// ////////// ////////// ////////// //////////
    // Random, certificates, calls.

    // Fills a buffer with random bytes.
    void random_bytes(void * buffer, uint64_t count)
    {
        uint8_t * bytes = (uint8_t *)buffer;

        for (uint64_t k = 0; k < count; k += 4)
        {
            unsigned int value = 0;
            rand_s(&value);

            for (uint64_t b = 0; b < 4 && k + b < count; b++)
                bytes[k + b] = (uint8_t)(value >> (8 * b));
        }
    }

    namespace
    {
        // The certificates of the store "ROOT" of Windows (DER), read once. crypt32.dll is loaded when it is needed, so that the programs do not link it.
        std::vector<std::vector<uint8_t>> __load_root_certificates()
        {
            std::vector<std::vector<uint8_t>> certificates;

            struct cert_context_t { unsigned long encoding; unsigned char * data; unsigned long size; void * info; void * store; };

            typedef void * (__stdcall * open_t)(uintptr_t, const wchar_t *);
            typedef cert_context_t * (__stdcall * enum_t)(void *, cert_context_t *);
            typedef int (__stdcall * close_t)(void *, unsigned long);

            HMODULE module = LoadLibraryW(L"crypt32.dll");
            if (module == nullptr)
                return certificates;

            open_t open = (open_t)GetProcAddress(module, "CertOpenSystemStoreW");
            enum_t enumerate = (enum_t)GetProcAddress(module, "CertEnumCertificatesInStore");
            close_t close = (close_t)GetProcAddress(module, "CertCloseStore");

            if (open != nullptr && enumerate != nullptr)
            {
                void * store = open(0, L"ROOT");
                if (store != nullptr)
                {
                    for (cert_context_t * context = enumerate(store, nullptr); context != nullptr; context = enumerate(store, context))
                    {
                        // Only the certificates that are encoded as X.509 (DER).
                        if ((context->encoding & 1) != 0)
                            certificates.push_back(std::vector<uint8_t>(context->data, context->data + context->size));
                    }

                    if (close != nullptr)
                        close(store, 0);
                }
            }

            return certificates;
        }
    }

    // The certificates of the store of trusted roots of the system.
    const std::vector<std::vector<uint8_t>> & root_certificates()
    {
        static std::vector<std::vector<uint8_t>> certificates;
        static std::once_flag once;

        std::call_once(once, [] { certificates = __load_root_certificates(); });
        return certificates;
    }

    // The stack of the calls: not available (there is no backtrace(3) on Windows).
    std::string call_stack_text(int trim)
    {
        (void)trim;
        return std::string();
    }

    // Prints the stack of the calls: an empty one.
    void print_call_stack(int trim)
    {
        (void)trim;
        std::wcout << std::endl;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

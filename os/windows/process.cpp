
#include <os_process.h>

#include <cstdio>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // Run and wait.

    namespace
    {
        // Quotes an argument of a Windows command line (the rules of CommandLineToArgvW).
        std::string __quote(const std::string & s)
        {
            if (!s.empty() && s.find_first_of(" \t\n\v\"") == std::string::npos)
                return s;

            std::string r = "\"";
            for (size_t k = 0; ; k++)
            {
                size_t slashes = 0;
                while (k < s.size() && s[k] == '\\')
                    k++, slashes++;

                if (k == s.size())
                {
                    r.append(slashes * 2, '\\');
                    break;
                }

                if (s[k] == '"')
                {
                    r.append(slashes * 2 + 1, '\\');
                    r += '"';
                }
                else
                {
                    r.append(slashes, '\\');
                    r += s[k];
                }
            }

            return r + "\"";
        }

        // Starts a process and waits for it. The write end of a pipe (if not null) is its
        // standard output, the read end is drained into `output`.
        bool __run(const std::vector<std::string> & argv, HANDLE out_write, HANDLE out_read,
                   std::string * output, int & code, std::string & error)
        {
            std::string command;
            for (size_t k = 0; k < argv.size(); k++)
                command += (k > 0? " " : "") + __quote(argv[k]);

            STARTUPINFOA si = { };
            si.cb = sizeof(si);
            si.dwFlags = STARTF_USESTDHANDLES;
            si.hStdInput  = GetStdHandle(STD_INPUT_HANDLE);
            si.hStdOutput = out_write? out_write : GetStdHandle(STD_OUTPUT_HANDLE);
            si.hStdError  = GetStdHandle(STD_ERROR_HANDLE);

            PROCESS_INFORMATION pi = { };
            std::vector<char> buffer(command.begin(), command.end());
            buffer.push_back(0);

            // No application name: the executable is searched in PATH (".exe" appended).
            // A program that has no console (the IDE, that runs the compiler in its process) opens none for the tools that it starts (clang, the linker): they
            // would show a window for each run.
            DWORD flags = GetConsoleWindow() == nullptr? CREATE_NO_WINDOW : 0;
            BOOL ok = CreateProcessA(nullptr, buffer.data(), nullptr, nullptr, TRUE, flags,
                                     nullptr, nullptr, &si, &pi);
            DWORD err = ok? 0 : GetLastError();

            if (out_write)
                CloseHandle(out_write);

            if (!ok)
            {
                if (out_read)
                    CloseHandle(out_read);

                error = "cannot run '" + argv[0] + "': error " + std::to_string(err)
                    + (err == ERROR_FILE_NOT_FOUND || err == ERROR_PATH_NOT_FOUND?
                                    " (is it installed and in PATH?)" : "");
                return false;
            }

            if (out_read)
            {
                char chunk[4096];
                DWORD n;
                while (ReadFile(out_read, chunk, sizeof(chunk), &n, nullptr) && n > 0)
                    output->append(chunk, (size_t)n);

                CloseHandle(out_read);
            }

            WaitForSingleObject(pi.hProcess, INFINITE);

            DWORD exit_code = 1;
            GetExitCodeProcess(pi.hProcess, &exit_code);

            CloseHandle(pi.hThread);
            CloseHandle(pi.hProcess);

            code = (int)exit_code;
            return true;
        }
    }

    // Runs a program and waits for it.
    bool run_process(const std::vector<std::string> & argv, std::string * output, int & code,
                     std::string & error)
    {
        if (argv.empty())
        {
            error = "empty command";
            return false;
        }

        if (output == nullptr)
            return __run(argv, nullptr, nullptr, nullptr, code, error);

        output->clear();

        SECURITY_ATTRIBUTES sa = { sizeof(sa), nullptr, TRUE };
        HANDLE read_end = nullptr, write_end = nullptr;
        if (!CreatePipe(&read_end, &write_end, &sa, 0))
        {
            error = "cannot create a pipe";
            return false;
        }

        // The child must not inherit the read end.
        SetHandleInformation(read_end, HANDLE_FLAG_INHERIT, 0);

        return __run(argv, write_end, read_end, output, code, error);
    }

    // Runs a command line with the shell, and takes its output.
    bool shell_capture(const std::string & command, std::string & output, int & code)
    {
        FILE * pipe = _popen(("\"" + command + "\"").c_str(), "r");
        if (pipe == nullptr)
            return false;

        char buffer[4096];
        size_t n;
        while ((n = fread(buffer, 1, sizeof(buffer), pipe)) > 0)
            output.append(buffer, n);

        code = _pclose(pipe);
        return true;
    }

    // Starts a program that goes on after this process ends.
    bool start_detached(const std::vector<std::string> & argv)
    {
        if (argv.empty())
            return false;

        std::string command;
        for (size_t k = 0; k < argv.size(); k++)
            command += (k > 0? " " : "") + __quote(argv[k]);

        STARTUPINFOA si = { };
        si.cb = sizeof(si);

        PROCESS_INFORMATION pi = { };
        std::vector<char> buffer(command.begin(), command.end());
        buffer.push_back(0);

        // No handle is inherited: the process does not hold the pipes or the console of its parent.
        BOOL ok = CreateProcessA(nullptr, buffer.data(), nullptr, nullptr, FALSE,
                                 CREATE_NO_WINDOW | DETACHED_PROCESS | CREATE_NEW_PROCESS_GROUP | BELOW_NORMAL_PRIORITY_CLASS,
                                 nullptr, nullptr, &si, &pi);
        if (!ok)
            return false;

        CloseHandle(pi.hThread);
        CloseHandle(pi.hProcess);
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // A process that runs along the program.

    struct child_process_t::__impl_t
    {
        HANDLE  process = nullptr;
        HANDLE  job = nullptr;
        HANDLE  in = nullptr, out = nullptr, err = nullptr;
        DWORD   pid = 0;

        ~__impl_t()
        {
            for (HANDLE h : { in, out, err, job, process })
            {
                if (h != nullptr)
                    CloseHandle(h);
            }
        }
    };

    namespace
    {
        // A pipe: the end that the process uses is inherited, the other one is not.
        bool __make_pipe(HANDLE & parent_end, HANDLE & child_end, bool child_reads)
        {
            SECURITY_ATTRIBUTES attributes = { sizeof(SECURITY_ATTRIBUTES), nullptr, TRUE };
            HANDLE read_end = nullptr, write_end = nullptr;

            if (!CreatePipe(&read_end, &write_end, &attributes, 0))
                return false;

            parent_end = child_reads? write_end : read_end;
            child_end = child_reads? read_end : write_end;
            SetHandleInformation(parent_end, HANDLE_FLAG_INHERIT, 0);
            return true;
        }
    }

    child_process_t::child_process_t() : __impl(new __impl_t())
    {
    }

    child_process_t::~child_process_t()
    {
    }

    // Starts a process.
    std::shared_ptr<child_process_t> child_process_t::start(const std::wstring & command,
                                                const std::wstring & directory, int flags)
    {
        std::shared_ptr<child_process_t> child(new child_process_t());
        __impl_t & impl = *child->__impl;

        HANDLE child_in = nullptr, child_out = nullptr, child_err = nullptr;
        bool ok = true;

        if ((flags & input) != 0)
            ok = ok && __make_pipe(impl.in, child_in, true);

        if ((flags & output) != 0)
            ok = ok && __make_pipe(impl.out, child_out, false);

        if ((flags & error) != 0)
            ok = ok && __make_pipe(impl.err, child_err, false);

        PROCESS_INFORMATION information = { 0 };

        if (ok)
        {
            STARTUPINFOW startup = { 0 };
            startup.cb = sizeof(startup);
            startup.dwFlags = STARTF_USESTDHANDLES;
            startup.hStdInput = child_in != nullptr? child_in : GetStdHandle(STD_INPUT_HANDLE);
            startup.hStdOutput = child_out != nullptr? child_out : GetStdHandle(STD_OUTPUT_HANDLE);
            startup.hStdError = child_err != nullptr? child_err : GetStdHandle(STD_ERROR_HANDLE);

            std::wstring line = L"cmd.exe /d /s /c \"" + command + L"\"";

            ok = CreateProcessW(nullptr, &line[0], nullptr, nullptr, TRUE,
                                CREATE_SUSPENDED | ((flags & no_window) != 0? CREATE_NO_WINDOW : 0), nullptr,
                                directory.empty()? nullptr : directory.c_str(), &startup, &information) != 0;
        }

        // The ends of the process are not the program's.
        for (HANDLE h : { child_in, child_out, child_err })
        {
            if (h != nullptr)
                CloseHandle(h);
        }

        if (!ok)
            return nullptr;

        // A job: the process and what it starts are ended together (kill).
        impl.job = CreateJobObjectW(nullptr, nullptr);
        if (impl.job != nullptr && !AssignProcessToJobObject(impl.job, information.hProcess))
        {
            CloseHandle(impl.job);
            impl.job = nullptr;
        }

        ResumeThread(information.hThread);
        CloseHandle(information.hThread);

        impl.process = information.hProcess;
        impl.pid = information.dwProcessId;

        return child;
    }

    // Reads from the output or the error.
    int child_process_t::read(int which, void * buffer, int count)
    {
        HANDLE pipe_end = which == 1? __impl->out : __impl->err;
        if (pipe_end == nullptr)
            return -1;

        // The end of a pipe is the error ERROR_BROKEN_PIPE; a read of 0 bytes that succeeds is a write of 0 bytes of the process.
        for (;;)
        {
            DWORD n = 0;
            if (ReadFile(pipe_end, buffer, (DWORD)count, &n, nullptr))
            {
                if (n == 0)
                    continue;

                return (int)n;
            }

            return GetLastError() == ERROR_BROKEN_PIPE? 0 : -1;
        }
    }

    // Writes to the standard input.
    int child_process_t::write(const void * buffer, int count)
    {
        HANDLE pipe_end = __impl->in;
        if (pipe_end == nullptr)
            return -1;

        DWORD n = 0;
        return WriteFile(pipe_end, buffer, (DWORD)count, &n, nullptr)? (int)n : -1;
    }

    // Closes the standard input.
    void child_process_t::close_input()
    {
        if (__impl->in != nullptr)
        {
            CloseHandle(__impl->in);
            __impl->in = nullptr;
        }
    }

    // Waits for the end of the process.
    bool child_process_t::wait(int timeout)
    {
        return WaitForSingleObject(__impl->process, timeout < 0? INFINITE : (DWORD)timeout) == WAIT_OBJECT_0;
    }

    // The exit code of a process that has ended.
    int child_process_t::exit_code()
    {
        DWORD value = 0;
        return GetExitCodeProcess(__impl->process, &value)? (int)value : -1;
    }

    // Ends the process and what it started.
    void child_process_t::kill()
    {
        if (__impl->job != nullptr)
            TerminateJobObject(__impl->job, 1);
        else
            TerminateProcess(__impl->process, 1);
    }

    // The number of the process.
    int child_process_t::id() const
    {
        return (int)__impl->pid;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

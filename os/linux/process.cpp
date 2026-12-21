
#include <os_process.h>

#include <cerrno>
#include <cstdio>
#include <cstring>
#include <filesystem>
#include <mutex>

#include <fcntl.h>
#include <signal.h>
#include <spawn.h>
#include <sys/wait.h>
#include <unistd.h>

extern char ** environ;

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // Run and wait.

    namespace
    {
        // Returns the exit code of a wait status.
        int __exit_code_of(int status)
        {
            if (WIFEXITED(status))
                return WEXITSTATUS(status);

            if (WIFSIGNALED(status))
                return 128 + WTERMSIG(status);

            return 1;
        }

        // Converts to a argv array, valid while `argv` lives.
        std::vector<char *> __to_c_argv(const std::vector<std::string> & argv)
        {
            std::vector<char *> r;
            for (const std::string & s : argv)
                r.push_back(const_cast<char *>(s.c_str()));

            r.push_back(nullptr);
            return r;
        }
    }

    // Starts a program that goes on after this process ends.
    bool start_detached(const std::vector<std::string> & argv)
    {
        if (argv.empty())
            return false;

        std::vector<char *> c_argv = __to_c_argv(argv);

        pid_t pid = fork();
        if (pid < 0)
            return false;

        if (pid == 0)
        {
            // A session of its own, nothing on the standard streams, a low priority.
            setsid();

            int null = open("/dev/null", O_RDWR);
            if (null >= 0)
            {
                dup2(null, 0);
                dup2(null, 1);
                dup2(null, 2);
                if (null > 2)
                    close(null);
            }

            nice(10);
            execvp(c_argv[0], c_argv.data());
            _exit(127);
        }

        return true;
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

        std::vector<char *> c_argv = __to_c_argv(argv);
        int fds[2] = { -1, -1 };
        posix_spawn_file_actions_t actions;
        posix_spawn_file_actions_t * actions_pointer = nullptr;

        if (output != nullptr)
        {
            output->clear();

            if (pipe(fds) != 0)
            {
                error = "cannot create a pipe";
                return false;
            }

            posix_spawn_file_actions_init(&actions);
            posix_spawn_file_actions_adddup2(&actions, fds[1], STDOUT_FILENO);
            posix_spawn_file_actions_addclose(&actions, fds[0]);
            posix_spawn_file_actions_addclose(&actions, fds[1]);
            actions_pointer = &actions;
        }

        pid_t pid;
        int err = posix_spawnp(&pid, argv[0].c_str(), actions_pointer, nullptr, c_argv.data(), environ);

        if (output != nullptr)
        {
            posix_spawn_file_actions_destroy(&actions);
            close(fds[1]);
        }

        if (err != 0)
        {
            if (output != nullptr)
                close(fds[0]);

            error = "cannot run '" + argv[0] + "': " + std::strerror(err)
                    + (err == ENOENT? " (is it installed and in PATH?)" : "");
            return false;
        }

        if (output != nullptr)
        {
            char buffer[4096];
            for (;;)
            {
                ssize_t n = read(fds[0], buffer, sizeof(buffer));
                if (n > 0)
                    output->append(buffer, (size_t)n);
                else if (n == 0 || errno != EINTR)
                    break;
            }

            close(fds[0]);
        }

        int status = 0;
        while (waitpid(pid, &status, 0) < 0)
        {
            if (errno != EINTR)
            {
                error = "waiting for '" + argv[0] + "' failed";
                return false;
            }
        }

        code = __exit_code_of(status);
        return true;
    }

    // Runs a command line with the shell, and takes its output.
    bool shell_capture(const std::string & command, std::string & output, int & code)
    {
        FILE * pipe = popen(command.c_str(), "r");
        if (pipe == nullptr)
            return false;

        char buffer[4096];
        size_t n;
        while ((n = fread(buffer, 1, sizeof(buffer), pipe)) > 0)
            output.append(buffer, n);

        int status = pclose(pipe);
        code = (status != -1 && WIFEXITED(status))? WEXITSTATUS(status) : status;
        return true;
    }

    ////////// ////////// ////////// ////////// //////////
    // A process that runs along the program.

    struct child_process_t::__impl_t
    {
        pid_t   pid = 0;
        int     in = -1, out = -1, err = -1;
        bool    done = false;
        int     status = 0;
        std::mutex  lock;

        ~__impl_t()
        {
            for (int fd : { in, out, err })
            {
                if (fd >= 0)
                    close(fd);
            }
        }
    };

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

        int in_pipe[2] = { -1, -1 }, out_pipe[2] = { -1, -1 }, err_pipe[2] = { -1, -1 };

        if (((flags & input) != 0 && pipe(in_pipe) != 0) || ((flags & output) != 0 && pipe(out_pipe) != 0) || ((flags & error) != 0 && pipe(err_pipe) != 0))
            return nullptr;

        std::string line = std::filesystem::path(command).string();
        std::string where = std::filesystem::path(directory).string();

        pid_t pid = fork();
        if (pid < 0)
            return nullptr;

        if (pid == 0)
        {
            setpgid(0, 0);

            if (in_pipe[0] >= 0) { dup2(in_pipe[0], 0); close(in_pipe[0]); close(in_pipe[1]); }
            if (out_pipe[1] >= 0) { dup2(out_pipe[1], 1); close(out_pipe[0]); close(out_pipe[1]); }
            if (err_pipe[1] >= 0) { dup2(err_pipe[1], 2); close(err_pipe[0]); close(err_pipe[1]); }

            if (!where.empty() && chdir(where.c_str()) != 0)
                _exit(127);

            execl("/bin/sh", "sh", "-c", line.c_str(), (char *)nullptr);
            _exit(127);
        }

        if (in_pipe[0] >= 0) close(in_pipe[0]);
        if (out_pipe[1] >= 0) close(out_pipe[1]);
        if (err_pipe[1] >= 0) close(err_pipe[1]);

        impl.pid = pid;
        impl.in = in_pipe[1];
        impl.out = out_pipe[0];
        impl.err = err_pipe[0];

        return child;
    }

    // Reads from the output or the error.
    int child_process_t::read(int which, void * buffer, int count)
    {
        int fd = which == 1? __impl->out : __impl->err;
        if (fd < 0)
            return -1;

        ssize_t n;
        do { n = ::read(fd, buffer, (size_t)count); } while (n < 0 && errno == EINTR);
        return n >= 0? (int)n : -1;
    }

    // Writes to the standard input.
    int child_process_t::write(const void * buffer, int count)
    {
        int fd = __impl->in;
        if (fd < 0)
            return -1;

        ssize_t n;
        do { n = ::write(fd, buffer, (size_t)count); } while (n < 0 && errno == EINTR);
        return n >= 0? (int)n : -1;
    }

    // Closes the standard input.
    void child_process_t::close_input()
    {
        if (__impl->in >= 0)
        {
            close(__impl->in);
            __impl->in = -1;
        }
    }

    // Waits for the end of the process.
    bool child_process_t::wait(int timeout)
    {
        std::lock_guard<std::mutex> guard(__impl->lock);
        int waited = 0;

        while (!__impl->done)
        {
            pid_t r = waitpid(__impl->pid, &__impl->status, timeout < 0? 0 : WNOHANG);
            if (r == __impl->pid || (r < 0 && errno != EINTR))
            {
                __impl->done = true;
                break;
            }

            if (timeout >= 0)
            {
                if (waited >= timeout)
                    break;

                usleep(1000);
                waited++;
            }
        }

        return __impl->done;
    }

    // The exit code of a process that has ended.
    int child_process_t::exit_code()
    {
        std::lock_guard<std::mutex> guard(__impl->lock);

        if (!__impl->done)
            return -1;

        int status = __impl->status;
        return WIFEXITED(status)? WEXITSTATUS(status) : (WIFSIGNALED(status)? 128 + WTERMSIG(status) : status);
    }

    // Ends the process and what it started.
    void child_process_t::kill()
    {
        if (::kill(-__impl->pid, SIGKILL) != 0)
            ::kill(__impl->pid, SIGKILL);
    }

    // The number of the process.
    int child_process_t::id() const
    {
        return (int)__impl->pid;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

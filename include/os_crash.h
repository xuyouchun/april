#ifndef __OS_CRASH_H__
#define __OS_CRASH_H__

// What the platform does when a process crashes (an access violation, a stack overflow, an abort): it writes a dump of the process and a text with what is known,
// in a directory that is kept, for the diagnosis. Implemented by os/<APRIL_OS>/crash.cpp. See docs/os-layer.md.

#include <string>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::os {

    // Makes the process write a dump when it crashes. `program` names the files, `info` goes into the text (the version of April). The directory is APRIL_CRASH_DIR, or
    // `crashes` in the local data of the user (the cache directory of April is next to it). APRIL_CRASH_DUMP=full writes all the memory, off turns it off. Called once, early.
    void install_crash_handler(const std::string & program, const std::string & info);

    // The program ends by itself with an error that nothing handles (an exception that nobody catches, an invalid cast, an index out of range of native code): it
    // would end without a trace, so the reason and the stack are written as a text (`<program>-<time>-<pid>.failure.txt`) into the directory of the dumps, then the
    // process exits with the code. Without the handler (APRIL_CRASH_DUMP=off, Linux) only the exit.
    void fail_process(const std::string & reason, int exit_code);

    // The directory of the dumps.
    std::string crash_directory();

    // A dump that was written: the path of the dump, and of the text.
    struct crash_entry_t
    {
        std::string dump;
        std::string text;
        long long   time = 0;       // seconds since 1970
        long long   size = 0;       // bytes of the dump
    };

    // The dumps in the directory, the newest first.
    std::vector<crash_entry_t> list_crashes();

}

#endif

#ifndef __OS_SYSTEM_H__
#define __OS_SYSTEM_H__

// The system: the environment and the process, the files, the console, the paths, the random bytes,
// the stack of the calls, and the facts of the platform. What the rest of april asks the operating
// system for, with no #if of the platform in it. Implemented by os/<APRIL_OS>/system.cpp and
// file.cpp. See docs/os-layer.md.

#include <cstdint>
#include <cstdio>
#include <filesystem>
#include <string>
#include <vector>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The process and the environment.

    // The number of the running process.
    int process_id();

    // Sets a variable of the environment, a null value removes it; false when it fails.
    bool set_env(const std::string & name, const char * value);

    // Whether the stream is a terminal.
    bool is_terminal(FILE * file);

    // The arguments of the command line as UTF-8. The arguments of main are in the code page of the
    // system on Windows, and the paths with other characters would not survive.
    std::vector<std::string> command_line_arguments(int argc, char ** argv);

    // The name of the locale of the user ("en-US"), empty when the system does not tell.
    std::string user_locale_name();

    // The directory where the user's caches are kept, empty when the system has none ("%LOCALAPPDATA%/april/cache",
    // "$XDG_CACHE_HOME/april", "$HOME/.cache/april").
    std::filesystem::path user_cache_directory();

    // The id of the time zone of the system: the key of Windows ("Pacific Standard Time"), or the name of
    // the IANA database; empty when it is not known.
    std::wstring time_zone_id();

    ////////// ////////// ////////// ////////// //////////
    // Text, files and paths.

    // Whether the narrow strings of the system (the paths, the streams) are in its code page, not in UTF-8
    // (Windows): the programs set UTF-8 for the paths and the wide streams then.
    bool narrow_text_is_ansi();

    // Makes the console write UTF-8.
    void set_console_utf8();

    // Whether a character separates the parts of a path.
    bool is_path_separator(int c);

    // The character that separates the paths of a list (PATH): ';' or ':'.
    char path_list_separator();

    // The path of a text, to open a file: the path is not in the code page of the system.
    std::filesystem::path path_of_text(const std::wstring & text);

    // Opens a file, or an address, with the program that the system has for it (the default browser for a page); false when it cannot.
    bool open_with_default_app(const std::filesystem::path & path);

    // Opens a file (fopen).
    FILE * open_file(const std::filesystem::path & path, const char * mode);

    // The position of a file, 64 bits.
    int64_t file_tell(FILE * file);

    // Moves in a file (fseek), 64 bits; 0 when it is done.
    int file_seek(FILE * file, int64_t offset, int origin);

    // Sets the length of an open file; true when it is done.
    bool file_truncate(FILE * file, int64_t length);

    ////////// ////////// ////////// ////////// //////////
    // Random, certificates, calls.

    // Fills a buffer with random bytes of the generator of the system (for keys).
    void random_bytes(void * buffer, uint64_t count);

    // The certificates (DER) of the store of trusted roots of the system; none on the platforms that have no store
    // that the programs can read.
    const std::vector<std::vector<uint8_t>> & root_certificates();

    // The stack of the calls, a frame per line; the first `trim` frames are not in it. Empty when the platform
    // cannot tell.
    std::string call_stack_text(int trim);

    // Prints the stack of the calls to the standard output.
    void print_call_stack(int trim);

}   // namespace X_ROOT_NS::os

#endif // __OS_SYSTEM_H__

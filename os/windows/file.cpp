
#include <os_system.h>

#include <io.h>
#include <stdio.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // Files.

    // Opens a file (the path is wide: it is not in the code page of the system).
    FILE * open_file(const std::filesystem::path & path, const char * mode)
    {
        std::wstring wmode;
        for (const char * p = mode; *p != 0; p++)
            wmode += (wchar_t)*p;

        return _wfopen(path.c_str(), wmode.c_str());
    }

    // The position of a file.
    int64_t file_tell(FILE * file)
    {
        return _ftelli64(file);
    }

    // Moves in a file.
    int file_seek(FILE * file, int64_t offset, int origin)
    {
        return _fseeki64(file, offset, origin);
    }

    // Sets the length of an open file.
    bool file_truncate(FILE * file, int64_t length)
    {
        return _chsize_s(_fileno(file), length) == 0;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

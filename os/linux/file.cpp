
#include <os_system.h>

#include <stdio.h>
#include <unistd.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // Files.

    // Opens a file.
    FILE * open_file(const std::filesystem::path & path, const char * mode)
    {
        return fopen(path.string().c_str(), mode);
    }

    // The position of a file.
    int64_t file_tell(FILE * file)
    {
        return ftello(file);
    }

    // Moves in a file.
    int file_seek(FILE * file, int64_t offset, int origin)
    {
        return fseeko(file, offset, origin);
    }

    // Sets the length of an open file.
    bool file_truncate(FILE * file, int64_t length)
    {
        return ftruncate(fileno(file), (off_t)length) == 0;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

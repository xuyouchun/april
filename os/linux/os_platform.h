#ifndef __OS_PLATFORM_H__
#define __OS_PLATFORM_H__

// The macros of the platform (Linux, and the other POSIX systems) that the headers of april use.
// Nothing else is here: the platform headers are found through the include path (os/<APRIL_OS>), so
// a header that includes <os_platform.h> gets the one of the platform it is built for, and has no
// #if of its own.

// A symbol of a shared library that others use: the one that the library gives out, and the one
// that the user of the library takes.
#define X_OS_DLL_EXPORT     __attribute__((visibility("default")))
#define X_OS_DLL_IMPORT     __attribute__((visibility("default")))

#endif // __OS_PLATFORM_H__

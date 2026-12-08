#ifndef __OS_PLATFORM_H__
#define __OS_PLATFORM_H__

// The macros of the platform (Windows) that the headers of april use. Nothing else is here: the
// platform headers are found through the include path (os/<APRIL_OS>), so a header that includes
// <os_platform.h> gets the one of the platform it is built for, and has no #if of its own.

// A symbol of a shared library that others use: the one that the library gives out, and the one
// that the user of the library takes (MinGW links to the symbols of a DLL without dllimport).
#define X_OS_DLL_EXPORT     __declspec(dllexport)
#define X_OS_DLL_IMPORT

#endif // __OS_PLATFORM_H__

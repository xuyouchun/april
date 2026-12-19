/* The library of C that the tests of DllImport call (test_ffi.py makes it with clang). */

#include <stdint.h>
#include <string.h>
#include <stdlib.h>

#ifdef _WIN32
    #define EXPORT __declspec(dllexport)
#else
    #define EXPORT
#endif

/* Out and ref params. */
EXPORT void ffi_divmod(int32_t a, int32_t b, int32_t * quotient, int32_t * remainder)
{
    *quotient = a / b;
    *remainder = a % b;
}

EXPORT void ffi_scale(double * value, double factor) { *value *= factor; }

EXPORT void ffi_set_flag(uint8_t * flag, uint16_t * letter, void ** pointer)
{
    *flag = 1;
    *letter = 'Z';
    *pointer = (void *)flag;
}

/* An array of strings (char **, the last one is null). */
EXPORT int32_t ffi_count(const char ** items)
{
    int32_t count = 0;
    while (items != NULL && items[count] != NULL)
        count++;
    return count;
}

EXPORT int64_t ffi_total_length(const char ** items)
{
    int64_t total = 0;
    for (int32_t k = 0; items != NULL && items[k] != NULL; k++)
        total += (int64_t)strlen(items[k]);
    return total;
}

EXPORT const char * ffi_item(const char ** items, int32_t index) { return items[index]; }

/* The same with 16 bit characters. */
EXPORT int64_t ffi_wide_total_length(const uint16_t ** items)
{
    int64_t total = 0;
    for (int32_t k = 0; items != NULL && items[k] != NULL; k++)
    {
        int32_t n = 0;
        while (items[k][n] != 0)
            n++;
        total += n;
    }
    return total;
}

/* A string that the function makes (the program copies it). */
static char __text[64];

EXPORT const char * ffi_greeting(const char * name)
{
    strcpy(__text, "hello ");
    strncat(__text, name == NULL? "nobody" : name, 40);
    return __text;
}

/* The integers of the width of the pointer: NInt, NUInt. */
EXPORT intptr_t ffi_nint_add(intptr_t a, intptr_t b) { return a + b; }

EXPORT uintptr_t ffi_nuint_shift(uintptr_t a, int32_t n) { return a << n; }

EXPORT void ffi_nint_out(intptr_t * result, uintptr_t * unsigned_result)
{
    *result = -(intptr_t)sizeof(intptr_t);
    *unsigned_result = (uintptr_t)sizeof(uintptr_t) * 3;
}

EXPORT intptr_t ffi_nint_size(void) { return (intptr_t)sizeof(intptr_t); }

/* A string of 16 bit characters (the W functions of Windows give such strings), and a call that waits. */
EXPORT const uint16_t * ffi_wide_greeting(void)
{
    static const uint16_t text[] = { 'h', 0x00E9, 'l', 'l', 'o', ' ', 0x4E16, 0x754C, 0 };
    return text;
}

#ifdef _WIN32
#include <windows.h>
EXPORT void ffi_wait(int32_t milliseconds) { Sleep((DWORD)milliseconds); }
#else
#include <unistd.h>
EXPORT void ffi_wait(int32_t milliseconds) { usleep((useconds_t)milliseconds * 1000); }
#endif

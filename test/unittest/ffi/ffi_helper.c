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

/* A struct that C fills (and reads): [StructLayout(LayoutKind.Sequential)] on the side of the program. */
typedef struct ffi_point_t { int32_t x; int32_t y; double weight; uint8_t flag; int64_t big; } ffi_point_t;

EXPORT void ffi_point_fill(ffi_point_t * p) { p->x = 3; p->y = -4; p->weight = 2.5; p->flag = 1; p->big = 1234567890123LL; }

EXPORT void ffi_point_scale(ffi_point_t * p, int32_t k) { p->x *= k; p->y *= k; p->weight *= k; p->big += k; }

/* Callbacks: C calls a function pointer of the program. */
EXPORT int32_t ffi_apply_int(int32_t (*f)(int32_t, int32_t), int32_t n)
{
    int32_t sum = 0;
    for (int32_t i = 1; i <= n; i++)
        sum += f(i, i * 2);
    return sum;
}

EXPORT double ffi_apply_double(double (*f)(double, float, int64_t), double a)
{
    return f(a, 1.5f, 40) + f(a * 2, 0.5f, 2);
}

EXPORT void ffi_apply_void(void (*f)(const void *), int32_t * value)
{
    f(value);
}

EXPORT int32_t ffi_apply_bool(uint8_t (*f)(int32_t), int32_t n)
{
    int32_t count = 0;
    for (int32_t i = 0; i < n; i++)
        if (f(i))
            count++;
    return count;
}

/* Structs, unions and bit fields: the memory that the language layout makes is the one that C makes. */
typedef struct { uint32_t ready : 1; uint32_t mode : 3; uint32_t : 4; uint32_t count : 8; } layout_flags_t;
typedef struct { int32_t a : 3; int32_t b : 5; uint8_t c : 2; uint8_t d : 6; int32_t : 0; int32_t e : 4; } layout_signed_t;
typedef union { int32_t whole; uint32_t low : 4; int32_t high : 8; } layout_mixed_t;
typedef struct { int32_t kind; union { int32_t i; float f; } value; union { int16_t lo; int16_t other; }; uint8_t tag[4]; } layout_packet_t;

EXPORT void ffi_layout_flags_fill(layout_flags_t * f) { f->ready = 1; f->mode = 5; f->count = 200; }
EXPORT int32_t ffi_layout_flags_sum(layout_flags_t * f) { return f->ready * 10000 + f->mode * 1000 + f->count; }
EXPORT void ffi_layout_signed_fill(layout_signed_t * s) { s->a = -3; s->b = 15; s->c = 3; s->d = 33; s->e = 5; }
EXPORT int32_t ffi_layout_signed_sum(layout_signed_t * s) { return s->a * 10000 + s->b * 1000 + s->c * 100 + s->d * 10 + s->e; }
EXPORT int32_t ffi_layout_mixed_read(layout_mixed_t * m) { return m->low * 1000 + m->high; }
EXPORT void ffi_layout_packet_fill(layout_packet_t * p) { p->kind = 3; p->value.f = 2.0f; p->lo = 7; p->tag[1] = 9; }
EXPORT int32_t ffi_layout_packet_sum(layout_packet_t * p) { return p->kind + p->value.i + p->other + p->tag[1]; }
EXPORT int32_t ffi_layout_sizes(int32_t which)
{
    switch (which)
    {
        case 0: return (int32_t)sizeof(layout_flags_t);
        case 1: return (int32_t)sizeof(layout_signed_t);
        case 2: return (int32_t)sizeof(layout_mixed_t);
        default: return (int32_t)sizeof(layout_packet_t);
    }
}


#include <os_memory.h>

// Declared here instead of including <windows.h>, whose macros pollute the project.
extern "C" {
    __declspec(dllimport) void * __stdcall VirtualAlloc(void * address, size_t size, unsigned long type, unsigned long protect);
    __declspec(dllimport) int __stdcall VirtualFree(void * address, size_t size, unsigned long type);
    __declspec(dllimport) void __stdcall GetCurrentThreadStackLimits(unsigned long long * low, unsigned long long * high);
}

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The address space.

    // Reserves address space.
    void * reserve_address_space(uint64_t bytes)
    {
        return ::VirtualAlloc(nullptr, bytes, 0x2000 /* MEM_RESERVE */, 1 /* PAGE_NOACCESS */);
    }

    // Gives a reservation back (the size is not needed: the whole reservation goes).
    void release_address_space(void * address, uint64_t bytes)
    {
        (void)bytes;
        ::VirtualFree(address, 0, 0x8000 /* MEM_RELEASE */);
    }

    // Makes the pages usable.
    bool commit_memory(void * address, uint64_t bytes)
    {
        return ::VirtualAlloc(address, bytes, 0x1000 /* MEM_COMMIT */, 4 /* PAGE_READWRITE */) != nullptr;
    }

    // Takes the memory of the pages back.
    void decommit_memory(void * address, uint64_t bytes)
    {
        ::VirtualFree(address, bytes, 0x4000 /* MEM_DECOMMIT */);
    }

    ////////// ////////// ////////// ////////// //////////
    // The stack.

    // The high bound of the stack of the calling thread.
    void ** stack_high()
    {
        unsigned long long low = 0, high = 0;
        ::GetCurrentThreadStackLimits(&low, &high);

        return (void **)high;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

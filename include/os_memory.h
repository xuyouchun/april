#ifndef __OS_MEMORY_H__
#define __OS_MEMORY_H__

// The address space and the stack: what the garbage collector asks the operating system for.
// Implemented by os/<APRIL_OS>/memory.cpp. See docs/os-layer.md.

#include <cstdint>

#ifndef X_ROOT_NS
#define X_ROOT_NS april
#endif

namespace X_ROOT_NS::os {

    // Reserves `bytes` of address space (no memory is used, nothing can be accessed yet); null when it
    // cannot be. The address is not aligned more than a page.
    void * reserve_address_space(uint64_t bytes);

    // Gives a reservation back. `bytes` is the size that was reserved.
    void release_address_space(void * address, uint64_t bytes);

    // Makes the pages of a reserved range usable (readable and writable, zero filled when they were not
    // used before); false when the system has no memory for them.
    bool commit_memory(void * address, uint64_t bytes);

    // Takes the memory of the pages back (the range stays reserved, and can not be accessed).
    void decommit_memory(void * address, uint64_t bytes);

    // The high bound of the stack of the calling thread (the stack grows down from it); null when the
    // system cannot tell.
    void ** stack_high();

}   // namespace X_ROOT_NS::os

#endif // __OS_MEMORY_H__

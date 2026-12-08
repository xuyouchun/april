
#include <os_memory.h>

#include <pthread.h>
#include <sys/mman.h>

namespace X_ROOT_NS::os {

    ////////// ////////// ////////// ////////// //////////
    // The address space.

    // Reserves address space.
    void * reserve_address_space(uint64_t bytes)
    {
        void * p = ::mmap(nullptr, bytes, PROT_NONE, MAP_PRIVATE | MAP_ANONYMOUS | MAP_NORESERVE, -1, 0);
        return p == MAP_FAILED? nullptr : p;
    }

    // Gives a reservation back.
    void release_address_space(void * address, uint64_t bytes)
    {
        ::munmap(address, bytes);
    }

    // Makes the pages usable.
    bool commit_memory(void * address, uint64_t bytes)
    {
        return ::mprotect(address, bytes, PROT_READ | PROT_WRITE) == 0;
    }

    // Takes the memory of the pages back.
    void decommit_memory(void * address, uint64_t bytes)
    {
        ::madvise(address, bytes, MADV_DONTNEED);
        ::mprotect(address, bytes, PROT_NONE);
    }

    ////////// ////////// ////////// ////////// //////////
    // The stack.

    // The high bound of the stack of the calling thread.
    void ** stack_high()
    {
        void ** high = nullptr;

        pthread_attr_t attr;
        if (pthread_getattr_np(pthread_self(), &attr) == 0)
        {
            void * stack_addr = nullptr;
            size_t stack_size = 0;

            if (pthread_attr_getstack(&attr, &stack_addr, &stack_size) == 0)
                high = (void **)((char *)stack_addr + stack_size);

            pthread_attr_destroy(&attr);
        }

        return high;
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os


#include <os_memory.h>

#include <pthread.h>
#include <sys/mman.h>
#include <sys/resource.h>
#include <unistd.h>
#include <cstdio>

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
    // The memory of the process.

    // The resident-and-private memory of the process, from /proc/self/statm (in pages).
    uint64_t process_memory_bytes()
    {
        unsigned long long size = 0, resident = 0;
        FILE * f = ::fopen("/proc/self/statm", "r");
        if (f == nullptr)
            return 0;

        int n = ::fscanf(f, "%llu %llu", &size, &resident);
        ::fclose(f);
        return n == 2? resident * (uint64_t)::sysconf(_SC_PAGESIZE) : 0;
    }

    // The physical memory of the machine.
    uint64_t physical_memory_bytes()
    {
        long pages = ::sysconf(_SC_PHYS_PAGES), size = ::sysconf(_SC_PAGESIZE);
        return pages > 0 && size > 0? (uint64_t)pages * (uint64_t)size : 0;
    }

    // RLIMIT_DATA (not RLIMIT_AS: the address space the GC reserves does not use memory).
    void limit_process_memory(uint64_t bytes)
    {
        rlimit limit = { (rlim_t)bytes, (rlim_t)bytes };
        ::setrlimit(RLIMIT_DATA, &limit);
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

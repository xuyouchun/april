
#include <os_memory.h>

// Declared here instead of including <windows.h>, whose macros pollute the project.
extern "C" {
    __declspec(dllimport) void * __stdcall VirtualAlloc(void * address, size_t size, unsigned long type, unsigned long protect);
    __declspec(dllimport) int __stdcall VirtualFree(void * address, size_t size, unsigned long type);
    __declspec(dllimport) void __stdcall GetCurrentThreadStackLimits(unsigned long long * low, unsigned long long * high);
    __declspec(dllimport) void * __stdcall GetCurrentProcess();
    __declspec(dllimport) void * __stdcall CreateJobObjectW(void * attributes, const wchar_t * name);
    __declspec(dllimport) int __stdcall AssignProcessToJobObject(void * job, void * process);
    __declspec(dllimport) int __stdcall SetInformationJobObject(void * job, int info_class, void * info, unsigned long size);
    __declspec(dllimport) int __stdcall K32GetProcessMemoryInfo(void * process, void * counters, unsigned long size);
    __declspec(dllimport) int __stdcall GlobalMemoryStatusEx(void * status);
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
    // The memory of the process.

    // The committed memory of the process (PROCESS_MEMORY_COUNTERS_EX::PrivateUsage).
    uint64_t process_memory_bytes()
    {
        struct counters_t
        {
            unsigned long cb, page_faults;
            size_t peak_working_set, working_set, quota_peak_paged, quota_paged, quota_peak_nonpaged,
                   quota_nonpaged, pagefile, peak_pagefile, private_usage;
        } c = {};

        c.cb = sizeof(c);
        return ::K32GetProcessMemoryInfo(::GetCurrentProcess(), &c, sizeof(c))? (uint64_t)c.private_usage : 0;
    }

    // The physical memory of the machine.
    uint64_t physical_memory_bytes()
    {
        struct status_t
        {
            unsigned long length, load;
            unsigned long long total_phys, avail_phys, total_page, avail_page, total_virtual, avail_virtual, avail_ext;
        } s = {};

        s.length = sizeof(s);
        return ::GlobalMemoryStatusEx(&s)? (uint64_t)s.total_phys : 0;
    }

    // A Job Object with a memory limit per process: it holds for the children (they join the job).
    void limit_process_memory(uint64_t bytes)
    {
        void * job = ::CreateJobObjectW(nullptr, nullptr);
        if (job == nullptr)
            return;

        // JOBOBJECT_EXTENDED_LIMIT_INFORMATION (x64): basic 64 bytes, io counters 48, then the four sizes.
        struct info_t
        {
            long long per_process_time, per_job_time;
            unsigned long flags;
            size_t min_ws, max_ws;
            unsigned long active_processes;
            size_t affinity;
            unsigned long priority, scheduling;
            unsigned long long io[6];
            size_t process_limit, job_limit, peak_process, peak_job;
        } info = {};

        info.flags = 0x100;                 // JOB_OBJECT_LIMIT_PROCESS_MEMORY
        info.process_limit = (size_t)bytes;

        if (::SetInformationJobObject(job, 9 /* JobObjectExtendedLimitInformation */, &info, sizeof(info)))
            ::AssignProcessToJobObject(job, ::GetCurrentProcess());     // The job stays open for the life of the process.
    }

    ////////// ////////// ////////// ////////// //////////

}   // namespace X_ROOT_NS::os

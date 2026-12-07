#ifndef __PARALLEL_H__
#define __PARALLEL_H__

#include <common.h>
#include <algorithm>
#include <atomic>
#include <cstdlib>
#include <exception>
#include <thread>
#include <vector>

namespace X_ROOT_NS {

    ////////// ////////// ////////// ////////// //////////

    // The number of threads that the compiler uses for the work that is done by file (the read of the files, the syntax of the files): the
    // environment variable APRIL_JOBS tells it, 1 turns the threads off. Without it, it is the number of the cores, 8 at most.
    inline size_t parallel_jobs()
    {
        static const size_t jobs = []() -> size_t {
            if (const char * text = std::getenv("APRIL_JOBS"))
            {
                long n = std::atol(text);
                if (n >= 1)
                    return (size_t)std::min<long>(n, 64);
            }

            unsigned cores = std::thread::hardware_concurrency();
            return cores == 0? 1 : (size_t)std::min<unsigned>(cores, 8);
        }();

        return jobs;
    }

    // Calls fn(index) for each index of [0, count): the calls are made by `jobs` threads (the calling thread is one of them), an index is given to
    // one thread only, in the order of the indexes. The call that throws does not stop the others: the exception of the first one (by index) is
    // thrown after all of them have ended.
    template<typename fn_t>
    void parallel_for(size_t count, size_t jobs, fn_t && fn)
    {
        if (count == 0)
            return;

        jobs = std::min(jobs, count);
        if (jobs <= 1)
        {
            for (size_t index = 0; index < count; index++)
                fn(index);

            return;
        }

        std::atomic<size_t> next(0);
        std::vector<std::exception_ptr> errors(count);

        auto work = [&]() {
            while (true)
            {
                size_t index = next.fetch_add(1);
                if (index >= count)
                    break;

                try
                {
                    fn(index);
                }
                catch (...)
                {
                    errors[index] = std::current_exception();
                }
            }
        };

        std::vector<std::thread> threads;
        for (size_t k = 1; k < jobs; k++)
            threads.emplace_back(work);

        work();

        for (std::thread & thread : threads)
            thread.join();

        for (std::exception_ptr & error : errors)
        {
            if (error)
                std::rethrow_exception(error);
        }
    }

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS

#endif  // __PARALLEL_H__

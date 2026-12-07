#ifndef __PHASE_TIMES_H__
#define __PHASE_TIMES_H__

#include <common.h>
#include <chrono>
#include <cstdio>
#include <cstdlib>

namespace X_ROOT_NS {

    ////////// ////////// ////////// ////////// //////////

    // The times of the phases of the compiler (tools/bench_compile.py): APRIL_TIMES=1 writes to the error output the time of each phase, from the start of
    // main. It costs one test of a variable when it is off.
    //
    //     [times]     12.3 ms  main
    //     [times]     95.1 ms  references loaded                   82.8 ms
    //
    // The origin is in the environment (APRIL_TIMES_T0, the first mark sets it), so all the modules of the process have the same one.

    inline bool phase_times_on()
    {
        static const bool on = std::getenv("APRIL_TIMES") != nullptr;
        return on;
    }

    inline double phase_clock_ms()
    {
        return std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now().time_since_epoch()).count();
    }

    inline double phase_origin_ms()
    {
        static const double origin = []() {
            if (const char * text = std::getenv("APRIL_TIMES_T0"))
                return std::atof(text);

            double now = phase_clock_ms();
            char buffer[64];
            std::snprintf(buffer, sizeof(buffer), "%.6f", now);
        #ifdef _WIN32
            _putenv_s("APRIL_TIMES_T0", buffer);
        #else
            setenv("APRIL_TIMES_T0", buffer, 1);
        #endif
            return now;
        }();

        return origin;
    }

    // A mark: what happened at this time.
    inline void phase_mark(const char * name)
    {
        if (phase_times_on())
            std::fprintf(stderr, "[times] %9.1f ms  %s\n", phase_clock_ms() - phase_origin_ms(), name);
    }

    // The time of a scope: it is told when the scope ends.
    class phase_scope_t
    {
    public:
        explicit phase_scope_t(const char * name) : __name(name), __start(phase_times_on()? phase_clock_ms() : 0) { }

        ~phase_scope_t()
        {
            if (phase_times_on())
            {
                double now = phase_clock_ms();
                std::fprintf(stderr, "[times] %9.1f ms  %-36s %8.1f ms\n", now - phase_origin_ms(), __name, now - __start);
            }
        }

    private:
        const char *    __name;
        double          __start;
    };

    ////////// ////////// ////////// ////////// //////////

}   // X_ROOT_NS

#endif  // __PHASE_TIMES_H__

// Linux: no backend of the system yet (X11 comes later): the library uses the null backend.

#include <os_window.h>
#include <time.h>

const forms_backend_t * os_forms_backend() { return nullptr; }

int64_t os_forms_tick_ms()
{
    timespec ts;
    clock_gettime(CLOCK_MONOTONIC, &ts);
    return (int64_t)ts.tv_sec * 1000 + ts.tv_nsec / 1000000;
}

void os_forms_sleep_ms(int32_t ms)
{
    timespec ts = { ms / 1000, (long)(ms % 1000) * 1000000L };
    nanosleep(&ts, nullptr);
}

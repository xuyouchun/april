// april_forms: the exported functions of include/os_window.h. They send the work to the backend (the one of the system or the null one) and keep the queue of the
// events. No STL, no exceptions: the library has no dependency but the system (docs/forms-design.md).

#include <stdio.h>
#include <stdlib.h>
#include <os_window.h>
#include <string.h>

namespace {

const int QUEUE_SIZE = 4096;                // a power of two

forms_event_t       __queue[QUEUE_SIZE];
volatile int        __lock;
unsigned            __head, __tail;         // the events are __queue[__head .. __tail)
const forms_backend_t * __backend;
int                 __started;

struct __guard_t
{
    __guard_t()  { while (__atomic_exchange_n(&__lock, 1, __ATOMIC_ACQUIRE)) { } }
    ~__guard_t() { __atomic_store_n(&__lock, 0, __ATOMIC_RELEASE); }
};

bool __pop(forms_event_t * event)
{
    __guard_t guard;
    if (__head == __tail)
        return false;

    *event = __queue[__head % QUEUE_SIZE];
    __head++;
    return true;
}

bool __ascii_equals(const uint16_t * text, const char * ascii)
{
    if (text == nullptr)
        return *ascii == 0;

    for (; *ascii; ascii++, text++)
        if (*text != (uint16_t)*ascii)
            return false;

    return *text == 0;
}

} // namespace

void forms_push_event(const forms_event_t * event)
{
    __guard_t guard;

    // When the queue is full the oldest mouse move is the best one to lose; for the simplicity the oldest event goes.
    if (__tail - __head >= (unsigned)QUEUE_SIZE)
        __head++;

    forms_event_t & e = __queue[__tail % QUEUE_SIZE];
    e = *event;
    if (e.time == 0)
        e.time = os_forms_tick_ms();

    __tail++;
}

int32_t forms_queue_count()
{
    __guard_t guard;
    return (int32_t)(__tail - __head);
}

namespace {
uint16_t __composition[1024];
int32_t  __composition_length;
}

void forms_push_composition(int64_t window, const uint16_t * text, int32_t length, int32_t cursor)
{
    if (length > 1023)
        length = 1023;

    for (int32_t i = 0; i < length; i++)
        __composition[i] = text[i];

    __composition_length = length;

    forms_event_t e;
    memset(&e, 0, sizeof(e));
    e.kind = FORMS_EVENT_COMPOSITION;
    e.window = window;
    e.a = cursor;
    e.b = length;
    forms_push_event(&e);
}

X_FORMS_API int32_t forms_composition_text(uint16_t * buffer, int32_t capacity)
{
    int32_t n = __composition_length < capacity ? __composition_length : capacity;
    for (int32_t i = 0; i < n; i++)
        buffer[i] = __composition[i];

    return __composition_length;
}

X_FORMS_API int32_t forms_abi_version(void) { return APRIL_FORMS_ABI_VERSION; }

X_FORMS_API int32_t forms_init(const uint16_t * app_name, const uint16_t * backend)
{
    if (__started)
        return 1;

    __backend = nullptr;
    if (!__ascii_equals(backend, "null"))
        __backend = os_forms_backend();

    if (__backend != nullptr && !__backend->init(app_name))
        __backend = nullptr;

    if (__backend == nullptr)
    {
        if (backend != nullptr && backend[0] != 0 && !__ascii_equals(backend, "null"))
            return 0;                       // a backend was asked and there is none

        __backend = forms_null_backend();
        if (!__backend->init(app_name))
            return 0;
    }

    { __guard_t guard; __head = __tail = 0; }
    __started = 1;
    return 1;
}

X_FORMS_API void forms_shutdown(void)
{
    if (__started)
    {
        __backend->shutdown();
        __started = 0;
        __backend = nullptr;
    }
}

static void (*__live_callback)(void) = nullptr;
static int32_t __live = 0;

X_FORMS_API void forms_test_run_live(void) { forms_run_live_callback(); }

X_FORMS_API void forms_set_live_callback(void (*callback)(void)) { __live_callback = callback; }

void forms_run_live_callback()
{
    if (__live_callback == nullptr || __live)
        return;

    __live = 1;
    __live_callback();
    __live = 0;
}

X_FORMS_API void forms_window_begin_resize(int64_t window)
{
    if (__started && __backend->window_begin_resize != nullptr)
        __backend->window_begin_resize(window);
}

X_FORMS_API int32_t forms_next_event(int32_t timeout_ms, forms_event_t * event)
{
    if (!__started)
        return 0;

    int64_t start = os_forms_tick_ms();

    for (;;)
    {
        if (__pop(event))
            return 1;

        int32_t wait = timeout_ms;
        if (timeout_ms > 0)
        {
            int64_t left = timeout_ms - (os_forms_tick_ms() - start);
            wait = left > 0 ? (int32_t)left : 0;
        }

        // (in the loop of the system that changes a size the system must not be asked for messages: it has its own)
        if (!__live)
            __backend->pump(wait);

        if (__pop(event))
            return 1;

        if (timeout_ms == 0)
            return 0;

        if (timeout_ms > 0 && os_forms_tick_ms() - start >= timeout_ms)
            return 0;
    }
}

X_FORMS_API void forms_wake(void)
{
    forms_event_t e;
    memset(&e, 0, sizeof(e));
    e.kind = FORMS_EVENT_WAKE;
    forms_push_event(&e);

    if (__backend != nullptr)
        __backend->wake();
}

X_FORMS_API void forms_test_post_event(const forms_event_t * event)
{
    forms_push_event(event);
    if (__backend != nullptr)
        __backend->wake();
}

X_FORMS_API int64_t forms_timer_start(int32_t ms, int32_t repeat) { return __started ? __backend->timer_start(ms, repeat) : 0; }
X_FORMS_API void forms_timer_cancel(int64_t timer) { if (__started) __backend->timer_cancel(timer); }

#define FORWARD(call) if (__started) __backend->call

X_FORMS_API int64_t forms_window_create(const uint16_t * title, int32_t width, int32_t height, int32_t flags, int64_t parent)
{
    return __started ? __backend->window_create(title, width, height, flags, parent) : 0;
}

X_FORMS_API void forms_window_destroy(int64_t window) { FORWARD(window_destroy(window)); }
X_FORMS_API void forms_window_set_title(int64_t window, const uint16_t * title) { FORWARD(window_set_title(window, title)); }
X_FORMS_API void forms_window_set_state(int64_t window, int32_t state) { FORWARD(window_set_state(window, state)); }
X_FORMS_API int32_t forms_window_get_state(int64_t window) { return __started ? __backend->window_get_state(window) : 0; }
X_FORMS_API void forms_window_set_position(int64_t window, int32_t x, int32_t y) { FORWARD(window_set_position(window, x, y)); }
X_FORMS_API void forms_window_set_size(int64_t window, int32_t width, int32_t height) { FORWARD(window_set_size(window, width, height)); }
X_FORMS_API void forms_window_set_min_size(int64_t window, int32_t width, int32_t height) { FORWARD(window_set_min_size(window, width, height)); }

X_FORMS_API void forms_window_get_bounds(int64_t window, int32_t * out)
{
    out[0] = out[1] = out[2] = out[3] = 0;
    FORWARD(window_get_bounds(window, out));
}

X_FORMS_API float forms_window_scale(int64_t window) { return __started ? __backend->window_scale(window) : 1.0f; }
X_FORMS_API void forms_window_set_cursor(int64_t window, int32_t cursor) { FORWARD(window_set_cursor(window, cursor)); }
X_FORMS_API void forms_window_focus(int64_t window) { FORWARD(window_focus(window)); }
X_FORMS_API int32_t forms_window_has_focus(int64_t window) { return __started ? __backend->window_has_focus(window) : 0; }
X_FORMS_API void forms_window_capture_mouse(int64_t window, int32_t capture) { FORWARD(window_capture_mouse(window, capture)); }

X_FORMS_API void forms_window_set_ime_rect(int64_t window, int32_t x, int32_t y, int32_t width, int32_t height)
{
    FORWARD(window_set_ime_rect(window, x, y, width, height));
}

X_FORMS_API void forms_window_invalidate(int64_t window) { FORWARD(window_invalidate(window)); }

X_FORMS_API void forms_window_present(int64_t window, const uint32_t * pixels, int32_t buffer_width, int32_t buffer_height, int32_t stride, int32_t x, int32_t y,
                                      int32_t width, int32_t height)
{
    // The rectangle is made to fit the buffer here so that the backends do not have to.
    if (x < 0) { width += x; x = 0; }
    if (y < 0) { height += y; y = 0; }
    if (x + width > buffer_width) width = buffer_width - x;
    if (y + height > buffer_height) height = buffer_height - y;

    if (pixels != nullptr && width > 0 && height > 0)
        FORWARD(window_present(window, pixels, buffer_width, buffer_height, stride, x, y, width, height));
}

X_FORMS_API int32_t forms_clipboard_get_text(uint16_t * buffer, int32_t capacity) { return __started ? __backend->clipboard_get_text(buffer, capacity) : 0; }
X_FORMS_API void forms_clipboard_set_text(const uint16_t * text, int32_t length) { FORWARD(clipboard_set_text(text, length)); }

X_FORMS_API void forms_platform_info(forms_platform_info_t * info)
{
    memset(info, 0, sizeof(*info));
    if (__started)
        __backend->platform_info(info);
}

X_FORMS_API int32_t forms_screen(int32_t index, int32_t * out6) { return __started ? __backend->screen(index, out6) : 0; }

X_FORMS_API void forms_window_set_menu(int64_t window, const uint16_t * spec, int32_t length)
{
    if (__started && __backend->window_set_menu != nullptr)
        __backend->window_set_menu(window, spec, length);
}

X_FORMS_API int32_t forms_dialog_message(int64_t owner, const uint16_t * title, const uint16_t * text, int32_t buttons, int32_t icon)
{
    return __started && __backend->dialog_message != nullptr ? __backend->dialog_message(owner, title, text, buttons, icon) : FORMS_RESULT_NONE;
}

X_FORMS_API void forms_window_set_menu_icon(int64_t window, int32_t id, const uint32_t * pixels, int32_t width, int32_t height)
{
    if (__started && __backend->window_set_menu_icon != nullptr)
        __backend->window_set_menu_icon(window, id, pixels, width, height);
}

X_FORMS_API void forms_tray_set(int64_t icon, const uint32_t * pixels, int32_t width, int32_t height, const uint16_t * tip, int32_t visible)
{
    if (__started && __backend->tray_set != nullptr)
        __backend->tray_set(icon, pixels, width, height, tip, visible);
}

X_FORMS_API int32_t forms_menu_popup(const uint16_t * spec, int32_t length)
{
    if (__started && __backend->menu_popup != nullptr)
        return __backend->menu_popup(spec, length);

    return 0;
}

X_FORMS_API void forms_tray_remove(int64_t icon)
{
    if (__started && __backend->tray_remove != nullptr)
        __backend->tray_remove(icon);
}

X_FORMS_API int32_t forms_dialog_file(int64_t owner, int32_t mode, const uint16_t * title, const uint16_t * filter, const uint16_t * initial_dir,
                                      const uint16_t * initial_name, uint16_t * buffer, int32_t capacity)
{
    if (capacity > 0 && buffer != nullptr)
        buffer[0] = 0;

    return __started && __backend->dialog_file != nullptr ? __backend->dialog_file(owner, mode, title, filter, initial_dir, initial_name, buffer, capacity) : 0;
}

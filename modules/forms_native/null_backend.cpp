// The backend without a screen: the windows are records, nothing is shown; the events come from forms_test_post_event and from the timers. It makes the
// tests of System.Forms the same on every machine (also without a display), and is the fallback where the system has no backend.

#include <os_window.h>
#include <string.h>

namespace {

const int MAX_WINDOWS = 64, MAX_TIMERS = 64, CLIPBOARD = 65536;

struct __window_t
{
    int64_t id;
    int32_t x, y, width, height, state, cursor, focused, min_width, min_height, capture;
};

struct __timer_t
{
    int64_t id;
    int64_t next;
    int32_t interval, repeat;
};

__window_t  __windows[MAX_WINDOWS];
__timer_t   __timers[MAX_TIMERS];
int64_t     __next_id = 1;
volatile int __woken;
uint16_t    __clipboard[CLIPBOARD];
int32_t     __clipboard_length;
int64_t     __last_present;

__window_t * __find(int64_t id)
{
    for (int i = 0; i < MAX_WINDOWS; i++)
        if (__windows[i].id == id && id != 0)
            return &__windows[i];

    return nullptr;
}

void __emit(int kind, __window_t * w, int a = 0, int b = 0, int c = 0, int d = 0)
{
    forms_event_t e;
    memset(&e, 0, sizeof(e));
    e.kind = kind;
    e.window = w ? w->id : 0;
    e.a = a; e.b = b; e.c = c; e.d = d;
    forms_push_event(&e);
}

int __init(const uint16_t *)
{
    memset(__windows, 0, sizeof(__windows));
    memset(__timers, 0, sizeof(__timers));
    __clipboard_length = 0;
    return 1;
}

void __shutdown() { }

void __fire_timers()
{
    int64_t now = os_forms_tick_ms();

    for (int i = 0; i < MAX_TIMERS; i++)
    {
        __timer_t & t = __timers[i];
        if (t.id != 0 && t.next <= now)
        {
            forms_event_t e;
            memset(&e, 0, sizeof(e));
            e.kind = FORMS_EVENT_TIMER;
            e.id = t.id;
            forms_push_event(&e);

            if (t.repeat)
                t.next = now + (t.interval > 0 ? t.interval : 1);
            else
                t.id = 0;
        }
    }
}

void __pump(int32_t timeout_ms)
{
    int64_t start = os_forms_tick_ms();

    for (;;)
    {
        __fire_timers();

        if (forms_queue_count() > 0 || __woken)
        {
            __woken = 0;
            return;
        }

        if (timeout_ms == 0)
            return;

        if (timeout_ms > 0 && os_forms_tick_ms() - start >= timeout_ms)
            return;

        os_forms_sleep_ms(1);
    }
}

void __wake() { __woken = 1; }

int64_t __timer_start(int32_t ms, int32_t repeat)
{
    for (int i = 0; i < MAX_TIMERS; i++)
    {
        if (__timers[i].id == 0)
        {
            __timers[i].id = __next_id++;
            __timers[i].interval = ms;
            __timers[i].repeat = repeat;
            __timers[i].next = os_forms_tick_ms() + ms;
            return __timers[i].id;
        }
    }

    return 0;
}

void __timer_cancel(int64_t id)
{
    for (int i = 0; i < MAX_TIMERS; i++)
        if (__timers[i].id == id)
            __timers[i].id = 0;
}

int64_t __window_create(const uint16_t *, int32_t width, int32_t height, int32_t, int64_t)
{
    for (int i = 0; i < MAX_WINDOWS; i++)
    {
        if (__windows[i].id == 0)
        {
            __window_t & w = __windows[i];
            memset(&w, 0, sizeof(w));
            w.id = __next_id++;
            w.x = 100 + 20 * i;
            w.y = 100 + 20 * i;
            w.width = width;
            w.height = height;
            return w.id;
        }
    }

    return 0;
}

void __window_destroy(int64_t id) { __window_t * w = __find(id); if (w) w->id = 0; }
void __window_set_title(int64_t, const uint16_t *) { }

void __window_set_state(int64_t id, int32_t state)
{
    __window_t * w = __find(id);
    if (w)
    {
        w->state = state;
        if (state == FORMS_STATE_NORMAL || state == FORMS_STATE_MAXIMIZED)
            __emit(FORMS_EVENT_PAINT, w, 0, 0, w->width, w->height);
    }
}

int32_t __window_get_state(int64_t id) { __window_t * w = __find(id); return w ? w->state : 0; }

void __window_set_position(int64_t id, int32_t x, int32_t y)
{
    __window_t * w = __find(id);
    if (w && (w->x != x || w->y != y))
    {
        w->x = x; w->y = y;
        __emit(FORMS_EVENT_MOVE, w, x, y);
    }
}

void __window_set_size(int64_t id, int32_t width, int32_t height)
{
    __window_t * w = __find(id);
    if (w && (w->width != width || w->height != height))
    {
        w->width = width < w->min_width ? w->min_width : width;
        w->height = height < w->min_height ? w->min_height : height;
        __emit(FORMS_EVENT_RESIZE, w, w->width, w->height);
    }
}

void __window_set_min_size(int64_t id, int32_t width, int32_t height)
{
    __window_t * w = __find(id);
    if (w) { w->min_width = width; w->min_height = height; }
}

void __window_get_bounds(int64_t id, int32_t * out)
{
    __window_t * w = __find(id);
    if (w) { out[0] = w->x; out[1] = w->y; out[2] = w->width; out[3] = w->height; }
}

float __window_scale(int64_t) { return 1.0f; }
void __window_set_cursor(int64_t id, int32_t cursor) { __window_t * w = __find(id); if (w) w->cursor = cursor; }

void __window_focus(int64_t id)
{
    for (int i = 0; i < MAX_WINDOWS; i++)
    {
        if (__windows[i].id != 0 && __windows[i].focused && __windows[i].id != id)
        {
            __windows[i].focused = 0;
            __emit(FORMS_EVENT_FOCUS, &__windows[i], 0);
        }
    }

    __window_t * w = __find(id);
    if (w && !w->focused)
    {
        w->focused = 1;
        __emit(FORMS_EVENT_FOCUS, w, 1);
    }
}

int32_t __window_has_focus(int64_t id) { __window_t * w = __find(id); return w ? w->focused : 0; }
void __window_capture_mouse(int64_t id, int32_t capture) { __window_t * w = __find(id); if (w) w->capture = capture; }
void __window_set_ime_rect(int64_t, int32_t, int32_t, int32_t, int32_t) { }

void __window_invalidate(int64_t id)
{
    __window_t * w = __find(id);
    if (w && w->state != FORMS_STATE_HIDDEN)
        __emit(FORMS_EVENT_PAINT, w, 0, 0, w->width, w->height);
}

void __window_present(int64_t, const uint32_t *, int32_t, int32_t, int32_t, int32_t, int32_t, int32_t, int32_t)
{
    __last_present++;
}

int32_t __clipboard_get(uint16_t * buffer, int32_t capacity)
{
    for (int32_t i = 0; i < __clipboard_length && i < capacity; i++)
        buffer[i] = __clipboard[i];

    return __clipboard_length;
}

void __clipboard_set(const uint16_t * text, int32_t length)
{
    if (length > CLIPBOARD)
        length = CLIPBOARD;

    for (int32_t i = 0; i < length; i++)
        __clipboard[i] = text[i];

    __clipboard_length = length;
}

void __platform_info(forms_platform_info_t * info)
{
    info->kind = FORMS_PLATFORM_NULL;
    info->double_click_ms = 500;
    info->caret_blink_ms = 530;
    info->scroll_lines = 3;
    info->accent = 0xFF0078D4u;
    info->scroll_bar_width = 17;
    info->drag_distance = 4;
}

int32_t __screen(int32_t index, int32_t * out)
{
    if (index == 0)
    {
        out[0] = 0; out[1] = 0; out[2] = 1920; out[3] = 1080; out[4] = 100; out[5] = 1;
    }

    return 1;
}

const int TEXT = 4096;

uint16_t    __answer_files[TEXT];
int32_t     __answer_length;
int32_t     __answer_message = FORMS_RESULT_OK;
uint16_t    __last_dialog[TEXT];
int32_t     __last_length;

void __put(const uint16_t * text)
{
    for (; text != nullptr && *text != 0 && __last_length < TEXT; text++)
        __last_dialog[__last_length++] = *text;
}

void __put_char(uint16_t c)
{
    if (__last_length < TEXT)
        __last_dialog[__last_length++] = c;
}

void __window_set_menu(int64_t, const uint16_t *, int32_t) { }

int32_t __dialog_message(int64_t, const uint16_t * title, const uint16_t * text, int32_t buttons, int32_t icon)
{
    __last_length = 0;
    __put((const uint16_t *)u"message\t"); __put(title); __put_char('\t'); __put(text); __put_char('\t'); __put_char((uint16_t)('0' + buttons % 10));
    __put_char('\t'); __put_char((uint16_t)('0' + icon % 10));
    return __answer_message;
}

int32_t __dialog_file(int64_t, int32_t mode, const uint16_t * title, const uint16_t * filter, const uint16_t * initial_dir, const uint16_t * initial_name,
                      uint16_t * buffer, int32_t capacity)
{
    __last_length = 0;
    __put((const uint16_t *)u"file\t"); __put(title); __put_char('\t'); __put_char((uint16_t)('0' + mode % 10)); __put_char('\t'); __put(filter);
    __put_char('\t'); __put(initial_dir); __put_char('\t'); __put(initial_name);

    for (int32_t n = 0; n < __answer_length && n < capacity; n++)
        buffer[n] = __answer_files[n];

    return __answer_length;
}

const forms_backend_t __null_backend =
{
    "null", __init, __shutdown, __pump, __wake, __timer_start, __timer_cancel, __window_create, __window_destroy, __window_set_title, __window_set_state,
    __window_get_state, __window_set_position, __window_set_size, __window_set_min_size, __window_get_bounds, __window_scale, __window_set_cursor,
    __window_focus, __window_has_focus, __window_capture_mouse, __window_set_ime_rect, __window_invalidate, __window_present, __clipboard_get, __clipboard_set,
    __platform_info, __screen, __window_set_menu, __dialog_message, __dialog_file,
};

} // namespace

const forms_backend_t * forms_null_backend() { return &__null_backend; }

X_FORMS_API void forms_test_set_dialog_answer(int32_t message_result, const uint16_t * files, int32_t length)
{
    __answer_message = message_result;
    __answer_length = 0;
    for (int32_t i = 0; files != nullptr && i < length && i < TEXT; i++)
        __answer_files[__answer_length++] = files[i];
}

X_FORMS_API int32_t forms_test_last_dialog(uint16_t * buffer, int32_t capacity)
{
    for (int32_t i = 0; i < __last_length && i < capacity; i++)
        buffer[i] = __last_dialog[i];

    return __last_length;
}

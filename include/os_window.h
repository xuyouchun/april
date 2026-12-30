#ifndef __OS_WINDOW_H__
#define __OS_WINDOW_H__

// The native part of System.Forms (april_forms): windows, the events of the input, timers, the clipboard, the information of the platform. A plain library of C
// (no april code): it is a resource of System.Forms.apl and is loaded by DllImport (docs/forms-design.md).
// Implemented by modules/forms_native/*.cpp (the queue of the events, the null backend) and by the backend of the system: os/<APRIL_OS>/forms/*.cpp.
//
// All functions are called on the thread that called forms_init (the UI thread), except forms_wake and forms_test_post_event.
// Ids (windows, timers) are int64_t, 0 is none. Texts are UTF-16 (uint16_t). Sizes and positions are in device pixels, the origin of the position is the
// upper left corner of the client area on the screen. The pixels are 32 bit, B G R A in memory, premultiplied (as System.Drawing makes them).

#include <stdint.h>

#ifdef __cplusplus
#define X_FORMS_EXTERN extern "C"
#else
#define X_FORMS_EXTERN
#endif

#if defined(_WIN32)
#   ifdef APRIL_FORMS_BUILD
#       define X_FORMS_API X_FORMS_EXTERN __declspec(dllexport)
#   else
#       define X_FORMS_API X_FORMS_EXTERN __declspec(dllimport)
#   endif
#else
#   define X_FORMS_API X_FORMS_EXTERN __attribute__((visibility("default")))
#endif

#define APRIL_FORMS_ABI_VERSION     1

X_FORMS_API int32_t forms_abi_version(void);

////////// ////////// ////////// ////////// //////////
// Events

enum forms_event_kind_t
{
    FORMS_EVENT_NONE = 0,
    FORMS_EVENT_CLOSE,          // the user asks to close the window (it is not closed: the program decides)
    FORMS_EVENT_RESIZE,         // a = width, b = height of the client area
    FORMS_EVENT_MOVE,           // a = x, b = y of the client area on the screen
    FORMS_EVENT_FOCUS,          // a = 1 got, 0 lost
    FORMS_EVENT_SCALE,          // a = the scale in percent (100, 125, 150 ...)
    FORMS_EVENT_KEY_DOWN,       // a = key (forms_key_t), b = 1 if it is a repeat, c = the scan code of the system
    FORMS_EVENT_KEY_UP,         // a = key
    FORMS_EVENT_TEXT,           // a = the code point of a typed character (the text of the keyboard and of the input methods)
    FORMS_EVENT_MOUSE_MOVE,     // a = x, b = y in the client area
    FORMS_EVENT_MOUSE_DOWN,     // a = x, b = y, c = button (forms_button_t), d = 1 click, 2 double click
    FORMS_EVENT_MOUSE_UP,       // a = x, b = y, c = button
    FORMS_EVENT_MOUSE_WHEEL,    // a = x, b = y, c = horizontal, d = vertical; one notch of a wheel is 120
    FORMS_EVENT_MOUSE_ENTER,
    FORMS_EVENT_MOUSE_LEAVE,
    FORMS_EVENT_PAINT,          // a, b, c, d = x, y, width, height of the area that must be drawn again
    FORMS_EVENT_TIMER,          // id = the timer
    FORMS_EVENT_WAKE,           // forms_wake was called
    FORMS_EVENT_THEME,          // a = 1 if the system uses a dark theme
    FORMS_EVENT_COMPOSITION,    // the text of an input method that is not yet typed changed: a = the cursor in it, b = its length (0: ended); the text: forms_composition_text
    FORMS_EVENT_MENU,           // an item of the menu bar was chosen: a = its command id
    FORMS_EVENT_TRAY,           // the icon of the notification area (forms_tray_set) was used: id = the icon, a = forms_tray_action_t
};

enum forms_tray_action_t { FORMS_TRAY_CLICK = 0, FORMS_TRAY_RIGHT_CLICK = 1, FORMS_TRAY_DOUBLE_CLICK = 2 };

// The modifiers of the keys and of the mouse (a bit set).
enum forms_mods_t { FORMS_MOD_SHIFT = 1, FORMS_MOD_CTRL = 2, FORMS_MOD_ALT = 4, FORMS_MOD_META = 8 };

enum forms_button_t { FORMS_BUTTON_LEFT = 0, FORMS_BUTTON_RIGHT = 1, FORMS_BUTTON_MIDDLE = 2, FORMS_BUTTON_X1 = 3, FORMS_BUTTON_X2 = 4 };

// The keys: letters 'A'..'Z' and digits '0'..'9' are their ASCII codes; the others have the numbers of the virtual keys of Windows (VK_*), which the other backends
// map to (BACK 8, TAB 9, RETURN 13, SHIFT 16, CONTROL 17, MENU(Alt) 18, ESCAPE 27, SPACE 32, PRIOR 33, NEXT 34, END 35, HOME 36, LEFT 37, UP 38, RIGHT 39, DOWN 40,
// INSERT 45, DELETE 46, F1..F24 112..135, the keys of OEM 186..222 ...).
typedef int32_t forms_key_t;

struct forms_event_t
{
    int32_t kind;
    int32_t mods;           // the modifiers at that time
    int64_t window;
    int64_t id;             // the timer of a timer event
    int32_t a, b, c, d;
    int64_t time;           // milliseconds, from the start of the system
};

// Waits for an event up to timeout_ms (0: does not wait, -1: for ever) and writes it into *event. Returns 1 if there is one, 0 for the timeout.
X_FORMS_API int32_t forms_next_event(int32_t timeout_ms, forms_event_t * event);

// The text of the last COMPOSITION event: writes at most `capacity` characters, returns the length.
X_FORMS_API int32_t forms_composition_text(uint16_t * buffer, int32_t capacity);

// From any thread: puts the event WAKE into the queue and makes forms_next_event return.
X_FORMS_API void forms_wake(void);

// A function that is called while the system has the thread in a loop of its own (a window that is dragged to a new size): it draws what the events that wait ask for, so the
// window follows the mouse. forms_next_event does not wait for the system then. null: none.
X_FORMS_API void forms_set_live_callback(void (*callback)(void));

// Puts an event into the queue as if the system had made it (for the tests and for the programs that make the input themselves). Any thread.
X_FORMS_API void forms_test_post_event(const forms_event_t * event);

////////// ////////// ////////// ////////// //////////
// The loop and the timers

// Starts the library. backend: "" the one of the system, "null" the one without a screen (windows are only records, nothing is shown). Returns 1 on success,
// 0 if there is no display; which backend is used tells forms_platform_info (kind: NULL for the one without a screen).
X_FORMS_API int32_t forms_init(const uint16_t * app_name, const uint16_t * backend);
X_FORMS_API void forms_shutdown(void);

// Timer events every `ms` milliseconds (repeat != 0) or once. Returns the id.
X_FORMS_API int64_t forms_timer_start(int32_t ms, int32_t repeat);
X_FORMS_API void forms_timer_cancel(int64_t timer);

////////// ////////// ////////// ////////// //////////
// Windows

enum forms_window_flags_t
{
    FORMS_WINDOW_RESIZABLE = 1,
    FORMS_WINDOW_TOOL = 2,          // a small window without an entry in the task bar
    FORMS_WINDOW_NO_FRAME = 4,      // without title and border (the programs that draw it themselves, popups)
    FORMS_WINDOW_TOPMOST = 8,
    FORMS_WINDOW_NO_ACTIVATE = 16,  // is shown without taking the focus (tooltips, completion lists)
    FORMS_WINDOW_NO_MINIMIZE = 32,  // no button to minimize (dialogs)
    FORMS_WINDOW_NO_MAXIMIZE = 64,  // no button to maximize (a resizable window keeps its frame)
};

enum forms_window_state_t { FORMS_STATE_HIDDEN = 0, FORMS_STATE_NORMAL = 1, FORMS_STATE_MINIMIZED = 2, FORMS_STATE_MAXIMIZED = 3 };

enum forms_cursor_t
{
    FORMS_CURSOR_ARROW = 0, FORMS_CURSOR_IBEAM, FORMS_CURSOR_HAND, FORMS_CURSOR_WAIT, FORMS_CURSOR_CROSS, FORMS_CURSOR_SIZE_WE, FORMS_CURSOR_SIZE_NS,
    FORMS_CURSOR_SIZE_NWSE, FORMS_CURSOR_SIZE_NESW, FORMS_CURSOR_SIZE_ALL, FORMS_CURSOR_NO, FORMS_CURSOR_NONE, FORMS_CURSOR_ARROW_RIGHT,
};

// Creates a window (hidden) with a client area of width x height, at the place that the system chooses (see forms_window_set_position). parent: a window or 0.
X_FORMS_API int64_t forms_window_create(const uint16_t * title, int32_t width, int32_t height, int32_t flags, int64_t parent);
X_FORMS_API void forms_window_destroy(int64_t window);

X_FORMS_API void forms_window_set_title(int64_t window, const uint16_t * title);
X_FORMS_API void forms_window_set_state(int64_t window, int32_t state);     // forms_window_state_t
X_FORMS_API int32_t forms_window_get_state(int64_t window);
X_FORMS_API void forms_window_set_position(int64_t window, int32_t x, int32_t y);
X_FORMS_API void forms_window_set_size(int64_t window, int32_t width, int32_t height);       // of the client area
// Starts the change of the size by the mouse from the lower right corner (the left button is down); the size follows the mouse until it is up. For a grip drawn by the program.
X_FORMS_API void forms_window_begin_resize(int64_t window);
X_FORMS_API void forms_window_set_min_size(int64_t window, int32_t width, int32_t height);   // of the client area, 0: none
X_FORMS_API void forms_window_get_bounds(int64_t window, int32_t * out_xywh);                // the client area on the screen
X_FORMS_API float forms_window_scale(int64_t window);                                        // 1.0, 1.25, 1.5 ...
X_FORMS_API void forms_window_set_cursor(int64_t window, int32_t cursor);                    // forms_cursor_t
X_FORMS_API void forms_window_focus(int64_t window);
X_FORMS_API int32_t forms_window_has_focus(int64_t window);
X_FORMS_API void forms_window_capture_mouse(int64_t window, int32_t capture);
X_FORMS_API void forms_window_set_ime_rect(int64_t window, int32_t x, int32_t y, int32_t width, int32_t height);   // the caret, in the client area
X_FORMS_API void forms_window_invalidate(int64_t window);                                    // a PAINT event for the whole client area

// Shows the pixels (stride in pixels) of the rectangle (x, y, width, height) of a buffer at the same place of the client area.
X_FORMS_API void forms_window_present(int64_t window, const uint32_t * pixels, int32_t buffer_width, int32_t buffer_height, int32_t stride, int32_t x, int32_t y,
                                      int32_t width, int32_t height);

////////// ////////// ////////// ////////// //////////
// The menu bar

// Sets the menu bar of a window (length 0: none). It is a text of lines (ended by '\n'), each line: depth '\t' id '\t' flags '\t' text. depth 0 is an item of the bar, an
// item whose next line is deeper has a submenu made of the deeper lines. id is the command (1 .. 65535) that FORMS_EVENT_MENU gives back. flags: a bit set of
// forms_menu_flags_t. In text, '&' marks the mnemonic, and what follows a '\t' is the text of the shortcut (shown at the right; the shortcuts themselves are handled by
// the program). Setting the menu keeps the size of the client area.
enum forms_menu_flags_t { FORMS_MENU_DISABLED = 1, FORMS_MENU_CHECKED = 2, FORMS_MENU_SEPARATOR = 4 };

X_FORMS_API void forms_window_set_menu(int64_t window, const uint16_t * spec, int32_t length);

// Gives an item of the menu bar (by its command id) a picture that is shown before the text: width x height pixels, B G R A in the memory, premultiplied by the alpha.
// It is for the menu that forms_window_set_menu made last (setting the menu again takes the pictures away).
X_FORMS_API void forms_window_set_menu_icon(int64_t window, int32_t id, const uint32_t * pixels, int32_t width, int32_t height);

////////// ////////// ////////// ////////// //////////
// The notification area (the tray)

// Makes the icon `icon` (a number the program chooses) of the notification area, or changes it: the picture (width x height pixels, B G R A in the memory, premultiplied by
// the alpha; null: the picture stays), the tip (null: stays) and whether it is shown. The clicks on it come as FORMS_EVENT_TRAY. A backend without a notification area does nothing.
X_FORMS_API void forms_tray_set(int64_t icon, const uint32_t * pixels, int32_t width, int32_t height, const uint16_t * tip, int32_t visible);
X_FORMS_API void forms_tray_remove(int64_t icon);

// Shows a menu of the system at the mouse (for the icon of the notification area), waits until it is closed, and returns the command id of the item chosen (0: none, or a backend
// that has no such menu). The spec is the one of forms_window_set_menu, all the items of depth 0 are the items of the menu.
X_FORMS_API int32_t forms_menu_popup(const uint16_t * spec, int32_t length);

////////// ////////// ////////// ////////// //////////
// Dialogs of the system: they are modal, the function returns when the user ends the dialog (the events of the window wait in the queue).

enum forms_message_buttons_t { FORMS_BUTTONS_OK = 0, FORMS_BUTTONS_OK_CANCEL = 1, FORMS_BUTTONS_YES_NO = 2, FORMS_BUTTONS_YES_NO_CANCEL = 3, FORMS_BUTTONS_RETRY_CANCEL = 4 };
enum forms_message_icon_t { FORMS_ICON_NONE = 0, FORMS_ICON_INFO, FORMS_ICON_WARNING, FORMS_ICON_ERROR, FORMS_ICON_QUESTION };
enum forms_dialog_result_t { FORMS_RESULT_NONE = 0, FORMS_RESULT_OK = 1, FORMS_RESULT_CANCEL = 2, FORMS_RESULT_YES = 3, FORMS_RESULT_NO = 4, FORMS_RESULT_RETRY = 5 };

// A message box; owner: a window or 0. Returns a forms_dialog_result_t (NONE if it could not be shown).
X_FORMS_API int32_t forms_dialog_message(int64_t owner, const uint16_t * title, const uint16_t * text, int32_t buttons, int32_t icon);

enum forms_file_mode_t { FORMS_FILE_OPEN = 0, FORMS_FILE_SAVE = 1, FORMS_FILE_FOLDER = 2, FORMS_FILE_OPEN_MULTIPLE = 3 };

// A dialog of files. filter: "Name|*.a;*.b|Name|*.*" (pairs of a name and patterns, parts are separated by '|'), may be null. initial_dir, initial_name may be null.
// The paths (many for FORMS_FILE_OPEN_MULTIPLE, separated by '\n') are written to `buffer` (at most `capacity` characters); returns the length of the text, 0 if the user cancelled.
X_FORMS_API int32_t forms_dialog_file(int64_t owner, int32_t mode, const uint16_t * title, const uint16_t * filter, const uint16_t * initial_dir,
                                      const uint16_t * initial_name, uint16_t * buffer, int32_t capacity);

// The backend without a screen answers the dialogs with what the test sets: the result of a message box, and the text that a dialog of files gives (empty: cancelled).
X_FORMS_API void forms_test_set_dialog_answer(int32_t message_result, const uint16_t * files, int32_t length);

// What the last dialog of the backend without a screen was: "message\ttitle\ttext\tbuttons\ticon" or "file\ttitle\tmode\tfilter\tinitial_dir\tinitial_name"; returns the length.
X_FORMS_API int32_t forms_test_last_dialog(uint16_t * buffer, int32_t capacity);

////////// ////////// ////////// ////////// //////////
// The system

// Text of the clipboard: forms_clipboard_get_text writes at most `capacity` characters (not ended by a 0) and returns the length of the text (0: no text), also
// when it is longer than the buffer.
X_FORMS_API int32_t forms_clipboard_get_text(uint16_t * buffer, int32_t capacity);
X_FORMS_API void forms_clipboard_set_text(const uint16_t * text, int32_t length);

enum forms_platform_kind_t { FORMS_PLATFORM_NULL = 0, FORMS_PLATFORM_WINDOWS = 1, FORMS_PLATFORM_LINUX = 2, FORMS_PLATFORM_MACOS = 3 };

struct forms_platform_info_t
{
    int32_t kind;               // forms_platform_kind_t
    int32_t version_major, version_minor, version_build;
    int32_t double_click_ms;
    int32_t caret_blink_ms;     // 0: no blinking
    int32_t scroll_lines;       // the lines of one notch of the wheel
    int32_t dark;               // 1: the system uses a dark theme
    uint32_t accent;            // 0xAARRGGBB
    int32_t scroll_bar_width;   // in pixels, at the scale 1
    int32_t drag_distance;      // the pixels that make a drag
    int32_t reserved[5];
};

X_FORMS_API void forms_platform_info(forms_platform_info_t * info);

// The screens: returns the count; for index >= 0 writes x, y, width, height of the work area, the scale in percent and 1 for the primary one (6 numbers).
X_FORMS_API int32_t forms_screen(int32_t index, int32_t * out6);

////////// ////////// ////////// ////////// //////////
// The interface of a backend (not exported): os/<APRIL_OS>/forms/*.cpp gives one with os_forms_backend(), or returns null where there is none.

struct forms_backend_t
{
    const char * name;
    int  (*init)(const uint16_t * app_name);
    void (*shutdown)(void);
    void (*pump)(int32_t timeout_ms);       // handles the messages of the system, waits for one up to the timeout (also ends when wake was called); events go to forms_push_event
    void (*wake)(void);                     // any thread
    int64_t (*timer_start)(int32_t ms, int32_t repeat);
    void (*timer_cancel)(int64_t timer);
    int64_t (*window_create)(const uint16_t * title, int32_t width, int32_t height, int32_t flags, int64_t parent);
    void (*window_destroy)(int64_t window);
    void (*window_set_title)(int64_t window, const uint16_t * title);
    void (*window_set_state)(int64_t window, int32_t state);
    int32_t (*window_get_state)(int64_t window);
    void (*window_set_position)(int64_t window, int32_t x, int32_t y);
    void (*window_set_size)(int64_t window, int32_t width, int32_t height);
    void (*window_set_min_size)(int64_t window, int32_t width, int32_t height);
    void (*window_get_bounds)(int64_t window, int32_t * out_xywh);
    float (*window_scale)(int64_t window);
    void (*window_set_cursor)(int64_t window, int32_t cursor);
    void (*window_focus)(int64_t window);
    int32_t (*window_has_focus)(int64_t window);
    void (*window_capture_mouse)(int64_t window, int32_t capture);
    void (*window_set_ime_rect)(int64_t window, int32_t x, int32_t y, int32_t width, int32_t height);
    void (*window_invalidate)(int64_t window);
    void (*window_present)(int64_t window, const uint32_t * pixels, int32_t buffer_width, int32_t buffer_height, int32_t stride, int32_t x, int32_t y,
                           int32_t width, int32_t height);
    int32_t (*clipboard_get_text)(uint16_t * buffer, int32_t capacity);
    void (*clipboard_set_text)(const uint16_t * text, int32_t length);
    void (*platform_info)(forms_platform_info_t * info);
    int32_t (*screen)(int32_t index, int32_t * out6);
    void (*window_set_menu)(int64_t window, const uint16_t * spec, int32_t length);
    int32_t (*dialog_message)(int64_t owner, const uint16_t * title, const uint16_t * text, int32_t buttons, int32_t icon);
    int32_t (*dialog_file)(int64_t owner, int32_t mode, const uint16_t * title, const uint16_t * filter, const uint16_t * initial_dir, const uint16_t * initial_name,
                           uint16_t * buffer, int32_t capacity);
    void (*window_set_menu_icon)(int64_t window, int32_t id, const uint32_t * pixels, int32_t width, int32_t height);
    void (*tray_set)(int64_t icon, const uint32_t * pixels, int32_t width, int32_t height, const uint16_t * tip, int32_t visible);
    void (*tray_remove)(int64_t icon);
    int32_t (*menu_popup)(const uint16_t * spec, int32_t length);
    void (*window_begin_resize)(int64_t window);        // the user's way of changing the size by the lower right corner starts (the mouse is down); may be null
};

// The backends: the one of the system (null if there is none) and the one without a screen.
const forms_backend_t * os_forms_backend();
const forms_backend_t * forms_null_backend();

// For the backends: puts an event into the queue (any thread). The time is filled in if it is 0.
void forms_push_event(const forms_event_t * event);

// For the backends: a COMPOSITION event with its text (UI thread).
void forms_push_composition(int64_t window, const uint16_t * text, int32_t length, int32_t cursor);

// The time of the system and a sleep, for the null backend and the queue (os/<APRIL_OS>/forms/).
int64_t os_forms_tick_ms();
void os_forms_sleep_ms(int32_t ms);

// For the backends: calls the function of forms_set_live_callback, when there is one (the loop of the system that changes the size of a window calls it).
void forms_run_live_callback();

// The number of the events that wait in the queue (any thread).
int32_t forms_queue_count();

#endif

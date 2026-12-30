// The backend of april_forms for Windows (Win32): windows, the input, timers, the clipboard, the information of the system. The windows are per-monitor DPI aware
// (the sizes of the interface are device pixels, forms_window_scale tells the factor). The messages are handled in pump(), on the thread of forms_init.

#ifndef UNICODE
#define UNICODE
#endif
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <windowsx.h>
#include <imm.h>
#include <commdlg.h>
#include <shlobj.h>
#include <shellapi.h>
#include <os_window.h>
#include <string.h>
#include <stdlib.h>

int64_t os_forms_tick_ms() { return (int64_t)GetTickCount64(); }
void os_forms_sleep_ms(int32_t ms) { Sleep(ms < 0 ? 0 : ms); }

namespace {

const wchar_t * CLASS_NAME = L"AprilFormsWindow";
const UINT WM_FORMS_WAKE = WM_APP + 1;

struct __window_data_t
{
    int32_t flags;
    int32_t cursor;
    int32_t min_width, min_height;      // of the client area
    int32_t tracking;                   // the mouse is inside (TrackMouseEvent is on)
    int32_t sizing;                     // the system is in its loop that changes the size by the mouse
    int32_t drag_hit;                   // the window follows the mouse to change its size (the program has its own loop: the part of the border that was taken, HTLEFT ...), else 0
    POINT   drag_start;                 // the mouse on the screen, and the rectangle of the window, when it was taken
    RECT    drag_rect;
    uint16_t high_surrogate;
    HBITMAP menu_icons[256];            // the pictures of the items of the menu bar (the menu holds them: freed when the menu is made again)
    int32_t menu_icon_count;
};

struct __timer_t { UINT_PTR id; int32_t repeat; };

DWORD       __ui_thread;
HINSTANCE   __instance;
__timer_t   __timers[64];
int         __dpi_aware;

typedef BOOL (WINAPI * set_dpi_context_t)(HANDLE);
typedef UINT (WINAPI * get_dpi_for_window_t)(HWND);
typedef BOOL (WINAPI * adjust_rect_dpi_t)(LPRECT, DWORD, BOOL, DWORD, UINT);
typedef LONG (WINAPI * rtl_get_version_t)(OSVERSIONINFOW *);
typedef HRESULT (WINAPI * get_dpi_for_monitor_t)(HMONITOR, int, UINT *, UINT *);

FARPROC __user32(const char * name) { return GetProcAddress(GetModuleHandleW(L"user32.dll"), name); }

UINT __dpi(HWND hwnd)
{
    static get_dpi_for_window_t get = (get_dpi_for_window_t)__user32("GetDpiForWindow");
    UINT dpi = (get != nullptr && hwnd != nullptr) ? get(hwnd) : 0;
    if (dpi != 0)
        return dpi;

    HDC dc = GetDC(nullptr);
    dpi = (UINT)GetDeviceCaps(dc, LOGPIXELSX);
    ReleaseDC(nullptr, dc);
    return dpi ? dpi : 96;
}

// The size of a window that has the given client area.
void __adjust(RECT * rect, DWORD style, DWORD ex_style, UINT dpi, BOOL menu = FALSE)
{
    static adjust_rect_dpi_t adjust = (adjust_rect_dpi_t)__user32("AdjustWindowRectExForDpi");

    if (adjust != nullptr)
        adjust(rect, style, menu, ex_style, dpi);
    else
        AdjustWindowRectEx(rect, style, menu, ex_style);
}

int32_t __mods()
{
    int32_t m = 0;
    if (GetKeyState(VK_SHIFT) & 0x8000) m |= FORMS_MOD_SHIFT;
    if (GetKeyState(VK_CONTROL) & 0x8000) m |= FORMS_MOD_CTRL;
    if (GetKeyState(VK_MENU) & 0x8000) m |= FORMS_MOD_ALT;
    if ((GetKeyState(VK_LWIN) & 0x8000) || (GetKeyState(VK_RWIN) & 0x8000)) m |= FORMS_MOD_META;
    return m;
}

void __emit(HWND hwnd, int kind, int a = 0, int b = 0, int c = 0, int d = 0, int64_t id = 0)
{
    forms_event_t e;
    memset(&e, 0, sizeof(e));
    e.kind = kind;
    e.mods = __mods();
    e.window = (int64_t)(intptr_t)hwnd;
    e.id = id;
    e.a = a; e.b = b; e.c = c; e.d = d;
    forms_push_event(&e);
}

__window_data_t * __data(HWND hwnd) { return (__window_data_t *)GetWindowLongPtrW(hwnd, GWLP_USERDATA); }
HWND __hwnd(int64_t window) { return (HWND)(intptr_t)window; }

bool __is_dark()
{
    DWORD light = 1, size = sizeof(light);
    if (RegGetValueW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", L"AppsUseLightTheme", RRF_RT_REG_DWORD, nullptr, &light,
                     &size) != ERROR_SUCCESS)
        return false;

    return light == 0;
}

// The arrow of the system, turned to the right (the margin of the breakpoints): the picture is turned, the hot spot goes to the other side.
HCURSOR __arrow_right()
{
    static HCURSOR cursor = [] () -> HCURSOR {
        HCURSOR arrow = LoadCursorW(nullptr, IDC_ARROW);
        ICONINFO info;
        if (!GetIconInfo(arrow, &info))
            return arrow;

        HCURSOR result = arrow;
        BITMAP bm;
        if (info.hbmColor != nullptr && GetObjectW(info.hbmColor, sizeof(bm), &bm) != 0 && bm.bmWidth > 0 && bm.bmHeight > 0)
        {
            int w = bm.bmWidth, h = bm.bmHeight;
            uint32_t * color = (uint32_t *)malloc((size_t)w * h * sizeof(uint32_t));
            uint32_t * mask = (uint32_t *)malloc((size_t)w * h * sizeof(uint32_t));
            if (color == nullptr || mask == nullptr)
            {
                free(color);
                free(mask);
                DeleteObject(info.hbmColor);
                DeleteObject(info.hbmMask);
                return arrow;
            }

            BITMAPINFO bi = {};
            bi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
            bi.bmiHeader.biWidth = w;
            bi.bmiHeader.biHeight = -h;
            bi.bmiHeader.biPlanes = 1;
            bi.bmiHeader.biBitCount = 32;
            bi.bmiHeader.biCompression = BI_RGB;

            HDC dc = GetDC(nullptr);
            bool ok = GetDIBits(dc, info.hbmColor, 0, h, color, &bi, DIB_RGB_COLORS) == h
                   && GetDIBits(dc, info.hbmMask, 0, h, mask, &bi, DIB_RGB_COLORS) == h;

            if (ok)
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w / 2; x++)
                    {
                        uint32_t t = color[(size_t)y * w + x];
                        color[(size_t)y * w + x] = color[(size_t)y * w + w - 1 - x];
                        color[(size_t)y * w + w - 1 - x] = t;
                        t = mask[(size_t)y * w + x];
                        mask[(size_t)y * w + x] = mask[(size_t)y * w + w - 1 - x];
                        mask[(size_t)y * w + w - 1 - x] = t;
                    }
                }

                void * bits = nullptr;
                HBITMAP c = CreateDIBSection(dc, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
                HBITMAP m = CreateBitmap(w, h, 1, 1, nullptr);
                if (c != nullptr && bits != nullptr && m != nullptr)
                {
                    memcpy(bits, color, (size_t)w * h * sizeof(uint32_t));
                    SetDIBits(dc, m, 0, h, mask, &bi, DIB_RGB_COLORS);

                    ICONINFO turned = {};
                    turned.fIcon = FALSE;
                    turned.xHotspot = (DWORD)(w - 1 - (int)info.xHotspot);
                    turned.yHotspot = info.yHotspot;
                    turned.hbmColor = c;
                    turned.hbmMask = m;
                    HCURSOR made = (HCURSOR)CreateIconIndirect(&turned);
                    if (made != nullptr)
                        result = made;
                }

                if (c != nullptr)
                    DeleteObject(c);
                if (m != nullptr)
                    DeleteObject(m);
            }

            ReleaseDC(nullptr, dc);
            free(color);
            free(mask);
        }

        if (info.hbmColor != nullptr)
            DeleteObject(info.hbmColor);
        if (info.hbmMask != nullptr)
            DeleteObject(info.hbmMask);

        return result;
    }();

    return cursor;
}

LPCWSTR __cursor_id(int32_t cursor)
{
    switch (cursor)
    {
        case FORMS_CURSOR_IBEAM:     return IDC_IBEAM;
        case FORMS_CURSOR_HAND:      return IDC_HAND;
        case FORMS_CURSOR_WAIT:      return IDC_WAIT;
        case FORMS_CURSOR_CROSS:     return IDC_CROSS;
        case FORMS_CURSOR_SIZE_WE:   return IDC_SIZEWE;
        case FORMS_CURSOR_SIZE_NS:   return IDC_SIZENS;
        case FORMS_CURSOR_SIZE_NWSE: return IDC_SIZENWSE;
        case FORMS_CURSOR_SIZE_NESW: return IDC_SIZENESW;
        case FORMS_CURSOR_SIZE_ALL:  return IDC_SIZEALL;
        case FORMS_CURSOR_NO:        return IDC_NO;
        default:                     return IDC_ARROW;
    }
}

void __mouse_button(HWND hwnd, int kind, int button, int clicks, LPARAM lparam)
{
    __emit(hwnd, kind, GET_X_LPARAM(lparam), GET_Y_LPARAM(lparam), button, clicks);
}

// The change of the size by the mouse is done by the program: the loop that the system has for it (it runs inside of one call of the program) does not let the program
// draw the controls while the mouse moves. The window follows the mouse here (the mouse is captured) and the messages of the size are handled by the loop of the program.
void __drag_begin(HWND hwnd, __window_data_t * data, int hit)
{
    GetCursorPos(&data->drag_start);
    GetWindowRect(hwnd, &data->drag_rect);
    data->drag_hit = hit;
    SetCapture(hwnd);
}

void __drag_end(HWND hwnd, __window_data_t * data)
{
    if (data->drag_hit != 0)
    {
        data->drag_hit = 0;
        if (GetCapture() == hwnd)
            ReleaseCapture();
    }
}

void __drag_move(HWND hwnd, __window_data_t * data)
{
    POINT now;
    GetCursorPos(&now);
    int dx = now.x - data->drag_start.x, dy = now.y - data->drag_start.y;

    MINMAXINFO info = {};
    info.ptMinTrackSize.x = GetSystemMetrics(SM_CXMINTRACK);
    info.ptMinTrackSize.y = GetSystemMetrics(SM_CYMINTRACK);
    info.ptMaxTrackSize.x = info.ptMaxTrackSize.y = 1 << 20;
    SendMessageW(hwnd, WM_GETMINMAXINFO, 0, (LPARAM)&info);

    RECT r = data->drag_rect;
    bool left = data->drag_hit == HTLEFT || data->drag_hit == HTTOPLEFT || data->drag_hit == HTBOTTOMLEFT;
    bool right = data->drag_hit == HTRIGHT || data->drag_hit == HTTOPRIGHT || data->drag_hit == HTBOTTOMRIGHT;
    bool top = data->drag_hit == HTTOP || data->drag_hit == HTTOPLEFT || data->drag_hit == HTTOPRIGHT;
    bool bottom = data->drag_hit == HTBOTTOM || data->drag_hit == HTBOTTOMLEFT || data->drag_hit == HTBOTTOMRIGHT;

    if (left)   r.left += dx;
    if (right)  r.right += dx;
    if (top)    r.top += dy;
    if (bottom) r.bottom += dy;

    LONG minw = info.ptMinTrackSize.x, minh = info.ptMinTrackSize.y, maxw = info.ptMaxTrackSize.x, maxh = info.ptMaxTrackSize.y;
    if (r.right - r.left < minw) { if (left) r.left = r.right - minw; else r.right = r.left + minw; }
    if (r.right - r.left > maxw) { if (left) r.left = r.right - maxw; else r.right = r.left + maxw; }
    if (r.bottom - r.top < minh) { if (top) r.top = r.bottom - minh; else r.bottom = r.top + minh; }
    if (r.bottom - r.top > maxh) { if (top) r.top = r.bottom - maxh; else r.bottom = r.top + maxh; }

    SetWindowPos(hwnd, nullptr, r.left, r.top, r.right - r.left, r.bottom - r.top, SWP_NOZORDER | SWP_NOACTIVATE);
}

LRESULT CALLBACK __wndproc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam)
{
    __window_data_t * data = __data(hwnd);

    switch (message)
    {
        case WM_NCCREATE:
        {
            CREATESTRUCTW * cs = (CREATESTRUCTW *)lparam;
            SetWindowLongPtrW(hwnd, GWLP_USERDATA, (LONG_PTR)cs->lpCreateParams);
            break;
        }

        case WM_CLOSE:
            __emit(hwnd, FORMS_EVENT_CLOSE);
            return 0;

        case WM_DESTROY:
            if (data != nullptr)
            {
                SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0);
                LocalFree(data);
            }
            return 0;

        case WM_ERASEBKGND:
            return 1;

        case WM_PAINT:
        {
            PAINTSTRUCT ps;
            BeginPaint(hwnd, &ps);
            EndPaint(hwnd, &ps);
            __emit(hwnd, FORMS_EVENT_PAINT, ps.rcPaint.left, ps.rcPaint.top, ps.rcPaint.right - ps.rcPaint.left, ps.rcPaint.bottom - ps.rcPaint.top);
            return 0;
        }

        case WM_COMMAND:
            if (HIWORD(wparam) == 0 && lparam == 0)
            {
                __emit(hwnd, FORMS_EVENT_MENU, LOWORD(wparam));
                return 0;
            }
            break;

        case WM_SIZE:
            if (wparam != SIZE_MINIMIZED)
            {
                __emit(hwnd, FORMS_EVENT_RESIZE, LOWORD(lparam), HIWORD(lparam));

                // while the system has the thread in its loop of the size, the program does not run: it is asked to draw the window at the new size now
                if (data != nullptr && data->sizing)
                    forms_run_live_callback();
            }
            return 0;

        case WM_ENTERSIZEMOVE:
            if (data != nullptr)
                data->sizing = 1;
            break;

        case WM_EXITSIZEMOVE:
            if (data != nullptr)
                data->sizing = 0;
            break;

        case WM_MOVE:
            __emit(hwnd, FORMS_EVENT_MOVE, (int)(short)LOWORD(lparam), (int)(short)HIWORD(lparam));
            return 0;

        case WM_SETFOCUS:  __emit(hwnd, FORMS_EVENT_FOCUS, 1); return 0;
        case WM_KILLFOCUS: __emit(hwnd, FORMS_EVENT_FOCUS, 0); return 0;

        case WM_GETMINMAXINFO:
            if (data != nullptr && (data->min_width > 0 || data->min_height > 0))
            {
                RECT r = { 0, 0, data->min_width, data->min_height };
                __adjust(&r, (DWORD)GetWindowLongPtrW(hwnd, GWL_STYLE), (DWORD)GetWindowLongPtrW(hwnd, GWL_EXSTYLE), __dpi(hwnd), GetMenu(hwnd) != nullptr);

                MINMAXINFO * info = (MINMAXINFO *)lparam;
                info->ptMinTrackSize.x = r.right - r.left;
                info->ptMinTrackSize.y = r.bottom - r.top;
                return 0;
            }
            break;

        case WM_DPICHANGED:
        {
            __emit(hwnd, FORMS_EVENT_SCALE, (int)HIWORD(wparam) * 100 / 96);

            const RECT * r = (const RECT *)lparam;
            SetWindowPos(hwnd, nullptr, r->left, r->top, r->right - r->left, r->bottom - r->top, SWP_NOZORDER | SWP_NOACTIVATE);
            return 0;
        }

        case WM_SETTINGCHANGE:
            if (lparam != 0 && wcscmp((const wchar_t *)lparam, L"ImmersiveColorSet") == 0)
                __emit(hwnd, FORMS_EVENT_THEME, __is_dark() ? 1 : 0);
            break;

        case WM_SETCURSOR:
            if (LOWORD(lparam) == HTCLIENT && data != nullptr)
            {
                SetCursor(data->cursor == FORMS_CURSOR_NONE ? nullptr : data->cursor == FORMS_CURSOR_ARROW_RIGHT ? __arrow_right()
                                                                                : LoadCursorW(nullptr, __cursor_id(data->cursor)));
                return TRUE;
            }
            break;

        case WM_KEYDOWN:
        case WM_SYSKEYDOWN:
            // Escape ends the change of the size by the mouse and gives the size back
            if (data != nullptr && data->drag_hit != 0 && wparam == VK_ESCAPE)
            {
                SetWindowPos(hwnd, nullptr, data->drag_rect.left, data->drag_rect.top, data->drag_rect.right - data->drag_rect.left,
                             data->drag_rect.bottom - data->drag_rect.top, SWP_NOZORDER | SWP_NOACTIVATE);
                __drag_end(hwnd, data);
                return 0;
            }

        {
            int key = (int)wparam;

            // An input method that takes the key (Ctrl+Space is the switch of the Chinese ones) sends VK_PROCESSKEY: the key that was pressed is asked from it, so that the
            // shortcuts of the program still get it.
            if (key == VK_PROCESSKEY)
            {
                int real = (int)ImmGetVirtualKey(hwnd);
                if (real == 0 || real == VK_PROCESSKEY)
                    break;

                // Only the shortcuts (Ctrl and a key): the keys that build a composition stay with the input method.
                if (!(GetKeyState(VK_CONTROL) & 0x8000))
                    break;

                key = real;
            }

            // Alt+F4 and Alt+Space are the ones of the system.
            if (message == WM_SYSKEYDOWN && (key == VK_F4 || key == VK_SPACE))
                break;

            __emit(hwnd, FORMS_EVENT_KEY_DOWN, key, (lparam & 0x40000000) ? 1 : 0, (int)((lparam >> 16) & 0xFF));
            return 0;
        }

        case WM_KEYUP:
        case WM_SYSKEYUP:
            if (message == WM_SYSKEYUP && (wparam == VK_F4 || wparam == VK_SPACE))
                break;

            __emit(hwnd, FORMS_EVENT_KEY_UP, (int)wparam, 0, (int)((lparam >> 16) & 0xFF));
            return 0;

        case WM_SYSCHAR:
            return 0;

        // The composition of an input method is drawn by the program: the window of the system is not shown, the result is sent as text.
        case WM_IME_STARTCOMPOSITION:
            return 0;

        case WM_IME_ENDCOMPOSITION:
            forms_push_composition((int64_t)(intptr_t)hwnd, nullptr, 0, 0);
            return 0;

        case WM_IME_COMPOSITION:
        {
            HIMC imc = ImmGetContext(hwnd);
            if (imc == nullptr)
                break;

            uint16_t text[1024];

            if (lparam & GCS_RESULTSTR)
            {
                LONG bytes = ImmGetCompositionStringW(imc, GCS_RESULTSTR, text, sizeof(text));
                for (LONG i = 0; i < bytes / 2; i++)
                {
                    int code = text[i];
                    if (code >= 0xD800 && code < 0xDC00 && i + 1 < bytes / 2)
                        code = 0x10000 + ((code - 0xD800) << 10) + (text[++i] - 0xDC00);

                    __emit(hwnd, FORMS_EVENT_TEXT, code);
                }
            }

            if (lparam & GCS_COMPSTR)
            {
                LONG bytes = ImmGetCompositionStringW(imc, GCS_COMPSTR, text, sizeof(text));
                LONG cursor = ImmGetCompositionStringW(imc, GCS_CURSORPOS, nullptr, 0);
                forms_push_composition((int64_t)(intptr_t)hwnd, text, bytes > 0 ? bytes / 2 : 0, (int)cursor);
            }
            else if (lparam & GCS_RESULTSTR)
            {
                forms_push_composition((int64_t)(intptr_t)hwnd, nullptr, 0, 0);
            }

            ImmReleaseContext(hwnd, imc);
            return 0;
        }

        case WM_CHAR:
        {
            uint16_t unit = (uint16_t)wparam;
            if (data == nullptr)
                break;

            if (unit >= 0xD800 && unit < 0xDC00)
            {
                data->high_surrogate = unit;
                return 0;
            }

            int code = unit;
            if (unit >= 0xDC00 && unit < 0xE000)
            {
                if (data->high_surrogate == 0)
                    return 0;

                code = 0x10000 + ((data->high_surrogate - 0xD800) << 10) + (unit - 0xDC00);
            }

            data->high_surrogate = 0;
            if (code >= 32 && code != 127)
                __emit(hwnd, FORMS_EVENT_TEXT, code);

            return 0;
        }

        case WM_NCLBUTTONDOWN:
            // a border or a corner: the program changes the size (see __drag_begin); the system does it for the rest
            if (data != nullptr && wparam >= HTLEFT && wparam <= HTBOTTOMRIGHT && !IsZoomed(hwnd))
            {
                __drag_begin(hwnd, data, (int)wparam);
                return 0;
            }
            break;

        case WM_CAPTURECHANGED:
            if (data != nullptr)
                data->drag_hit = 0;
            break;

        case WM_MOUSEMOVE:
            if (data != nullptr && data->drag_hit != 0)
            {
                __drag_move(hwnd, data);
                return 0;
            }

            if (data != nullptr && !data->tracking)
            {
                TRACKMOUSEEVENT t = { sizeof(t), TME_LEAVE, hwnd, 0 };
                TrackMouseEvent(&t);
                data->tracking = 1;
                __emit(hwnd, FORMS_EVENT_MOUSE_ENTER, GET_X_LPARAM(lparam), GET_Y_LPARAM(lparam));
            }

            __emit(hwnd, FORMS_EVENT_MOUSE_MOVE, GET_X_LPARAM(lparam), GET_Y_LPARAM(lparam));
            return 0;

        case WM_MOUSELEAVE:
            if (data != nullptr)
                data->tracking = 0;

            __emit(hwnd, FORMS_EVENT_MOUSE_LEAVE);
            return 0;

        case WM_LBUTTONDOWN:   __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_LEFT, 1, lparam); return 0;
        case WM_LBUTTONDBLCLK: __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_LEFT, 2, lparam); return 0;
        case WM_LBUTTONUP:
            if (data != nullptr && data->drag_hit != 0)
                __drag_end(hwnd, data);

            __mouse_button(hwnd, FORMS_EVENT_MOUSE_UP, FORMS_BUTTON_LEFT, 1, lparam);
            return 0;
        case WM_RBUTTONDOWN:   __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_RIGHT, 1, lparam); return 0;
        case WM_RBUTTONDBLCLK: __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_RIGHT, 2, lparam); return 0;
        case WM_RBUTTONUP:     __mouse_button(hwnd, FORMS_EVENT_MOUSE_UP, FORMS_BUTTON_RIGHT, 1, lparam); return 0;
        case WM_MBUTTONDOWN:   __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_MIDDLE, 1, lparam); return 0;
        case WM_MBUTTONDBLCLK: __mouse_button(hwnd, FORMS_EVENT_MOUSE_DOWN, FORMS_BUTTON_MIDDLE, 2, lparam); return 0;
        case WM_MBUTTONUP:     __mouse_button(hwnd, FORMS_EVENT_MOUSE_UP, FORMS_BUTTON_MIDDLE, 1, lparam); return 0;

        case WM_XBUTTONDOWN:
        case WM_XBUTTONDBLCLK:
        case WM_XBUTTONUP:
        {
            int button = GET_XBUTTON_WPARAM(wparam) == XBUTTON1 ? FORMS_BUTTON_X1 : FORMS_BUTTON_X2;
            __mouse_button(hwnd, message == WM_XBUTTONUP ? FORMS_EVENT_MOUSE_UP : FORMS_EVENT_MOUSE_DOWN, button, message == WM_XBUTTONDBLCLK ? 2 : 1, lparam);
            return TRUE;
        }

        case WM_MOUSEWHEEL:
        case WM_MOUSEHWHEEL:
        {
            POINT p = { GET_X_LPARAM(lparam), GET_Y_LPARAM(lparam) };
            ScreenToClient(hwnd, &p);

            int delta = GET_WHEEL_DELTA_WPARAM(wparam);
            __emit(hwnd, FORMS_EVENT_MOUSE_WHEEL, p.x, p.y, message == WM_MOUSEHWHEEL ? delta : 0, message == WM_MOUSEWHEEL ? delta : 0);
            return 0;
        }
    }

    return DefWindowProcW(hwnd, message, wparam, lparam);
}

int __init(const uint16_t *)
{
    __ui_thread = GetCurrentThreadId();
    __instance = GetModuleHandleW(nullptr);

    if (!__dpi_aware)
    {
        set_dpi_context_t set = (set_dpi_context_t)__user32("SetProcessDpiAwarenessContext");
        if (set != nullptr)
            set((HANDLE)-4);            // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
        else
            SetProcessDPIAware();

        __dpi_aware = 1;
    }

    WNDCLASSEXW wc;
    memset(&wc, 0, sizeof(wc));
    wc.cbSize = sizeof(wc);
    wc.style = CS_DBLCLKS;
    wc.lpfnWndProc = __wndproc;
    wc.hInstance = __instance;
    wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
    wc.lpszClassName = CLASS_NAME;

    // The icon of the program (resource 1 of the exe: os/windows/april.rc.in), else the one of the system.
    wc.hIcon = (HICON)LoadImageW(__instance, MAKEINTRESOURCEW(1), IMAGE_ICON, GetSystemMetrics(SM_CXICON), GetSystemMetrics(SM_CYICON), LR_DEFAULTCOLOR);
    wc.hIconSm = (HICON)LoadImageW(__instance, MAKEINTRESOURCEW(1), IMAGE_ICON, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON), LR_DEFAULTCOLOR);
    if (wc.hIcon == nullptr)
        wc.hIcon = LoadIconW(nullptr, IDI_APPLICATION);

    if (!RegisterClassExW(&wc) && GetLastError() != ERROR_CLASS_ALREADY_EXISTS)
        return 0;

    MSG msg;
    PeekMessageW(&msg, nullptr, WM_USER, WM_USER, PM_NOREMOVE);     // makes the queue of the thread
    memset(__timers, 0, sizeof(__timers));
    return 1;
}

void __tray_remove_all();

void __shutdown()
{
    __tray_remove_all();
    for (int i = 0; i < 64; i++)
        if (__timers[i].id != 0)
            KillTimer(nullptr, __timers[i].id);

    memset(__timers, 0, sizeof(__timers));
}

void __handle_timer(UINT_PTR id)
{
    for (int i = 0; i < 64; i++)
    {
        if (__timers[i].id == id)
        {
            if (!__timers[i].repeat)
            {
                KillTimer(nullptr, id);
                __timers[i].id = 0;
            }

            __emit(nullptr, FORMS_EVENT_TIMER, 0, 0, 0, 0, (int64_t)id);
            return;
        }
    }
}

void __pump(int32_t timeout_ms)
{
    int64_t start = (int64_t)GetTickCount64();

    for (;;)
    {
        MSG msg;
        while (PeekMessageW(&msg, nullptr, 0, 0, PM_REMOVE))
        {
            if (msg.hwnd == nullptr && msg.message == WM_TIMER)
                __handle_timer(msg.wParam);
            else if (msg.hwnd == nullptr && msg.message == WM_FORMS_WAKE)
                { }
            else
            {
                TranslateMessage(&msg);
                DispatchMessageW(&msg);
            }
        }

        if (timeout_ms == 0 || forms_queue_count() > 0)
            return;

        DWORD wait = INFINITE;
        if (timeout_ms > 0)
        {
            int64_t left = timeout_ms - ((int64_t)GetTickCount64() - start);
            if (left <= 0)
                return;

            wait = (DWORD)left;
        }

        if (MsgWaitForMultipleObjectsEx(0, nullptr, wait, QS_ALLINPUT, MWMO_INPUTAVAILABLE) == WAIT_TIMEOUT)
            return;
    }
}

void __window_begin_resize(int64_t window)
{
    HWND hwnd = (HWND)(intptr_t)window;
    __window_data_t * data = __data(hwnd);
    if (data != nullptr && !IsZoomed(hwnd))
        __drag_begin(hwnd, data, HTBOTTOMRIGHT);
}

void __wake() { PostThreadMessageW(__ui_thread, WM_FORMS_WAKE, 0, 0); }

int64_t __timer_start(int32_t ms, int32_t repeat)
{
    UINT_PTR id = SetTimer(nullptr, 0, ms < 1 ? 1 : (UINT)ms, nullptr);
    if (id == 0)
        return 0;

    for (int i = 0; i < 64; i++)
    {
        if (__timers[i].id == 0)
        {
            __timers[i].id = id;
            __timers[i].repeat = repeat;
            return (int64_t)id;
        }
    }

    KillTimer(nullptr, id);
    return 0;
}

void __timer_cancel(int64_t id)
{
    for (int i = 0; i < 64; i++)
    {
        if (__timers[i].id == (UINT_PTR)id && id != 0)
        {
            KillTimer(nullptr, __timers[i].id);
            __timers[i].id = 0;
        }
    }
}

void __styles(int32_t flags, DWORD * style, DWORD * ex_style)
{
    if (flags & FORMS_WINDOW_NO_FRAME)
        *style = WS_POPUP;
    else if (flags & FORMS_WINDOW_RESIZABLE)
        *style = WS_OVERLAPPEDWINDOW;
    else
        *style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;

    if (flags & FORMS_WINDOW_NO_MINIMIZE) *style &= ~(DWORD)WS_MINIMIZEBOX;
    if (flags & FORMS_WINDOW_NO_MAXIMIZE) *style &= ~(DWORD)WS_MAXIMIZEBOX;

    *ex_style = 0;
    if (flags & FORMS_WINDOW_TOOL) *ex_style |= WS_EX_TOOLWINDOW;
    if (flags & FORMS_WINDOW_TOPMOST) *ex_style |= WS_EX_TOPMOST;
    if (flags & FORMS_WINDOW_NO_ACTIVATE) *ex_style |= WS_EX_NOACTIVATE;
}

int64_t __window_create(const uint16_t * title, int32_t width, int32_t height, int32_t flags, int64_t parent)
{
    DWORD style, ex_style;
    __styles(flags, &style, &ex_style);

    RECT r = { 0, 0, width, height };
    __adjust(&r, style, ex_style, __dpi(nullptr));

    __window_data_t * data = (__window_data_t *)LocalAlloc(LPTR, sizeof(__window_data_t));
    if (data == nullptr)
        return 0;

    data->flags = flags;

    HWND hwnd = CreateWindowExW(ex_style, CLASS_NAME, (const wchar_t *)title, style, CW_USEDEFAULT, CW_USEDEFAULT, r.right - r.left, r.bottom - r.top,
                                __hwnd(parent), nullptr, __instance, data);
    if (hwnd == nullptr)
    {
        LocalFree(data);
        return 0;
    }

    // The window may be on a monitor of another scale than the system: the size is made again for it.
    UINT dpi = __dpi(hwnd);
    if (dpi != __dpi(nullptr))
    {
        RECT again = { 0, 0, width, height };
        __adjust(&again, style, ex_style, dpi);
        SetWindowPos(hwnd, nullptr, 0, 0, again.right - again.left, again.bottom - again.top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    return (int64_t)(intptr_t)hwnd;
}

void __window_destroy(int64_t window) { DestroyWindow(__hwnd(window)); }
void __window_set_title(int64_t window, const uint16_t * title) { SetWindowTextW(__hwnd(window), (const wchar_t *)title); }

void __window_set_state(int64_t window, int32_t state)
{
    HWND hwnd = __hwnd(window);
    __window_data_t * data = __data(hwnd);
    bool no_activate = data != nullptr && (data->flags & FORMS_WINDOW_NO_ACTIVATE);

    switch (state)
    {
        case FORMS_STATE_HIDDEN:    ShowWindow(hwnd, SW_HIDE); break;
        case FORMS_STATE_MINIMIZED: ShowWindow(hwnd, SW_SHOWMINIMIZED); break;
        case FORMS_STATE_MAXIMIZED: ShowWindow(hwnd, SW_SHOWMAXIMIZED); break;
        default:                    ShowWindow(hwnd, no_activate ? SW_SHOWNOACTIVATE : SW_SHOWNORMAL); break;
    }

    if (state != FORMS_STATE_HIDDEN && state != FORMS_STATE_MINIMIZED)
        UpdateWindow(hwnd);
}

int32_t __window_get_state(int64_t window)
{
    HWND hwnd = __hwnd(window);

    if (!IsWindowVisible(hwnd))
        return IsIconic(hwnd) ? FORMS_STATE_MINIMIZED : FORMS_STATE_HIDDEN;

    if (IsIconic(hwnd)) return FORMS_STATE_MINIMIZED;
    if (IsZoomed(hwnd)) return FORMS_STATE_MAXIMIZED;
    return FORMS_STATE_NORMAL;
}

void __window_set_position(int64_t window, int32_t x, int32_t y)
{
    HWND hwnd = __hwnd(window);

    // The position is the one of the client area: the frame is the difference between the window and its client origin.
    RECT w;
    GetWindowRect(hwnd, &w);
    POINT origin = { 0, 0 };
    ClientToScreen(hwnd, &origin);

    SetWindowPos(hwnd, nullptr, x - (origin.x - w.left), y - (origin.y - w.top), 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
}

void __window_set_size(int64_t window, int32_t width, int32_t height)
{
    HWND hwnd = __hwnd(window);
    RECT r = { 0, 0, width, height };
    __adjust(&r, (DWORD)GetWindowLongPtrW(hwnd, GWL_STYLE), (DWORD)GetWindowLongPtrW(hwnd, GWL_EXSTYLE), __dpi(hwnd), GetMenu(hwnd) != nullptr);

    SetWindowPos(hwnd, nullptr, 0, 0, r.right - r.left, r.bottom - r.top, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
}

void __window_set_min_size(int64_t window, int32_t width, int32_t height)
{
    __window_data_t * data = __data(__hwnd(window));
    if (data != nullptr)
    {
        data->min_width = width;
        data->min_height = height;
    }
}

void __window_get_bounds(int64_t window, int32_t * out)
{
    HWND hwnd = __hwnd(window);
    RECT client;
    POINT origin = { 0, 0 };

    GetClientRect(hwnd, &client);
    ClientToScreen(hwnd, &origin);
    out[0] = origin.x;
    out[1] = origin.y;
    out[2] = client.right;
    out[3] = client.bottom;
}

float __window_scale(int64_t window) { return (float)__dpi(__hwnd(window)) / 96.0f; }

void __window_set_cursor(int64_t window, int32_t cursor)
{
    HWND hwnd = __hwnd(window);
    __window_data_t * data = __data(hwnd);
    if (data == nullptr)
        return;

    data->cursor = cursor;

    // At once when the mouse is over the window.
    POINT p;
    if (GetCursorPos(&p) && WindowFromPoint(p) == hwnd)
        SetCursor(cursor == FORMS_CURSOR_NONE ? nullptr : LoadCursorW(nullptr, __cursor_id(cursor)));
}

void __window_focus(int64_t window) { SetForegroundWindow(__hwnd(window)); SetFocus(__hwnd(window)); }
int32_t __window_has_focus(int64_t window) { return GetFocus() == __hwnd(window) ? 1 : 0; }

void __window_capture_mouse(int64_t window, int32_t capture)
{
    if (capture)
        SetCapture(__hwnd(window));
    else if (GetCapture() == __hwnd(window))
        ReleaseCapture();
}

void __window_set_ime_rect(int64_t window, int32_t x, int32_t y, int32_t width, int32_t height)
{
    HWND hwnd = __hwnd(window);
    HIMC imc = ImmGetContext(hwnd);
    if (imc == nullptr)
        return;

    COMPOSITIONFORM cf;
    cf.dwStyle = CFS_POINT;
    cf.ptCurrentPos.x = x;
    cf.ptCurrentPos.y = y;
    ImmSetCompositionWindow(imc, &cf);

    CANDIDATEFORM cand;
    cand.dwIndex = 0;
    cand.dwStyle = CFS_CANDIDATEPOS;
    cand.ptCurrentPos.x = x;
    cand.ptCurrentPos.y = y + height;
    ImmSetCandidateWindow(imc, &cand);

    ImmReleaseContext(hwnd, imc);
}

void __window_invalidate(int64_t window) { InvalidateRect(__hwnd(window), nullptr, FALSE); }

void __window_present(int64_t window, const uint32_t * pixels, int32_t buffer_width, int32_t buffer_height, int32_t stride, int32_t x, int32_t y, int32_t width,
                      int32_t height)
{
    HWND hwnd = __hwnd(window);
    HDC dc = GetDC(hwnd);
    if (dc == nullptr)
        return;

    // The rectangle is a picture of its own that starts at its first pixel (the vertical origin of a top-down picture is easy to get wrong with a source offset).
    BITMAPINFO bmi;
    memset(&bmi, 0, sizeof(bmi));
    bmi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bmi.bmiHeader.biWidth = stride;
    bmi.bmiHeader.biHeight = -height;               // top-down
    bmi.bmiHeader.biPlanes = 1;
    bmi.bmiHeader.biBitCount = 32;
    bmi.bmiHeader.biCompression = BI_RGB;

    (void)buffer_width;
    (void)buffer_height;
    StretchDIBits(dc, x, y, width, height, 0, 0, width, height, pixels + (int64_t)y * stride + x, &bmi, DIB_RGB_COLORS, SRCCOPY);
    ReleaseDC(hwnd, dc);
}

int32_t __clipboard_get(uint16_t * buffer, int32_t capacity)
{
    int32_t length = 0;

    if (!IsClipboardFormatAvailable(CF_UNICODETEXT) || !OpenClipboard(nullptr))
        return 0;

    HANDLE handle = GetClipboardData(CF_UNICODETEXT);
    if (handle != nullptr)
    {
        const uint16_t * text = (const uint16_t *)GlobalLock(handle);
        if (text != nullptr)
        {
            // The lines end with \n for the library.
            for (const uint16_t * p = text; *p; p++)
            {
                if (*p == '\r' && p[1] == '\n')
                    continue;

                if (length < capacity && buffer != nullptr)
                    buffer[length] = *p;

                length++;
            }

            GlobalUnlock(handle);
        }
    }

    CloseClipboard();
    return length;
}

void __clipboard_set(const uint16_t * text, int32_t length)
{
    int32_t extra = 0;
    for (int32_t i = 0; i < length; i++)
        if (text[i] == '\n' && (i == 0 || text[i - 1] != '\r'))
            extra++;

    HGLOBAL mem = GlobalAlloc(GMEM_MOVEABLE, (SIZE_T)(length + extra + 1) * 2);
    if (mem == nullptr)
        return;

    uint16_t * out = (uint16_t *)GlobalLock(mem);
    int32_t n = 0;
    for (int32_t i = 0; i < length; i++)
    {
        if (text[i] == '\n' && (i == 0 || text[i - 1] != '\r'))
            out[n++] = '\r';

        out[n++] = text[i];
    }

    out[n] = 0;
    GlobalUnlock(mem);

    if (OpenClipboard(nullptr))
    {
        EmptyClipboard();
        if (SetClipboardData(CF_UNICODETEXT, mem) == nullptr)
            GlobalFree(mem);

        CloseClipboard();
    }
    else
    {
        GlobalFree(mem);
    }
}

void __platform_info(forms_platform_info_t * info)
{
    info->kind = FORMS_PLATFORM_WINDOWS;

    rtl_get_version_t get = (rtl_get_version_t)GetProcAddress(GetModuleHandleW(L"ntdll.dll"), "RtlGetVersion");
    if (get != nullptr)
    {
        OSVERSIONINFOW v;
        memset(&v, 0, sizeof(v));
        v.dwOSVersionInfoSize = sizeof(v);
        get(&v);
        info->version_major = (int32_t)v.dwMajorVersion;
        info->version_minor = (int32_t)v.dwMinorVersion;
        info->version_build = (int32_t)v.dwBuildNumber;
    }

    info->double_click_ms = (int32_t)GetDoubleClickTime();

    UINT blink = GetCaretBlinkTime();
    info->caret_blink_ms = blink == INFINITE ? 0 : (int32_t)blink;

    UINT lines = 3;
    SystemParametersInfoW(SPI_GETWHEELSCROLLLINES, 0, &lines, 0);
    info->scroll_lines = (int32_t)lines;

    info->dark = __is_dark() ? 1 : 0;

    DWORD accent = 0xFF0078D4u, size = sizeof(accent);
    if (RegGetValueW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\DWM", L"AccentColor", RRF_RT_REG_DWORD, nullptr, &accent, &size) == ERROR_SUCCESS)
    {
        // 0xAABBGGRR -> 0xFFRRGGBB
        uint32_t abgr = accent;
        info->accent = 0xFF000000u | ((abgr & 0xFF) << 16) | (abgr & 0xFF00) | ((abgr >> 16) & 0xFF);
    }
    else
    {
        info->accent = 0xFF0078D4u;
    }

    info->scroll_bar_width = GetSystemMetrics(SM_CXVSCROLL);
    info->drag_distance = GetSystemMetrics(SM_CXDRAG);
}

struct __screen_collect_t
{
    int32_t index, count;
    int32_t * out;
};

BOOL CALLBACK __screen_proc(HMONITOR monitor, HDC, LPRECT, LPARAM param)
{
    __screen_collect_t * c = (__screen_collect_t *)param;

    if (c->count == c->index && c->out != nullptr)
    {
        MONITORINFO mi;
        mi.cbSize = sizeof(mi);
        GetMonitorInfoW(monitor, &mi);

        UINT dx = 96, dy = 96;
        static get_dpi_for_monitor_t get = (get_dpi_for_monitor_t)GetProcAddress(LoadLibraryW(L"shcore.dll"), "GetDpiForMonitor");
        if (get != nullptr)
            get(monitor, 0, &dx, &dy);       // MDT_EFFECTIVE_DPI

        c->out[0] = mi.rcWork.left;
        c->out[1] = mi.rcWork.top;
        c->out[2] = mi.rcWork.right - mi.rcWork.left;
        c->out[3] = mi.rcWork.bottom - mi.rcWork.top;
        c->out[4] = (int32_t)(dx * 100 / 96);
        c->out[5] = (mi.dwFlags & MONITORINFOF_PRIMARY) ? 1 : 0;
    }

    c->count++;
    return TRUE;
}

int32_t __screen(int32_t index, int32_t * out)
{
    __screen_collect_t c = { index, 0, out };
    EnumDisplayMonitors(nullptr, nullptr, __screen_proc, (LPARAM)&c);
    return c.count;
}


struct __menu_entry_t
{
    int depth, id, flags;
    wchar_t * text;         // ended by 0, inside the copy of the spec
};

// Makes the items of `entries` from `index` that have the depth `depth` into `menu`; returns the index of the next one.
int __build_menu(HMENU menu, const __menu_entry_t * entries, int count, int index, int depth)
{
    while (index < count && entries[index].depth >= depth)
    {
        const __menu_entry_t & e = entries[index];
        UINT flags = ((e.flags & FORMS_MENU_DISABLED) ? MF_GRAYED : 0) | ((e.flags & FORMS_MENU_CHECKED) ? MF_CHECKED : 0);

        if (e.flags & FORMS_MENU_SEPARATOR)
        {
            AppendMenuW(menu, MF_SEPARATOR, 0, nullptr);
            index++;
        }
        else if (index + 1 < count && entries[index + 1].depth > e.depth)
        {
            HMENU sub = CreatePopupMenu();
            index = __build_menu(sub, entries, count, index + 1, e.depth + 1);
            AppendMenuW(menu, MF_POPUP | flags, (UINT_PTR)sub, e.text);
        }
        else
        {
            AppendMenuW(menu, MF_STRING | flags, (UINT_PTR)e.id, e.text);
            index++;
        }
    }

    return index;
}

// Makes a menu (the bar, or a popup) of the text of the spec (see forms_window_set_menu); null when the spec has no items.
HMENU __make_menu(const uint16_t * spec, int32_t length, bool popup)
{
    // A copy of the spec whose lines and fields are ended by 0.
    int32_t size = spec != nullptr && length > 0 ? length : 0;
    wchar_t * copy = (wchar_t *)LocalAlloc(LPTR, (size + 1) * sizeof(wchar_t));
    __menu_entry_t * entries = (__menu_entry_t *)LocalAlloc(LPTR, (size / 4 + 2) * sizeof(__menu_entry_t));
    int count = 0;

    if (copy == nullptr || entries == nullptr)
    {
        LocalFree(copy);
        LocalFree(entries);
        return nullptr;
    }

    memcpy(copy, spec, size * sizeof(wchar_t));

    for (int32_t pos = 0; pos < size && count < size / 4 + 1;)
    {
        // depth \t id \t flags \t text \n
        wchar_t * fields[4] = { copy + pos, nullptr, nullptr, nullptr };
        int field = 0;
        int32_t i = pos;

        for (; i < size && copy[i] != L'\n'; i++)
        {
            if (copy[i] == L'\t' && field < 3)
            {
                copy[i] = 0;
                fields[++field] = copy + i + 1;
            }
        }

        copy[i] = 0;
        pos = i + 1;

        if (field < 3)
            continue;

        entries[count].depth = _wtoi(fields[0]);
        entries[count].id = _wtoi(fields[1]);
        entries[count].flags = _wtoi(fields[2]);
        entries[count].text = fields[3];
        count++;
    }

    HMENU made = nullptr;
    if (count > 0)
    {
        made = popup ? CreatePopupMenu() : CreateMenu();
        __build_menu(made, entries, count, 0, 0);
    }

    LocalFree(copy);
    LocalFree(entries);
    return made;
}

void __window_set_menu(int64_t window, const uint16_t * spec, int32_t length)
{
    HWND hwnd = __hwnd(window);

    RECT client;
    GetClientRect(hwnd, &client);

    HMENU old = GetMenu(hwnd);
    HMENU bar = __make_menu(spec, length, false);

    SetMenu(hwnd, bar);
    if (old != nullptr)
        DestroyMenu(old);

    __window_data_t * menu_data = __data(hwnd);
    if (menu_data != nullptr)
    {
        for (int i = 0; i < menu_data->menu_icon_count; i++)
            DeleteObject(menu_data->menu_icons[i]);

        menu_data->menu_icon_count = 0;
    }

    // The bar takes some height of the window: the client area keeps its size.
    if (!IsIconic(hwnd) && !IsZoomed(hwnd))
        __window_set_size(window, client.right, client.bottom);

    DrawMenuBar(hwnd);
}

void __window_set_menu_icon(int64_t window, int32_t id, const uint32_t * pixels, int32_t width, int32_t height)
{
    HWND hwnd = __hwnd(window);
    __window_data_t * data = __data(hwnd);
    HMENU bar = GetMenu(hwnd);
    if (data == nullptr || bar == nullptr || pixels == nullptr || width <= 0 || height <= 0 || data->menu_icon_count >= 256)
        return;

    BITMAPINFO bi = {};
    bi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bi.bmiHeader.biWidth = width;
    bi.bmiHeader.biHeight = -height;
    bi.bmiHeader.biPlanes = 1;
    bi.bmiHeader.biBitCount = 32;
    bi.bmiHeader.biCompression = BI_RGB;

    void * bits = nullptr;
    HBITMAP bitmap = CreateDIBSection(nullptr, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
    if (bitmap == nullptr || bits == nullptr)
    {
        if (bitmap != nullptr)
            DeleteObject(bitmap);

        return;
    }

    memcpy(bits, pixels, (size_t)width * height * sizeof(uint32_t));

    MENUITEMINFOW info = {};
    info.cbSize = sizeof(info);
    info.fMask = MIIM_BITMAP;
    info.hbmpItem = bitmap;

    // The command id is looked for in the submenus too.
    if (SetMenuItemInfoW(bar, (UINT)id, FALSE, &info))
        data->menu_icons[data->menu_icon_count++] = bitmap;
    else
        DeleteObject(bitmap);
}

// The notification area: a window that only gets the messages of the icons (made when the first icon is), one NOTIFYICONDATA per icon of the program.

const UINT __tray_message = WM_APP + 1;
HWND __tray_window = nullptr;

struct __tray_icon_t
{
    int64_t id;
    HICON icon;
    bool added;
};

__tray_icon_t __tray_icons[64];
int __tray_count = 0;

LRESULT CALLBACK __tray_proc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam)
{
    if (message == __tray_message)
    {
        int action = -1;
        switch (LOWORD(lparam))
        {
            case WM_LBUTTONUP: action = FORMS_TRAY_CLICK; break;
            case WM_RBUTTONUP: action = FORMS_TRAY_RIGHT_CLICK; break;
            case WM_LBUTTONDBLCLK: action = FORMS_TRAY_DOUBLE_CLICK; break;
        }

        if (action >= 0)
        {
            forms_event_t e;
            memset(&e, 0, sizeof(e));
            e.kind = FORMS_EVENT_TRAY;
            e.id = (int64_t)wparam;
            e.a = action;
            forms_push_event(&e);
        }

        return 0;
    }

    return DefWindowProcW(hwnd, message, wparam, lparam);
}

HWND __tray_make_window();

HWND __tray_make_window()
{
    if (__tray_window != nullptr)
        return __tray_window;

    WNDCLASSEXW wc = {};
    wc.cbSize = sizeof(wc);
    wc.lpfnWndProc = __tray_proc;
    wc.hInstance = GetModuleHandleW(nullptr);
    wc.lpszClassName = L"AprilFormsTray";
    if (!RegisterClassExW(&wc) && GetLastError() != ERROR_CLASS_ALREADY_EXISTS)
        return nullptr;

    __tray_window = CreateWindowExW(0, L"AprilFormsTray", L"", 0, 0, 0, 0, 0, HWND_MESSAGE, nullptr, wc.hInstance, nullptr);
    return __tray_window;
}

__tray_icon_t * __tray_find(int64_t id, bool make)
{
    for (int i = 0; i < __tray_count; i++)
        if (__tray_icons[i].id == id)
            return &__tray_icons[i];

    if (!make || __tray_count >= 64)
        return nullptr;

    __tray_icon_t * t = &__tray_icons[__tray_count++];
    t->id = id;
    t->icon = nullptr;
    t->added = false;
    return t;
}

// An icon of the system from the pixels (premultiplied B G R A): the icons have the alpha as it is, not premultiplied.
HICON __tray_make_icon(const uint32_t * pixels, int32_t width, int32_t height)
{
    BITMAPINFO bi = {};
    bi.bmiHeader.biSize = sizeof(BITMAPINFOHEADER);
    bi.bmiHeader.biWidth = width;
    bi.bmiHeader.biHeight = -height;
    bi.bmiHeader.biPlanes = 1;
    bi.bmiHeader.biBitCount = 32;
    bi.bmiHeader.biCompression = BI_RGB;

    void * bits = nullptr;
    HBITMAP color = CreateDIBSection(nullptr, &bi, DIB_RGB_COLORS, &bits, nullptr, 0);
    if (color == nullptr || bits == nullptr)
        return nullptr;

    uint32_t * out = (uint32_t *)bits;
    for (int32_t i = 0; i < width * height; i++)
    {
        uint32_t p = pixels[i];
        uint32_t a = p >> 24, r = (p >> 16) & 0xFF, g = (p >> 8) & 0xFF, b = p & 0xFF;
        if (a != 0 && a != 255)
        {
            r = r * 255 / a; if (r > 255) r = 255;
            g = g * 255 / a; if (g > 255) g = 255;
            b = b * 255 / a; if (b > 255) b = 255;
        }

        out[i] = (a << 24) | (r << 16) | (g << 8) | b;
    }

    HBITMAP mask = CreateBitmap(width, height, 1, 1, nullptr);
    ICONINFO info = {};
    info.fIcon = TRUE;
    info.hbmColor = color;
    info.hbmMask = mask;
    HICON icon = CreateIconIndirect(&info);
    DeleteObject(color);
    DeleteObject(mask);
    return icon;
}

void __tray_set(int64_t icon, const uint32_t * pixels, int32_t width, int32_t height, const uint16_t * tip, int32_t visible)
{
    HWND window = __tray_make_window();
    __tray_icon_t * t = __tray_find(icon, visible != 0);
    if (window == nullptr || t == nullptr)
        return;

    if (pixels != nullptr && width > 0 && height > 0)
    {
        HICON made = __tray_make_icon(pixels, width, height);
        if (made != nullptr)
        {
            if (t->icon != nullptr)
                DestroyIcon(t->icon);

            t->icon = made;
        }
    }

    NOTIFYICONDATAW data = {};
    data.cbSize = sizeof(data);
    data.hWnd = window;
    data.uID = (UINT)icon;
    data.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
    data.uCallbackMessage = __tray_message;
    data.hIcon = t->icon;
    if (tip != nullptr)
        for (int i = 0; i < 127 && tip[i] != 0; i++)
            data.szTip[i] = (WCHAR)tip[i];

    if (visible != 0)
    {
        if (!t->added)
            t->added = Shell_NotifyIconW(NIM_ADD, &data) != FALSE;
        else
            Shell_NotifyIconW(NIM_MODIFY, &data);
    }
    else if (t->added)
    {
        Shell_NotifyIconW(NIM_DELETE, &data);
        t->added = false;
    }
}

void __tray_remove(int64_t icon)
{
    __tray_icon_t * t = __tray_find(icon, false);
    if (t == nullptr)
        return;

    if (t->added && __tray_window != nullptr)
    {
        NOTIFYICONDATAW data = {};
        data.cbSize = sizeof(data);
        data.hWnd = __tray_window;
        data.uID = (UINT)icon;
        Shell_NotifyIconW(NIM_DELETE, &data);
    }

    if (t->icon != nullptr)
        DestroyIcon(t->icon);

    *t = __tray_icons[--__tray_count];
}

void __tray_remove_all()
{
    while (__tray_count > 0)
        __tray_remove(__tray_icons[0].id);
}

// Dialogs.

int32_t __dialog_message(int64_t owner, const uint16_t * title, const uint16_t * text, int32_t buttons, int32_t icon)
{
    UINT type = MB_APPLMODAL;
    switch (buttons)
    {
        case FORMS_BUTTONS_OK_CANCEL:       type |= MB_OKCANCEL; break;
        case FORMS_BUTTONS_YES_NO:          type |= MB_YESNO; break;
        case FORMS_BUTTONS_YES_NO_CANCEL:   type |= MB_YESNOCANCEL; break;
        case FORMS_BUTTONS_RETRY_CANCEL:    type |= MB_RETRYCANCEL; break;
        default:                            type |= MB_OK; break;
    }

    switch (icon)
    {
        case FORMS_ICON_INFO:       type |= MB_ICONINFORMATION; break;
        case FORMS_ICON_WARNING:    type |= MB_ICONWARNING; break;
        case FORMS_ICON_ERROR:      type |= MB_ICONERROR; break;
        case FORMS_ICON_QUESTION:   type |= MB_ICONQUESTION; break;
        default: break;
    }

    switch (MessageBoxW(__hwnd(owner), (const wchar_t *)text, (const wchar_t *)title, type))
    {
        case IDOK:      return FORMS_RESULT_OK;
        case IDCANCEL:  return FORMS_RESULT_CANCEL;
        case IDYES:     return FORMS_RESULT_YES;
        case IDNO:      return FORMS_RESULT_NO;
        case IDRETRY:   return FORMS_RESULT_RETRY;
        default:        return FORMS_RESULT_NONE;
    }
}

int32_t __copy_out(const wchar_t * text, int32_t length, uint16_t * buffer, int32_t capacity)
{
    for (int32_t i = 0; i < length && i < capacity; i++)
        buffer[i] = (uint16_t)text[i];

    return length;
}

int32_t __dialog_file(int64_t owner, int32_t mode, const uint16_t * title, const uint16_t * filter, const uint16_t * initial_dir, const uint16_t * initial_name,
                      uint16_t * buffer, int32_t capacity)
{
    HWND hwnd = __hwnd(owner);
    const wchar_t * title_text = title != nullptr && title[0] != 0 ? (const wchar_t *)title : nullptr;
    const wchar_t * dir = initial_dir != nullptr && initial_dir[0] != 0 ? (const wchar_t *)initial_dir : nullptr;

    if (mode == FORMS_FILE_FOLDER)
    {
        CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

        BROWSEINFOW info;
        memset(&info, 0, sizeof(info));
        info.hwndOwner = hwnd;
        info.lpszTitle = title_text;
        info.ulFlags = BIF_RETURNONLYFSDIRS | BIF_NEWDIALOGSTYLE;

        PIDLIST_ABSOLUTE item = SHBrowseForFolderW(&info);
        if (item == nullptr)
            return 0;

        wchar_t path[MAX_PATH] = { 0 };
        BOOL ok = SHGetPathFromIDListW(item, path);
        CoTaskMemFree(item);

        return ok ? __copy_out(path, (int32_t)wcslen(path), buffer, capacity) : 0;
    }

    // "Name|*.a;*.b|Name|*.*": the parts are ended by 0, the list by two 0.
    wchar_t filter_text[1024] = { 0 };
    int filter_length = 0;
    for (; filter != nullptr && filter[filter_length] != 0 && filter_length < 1020; filter_length++)
        filter_text[filter_length] = filter[filter_length] == L'|' ? 0 : (wchar_t)filter[filter_length];

    const int FILE_CHARS = 32768;
    wchar_t * file = (wchar_t *)LocalAlloc(LPTR, FILE_CHARS * sizeof(wchar_t));
    if (file == nullptr)
        return 0;

    if (initial_name != nullptr)
        wcsncpy(file, (const wchar_t *)initial_name, FILE_CHARS - 1);

    OPENFILENAMEW ofn;
    memset(&ofn, 0, sizeof(ofn));
    ofn.lStructSize = sizeof(ofn);
    ofn.hwndOwner = hwnd;
    ofn.lpstrFilter = filter_length > 0 ? filter_text : nullptr;
    ofn.lpstrFile = file;
    ofn.nMaxFile = FILE_CHARS;
    ofn.lpstrInitialDir = dir;
    ofn.lpstrTitle = title_text;
    ofn.Flags = OFN_EXPLORER | OFN_NOCHANGEDIR | OFN_HIDEREADONLY;

    BOOL ok;
    if (mode == FORMS_FILE_SAVE)
    {
        ofn.Flags |= OFN_OVERWRITEPROMPT | OFN_PATHMUSTEXIST;
        ok = GetSaveFileNameW(&ofn);
    }
    else
    {
        ofn.Flags |= OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | (mode == FORMS_FILE_OPEN_MULTIPLE ? OFN_ALLOWMULTISELECT : 0);
        ok = GetOpenFileNameW(&ofn);
    }

    int32_t total = 0;
    if (ok)
    {
        // One file: its path. Many: the folder, then the names (each ended by 0, the list by two 0); they become the full paths separated by '\n'.
        int32_t first_length = (int32_t)wcslen(file);

        if (mode == FORMS_FILE_OPEN_MULTIPLE && file[first_length + 1] != 0)
        {
            for (const wchar_t * p = file + first_length + 1; *p != 0; p += wcslen(p) + 1)
            {
                int32_t name_length = (int32_t)wcslen(p);
                if (total > 0)
                {
                    if (total < capacity)
                        buffer[total] = '\n';
                    total++;
                }

                for (int32_t i = 0; i < first_length; i++, total++)
                    if (total < capacity)
                        buffer[total] = (uint16_t)file[i];

                if (total < capacity)
                    buffer[total] = '\\';
                total++;

                for (int32_t i = 0; i < name_length; i++, total++)
                    if (total < capacity)
                        buffer[total] = (uint16_t)p[i];
            }
        }
        else
        {
            total = __copy_out(file, first_length, buffer, capacity);
        }
    }

    LocalFree(file);
    return total;
}

// The menu at the mouse. The window of the tray owns it and gets the foreground first, else the menu does not close when something else is clicked.
int32_t __menu_popup(const uint16_t * spec, int32_t length)
{
    HMENU menu = __make_menu(spec, length, true);
    if (menu == nullptr)
        return 0;

    HWND owner = __tray_make_window();
    POINT at;
    GetCursorPos(&at);
    SetForegroundWindow(owner);
    int command = (int)TrackPopupMenu(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_NONOTIFY, at.x, at.y, 0, owner, nullptr);
    PostMessageW(owner, WM_NULL, 0, 0);
    DestroyMenu(menu);
    return command;
}

const forms_backend_t __windows_backend =
{
    "windows", __init, __shutdown, __pump, __wake, __timer_start, __timer_cancel, __window_create, __window_destroy, __window_set_title, __window_set_state,
    __window_get_state, __window_set_position, __window_set_size, __window_set_min_size, __window_get_bounds, __window_scale, __window_set_cursor,
    __window_focus, __window_has_focus, __window_capture_mouse, __window_set_ime_rect, __window_invalidate, __window_present, __clipboard_get, __clipboard_set,
    __platform_info, __screen, __window_set_menu, __dialog_message, __dialog_file,
    __window_set_menu_icon, __tray_set, __tray_remove, __menu_popup, __window_begin_resize,
};

} // namespace

const forms_backend_t * os_forms_backend() { return &__windows_backend; }

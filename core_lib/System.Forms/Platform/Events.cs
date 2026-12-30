/*
 *  System.Forms.dll
 *
 *  The events of the platform (what include/os_window.h tells): kinds, keys, modifiers, mouse buttons and the event itself.
 */

using System;

namespace Platform;

public enum EventKind : int
{
    None = 0,
    Close,          // the user asks to close the window (nothing is closed: the program decides)
    Resize,         // A = width, B = height of the client area
    Move,           // A = x, B = y of the client area on the screen
    Focus,          // A = 1 got, 0 lost
    Scale,          // A = the scale in percent
    KeyDown,        // A = the key, B = 1 for a repeat, C = the scan code
    KeyUp,          // A = the key
    Text,           // A = the code point of a typed character
    MouseMove,      // A = x, B = y
    MouseDown,      // A = x, B = y, C = the button, D = 1 click or 2 double click
    MouseUp,        // A = x, B = y, C = the button
    MouseWheel,     // A = x, B = y, C = horizontal, D = vertical (120 for a notch)
    MouseEnter,
    MouseLeave,
    Paint,          // A, B, C, D = x, y, width, height to draw again
    Timer,          // Id = the timer
    Wake,           // Host.Wake was called
    Theme,          // A = 1 if the system uses a dark theme
    Composition,    // reserved
    Menu,           // A = the command id of the item of the menu bar that was chosen
    Tray,           // the icon of the notification area was used: Id = the icon, A = 0 click, 1 right click, 2 double click
}

[Flags]
public enum Modifiers : int
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
    Meta = 8,
}

public enum MouseButton : int
{
    Left = 0,
    Right = 1,
    Middle = 2,
    X1 = 3,
    X2 = 4,
}

public enum CursorKind : int
{
    Arrow = 0, IBeam, Hand, Wait, Cross, SizeWE, SizeNS, SizeNWSE, SizeNESW, SizeAll, No, None, ArrowRight,
}

public enum WindowState : int
{
    Hidden = 0,
    Normal = 1,
    Minimized = 2,
    Maximized = 3,
}

[Flags]
public enum WindowFlags : int
{
    None = 0,
    Resizable = 1,
    Tool = 2,           // a small window without an entry in the task bar
    NoFrame = 4,        // without title and border: popups, or windows that draw them themselves
    Topmost = 8,
    NoActivate = 16,    // is shown without the focus (tooltips, completion lists)
    NoMinimize = 32,    // no button to minimize (dialogs)
    NoMaximize = 64,    // no button to maximize
}

// The keys: the letters and digits are their ASCII codes, the others are the virtual keys of Windows (the other systems are mapped to these numbers).
public enum Key : int
{
    None = 0,
    Back = 8, Tab = 9, Enter = 13, Shift = 16, Control = 17, Alt = 18, Pause = 19, CapsLock = 20, Escape = 27, Space = 32,
    PageUp = 33, PageDown = 34, End = 35, Home = 36, Left = 37, Up = 38, Right = 39, Down = 40, PrintScreen = 44, Insert = 45, Delete = 46,
    D0 = 48, D1, D2, D3, D4, D5, D6, D7, D8, D9,
    A = 65, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
    LeftMeta = 91, RightMeta = 92, Menu = 93,
    NumPad0 = 96, NumPad1, NumPad2, NumPad3, NumPad4, NumPad5, NumPad6, NumPad7, NumPad8, NumPad9,
    Multiply = 106, Add = 107, Separator = 108, Subtract = 109, Decimal = 110, Divide = 111,
    F1 = 112, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15, F16, F17, F18, F19, F20, F21, F22, F23, F24,
    NumLock = 144, ScrollLock = 145,
    Semicolon = 186, Equals = 187, Comma = 188, Minus = 189, Period = 190, Slash = 191, Backtick = 192,
    LeftBracket = 219, Backslash = 220, RightBracket = 221, Quote = 222,
}

public struct PlatformEvent
{
    public EventKind Kind;
    public Modifiers Modifiers;
    public long Window;
    public long Id;
    public int A, B, C, D;
    public long Time;              // milliseconds

    public Key Key => (Key)A;
    public MouseButton Button => (MouseButton)C;

    public string ToString() => Kind + " window=" + Window + " a=" + A + " b=" + B + " c=" + C + " d=" + D;
}

public struct PlatformInfo
{
    public int Kind;              // 0 null (no screen), 1 Windows, 2 Linux, 3 macOS
    public int VersionMajor, VersionMinor, VersionBuild;
    public int DoubleClickMs;
    public int CaretBlinkMs;      // 0: no blinking
    public int ScrollLines;       // lines for a notch of the wheel
    public bool Dark;
    public int Accent;            // 0xAARRGGBB
    public int ScrollBarWidth;
    public int DragDistance;

    public bool IsNull => Kind == 0;
}

public struct ScreenInfo
{
    public int X, Y, Width, Height;       // the work area
    public int ScalePercent;
    public bool Primary;
}

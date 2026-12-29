# System.Forms: the window library (plan)

Two libraries written in April: `System.Drawing.apl` (drawing, images, fonts: no window needed) and `System.Forms.apl` (windows and controls, over Drawing),
for Windows, Linux and (later) macOS, with **no difference that the program can see**. Each one carries its own native part inside (section 3). The IDE is the first program on it (phase 1: colors of the keywords and lexical completion for every language). 2026-12-19.

Decisions (owner): own IDE, built on System.Forms; the libraries hide the differences of the systems; completion of the first phase is lexical, for all the
languages including the embedded ones (from their pattern text); *native shell, drawn content* (section 1); Windows first, **no macOS now, but the code is made
for many systems**; the native code is a resource of the apl that owns it, and one apl can carry the native code of **several platforms**; .NET names in Drawing.

## 1. The shape: native shell, drawn content

| Native (the system does it, we call it) | Drawn (April draws it, the same code everywhere) |
|---|---|
| the window, its frame, title bar, close/min/max, dark title | all the controls: Label, Button, TextBox, ListBox, TreeView, Tab, ScrollBar, Splitter, ComboBox, StatusBar, ToolTip |
| the menu bar and context menus (macOS: the bar at the top of the screen) | the editor of the IDE |
| file dialogs, folder dialog, message box, color/font dialog (later) | popups (completion list), drag of splitters and bars |
| clipboard, cursor shapes, IME (composition, candidate window), drag and drop of files | the layout, focus, keyboard routing, shortcuts |
| the event loop, timers, the DPI of the screen, the dark/light mode, the accent color | the theme (colors, metrics, fonts) of each system, tracking the OS theme |

Why not all native: the FFI has no callbacks and no structs by value (docs/ffi.md); three object models (Win32 messages, GTK signals, Cocoa
runtime); a control of each system for each of ~12 widgets is ~36 adapters with different behaviour, and the editor has to be drawn anyway.
Why not all drawn: the menu bar, dialogs, IME and clipboard are exactly what users feel to be wrong when they are not the system's.
So only what has *no look of its own* or *cannot be imitated* is native; everything with a look is drawn with the theme of the system.

## 2. How the differences are hidden: the rules

1. **One interface to the system, in C++: `include/os_window.h` (windows, events, menus, dialogs, clipboard) and `include/os_drawing.h` (fonts, glyphs)** (the rule of docs/os-layer.md: no `#ifdef` outside `os/<APRIL_OS>/`). April code never
   sees a handle, a message, an `HWND`, an X atom. The interface is a *small* set of C functions on opaque ids (section 3); the backend of a system
   implements them in `os/<APRIL_OS>/window.cpp` (+ `window_<x>.cpp` for the parts: menus, dialogs, fonts, IME).
2. **Polled events, no callbacks.** The backend turns what the system sends (messages, X events, `NSEvent`) into one normalized `event_t` queue.
   The April loop pulls from it. So there is no FFI callback, and no reentry from the system into the interpreter.
3. **The API has no system names; it has meanings.** The differences below are solved *in the backend or in the library*, never by the program:

| Difference | How it is hidden |
|---|---|
| Ctrl on Windows/Linux, Cmd on macOS for the shortcuts | `Keys.Shortcut` (a modifier that means "the command key of this system") and `KeyBinding("Shortcut+S")`; raw `Ctrl/Alt/Shift/Meta` are for the ones that need them |
| key codes (scan codes, virtual keys, keysyms, `keyCode`) | `Key` enum (a, b, F1, Enter, ...), mapped by the backend by the *position* of the key (layout independent) and the *character* typed is in the separate `Text` event |
| typed text, dead keys, IME composition | the `Text` event has the final code points; `Composition` events (string + caret + the clauses) for the IME; the editor draws the composition |
| DPI, scale 100/125/150/200 %, per monitor | all sizes are device independent units; `Window.Scale` changes with the monitor, the canvas multiplies, fonts are opened at the scaled size |
| coordinates: origin top-left or bottom-left (Cocoa), client area vs frame | always top-left, the client area; the backend converts |
| mouse wheel: lines on Windows, pixels and "natural" on macOS, smooth, horizontal | the event has `DeltaX/DeltaY` in pixels and a `Precise` flag; the lines are converted with the system setting |
| mouse buttons, double click time and distance, drag threshold | the backend reports the system values (`Platform.DoubleClickTime`, ...); the library makes the click counts |
| menu: window bar vs global bar, accelerator text, the items that macOS puts in the app menu (About, Preferences, Quit) | `MenuBar` is a model (items, shortcuts, enabled, checked, roles `About/Preferences/Quit`); the backend builds the native menu from it; on Linux it is drawn by the library inside the window |
| dialogs: modal or sheet, filters, multi select | `FileDialog` / `FolderDialog` / `MessageBox` return the result (`Task`/awaitable and a blocking form); the backend picks the system dialog (Windows IFileDialog, GTK portal / GtkFileChooser, NSOpenPanel) |
| clipboard formats (CF_UNICODETEXT, UTF8_STRING + selections, pasteboard types) | `Clipboard.Text`, `Clipboard.Files`; "primary selection" of X11 as `Clipboard.Selection` (null elsewhere) |
| fonts: names, fallback, hinting, the default UI font | `Font` (family list with fallbacks, size, weight, style); `Theme.UiFont`/`Theme.CodeFont` are the system's; `System.Drawing` renders the glyph masks through `os_drawing.h` and caches them |
| the thread of the UI (macOS: the main thread only) | the loop runs on the thread that called `Application.Run` and *that must be the main thread* (checked); other threads use `Application.Invoke` |
| paths, line endings, file name case | System.IO already hides them; the dialogs return April paths |
| dark mode, accent color, reduced motion, high contrast | `Theme.Current` follows the system and fires `Changed`; the drawn controls repaint |
| window features that not everywhere exist (tool windows, always on top, transparency, icons in the task bar) | `Platform.Capabilities` flags; a property that is not supported does nothing and `Capabilities.X` says so; none throws |
| display server (X11, Wayland) | one Linux backend over X11 (XWayland runs it on Wayland); a native Wayland backend later, behind the same header |

4. **The contract is tested once.** `forms_backend_conformance` is a program (April) that runs the same checks on any backend (open, resize, events
   in order, text and IME events, clipboard round trip, menu model, scale). The null backend passes it in CI; the real ones are run by hand/on a
   machine with a display (Xvfb for Linux). A new system is "done" when the conformance passes.

## 3. The native part is a resource of the apl

Each of the two libraries has a native library of its own, `april_forms` and `april_drawing` (C ABI, plain `extern "C"`, nothing of april inside: they
use only the headers of `os/`). It is **inside the apl**, as resources; it is not a file in `bin/`.

### How it is bound

- **In the project** (`core_lib/System.Forms/System.Forms.project`): `<resource><path>native/*/*</path></resource>`. By the rule of docs/resources.md the name of
  a resource is the project name and the path with dots: `native/windows-x64/april_forms.dll` is `System.Forms.native.windows-x64.april_forms.dll`.
  **One apl carries the files of as many platforms as are in `native/`**: `windows-x64`, `windows-arm64`, `linux-x64`, `linux-arm64`, `macos-x64`, `macos-arm64`
  (the names of the runtime identifier of `os::`). The managed code is the same for all of them (xils), so the same apl runs on every platform that it has a file for.
- **In the program**: `[DllImport("april_forms")] static extern ...`. The library is looked for first in the resources of the assembly that declares the
  method, with the name `<Assembly>.native.<this platform>.<file name of the system>`; then, as today, in the files (`APRIL_LIB_PATH`, the directory of the program, ...).
  So a stray `april_forms.dll` in the `PATH` is never loaded in place of the one of the apl.
- **The load**: the bytes are written once to `<cache>/native/<sha256 of the bytes>/<file>` (to a temporary file, then renamed: two processes at the same time are safe;
  the same content is the same path, so versions do not meet; a file that is there with the same size and hash is used as it is) and loaded with `os::library_open`.
  The cache is `APRIL_CACHE` or the cache folder of the user (`%LOCALAPPDATA%\april`, `~/.cache/april`), made private to the user. Never unloaded (as the other
  DllImport libraries).
- **No platform file** (`System.Forms has no native part for linux-arm64`): a `DllNotFoundException` that says what the apl has and what is needed.
- **Version**: each library exports `<lib>_abi_version()`, and the managed side compares it at the first call, so an old file of the cache or of a stray
  DLL cannot meet new code.
- **JIT and the native executables**: the same resolution in `modules/rtlib/native_call.cpp` and in `april_native_dllimport` (`native_rt.cpp`; the resources of the
  executable are constants of the module, registered at the start). This is the only change of the runtime, and it makes the way general: any apl can carry native code
  (the OpenBLAS wrapper of System.ScientificComputing can use it later).
- **Not done by loading from memory**: Windows has no supported way to load a DLL from memory, and a hand written loader is fragile and is flagged by the antivirus;
  Linux (`memfd_create`) could, but one way for all the systems is a file.

### How it is built

1. CMake builds `april_forms` and `april_drawing` for the platform of the machine (targets `april_forms`, `april_drawing`; the sources are `modules/forms_native/`,
   `modules/drawing_native/` and the `os/<APRIL_OS>/window*.cpp`, `drawing*.cpp`), and copies them to `core_lib/System.Forms/native/<platform>/` and
   `core_lib/System.Drawing/native/<platform>/` (the folders are not in git).
2. `april build core_lib/System.Drawing/System.Drawing.project` and then `System.Forms.project` pack all the files that are in `native/*/`.
3. **A multi-platform apl** is made by putting the files of the other platforms in the same folders before step 2: each platform's build (a machine, or the CI of that
   platform) gives its `native/<platform>/` folder, `tools/package.py --native-from <dir>...` merges them and builds the apls once. On a developer machine
   the apl has only the file of the machine, which is enough to run there. A platform that cannot be built here (Linux, macOS) is built where it can be.

### The two exported C ABIs

Plain C: numbers, `Ptr`, UTF-16 strings, no callbacks, no structs by value (what DllImport has today, docs/ffi.md). A record that is returned (an event, the
metrics of a font) is a **struct in native memory that the caller gives** (`Ptr`, a fixed size, the layout is in the header and in a `Layout` class of the library
with `Ptr<T>` reads), and the calls are coarse (one event, one rectangle, one glyph run) so that the cost of a libffi call is not seen.

## 4. The platform interfaces

Ids are `int64_t` (0 = none). Strings are UTF-16. The functions are called on the UI thread, except `forms_wake`.

**`include/os_window.h`** (`april_forms`; backends: `os/windows/window*.cpp`, later `os/linux/window*.cpp` (X11), `os/macos/window*.mm`; and the null backend in the
library itself, chosen by `APRIL_FORMS_BACKEND=null`, through a table of the functions of the backend):

```
// loop
bool  forms_init(app_info_t *);                       // name, id; false when there is no display
void  forms_shutdown();
int   forms_next_event(int timeout_ms, event_t *);    // 0: none, 1: event (written in the memory of the caller); blocks for the timeout (-1: forever)
void  forms_wake();                                   // any thread: posts the event "wake"
int   forms_timer(int ms, bool repeat);               // "timer" events;  forms_timer_cancel

// windows
window_t forms_window_create(window_options_t *);      // title, w, h, kind (normal/dialog/tool), parent, resizable, min/max size, state
void  forms_window_destroy(window_t);
void  forms_window_set(window_t, window_prop_t, ...);  // title, bounds, state, visible, topmost, icon, cursor, min/max size, dark title bar
void  forms_window_bounds(window_t, rect_t *);   float forms_window_scale(window_t);
void  forms_window_present(window_t, const void * pixels, int w, int h, int stride, rect_t dirty);   // BGRA premultiplied
void  forms_window_invalidate(window_t);               // "paint" event
void  forms_window_ime_rect(window_t, rect_t caret);   // where the candidate window goes
void  forms_window_capture_mouse(window_t, bool);

// the system
void  forms_platform_info(platform_info_t *);          // kind, version, double click time, caret blink, scroll lines, dark, accent, fonts, capabilities, scroll bar width
text  forms_clipboard_get(format_t);  void forms_clipboard_set(...);
menu_t forms_menu_create(const menu_model_t *);  void forms_window_set_menu(window_t, menu_t);   // activation = a "menu" event with the item id
void  forms_menu_popup(window_t, const menu_model_t *, point_t);                                 // context menu
int   forms_dialog_file(...);  int forms_dialog_folder(...);  int forms_dialog_message(...);     // modal, return the result
```

`event_t`: `kind` (close, resize, move, focus, scale, key_down/up (+repeat), text, composition, mouse_move/down/up/wheel/enter/leave, paint, menu, timer, wake, theme,
drop_files), `window`, the fields of the kind. No pointers into the system.

**`include/os_drawing.h`** (`april_drawing`; backends: `os/windows/drawing*.cpp` (DirectWrite, GDI as the fallback), `os/linux/drawing*.cpp` (FreeType and fontconfig through
`os_library`, optional), the built-in bitmap font (every build, for the tests)):

```
font_t drawing_font_open(const font_desc_t *, float px);   void drawing_font_close(font_t);
void   drawing_font_metrics(font_t, font_metrics_t *);     // ascent, descent, line gap, advance of the space
bool   drawing_glyph(font_t, uint32_t code_point, glyph_t *);   // the mask (8 bit coverage) into the memory of the caller, the advance, the bearings; false: no glyph
uint32_t drawing_font_fallback(font_t, uint32_t code_point);    // a font of the system that has the code point
int    drawing_font_families(...);                              // the list of the installed families
// the loops of pixels (portable C++, with the SIMD of the platform where it is worth it):
void   drawing_fill(...);  drawing_blit(...);  drawing_blend_glyphs(...);  drawing_scale(...);  drawing_gradient(...);
```

The loops are in one place for both libraries: `april_forms` does no drawing; it takes the pixels that `System.Drawing` made.

## 5. The libraries

**System.Drawing.apl** (`core_lib/System.Drawing`; namespace `System.Drawing` and `System.Drawing.Imaging`, `System.Drawing.Text`; the names of .NET, the members are those of
.NET where there is one, and fewer):
`Color`, `Point`/`PointF`, `Size`/`SizeF`, `Rectangle`/`RectangleF`, `Bitmap`/`Image` (pixel formats `Bgra32`, `Rgba32`, `Gray8`; `Lock`/`Span` access), `Graphics` (clip,
transform, `FillRectangle`, `DrawRectangle`, `DrawLine`, `DrawImage`, `DrawString` / `DrawText(TextLayout)`, rounded rectangles, gradients, anti-aliased paths later),
`Pen`, `SolidBrush`, `LinearGradientBrush`, `Font`/`FontFamily`, `TextLayout` (lines, wrapping, runs, measure, hit test, caret positions, fallback fonts), `ImageCodec`
(PNG and BMP encode/decode first; the Deflate of April is used; JPEG decode later), `GlyphCache`. Works without a window: pictures, charts of System.ScientificComputing,
the tests (on a bitmap, with the built-in font). No dependency on Forms.

**System.Forms.apl** (`core_lib/System.Forms`; depends on System.Drawing):
```
System.Forms.Platform   Platform (info, capabilities), Clipboard, Dialogs (File/Folder/Message), Screen        <- facade over os_window.h
System.Forms.Input      Key, Keys, MouseButton, KeyEvent, TextEvent, MouseEvent, WheelEvent, CompositionEvent, KeyBinding, Shortcut
System.Forms            Application, Window, Control, Panel, Label, Button, CheckBox, RadioButton, TextBox, ListBox, ComboBox, TreeView, TabControl,
                        ScrollBar, ScrollView, Splitter, StatusBar, ToolStrip, MenuBar/Menu/MenuItem, ToolTip, Popup, Timer
System.Forms.Layout     Dock, Anchor, StackPanel, Grid, WrapPanel; Measure/Arrange
System.Forms.Themes     Theme (colors, metrics, fonts, per control state), the themes of Windows, GNOME, macOS and the dark ones; the system picks the default
System.Forms.Text       TextBuffer (gap buffer + line index), TextView (selection, caret, scroll), Undo; used by TextBox and by the editor of the IDE
```
Tests: `test/unittest/core_lib/System.Drawing/` (a bitmap, compared by hash) and `test/unittest/core_lib/System.Forms/` (the null backend).

### What a program looks like (no system in it)

```csharp
using System.Forms;

class Main
{
    [EntryPoint] static void Run()
    {
        var w = new Window("April", 800, 600);
        var edit = new TextBox { Dock = Dock.Fill, Multiline = true };
        w.Menu = new MenuBar(
            new Menu("&File", new MenuItem("&Open...", "Shortcut+O", () => edit.Text = File.ReadAllText(Dialogs.OpenFile()))),
            new Menu("&Help", new MenuItem("About", role: MenuRole.About)));
        w.Controls.Add(edit);
        Application.Run(w);
    }
}
```

## 6. Drawing and the loop

- `Window` owns a back buffer (`Bitmap`, device pixels). The loop: `forms_next_event` → route → timers/invoked actions → layout if dirty → paint the dirty rects
  (`Control.OnPaint(Graphics)`, clipped, only the controls that intersect) → `forms_window_present(dirty)`.
- Text: `TextLayout` by code points with the advance of the font and the fallback fonts of the system. Ligatures, shaping of complex scripts (Arabic, Indic) and bidi
  are **not** in v1 (combining marks are placed at the advance 0). Documented as a limit.
- Repaint budget: only the dirty region; an idle window uses no CPU (the loop blocks in `forms_next_event`; the caret blink and animations are timers).

## 7. Controls, input, layout, themes

- `Control`: bounds, parent/children, `Visible/Enabled`, `Dock/Anchor/Margin/Padding/MinSize`, `Focusable/TabStop/TabIndex`, `Cursor`, `ToolTip`, state flags (hover, pressed,
  focused, disabled), `Invalidate`, virtuals `OnPaint/OnMouse*/OnKey*/OnText/OnFocus/OnLayout/OnThemeChanged`, events as April events.
- Routing: mouse to the control under the pointer (or the one that captured it), keys to the focused control then up the parents; shortcuts: focused control → parents →
  window → menu. Tab order.
- Layout: `Measure(available)` / `Arrange(rect)`; `Dock`, `Anchor`, `StackPanel`, `Grid` (fixed/auto/star), `WrapPanel`. Device independent units.
- `Popup` is a top layer **inside the window** in v1. `Window.ShowDialog()` runs a nested loop; `Dialogs.*` are the native ones.
- Accessibility: not in v1; the tree of controls is kept so that UIA/AT-SPI/NSAccessibility can be added by the backend.
- `Theme` is data + a painter per control kind; the default is chosen by `Platform.Info.Kind` and follows the dark/light mode of the system; the painters use the metrics of
  the system (scroll bar width, font size, caret width). Honest limit: close to the native look, not pixel equal.

## 8. The phases (each ends with tests that pass on the null backend / a bitmap, and a run on Windows)

| Phase | What | Exit |
|---|---|---|
| **R0** | the runtime: DllImport resolves a library from the resources of the declaring assembly (extract to the cache, hash, ABI check), in the interpreter, the JIT and the native executables; a test apl with a tiny native library as a resource, built for the platform of the machine | `test_native_resource.py`: a program calls a function of a library that is only inside its apl; a second platform's file in the same apl is ignored |
| **D0** | `april_drawing` (the fill/blit/blend loops, the built-in font, Windows fonts), `System.Drawing.apl`: Color, Point/Size/Rectangle, Bitmap, Graphics (rectangles, lines, text), PNG/BMP | a program draws and writes a PNG; the tests compare hashes |
| **F0** | `os_window.h`, null backend, Windows backend (window, events, present, clipboard, cursor, timers, scale), `Platform`; the conformance suite v1 | a program opens a window, draws a Bitmap, reads keys and mouse; the suite on null + Windows |
| **F1** | `Application`/`Window`/`Control`, layout, `Label`, `Button`, `Panel`, `TextBox`, `TextBuffer`, the Windows theme, IME composition | a form with these works; hashes of the null bitmap |
| **F2** | `ScrollBar`, `ScrollView`, `ListBox`, `Popup`, `Splitter`, `StatusBar`, `TabControl`, `TreeView`, `ComboBox`, `CheckBox`, `ToolTip`; the native menu bar, the dialogs | enough for the IDE shell |
| **IDE-1** | `CodeEditor` (on `System.Forms.Text`), the tokenizer API, colors, lexical completion from the pattern text (all the languages, the embedded ones too), files/tabs/tree | the first IDE |
| later | Linux (X11 for the window, FreeType for the fonts: written to the same headers, untested here), the GNOME theme and the drawn menu bar; macOS (`.mm`), Aqua; a multi-platform apl is made by `tools/package.py --native-from` | the same programs on those systems |

The code is made for several systems from the first line (`os_window.h`, `os_drawing.h` and the table of the backends, no system name in the libraries); only the Windows files
are written now.

## 9. Risks and what is not decided

- **Cost of a DllImport call** (libffi): the calls are coarse; the loops are native. If the editor needs more, a batch call (a list of drawing commands in a native buffer) is the next step.
- **The cache of the native files**: a read-only home, or a cache that the antivirus blocks, makes the library not loadable: the message tells the folder, and `APRIL_CACHE` can move it.
- **Fonts**: glyph masks differ by system; tests use the built-in bitmap font (`APRIL_DRAWING_FONT=builtin`).
- **Linux and macOS cannot be run here**: written to the same headers and the same conformance, marked untested like `os/linux` today.
- **IME and complex scripts** are the longest tail: v1 has composition for the editor and TextBox, no shaping/bidi.
- **Wayland**: through XWayland in v1; a native backend later.
- **Not decided**: the JPEG decoder, an animation system, whether `Popup` can leave the window.

## As built: D0 (System.Drawing)

- The native part is `include/os_drawing.h` (C ABI, version `APRIL_DRAWING_ABI_VERSION`), made of `modules/drawing_native/*.cpp` (pixels, builtin font, glyph cache) and
  `os/<APRIL_OS>/drawing/*.cpp` (the font backend: GDI on Windows, a stub with the builtin font on Linux). The backends are in a **subdirectory** because
  `april_add_module(os ...)` compiles only the files of `os/<APRIL_OS>/` itself. CMake target `april_drawing` (function `april_add_native_part`) puts the library into
  `core_lib/System.Drawing/native/<rid>/`; the project embeds that directory as a resource, so build the native part first, then the apl.
- The text is drawn by **runs**, not by glyphs: `drawing_draw_text` / `drawing_measure` take code points, the glyph masks are cached in the native part (one
  call for a line of text, not one call for each glyph). The strides are in pixels. Pixels are premultiplied BGRA (0xAARRGGBB).
- Managed side (`core_lib/System.Drawing`, namespace `System.Drawing`, `Imaging`): `Color`, `Point/Size/Rectangle(+F)`, `Bitmap` (native memory), `Graphics` (translate,
  clip stack, shapes, lines, gradients, images, text), `Pen`, `SolidBrush`, `LinearGradientBrush`, `Font` (`Font.Builtin(px)` is the same on all systems), `Png`
  (reads 8/16 bit gray/RGB/palette/alpha, all filters; writes RGBA), `Bmp` (24/32 bit). Tests: `test/unittest/test_drawing.py` (programs in `core_lib/System.Drawing/`,
  interpreter and native executable). Not there yet: `TextLayout` (wrapping, hit test, caret) and the Linux font backend; they come with F1.
- Language notes found on the way: a file's `namespace X;` is relative to the assembly name; `UInt32` arithmetic widens to `Int64` (cast back); `from` is a keyword.

## As built: F0 (the platform layer of System.Forms)

- `include/os_window.h` (C ABI, version `APRIL_FORMS_ABI_VERSION`): the queue of the events (`forms_next_event`, `forms_wake`, `forms_test_post_event`), timers, windows (create,
  title, state, position, client size, min size, bounds, scale, cursor, focus, mouse capture, IME rect, invalidate, `present` of a rectangle of a bitmap), clipboard text
  (lines are `\n` for the library), `forms_platform_info`, `forms_screen`. Events are a fixed 48-byte struct read with `Marshal`. Menus and dialogs are not in F0.
- Code: `modules/forms_native/forms.cpp` (exports, queue; no STL), `null_backend.cpp` (windows are records; `forms_init(app, "null")`, used by the tests and as the fallback),
  `os/windows/forms/window.cpp` (Win32: per-monitor DPI v2, wndproc -> events, thread timers, `StretchDIBits` present, clipboard CF_UNICODETEXT, IME candidate position),
  `os/linux/forms/window.cpp` (no backend yet: null is used). CMake target `april_forms` -> `core_lib/System.Forms/native/<rid>/`.
- Managed (`core_lib/System.Forms`, namespace `System.Forms.Platform`): `Host` (Initialize/NextEvent/Wake/PostEvent/timers/clipboard/Info/Screens), `NativeWindow`,
  `PlatformEvent`, `EventKind`, `Key`, `Modifiers`, `MouseButton`, `CursorKind`, `WindowState`, `WindowFlags`. (The class is `Host`, not `Platform`: a type with the name of its
  namespace is ambiguous.) Build: `april build core_lib/System.Forms/Forms.solution -o <dir>` makes System.Drawing.apl and System.Forms.apl together.
- Tests: `test/unittest/test_forms.py` (`platform_null.cs` on the null backend, `platform_system.cs` on the system backend with a window that is never shown), interpreter and
  native executable.
- Known limits: while Windows runs its own loop (dragging or sizing the frame) no events come (the program does not repaint until it ends); an IME composition is not
  shown inline yet (the committed text arrives as Text events); `forms_next_event` blocks with the runtime lock held in JIT/native programs (only the interpreter lets go),
  so other April threads wait while the UI thread waits (use short timeouts or fix with the F1 loop); no menus, dialogs, drop of files yet.

## As built: F1 (controls)

- Files (`core_lib/System.Forms`, root namespace `System.Forms`): `Control.cs` (tree, bounds, Dock/Margin/Padding, text/font/colors, painting, input hooks, focus flags), `Window.cs`
  (top level window: back buffer, dirty rectangle + layout flag, mouse routing with hover/capture, focus, Tab, default/cancel button, `Flush`), `Application.cs`
  (`Initialize/Run/Step/RunUntilIdle/Exit/Invoke/StartTimer`, `Timer`), `Theme.cs` (light/dark colors, metrics, fonts; `Theme.UseBuiltinFont` for the tests), `Layout.cs`
  (`Dock`, `Thickness`, `Orientation`, `TextAlign`), `Input.cs` (`MouseEvent`, `KeyEvent`), `Panel.cs` (`Panel`, `StackPanel`), `Label.cs`, `Button.cs`, `TextBox.cs`,
  `Text/TextBuffer.cs` (gap buffer + line index + undo with merge of typing).
- Units are **device pixels**; `Theme.Px(n)` scales metrics and `Window(title, w, h)` takes sizes at 96 dpi and multiplies them by the scale. The `Scale` event rebuilds the theme.
- One loop step (`Application.Step`): paint what is dirty, wait, handle a batch of events, run `Invoke`d actions, paint. A window paints only the union of its dirty rectangles; a
  `Paint` event of the system only shows the back buffer again.
- Layout: `Dock` in the order of adding (Fill last), `StackPanel`, free bounds. No Anchor/Grid/WrapPanel yet (F2). `GetPreferredSize()` is what a docked control asks for.
- `TextBox`: one or many lines, caret and selection by keys (arrows, ctrl+arrows words, Home/End, PageUp/Down, shift extends) and mouse (drag, double click word), clipboard, undo/redo
  (ctrl+Z/Y), tabs as stops, caret blink, scrolling (no scroll bars yet), IME composition drawn at the caret. The native window sends `Composition` events (text through
  `Host.GetCompositionText()`); the committed text comes as `Text` events. The IME path is written but **not tested** (no input method here).
- Tests: `test/unittest/core_lib/System.Forms/`: `textbuffer.cs`, `controls.cs` (the null backend, built-in font, hash of the pixels), plus the F0 ones.
- Fixed on the way: `StretchDIBits` with a source offset of a top-down picture showed the wrong rows for partial presents; now the rectangle is a picture that starts at its first pixel.
- Not done (still F2): `Anchor`, `Grid`, text wrapping (`TextLayout`), scroll bars in `TextBox`, context menus, the Linux backend of the menu and the dialogs.

### As built: F2 (controls)

- `ScrollBar` (Range/Page/Value, thumb drag, page click, wheel), `ScrollView` (a `Content` panel moved by two bars; `ContentSize`), `Rows.cs`: `RowsControl` (rows of one
  height, a bar, `DrawRow`, `EnsureVisible`) is the base of `ListBox` (items, `SelectedIndex`, `ItemActivated`, `HotTrack`) and `TreeView` (`TreeNode` tree, arrows by keys and mouse).
- `Popup` is drawn over everything **inside** the window (`Window.AddPopup`, `OnPaintOverlay`, hit test first); a click outside, or Escape, closes the popups that have `AutoClose`
  and does nothing else. `ComboBox` (drop-down list = Popup + ListBox), the tool tips (`Control.ToolTipText`, `Window.ToolTipDelay`, a timer of the window) use it.
- `CheckBox`, `RadioButton` (the group is the parent), `SplitContainer` (two panels, draggable bar, min sizes), `StatusBar` (sections), `TabControl`/`TabPage`.
- Test: `core_lib/System.Forms/controls2.cs` (interpreter and native exe).
- Compiler quirk found: inside a constructor of a class that derives from `Control`, `Dock = Dock.Bottom;` threw a NullReferenceException at run time (the name `Dock` is the property
  and the enum); `System.Forms.Dock.Bottom` works.


### As built: menu bar and dialogs

- C ABI (`include/os_window.h`): `forms_window_set_menu(window, spec, length)` (spec = lines `depth \t id \t flags \t text`, `\t shortcut` inside the text), event `FORMS_EVENT_MENU` (a = the
  command id), `forms_dialog_message`, `forms_dialog_file` (open, save, folder, open multiple; filter `Name|*.a;*.b|Name|*.*`; the paths come separated by `\n`). Backend table
  has `window_set_menu`, `dialog_message`, `dialog_file`.
- Windows: `CreateMenu`/`SetMenu` (the client area keeps its size, `AdjustWindowRect` knows the menu), `WM_COMMAND`, `MessageBoxW`, `GetOpenFileNameW`/`GetSaveFileNameW`,
  `SHBrowseForFolderW`. The null backend answers the dialogs with `Host.SetTestDialogAnswer` and tells the last one (`Host.LastDialog`). The native parts cannot use libc++
  (no `std::string`).
- April: `MenuBar`/`MenuItem` (`Menu.cs`: text with `&`, `Enabled`, `Checked`, `CheckOnClick`, `SetShortcut(key, modifiers)`, `Click`), `Window.MenuBar` (sent to the system at the
  next `Flush` when something changed), the shortcuts run when the focused control did not use the key (a `TextBox` keeps Ctrl+C/V/A...). `MessageBox`, `OpenFileDialog`,
  `SaveFileDialog`, `FolderBrowserDialog` (`Dialogs.cs`). Test: `menus_dialogs.cs`. The real Windows menu was only checked for the size of the client area (no one looked at it).

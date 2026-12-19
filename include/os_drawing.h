#ifndef __OS_DRAWING_H__
#define __OS_DRAWING_H__

// The native part of System.Drawing (april_drawing): the loops of the pixels, the glyph cache, and the interface of the fonts of the platform.
// It is a plain library of C (no april code, no STL: it is a resource of System.Drawing.apl and is loaded by DllImport, see docs/forms-design.md).
// Implemented by modules/drawing_native/*.cpp, and for the fonts by os/<APRIL_OS>/drawing/*.cpp.
//
// The pixels are 32 bit, B G R A in memory (0xAARRGGBB as a number), premultiplied by the alpha. The rectangles that the functions take are already clipped to
// the bitmap by the caller (System.Drawing.Graphics), unless the function has a clip of its own.

#include <stdint.h>

#ifdef __cplusplus
#define X_DRAWING_EXTERN extern "C"
#else
#define X_DRAWING_EXTERN
#endif

#if defined(_WIN32)
#   ifdef APRIL_DRAWING_BUILD
#       define X_DRAWING_API X_DRAWING_EXTERN __declspec(dllexport)
#   else
#       define X_DRAWING_API X_DRAWING_EXTERN __declspec(dllimport)
#   endif
#else
#   define X_DRAWING_API X_DRAWING_EXTERN __attribute__((visibility("default")))
#endif

// The version of the interface: System.Drawing compares it at the first call.
#define APRIL_DRAWING_ABI_VERSION   1

X_DRAWING_API int32_t drawing_abi_version(void);

////////// ////////// ////////// ////////// //////////
// Pixels (all strides are in pixels, not bytes)

// Fills a rectangle with a color (premultiplied): the color is put when it is opaque, else it is blended over the pixels.
X_DRAWING_API void drawing_fill_rect(uint32_t * pixels, int32_t stride, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t color);

// Copies a rectangle of pixels (mode 0), or blends it over the destination (mode 1: source over) with an opacity 0..255.
X_DRAWING_API void drawing_blit(uint32_t * dst, int32_t dst_stride, const uint32_t * src, int32_t src_stride, int32_t width, int32_t height, int32_t mode,
                                int32_t opacity);

// Blends a color through a mask of coverage (8 bits for each pixel): the glyphs, the edges of the shapes.
X_DRAWING_API void drawing_blend_mask(uint32_t * dst, int32_t dst_stride, const uint8_t * mask, int32_t mask_stride, int32_t width, int32_t height,
                                      uint32_t color);

// A line of one pixel from (x0, y0) to (x1, y1) inside the clip rectangle; aa != 0: anti-aliased.
X_DRAWING_API void drawing_draw_line(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                     int32_t x0, int32_t y0, int32_t x1, int32_t y1, uint32_t color, int32_t aa);

// A rectangle with round corners (radius 0: a plain one) in float coordinates, anti-aliased, inside the clip. thickness <= 0: filled; else the outline of that thickness.
X_DRAWING_API void drawing_round_rect(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                      float x, float y, float width, float height, float radius, float thickness, uint32_t color);

// An ellipse inside the box, anti-aliased, inside the clip. thickness <= 0: filled.
X_DRAWING_API void drawing_ellipse(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                   float x, float y, float width, float height, float thickness, uint32_t color);

// A linear gradient from color0 to color1 (premultiplied), vertical (top to bottom) or horizontal.
X_DRAWING_API void drawing_fill_gradient(uint32_t * pixels, int32_t stride, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t color0,
                                         uint32_t color1, int32_t vertical);

// Scales a bitmap to another size: mode 0 nearest, 1 bilinear.
X_DRAWING_API void drawing_scale(uint32_t * dst, int32_t dst_width, int32_t dst_height, int32_t dst_stride, const uint32_t * src, int32_t src_width,
                                 int32_t src_height, int32_t src_stride, int32_t mode);

////////// ////////// ////////// ////////// //////////
// Fonts and text

// The metrics of a font in pixels.
struct drawing_font_metrics_t
{
    int32_t ascent;         // from the baseline up
    int32_t descent;        // from the baseline down
    int32_t line_gap;       // between the lines
    int32_t space_advance;
    int32_t em_height;      // the size that was asked
};

// Opens a font: the family (UTF-16, to the 0: "Segoe UI", "Consolas"; the families that are not found give the one of the system; "builtin" is the font of the library), the
// size in pixels, the weight (400 normal, 700 bold), a flag of italic. Returns an id (never 0).
X_DRAWING_API int64_t drawing_font_open(const uint16_t * family, int32_t pixels, int32_t weight, int32_t italic);
X_DRAWING_API void drawing_font_close(int64_t font);
X_DRAWING_API void drawing_font_metrics(int64_t font, drawing_font_metrics_t * out);

// The advance of a character in pixels.
X_DRAWING_API int32_t drawing_glyph_advance(int64_t font, uint32_t code_point);

// Measures a run of characters (code points): the width in pixels.
X_DRAWING_API int32_t drawing_measure(int64_t font, const uint32_t * code_points, int32_t count);

// Draws a run of characters with the origin of the baseline at (x, y), inside the clip; returns the width. The color is premultiplied.
X_DRAWING_API int32_t drawing_draw_text(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                        int64_t font, const uint32_t * code_points, int32_t count, int32_t x, int32_t y, uint32_t color);

// The names of the installed families: UTF-16 texts separated by a 0, ended by two 0 (into the buffer of `capacity` characters); returns the count of families.
X_DRAWING_API int32_t drawing_font_families(uint16_t * buffer, int32_t capacity);

////////// ////////// ////////// ////////// //////////
// The font backend of the platform (os/<APRIL_OS>/drawing/): what drawing_font_* uses. Not exported.

struct os_glyph_t
{
    int32_t width, height;      // the mask
    int32_t left, top;          // the origin of the mask from the origin of the glyph (top: up from the baseline)
    int32_t advance;
    uint8_t * mask;             // width * height bytes of coverage; allocated with malloc, the caller frees it (null: no pixels, a space)
};

void * os_font_open(const uint16_t * family, int32_t pixels, int32_t weight, int32_t italic);
void   os_font_close(void * font);
void   os_font_metrics(void * font, drawing_font_metrics_t * out);
bool   os_font_glyph(void * font, uint32_t code_point, os_glyph_t * out);    // false: the font has no glyph for it
int32_t os_font_families(uint16_t * buffer, int32_t capacity);

#endif // __OS_DRAWING_H__

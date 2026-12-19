// Fonts and text of april_drawing: the glyph cache and the runs of text. The glyphs come from the font backend of the platform (os/<APRIL_OS>/drawing/),
// or from the built-in font (a 5x7 bitmap font that is the same on all the platforms: the tests use it).

#include <os_drawing.h>
#include <stdlib.h>
#include <string.h>

namespace
{
    ////////// ////////// ////////// ////////// //////////
    // The built-in font: 5 columns of 7 rows (+1 row of descender), a column is a byte (bit 0 is the top row). The characters 32 .. 126.

    const uint8_t __builtin_columns[95][5] = {
        {0x00,0x00,0x00,0x00,0x00},{0x00,0x00,0x5F,0x00,0x00},{0x00,0x07,0x00,0x07,0x00},{0x14,0x7F,0x14,0x7F,0x14},
        {0x24,0x2A,0x7F,0x2A,0x12},{0x23,0x13,0x08,0x64,0x62},{0x36,0x49,0x56,0x20,0x50},{0x00,0x08,0x07,0x03,0x00},
        {0x00,0x1C,0x22,0x41,0x00},{0x00,0x41,0x22,0x1C,0x00},{0x2A,0x1C,0x7F,0x1C,0x2A},{0x08,0x08,0x3E,0x08,0x08},
        {0x00,0x80,0x70,0x30,0x00},{0x08,0x08,0x08,0x08,0x08},{0x00,0x00,0x60,0x60,0x00},{0x20,0x10,0x08,0x04,0x02},
        {0x3E,0x51,0x49,0x45,0x3E},{0x00,0x42,0x7F,0x40,0x00},{0x72,0x49,0x49,0x49,0x46},{0x21,0x41,0x49,0x4D,0x33},
        {0x18,0x14,0x12,0x7F,0x10},{0x27,0x45,0x45,0x45,0x39},{0x3C,0x4A,0x49,0x49,0x31},{0x41,0x21,0x11,0x09,0x07},
        {0x36,0x49,0x49,0x49,0x36},{0x46,0x49,0x49,0x29,0x1E},{0x00,0x00,0x14,0x00,0x00},{0x00,0x40,0x34,0x00,0x00},
        {0x00,0x08,0x14,0x22,0x41},{0x14,0x14,0x14,0x14,0x14},{0x00,0x41,0x22,0x14,0x08},{0x02,0x01,0x59,0x09,0x06},
        {0x3E,0x41,0x5D,0x59,0x4E},{0x7C,0x12,0x11,0x12,0x7C},{0x7F,0x49,0x49,0x49,0x36},{0x3E,0x41,0x41,0x41,0x22},
        {0x7F,0x41,0x41,0x41,0x3E},{0x7F,0x49,0x49,0x49,0x41},{0x7F,0x09,0x09,0x09,0x01},{0x3E,0x41,0x41,0x51,0x73},
        {0x7F,0x08,0x08,0x08,0x7F},{0x00,0x41,0x7F,0x41,0x00},{0x20,0x40,0x41,0x3F,0x01},{0x7F,0x08,0x14,0x22,0x41},
        {0x7F,0x40,0x40,0x40,0x40},{0x7F,0x02,0x1C,0x02,0x7F},{0x7F,0x04,0x08,0x10,0x7F},{0x3E,0x41,0x41,0x41,0x3E},
        {0x7F,0x09,0x09,0x09,0x06},{0x3E,0x41,0x51,0x21,0x5E},{0x7F,0x09,0x19,0x29,0x46},{0x26,0x49,0x49,0x49,0x32},
        {0x03,0x01,0x7F,0x01,0x03},{0x3F,0x40,0x40,0x40,0x3F},{0x1F,0x20,0x40,0x20,0x1F},{0x3F,0x40,0x38,0x40,0x3F},
        {0x63,0x14,0x08,0x14,0x63},{0x03,0x04,0x78,0x04,0x03},{0x61,0x59,0x49,0x4D,0x43},{0x00,0x7F,0x41,0x41,0x41},
        {0x02,0x04,0x08,0x10,0x20},{0x00,0x41,0x41,0x41,0x7F},{0x04,0x02,0x01,0x02,0x04},{0x40,0x40,0x40,0x40,0x40},
        {0x00,0x03,0x07,0x08,0x00},{0x20,0x54,0x54,0x78,0x40},{0x7F,0x28,0x44,0x44,0x38},{0x38,0x44,0x44,0x44,0x28},
        {0x38,0x44,0x44,0x28,0x7F},{0x38,0x54,0x54,0x54,0x18},{0x00,0x08,0x7E,0x09,0x02},{0x18,0xA4,0xA4,0x9C,0x78},
        {0x7F,0x08,0x04,0x04,0x78},{0x00,0x44,0x7D,0x40,0x00},{0x20,0x40,0x40,0x3D,0x00},{0x7F,0x10,0x28,0x44,0x00},
        {0x00,0x41,0x7F,0x40,0x00},{0x7C,0x04,0x78,0x04,0x78},{0x7C,0x08,0x04,0x04,0x78},{0x38,0x44,0x44,0x44,0x38},
        {0xFC,0x18,0x24,0x24,0x18},{0x18,0x24,0x24,0x18,0xFC},{0x7C,0x08,0x04,0x04,0x08},{0x48,0x54,0x54,0x54,0x24},
        {0x04,0x04,0x3F,0x44,0x24},{0x3C,0x40,0x40,0x20,0x7C},{0x1C,0x20,0x40,0x20,0x1C},{0x3C,0x40,0x30,0x40,0x3C},
        {0x44,0x28,0x10,0x28,0x44},{0x4C,0x90,0x90,0x90,0x7C},{0x44,0x64,0x54,0x4C,0x44},{0x00,0x08,0x36,0x41,0x00},
        {0x00,0x00,0x77,0x00,0x00},{0x00,0x41,0x36,0x08,0x00},{0x02,0x01,0x02,0x04,0x02}
    };

    ////////// ////////// ////////// ////////// //////////
    // The fonts.

    struct __entry_t
    {
        uint32_t    code_point;
        bool        used;
        bool        has_glyph;
        os_glyph_t  glyph;
    };

    struct __font_t
    {
        void *                      backend;        // null: the built-in font
        int32_t                     scale;          // of the built-in font
        drawing_font_metrics_t      metrics;
        __entry_t *                 table;          // open addressing
        uint32_t                    capacity;
        uint32_t                    count;
        volatile int32_t            lock;
    };

    inline void __lock(volatile int32_t * lock)
    {
        while (__sync_lock_test_and_set(lock, 1))
        { }
    }

    inline void __unlock(volatile int32_t * lock)
    {
        __sync_lock_release(lock);
    }

    // The mask of a character of the built-in font, scaled.
    bool __builtin_glyph(__font_t * font, uint32_t code_point, os_glyph_t * out)
    {
        int32_t s = font->scale;

        if (code_point < 32 || code_point > 126)
        {
            // A box for the characters that the font has not.
            out->width = 4 * s; out->height = 7 * s; out->left = s; out->top = 7 * s; out->advance = 6 * s;
            out->mask = (uint8_t *)malloc((size_t)(out->width * out->height));
            if (out->mask == nullptr)
                return false;

            for (int32_t y = 0; y < out->height; y++)
                for (int32_t x = 0; x < out->width; x++)
                    out->mask[y * out->width + x] = (y < s || y >= out->height - s || x < s || x >= out->width - s)? 255 : 0;

            return true;
        }

        const uint8_t * columns = __builtin_columns[code_point - 32];

        out->width = 5 * s; out->height = 8 * s; out->left = 0; out->top = 7 * s; out->advance = 6 * s;

        if (code_point == 32)
        {
            out->mask = nullptr;
            return true;
        }

        out->mask = (uint8_t *)calloc((size_t)(out->width * out->height), 1);
        if (out->mask == nullptr)
            return false;

        for (int32_t column = 0; column < 5; column++)
        {
            for (int32_t row = 0; row < 8; row++)
            {
                if ((columns[column] >> row) & 1)
                {
                    for (int32_t dy = 0; dy < s; dy++)
                        for (int32_t dx = 0; dx < s; dx++)
                            out->mask[(row * s + dy) * out->width + column * s + dx] = 255;
                }
            }
        }

        return true;
    }

    // The entry of a character: made when it is asked for (the font is locked by the caller).
    __entry_t * __entry_of(__font_t * font, uint32_t code_point)
    {
        if (font->table == nullptr || font->count * 2 >= font->capacity)
        {
            uint32_t capacity = font->capacity == 0? 256 : font->capacity * 2;
            __entry_t * table = (__entry_t *)calloc(capacity, sizeof(__entry_t));
            if (table == nullptr)
                return nullptr;

            for (uint32_t k = 0; k < font->capacity; k++)
            {
                if (!font->table[k].used)
                    continue;

                uint32_t slot = (font->table[k].code_point * 2654435761u) & (capacity - 1);
                while (table[slot].used)
                    slot = (slot + 1) & (capacity - 1);

                table[slot] = font->table[k];
            }

            free(font->table);
            font->table = table;
            font->capacity = capacity;
        }

        uint32_t slot = (code_point * 2654435761u) & (font->capacity - 1);
        while (font->table[slot].used)
        {
            if (font->table[slot].code_point == code_point)
                return &font->table[slot];

            slot = (slot + 1) & (font->capacity - 1);
        }

        __entry_t * entry = &font->table[slot];
        entry->used = true;
        entry->code_point = code_point;
        entry->has_glyph = font->backend == nullptr? __builtin_glyph(font, code_point, &entry->glyph) : os_font_glyph(font->backend, code_point, &entry->glyph);
        font->count++;

        return entry;
    }

    // The font of an id; the glyph of a character (the lock is taken and the result is valid until the unlock).
    inline __font_t * __font_of(int64_t id)
    {
        return (__font_t *)(intptr_t)id;
    }

    int32_t __advance_of(__font_t * font, uint32_t code_point)
    {
        __entry_t * entry = __entry_of(font, code_point);
        return entry != nullptr && entry->has_glyph? entry->glyph.advance : font->metrics.space_advance;
    }

    bool __same_family(const uint16_t * family, const char * name)
    {
        for (; *name != 0; name++, family++)
        {
            if (*family != (uint16_t)*name)
                return false;
        }

        return *family == 0;
    }
}

X_DRAWING_API int64_t drawing_font_open(const uint16_t * family, int32_t pixels, int32_t weight, int32_t italic)
{
    if (pixels < 1)
        pixels = 1;

    __font_t * font = (__font_t *)calloc(1, sizeof(__font_t));
    if (font == nullptr)
        return 0;

    if (family == nullptr || !__same_family(family, "builtin"))
        font->backend = os_font_open(family, pixels, weight, italic);

    if (font->backend != nullptr)
    {
        os_font_metrics(font->backend, &font->metrics);
    }
    else
    {
        // The built-in font: 9 pixels of the line at the scale 1.
        int32_t s = (pixels + 4) / 9;
        if (s < 1) s = 1;

        font->scale = s;
        font->metrics.ascent = 7 * s;
        font->metrics.descent = 1 * s;
        font->metrics.line_gap = 1 * s;
        font->metrics.space_advance = 6 * s;
        font->metrics.em_height = pixels;
    }

    return (int64_t)(intptr_t)font;
}

X_DRAWING_API void drawing_font_close(int64_t id)
{
    __font_t * font = __font_of(id);
    if (font == nullptr)
        return;

    for (uint32_t k = 0; k < font->capacity; k++)
    {
        if (font->table[k].used)
            free(font->table[k].glyph.mask);
    }

    free(font->table);

    if (font->backend != nullptr)
        os_font_close(font->backend);

    free(font);
}

X_DRAWING_API void drawing_font_metrics(int64_t id, drawing_font_metrics_t * out)
{
    __font_t * font = __font_of(id);
    if (font != nullptr && out != nullptr)
        *out = font->metrics;
}

X_DRAWING_API int32_t drawing_glyph_advance(int64_t id, uint32_t code_point)
{
    __font_t * font = __font_of(id);
    if (font == nullptr)
        return 0;

    __lock(&font->lock);
    int32_t advance = __advance_of(font, code_point);
    __unlock(&font->lock);

    return advance;
}

X_DRAWING_API int32_t drawing_measure(int64_t id, const uint32_t * code_points, int32_t count)
{
    __font_t * font = __font_of(id);
    if (font == nullptr)
        return 0;

    int32_t width = 0;

    __lock(&font->lock);
    for (int32_t k = 0; k < count; k++)
        width += __advance_of(font, code_points[k]);
    __unlock(&font->lock);

    return width;
}

X_DRAWING_API int32_t drawing_draw_text(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                        int64_t id, const uint32_t * code_points, int32_t count, int32_t x, int32_t y, uint32_t color)
{
    __font_t * font = __font_of(id);
    if (font == nullptr)
        return 0;

    int32_t pen = x;

    __lock(&font->lock);

    for (int32_t k = 0; k < count; k++)
    {
        __entry_t * entry = __entry_of(font, code_points[k]);
        if (entry == nullptr || !entry->has_glyph)
        {
            pen += font->metrics.space_advance;
            continue;
        }

        const os_glyph_t & glyph = entry->glyph;

        if (glyph.mask != nullptr && glyph.width > 0 && glyph.height > 0)
        {
            int32_t gx = pen + glyph.left, gy = y - glyph.top;

            // The part of the mask that is in the clip.
            int32_t x0 = gx > clip_x? gx : clip_x, y0 = gy > clip_y? gy : clip_y;
            int32_t x1 = gx + glyph.width < clip_x + clip_width? gx + glyph.width : clip_x + clip_width;
            int32_t y1 = gy + glyph.height < clip_y + clip_height? gy + glyph.height : clip_y + clip_height;

            if (x1 > x0 && y1 > y0)
            {
                drawing_blend_mask(pixels + (int64_t)y0 * stride + x0, stride, glyph.mask + (int64_t)(y0 - gy) * glyph.width + (x0 - gx), glyph.width,
                                   x1 - x0, y1 - y0, color);
            }
        }

        pen += glyph.advance;
    }

    __unlock(&font->lock);

    return pen - x;
}

X_DRAWING_API int32_t drawing_font_families(uint16_t * buffer, int32_t capacity)
{
    return os_font_families(buffer, capacity);
}

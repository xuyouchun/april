// The fonts of Windows for april_drawing: GDI (GetGlyphOutline gives an 8 bit mask of coverage of a glyph). DirectWrite can replace it later behind the same functions.

#include <os_drawing.h>

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <stdlib.h>
#include <string.h>

namespace
{
    struct __gdi_font_t
    {
        HDC     dc;
        HFONT   font;
        HGDIOBJ previous;

        // The fonts for the characters that the family does not have (Chinese, Japanese, Korean, symbols), made when they are needed.
        int32_t pixels, weight, italic;
        HFONT   fallback[4];
        bool    fallback_tried[4];
    };

    // The families that are tried, in order, for a character that the font does not have.
    const wchar_t * const __fallback_families[4] = { L"Microsoft YaHei UI", L"Yu Gothic UI", L"Malgun Gothic", L"Segoe UI Symbol" };

    bool __has_glyph(HDC dc, uint32_t code_point)
    {
        wchar_t c = (wchar_t)code_point;
        WORD index = 0xFFFF;
        return GetGlyphIndicesW(dc, &c, 1, &index, GGI_MARK_NONEXISTING_GLYPHS) != GDI_ERROR && index != 0xFFFF;
    }

    // The default family of the user interface when the family is not given.
    const wchar_t * __default_family()
    {
        return L"Segoe UI";
    }
}

void * os_font_open(const uint16_t * family, int32_t pixels, int32_t weight, int32_t italic)
{
    __gdi_font_t * font = (__gdi_font_t *)calloc(1, sizeof(__gdi_font_t));
    if (font == nullptr)
        return nullptr;

    font->dc = CreateCompatibleDC(nullptr);
    if (font->dc == nullptr)
    {
        free(font);
        return nullptr;
    }

    const wchar_t * name = family != nullptr && family[0] != 0? (const wchar_t *)family : __default_family();

    font->font = CreateFontW(-pixels, 0, 0, 0, weight <= 0? FW_NORMAL : weight, italic != 0, FALSE, FALSE, DEFAULT_CHARSET, OUT_TT_PRECIS,
                             CLIP_DEFAULT_PRECIS, ANTIALIASED_QUALITY, DEFAULT_PITCH | FF_DONTCARE, name);
    if (font->font == nullptr)
    {
        DeleteDC(font->dc);
        free(font);
        return nullptr;
    }

    font->previous = SelectObject(font->dc, font->font);
    font->pixels = pixels;
    font->weight = weight;
    font->italic = italic;
    return font;
}

void os_font_close(void * handle)
{
    __gdi_font_t * font = (__gdi_font_t *)handle;
    if (font == nullptr)
        return;

    SelectObject(font->dc, font->previous);
    DeleteObject(font->font);
    for (int k = 0; k < 4; k++)
    {
        if (font->fallback[k] != nullptr)
            DeleteObject(font->fallback[k]);
    }

    DeleteDC(font->dc);
    free(font);
}

void os_font_metrics(void * handle, drawing_font_metrics_t * out)
{
    __gdi_font_t * font = (__gdi_font_t *)handle;

    TEXTMETRICW tm;
    GetTextMetricsW(font->dc, &tm);

    out->ascent = tm.tmAscent;
    out->descent = tm.tmDescent;
    out->line_gap = tm.tmExternalLeading;
    out->em_height = tm.tmHeight - tm.tmInternalLeading;

    ABC abc;
    SIZE size;
    out->space_advance = GetCharABCWidthsW(font->dc, ' ', ' ', &abc)? (int32_t)(abc.abcA + abc.abcB + abc.abcC) :
                         GetTextExtentPoint32W(font->dc, L" ", 1, &size)? (int32_t)size.cx : tm.tmAveCharWidth;
}

bool os_font_glyph(void * handle, uint32_t code_point, os_glyph_t * out)
{
    __gdi_font_t * font = (__gdi_font_t *)handle;

    // The characters outside of the first plane are not drawn by this backend (they are the box of the missing glyph).
    if (code_point > 0xFFFF)
        code_point = 0xFFFD;

    static const MAT2 identity = { { 0, 1 }, { 0, 0 }, { 0, 0 }, { 0, 1 } };
    GLYPHMETRICS gm;

    // A character that the font does not have is drawn with the first of the fallback fonts that has it.
    HGDIOBJ restore = nullptr;
    struct __restore_t
    {
        HDC dc; HGDIOBJ saved;
        ~__restore_t() { if (saved != nullptr) SelectObject(dc, saved); }
    } guard = { font->dc, nullptr };

    if (code_point >= 0x80 && !__has_glyph(font->dc, code_point))
    {
        for (int k = 0; k < 4; k++)
        {
            if (!font->fallback_tried[k])
            {
                font->fallback_tried[k] = true;
                HFONT made = CreateFontW(-font->pixels, 0, 0, 0, font->weight <= 0? FW_NORMAL : font->weight, font->italic != 0, FALSE, FALSE, DEFAULT_CHARSET,
                                         OUT_TT_PRECIS, CLIP_DEFAULT_PRECIS, ANTIALIASED_QUALITY, DEFAULT_PITCH | FF_DONTCARE, __fallback_families[k]);
                if (made != nullptr)
                {
                    // CreateFont gives some font for a family that is not installed: it is kept only when the family is the one.
                    HGDIOBJ old = SelectObject(font->dc, made);
                    wchar_t face[LF_FACESIZE] = {};
                    GetTextFaceW(font->dc, LF_FACESIZE, face);
                    SelectObject(font->dc, old);

                    if (_wcsicmp(face, __fallback_families[k]) == 0)
                        font->fallback[k] = made;
                    else
                        DeleteObject(made);
                }
            }

            if (font->fallback[k] == nullptr)
                continue;

            HGDIOBJ old = SelectObject(font->dc, font->fallback[k]);
            if (__has_glyph(font->dc, code_point))
            {
                guard.saved = old;
                break;
            }

            SelectObject(font->dc, old);
        }
    }
    (void)restore;

    DWORD size = GetGlyphOutlineW(font->dc, code_point, GGO_GRAY8_BITMAP, &gm, 0, nullptr, &identity);
    if (size == GDI_ERROR)
        return false;

    out->advance = gm.gmCellIncX;
    out->left = gm.gmptGlyphOrigin.x;
    out->top = gm.gmptGlyphOrigin.y;
    out->width = (int32_t)gm.gmBlackBoxX;
    out->height = (int32_t)gm.gmBlackBoxY;
    out->mask = nullptr;

    if (size == 0 || out->width <= 0 || out->height <= 0)
    {
        out->width = out->height = 0;
        return true;
    }

    uint8_t * bitmap = (uint8_t *)malloc(size);
    if (bitmap == nullptr)
        return false;

    if (GetGlyphOutlineW(font->dc, code_point, GGO_GRAY8_BITMAP, &gm, size, bitmap, &identity) == GDI_ERROR)
    {
        free(bitmap);
        return false;
    }

    // The rows are aligned to 4 bytes, the values are 0 .. 64.
    int32_t pitch = (int32_t)((out->width + 3) & ~3);
    out->mask = (uint8_t *)malloc((size_t)out->width * (size_t)out->height);
    if (out->mask == nullptr)
    {
        free(bitmap);
        return false;
    }

    for (int32_t y = 0; y < out->height; y++)
    {
        for (int32_t x = 0; x < out->width; x++)
        {
            uint32_t value = bitmap[(size_t)y * (size_t)pitch + (size_t)x];
            out->mask[(size_t)y * (size_t)out->width + (size_t)x] = (uint8_t)(value >= 64? 255 : value * 255 / 64);
        }
    }

    free(bitmap);
    return true;
}

namespace
{
    struct __families_t
    {
        uint16_t *  buffer;
        int32_t     capacity, used, count;
    };

    int CALLBACK __family(const LOGFONTW * lf, const TEXTMETRICW *, DWORD, LPARAM param)
    {
        __families_t * result = (__families_t *)param;

        // The names that begin with @ are the vertical ones.
        if (lf->lfFaceName[0] == L'@')
            return 1;

        int32_t length = (int32_t)wcsnlen(lf->lfFaceName, LF_FACESIZE);
        if (result->buffer != nullptr && result->used + length + 2 <= result->capacity)
        {
            memcpy(result->buffer + result->used, lf->lfFaceName, (size_t)length * 2);
            result->buffer[result->used + length] = 0;
            result->used += length + 1;
        }

        result->count++;
        return 1;
    }
}

int32_t os_font_families(uint16_t * buffer, int32_t capacity)
{
    HDC dc = CreateCompatibleDC(nullptr);

    LOGFONTW lf;
    memset(&lf, 0, sizeof(lf));
    lf.lfCharSet = DEFAULT_CHARSET;

    __families_t result = { buffer, capacity, 0, 0 };
    EnumFontFamiliesExW(dc, &lf, __family, (LPARAM)&result, 0);
    DeleteDC(dc);

    if (buffer != nullptr && result.used < capacity)
        buffer[result.used] = 0;

    return result.count;
}

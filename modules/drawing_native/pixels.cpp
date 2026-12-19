// The loops of the pixels of april_drawing. Plain C++ (no STL, no exceptions): the library is a resource of System.Drawing.apl.

#include <os_drawing.h>
#include <string.h>
#include <math.h>

namespace
{
    inline uint32_t __div255(uint32_t x)
    {
        x += 128;
        return (x + (x >> 8)) >> 8;
    }

    // The color scaled by a factor 0..255 (every channel, the alpha too: a premultiplied color stays premultiplied).
    inline uint32_t __scale(uint32_t color, uint32_t factor)
    {
        if (factor >= 255)
            return color;

        uint32_t a = __div255((color >> 24) * factor);
        uint32_t r = __div255(((color >> 16) & 0xFF) * factor);
        uint32_t g = __div255(((color >> 8) & 0xFF) * factor);
        uint32_t b = __div255((color & 0xFF) * factor);

        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    // source over destination, both premultiplied.
    inline uint32_t __over(uint32_t src, uint32_t dst)
    {
        uint32_t inverse = 255 - (src >> 24);
        if (inverse == 0)
            return src;

        uint32_t a = (src >> 24) + __div255((dst >> 24) * inverse);
        uint32_t r = ((src >> 16) & 0xFF) + __div255(((dst >> 16) & 0xFF) * inverse);
        uint32_t g = ((src >> 8) & 0xFF) + __div255(((dst >> 8) & 0xFF) * inverse);
        uint32_t b = (src & 0xFF) + __div255((dst & 0xFF) * inverse);

        if (a > 255) a = 255;
        if (r > 255) r = 255;
        if (g > 255) g = 255;
        if (b > 255) b = 255;

        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    inline int32_t __max(int32_t a, int32_t b) { return a > b? a : b; }
    inline int32_t __min(int32_t a, int32_t b) { return a < b? a : b; }
    inline float __clamp01(float v) { return v < 0.0f? 0.0f : v > 1.0f? 1.0f : v; }

    // Blends a color with the coverage 0..255 over a pixel.
    inline void __put(uint32_t * p, uint32_t color, uint32_t coverage)
    {
        if (coverage == 0)
            return;

        *p = __over(__scale(color, coverage), *p);
    }

    // The clip rectangle as the bounds.
    struct __clip_t
    {
        int32_t x0, y0, x1, y1;

        __clip_t(int32_t x, int32_t y, int32_t w, int32_t h) : x0(x), y0(y), x1(x + w), y1(y + h) { }
        bool contains(int32_t x, int32_t y) const { return x >= x0 && x < x1 && y >= y0 && y < y1; }
    };
}

X_DRAWING_API int32_t drawing_abi_version(void)
{
    return APRIL_DRAWING_ABI_VERSION;
}

X_DRAWING_API void drawing_fill_rect(uint32_t * pixels, int32_t stride, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t color)
{
    if (width <= 0 || height <= 0)
        return;

    uint32_t alpha = color >> 24;
    if (alpha == 0)
        return;

    for (int32_t row = 0; row < height; row++)
    {
        uint32_t * p = pixels + (int64_t)(y + row) * stride + x;

        if (alpha == 255)
        {
            for (int32_t k = 0; k < width; k++)
                p[k] = color;
        }
        else
        {
            for (int32_t k = 0; k < width; k++)
                p[k] = __over(color, p[k]);
        }
    }
}

X_DRAWING_API void drawing_blit(uint32_t * dst, int32_t dst_stride, const uint32_t * src, int32_t src_stride, int32_t width, int32_t height, int32_t mode,
                                int32_t opacity)
{
    if (width <= 0 || height <= 0 || opacity <= 0)
        return;

    if (opacity > 255)
        opacity = 255;

    for (int32_t row = 0; row < height; row++)
    {
        uint32_t * d = dst + (int64_t)row * dst_stride;
        const uint32_t * s = src + (int64_t)row * src_stride;

        if (mode == 0)
        {
            memmove(d, s, (size_t)width * 4);
        }
        else
        {
            for (int32_t k = 0; k < width; k++)
            {
                uint32_t pixel = opacity == 255? s[k] : __scale(s[k], (uint32_t)opacity);
                d[k] = __over(pixel, d[k]);
            }
        }
    }
}

X_DRAWING_API void drawing_blend_mask(uint32_t * dst, int32_t dst_stride, const uint8_t * mask, int32_t mask_stride, int32_t width, int32_t height,
                                      uint32_t color)
{
    if ((color >> 24) == 0)
        return;

    for (int32_t row = 0; row < height; row++)
    {
        uint32_t * d = dst + (int64_t)row * dst_stride;
        const uint8_t * m = mask + (int64_t)row * mask_stride;

        for (int32_t k = 0; k < width; k++)
            __put(d + k, color, m[k]);
    }
}

////////// ////////// ////////// ////////// //////////
// Lines

namespace
{
    void __plot(uint32_t * pixels, int32_t stride, const __clip_t & clip, int32_t x, int32_t y, uint32_t color, uint32_t coverage)
    {
        if (clip.contains(x, y))
            __put(pixels + (int64_t)y * stride + x, color, coverage);
    }

    inline float __fpart(float x) { return x - floorf(x); }
    inline float __rfpart(float x) { return 1.0f - __fpart(x); }
}

X_DRAWING_API void drawing_draw_line(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                     int32_t x0, int32_t y0, int32_t x1, int32_t y1, uint32_t color, int32_t aa)
{
    __clip_t clip(clip_x, clip_y, clip_width, clip_height);

    if (!aa)
    {
        // Bresenham.
        int32_t dx = x1 > x0? x1 - x0 : x0 - x1, sx = x0 < x1? 1 : -1;
        int32_t dy = y1 > y0? y0 - y1 : y1 - y0, sy = y0 < y1? 1 : -1;
        int32_t error = dx + dy;

        for (;;)
        {
            __plot(pixels, stride, clip, x0, y0, color, 255);

            if (x0 == x1 && y0 == y1)
                break;

            int32_t e2 = 2 * error;
            if (e2 >= dy) { error += dy; x0 += sx; }
            if (e2 <= dx) { error += dx; y0 += sy; }
        }

        return;
    }

    // Xiaolin Wu.
    float ax = (float)x0, ay = (float)y0, bx = (float)x1, by = (float)y1;
    bool steep = fabsf(by - ay) > fabsf(bx - ax);

    if (steep)
    {
        float t;
        t = ax; ax = ay; ay = t;
        t = bx; bx = by; by = t;
    }

    if (ax > bx)
    {
        float t;
        t = ax; ax = bx; bx = t;
        t = ay; ay = by; by = t;
    }

    float dx = bx - ax, dy = by - ay;
    float gradient = dx == 0.0f? 1.0f : dy / dx;
    float y = ay;

    for (int32_t x = (int32_t)ax; x <= (int32_t)bx; x++)
    {
        int32_t yi = (int32_t)floorf(y);
        uint32_t c1 = (uint32_t)(__rfpart(y) * 255.0f + 0.5f), c2 = (uint32_t)(__fpart(y) * 255.0f + 0.5f);

        if (steep)
        {
            __plot(pixels, stride, clip, yi, x, color, c1);
            __plot(pixels, stride, clip, yi + 1, x, color, c2);
        }
        else
        {
            __plot(pixels, stride, clip, x, yi, color, c1);
            __plot(pixels, stride, clip, x, yi + 1, color, c2);
        }

        y += gradient;
    }
}

////////// ////////// ////////// ////////// //////////
// Shapes

namespace
{
    // The signed distance of the point to a rectangle with round corners (negative inside): centered at (cx, cy), half sizes, radius.
    inline float __round_rect_distance(float px, float py, float cx, float cy, float hw, float hh, float r)
    {
        float qx = fabsf(px - cx) - (hw - r);
        float qy = fabsf(py - cy) - (hh - r);
        float ox = qx > 0.0f? qx : 0.0f, oy = qy > 0.0f? qy : 0.0f;
        float inside = (qx > qy? qx : qy);
        if (inside > 0.0f) inside = 0.0f;

        return sqrtf(ox * ox + oy * oy) + inside - r;
    }

    inline float __ellipse_distance(float px, float py, float cx, float cy, float rx, float ry)
    {
        // An approximation of the distance to the ellipse (exact for the circles): the length of the gradient normalizes it.
        float dx = (px - cx) / rx, dy = (py - cy) / ry;
        float k = sqrtf(dx * dx + dy * dy);
        if (k < 1e-6f)
            return -(rx < ry? rx : ry);

        float gx = dx / rx, gy = dy / ry;
        float length = sqrtf(gx * gx + gy * gy);
        return (k - 1.0f) * k / (length > 1e-6f? length : 1e-6f);
    }

    template<typename F>
    void __paint_shape(uint32_t * pixels, int32_t stride, const __clip_t & clip, float bx0, float by0, float bx1, float by1, float thickness, uint32_t color, F distance)
    {
        int32_t x0 = __max(clip.x0, (int32_t)floorf(bx0) - 1), x1 = __min(clip.x1, (int32_t)ceilf(bx1) + 1);
        int32_t y0 = __max(clip.y0, (int32_t)floorf(by0) - 1), y1 = __min(clip.y1, (int32_t)ceilf(by1) + 1);

        for (int32_t y = y0; y < y1; y++)
        {
            uint32_t * row = pixels + (int64_t)y * stride;

            for (int32_t x = x0; x < x1; x++)
            {
                float d = distance((float)x + 0.5f, (float)y + 0.5f);
                float coverage;

                if (thickness <= 0.0f)
                    coverage = __clamp01(0.5f - d);
                else
                    coverage = __clamp01(0.5f - d) * __clamp01(d + thickness + 0.5f);       // the band between the edge and thickness inside

                __put(row + x, color, (uint32_t)(coverage * 255.0f + 0.5f));
            }
        }
    }
}

X_DRAWING_API void drawing_round_rect(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                      float x, float y, float width, float height, float radius, float thickness, uint32_t color)
{
    if (width <= 0.0f || height <= 0.0f)
        return;

    float hw = width * 0.5f, hh = height * 0.5f;
    float r = radius < 0.0f? 0.0f : radius > (hw < hh? hw : hh)? (hw < hh? hw : hh) : radius;
    float cx = x + hw, cy = y + hh;

    __clip_t clip(clip_x, clip_y, clip_width, clip_height);

    // A plain rectangle on the pixels is done with the loops of the rows (the edges that are on the grid).
    if (r == 0.0f && thickness <= 0.0f && x == floorf(x) && y == floorf(y) && width == floorf(width) && height == floorf(height))
    {
        int32_t rx0 = __max(clip.x0, (int32_t)x), ry0 = __max(clip.y0, (int32_t)y);
        int32_t rx1 = __min(clip.x1, (int32_t)(x + width)), ry1 = __min(clip.y1, (int32_t)(y + height));

        if (rx1 > rx0 && ry1 > ry0)
            drawing_fill_rect(pixels, stride, rx0, ry0, rx1 - rx0, ry1 - ry0, color);

        return;
    }

    __paint_shape(pixels, stride, clip, x, y, x + width, y + height, thickness, color,
                  [&](float px, float py) { return __round_rect_distance(px, py, cx, cy, hw, hh, r); });
}

X_DRAWING_API void drawing_ellipse(uint32_t * pixels, int32_t stride, int32_t clip_x, int32_t clip_y, int32_t clip_width, int32_t clip_height,
                                   float x, float y, float width, float height, float thickness, uint32_t color)
{
    if (width <= 0.0f || height <= 0.0f)
        return;

    float rx = width * 0.5f, ry = height * 0.5f, cx = x + rx, cy = y + ry;

    __clip_t clip(clip_x, clip_y, clip_width, clip_height);
    __paint_shape(pixels, stride, clip, x, y, x + width, y + height, thickness, color,
                  [&](float px, float py) { return __ellipse_distance(px, py, cx, cy, rx, ry); });
}

X_DRAWING_API void drawing_fill_gradient(uint32_t * pixels, int32_t stride, int32_t x, int32_t y, int32_t width, int32_t height, uint32_t color0,
                                         uint32_t color1, int32_t vertical)
{
    if (width <= 0 || height <= 0)
        return;

    int32_t steps = vertical? height : width;

    for (int32_t row = 0; row < height; row++)
    {
        uint32_t * p = pixels + (int64_t)(y + row) * stride + x;

        for (int32_t k = 0; k < width; k++)
        {
            int32_t index = vertical? row : k;
            uint32_t t = steps <= 1? 0 : (uint32_t)(index * 255 / (steps - 1));

            uint32_t a = __div255((color0 >> 24) * (255 - t) + (color1 >> 24) * t);
            uint32_t r = __div255(((color0 >> 16) & 0xFF) * (255 - t) + ((color1 >> 16) & 0xFF) * t);
            uint32_t g = __div255(((color0 >> 8) & 0xFF) * (255 - t) + ((color1 >> 8) & 0xFF) * t);
            uint32_t b = __div255((color0 & 0xFF) * (255 - t) + (color1 & 0xFF) * t);

            uint32_t color = (a << 24) | (r << 16) | (g << 8) | b;
            p[k] = (color >> 24) == 255? color : __over(color, p[k]);
        }
    }
}

X_DRAWING_API void drawing_scale(uint32_t * dst, int32_t dst_width, int32_t dst_height, int32_t dst_stride, const uint32_t * src, int32_t src_width,
                                 int32_t src_height, int32_t src_stride, int32_t mode)
{
    if (dst_width <= 0 || dst_height <= 0 || src_width <= 0 || src_height <= 0)
        return;

    for (int32_t y = 0; y < dst_height; y++)
    {
        uint32_t * d = dst + (int64_t)y * dst_stride;

        if (mode == 0)
        {
            int32_t sy = (int32_t)(((int64_t)y * 2 + 1) * src_height / (2 * (int64_t)dst_height));
            const uint32_t * s = src + (int64_t)sy * src_stride;

            for (int32_t x = 0; x < dst_width; x++)
                d[x] = s[(int32_t)(((int64_t)x * 2 + 1) * src_width / (2 * (int64_t)dst_width))];

            continue;
        }

        // Bilinear: the centers of the pixels.
        float fy = ((float)y + 0.5f) * (float)src_height / (float)dst_height - 0.5f;
        int32_t y0 = (int32_t)floorf(fy);
        float ty = fy - (float)y0;
        int32_t ya = __max(0, __min(src_height - 1, y0)), yb = __max(0, __min(src_height - 1, y0 + 1));

        for (int32_t x = 0; x < dst_width; x++)
        {
            float fx = ((float)x + 0.5f) * (float)src_width / (float)dst_width - 0.5f;
            int32_t x0 = (int32_t)floorf(fx);
            float tx = fx - (float)x0;
            int32_t xa = __max(0, __min(src_width - 1, x0)), xb = __max(0, __min(src_width - 1, x0 + 1));

            uint32_t p00 = src[(int64_t)ya * src_stride + xa], p10 = src[(int64_t)ya * src_stride + xb];
            uint32_t p01 = src[(int64_t)yb * src_stride + xa], p11 = src[(int64_t)yb * src_stride + xb];

            uint32_t result = 0;
            for (int32_t shift = 0; shift < 32; shift += 8)
            {
                float c00 = (float)((p00 >> shift) & 0xFF), c10 = (float)((p10 >> shift) & 0xFF);
                float c01 = (float)((p01 >> shift) & 0xFF), c11 = (float)((p11 >> shift) & 0xFF);
                float top = c00 + (c10 - c00) * tx, bottom = c01 + (c11 - c01) * tx;
                uint32_t value = (uint32_t)(top + (bottom - top) * ty + 0.5f);

                result |= (value > 255? 255 : value) << shift;
            }

            d[x] = result;
        }
    }
}

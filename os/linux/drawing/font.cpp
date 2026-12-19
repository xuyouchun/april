// The fonts of Linux for april_drawing. NOT WRITTEN YET: FreeType and fontconfig (loaded with dlopen, so that they are optional) go here, behind the same functions.
// Until then there are no system fonts: april_drawing uses its built-in font. (Untested here: this machine is Windows.)

#include <os_drawing.h>

void * os_font_open(const uint16_t *, int32_t, int32_t, int32_t) { return nullptr; }
void   os_font_close(void *) { }
void   os_font_metrics(void *, drawing_font_metrics_t *) { }
bool   os_font_glyph(void *, uint32_t, os_glyph_t *) { return false; }
int32_t os_font_families(uint16_t *, int32_t) { return 0; }

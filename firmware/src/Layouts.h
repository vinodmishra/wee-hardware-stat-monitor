#pragma once

// Includes the chosen layout. Another one needs a line in Configuration_Settings.h and a part here.

#include "Displays.h"

#if defined(LAYOUT_AUTO) + defined(LAYOUT_DETAILED) + defined(LAYOUT_COMPACT) + defined(LAYOUT_TILES) + defined(LAYOUT_MINE) != 1
#error "Choose exactly one layout in Configuration_Settings.h"
#endif

#ifdef LAYOUT_AUTO
#if SCREEN_WIDTH == 320 && SCREEN_HEIGHT == 240
#define LAYOUT_DETAILED
#elif SCREEN_WIDTH == 128 && SCREEN_HEIGHT == 64
#define LAYOUT_COMPACT
#else
#define LAYOUT_TILES
#endif
#endif

#if defined(LAYOUT_DETAILED)
#include "layouts/Detailed.h"
#elif defined(LAYOUT_COMPACT)
#include "layouts/Compact.h"
#elif defined(LAYOUT_TILES)
#include "layouts/Tiles.h"
#elif defined(LAYOUT_MINE)
#include "../MyLayout.h"
#endif

#pragma once

// The most important values, for any display. Bigger ones get more of them.

#include "../Layout.h"

// The CPU has the first row, the GPU the second
#if SCREEN_WIDTH - 2 * SCREEN_INSET >= 400
#define COLUMNS 4
#elif SCREEN_WIDTH - 2 * SCREEN_INSET >= 220
#define COLUMNS 3
#elif SCREEN_WIDTH < 100
#define COLUMNS 1
#else
#define COLUMNS 2
#endif

static Tile tiles[] = {
    {"CT", "CPU temperature", "C", 0, "CPU", Color::Cyan, CPU_TJMAX},
    {"CL", "CPU load", "%", 0, "CPU", Color::Cyan},
#if COLUMNS >= 3
    {"CC", "CPU clock", "MHz", 0, "CPU", Color::Cyan},
#endif
#if COLUMNS >= 4
    {"CP", "CPU power", "W", 0, "CPU", Color::Cyan},
#endif

    {"GT", "GPU temperature", "C", 0, "GPU", Color::Green, GPU_TJMAX},
    {"GL", "GPU load", "%", 0, "GPU", Color::Green},
#if COLUMNS >= 3
    {"GCC", "GPU clock", "MHz", 0, "GPU", Color::Green},
#endif
#if COLUMNS >= 4
    {"GP", "GPU power", "W", 0, "GPU", Color::Green},
#endif

#if SCREEN_HEIGHT >= 100
    {"RL", "Memory load", "%", 0, "RAM", Color::Yellow},
#if COLUMNS >= 3
    {"RA", "Memory available", "GB", 0, "Free", Color::Yellow},
#endif
    {"OSDT", "System drive temperature", "C", 0, "C:", Color::White},
#if COLUMNS >= 4
    {"GMU", "GPU memory used", "MB", 0, "VRAM", Color::Green},
#endif
#endif
};

#include "../DrawTiles.h"

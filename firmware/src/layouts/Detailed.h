#pragma once

// CPU, GPU, memory, fans and water cooling on a colour display of 320x240

#include "../Layout.h"

#if SCREEN_WIDTH != 320 || SCREEN_HEIGHT != 240
#error "LAYOUT_DETAILED needs a display of 320x240. Choose LAYOUT_AUTO or LAYOUT_TILES in Configuration_Settings.h"
#endif

static Field cpuName("CN", "CPU name", "", Field::Text);
static Field cpuTemperature("CT", "CPU temperature", "C", 0);
static Field cpuLoad("CL", "CPU load", "%", 0);
static Field cpuClock("CC", "CPU clock", "MHz", 0);
static Field cpuPower("CP", "CPU power", "W", 0);

static Field gpuName("GN", "GPU name", "", Field::Text);
static Field gpuTemperature("GT", "GPU temperature", "C", 0);
static Field gpuLoad("GL", "GPU load", "%", 0);
static Field gpuClock("GCC", "GPU clock", "MHz", 0);
static Field gpuPower("GP", "GPU power", "W", 0);
static Field gpuMemoryClock("GMC", "GPU memory clock", "MHz", 0);
static Field gpuMemoryUsed("GMU", "GPU memory used", "MB", 0);
static Field gpuMemoryTotal("GMT", "GPU memory total", "MB", 0);

static Field memoryUsed("RU", "Memory used", "GB", 1);
static Field memoryFree("RA", "Memory available", "GB", 1);
static Field memorySlot2("RT1", "Memory slot 2 temperature", "C", 0);
static Field memorySlot4("RT2", "Memory slot 4 temperature", "C", 0);

static Field driveTemperature("OSDT", "System drive temperature", "C", 0);
static Field vrmTemperature("VRMT", "VRM temperature", "C", 0);
static Field boardTemperature("MBT", "Motherboard temperature", "C", 0);

static Field intakeFan("FI", "Intake fan", "RPM", 0);
static Field exhaustFan("FO", "Exhaust fan", "RPM", 0);
static Field rearFan("FR", "Rear fan", "RPM", 0);
static Field pump("WP", "Water pump", "RPM", 0);
static Field waterTemperature("WOT", "Water temperature", "C", 0);

#define DEGREES "\xF8"

// The part of the screen about the CPU or the GPU
struct Chip {
  const Field &name, &temperature, &load, &clock;
  const int16_t valueTop;
  const int boostClock;  // Normal highest clock in MHz
  const int throttlesAt;

  TextBox nameBox, temperatureBox, loadBox;
  ChipPicture picture;
  Pill pill;

  Chip(const Field &name, const Field &temperature, const Field &load, const Field &clock, ChipPicture::Kind kind, int16_t nameTop,
       int16_t valueTop, int16_t pictureTop, int16_t pillTop, int boostClock, int throttlesAt)
      : name(name), temperature(temperature), load(load), clock(clock), valueTop(valueTop), boostClock(boostClock), throttlesAt(throttlesAt),
        nameBox(16, nameTop, 1, 15, TextBox::Left), temperatureBox(103, valueTop, 2, 3), loadBox(152, valueTop, 2, 3),
        picture(16, pictureTop, name, kind), pill(106, pillTop) {}

  void drawFrame() {
    drawText(139, valueTop, 1, DEGREES "C");
    drawText(188, valueTop, 1, "%");
  }

  void drawValues() {
    char shortName[Field::MaxLength + 1];
    shortenName(name.value, shortName, sizeof(shortName));
    nameBox.draw(shortName);
    picture.draw();
    temperatureBox.draw(temperature);
    loadBox.draw(load);
    pill.showBoost(clock, boostClock, temperature, throttlesAt, SHOW_GAIN_IN_MHZ);
  }
};

static Chip cpu(cpuName, cpuTemperature, cpuLoad, cpuClock, ChipPicture::Cpu, 8, 25, 25, 90, CPU_BOOST, CPU_TJMAX);
static Chip gpu(gpuName, gpuTemperature, gpuLoad, gpuClock, ChipPicture::Gpu, 130, 144, 148, 207, GPU_BOOST, GPU_TJMAX);

static TextBox cpuClockBox(105, 55, 3, 4);
static TextBox cpuPowerBox(151, 80, 1, 6);
static TextBox gpuMemoryBox(110, 130, 1, 14, TextBox::Left);
static TextBox gpuMemoryClockBox(145, 175, 1, 5);
static TextBox gpuPowerBox(151, 185, 1, 6);
static TextBox gpuClockBox(151, 195, 1, 4);
static TextBox memoryUsedBox(206, 70, 2, 4);
static TextBox memoryTotalBox(268, 70, 2, 3);
static TextBox memorySlot2Box(288, 96, 1, 2);
static TextBox memorySlot4Box(288, 106, 1, 2);
static TextBox driveTemperatureBox(210, 140, 1, 5, TextBox::Left);
static TextBox vrmTemperatureBox(246, 140, 1, 5, TextBox::Left);
static TextBox boardTemperatureBox(282, 140, 1, 5, TextBox::Left);
static TextBox intakeFanBox(258, 155, 1, 4);
static TextBox exhaustFanBox(258, 165, 1, 4);
static TextBox rearFanBox(258, 175, 1, 4);
static TextBox pumpBox(258, 185, 1, 4);
static TextBox waterTemperatureBox(255, 215, 2, 2);

static void drawFrame() {
  gfx->drawRoundRect(2, 0, 200, 120, 8, Color::White);
  gfx->drawRoundRect(13, 22, 88, 89, 6, Color::White);
  drawText(116, 8, 1, "Temp    Load");
  gfx->drawFastHLine(110, 47, 85, Color::LightGrey);
  drawText(177, 55, 1, "MHz");
  drawText(109, 80, 1, "Power :      W");
  cpu.drawFrame();

  gfx->drawRoundRect(2, 123, 200, 114, 8, Color::Green);
  gfx->drawRoundRect(13, 144, 88, 89, 6, Color::White);
  gfx->drawFastHLine(110, 167, 85, Color::LightGrey);
  drawText(109, 175, 1, "VRAM :     MHz");
  drawText(109, 185, 1, "Power :      W");
  drawText(109, 195, 1, "Core  :    MHz");
  gpu.drawFrame();

  gfx->drawRoundRect(202, 0, 117, 120, 8, Color::Red);
  drawPicture(MemoryPicture, 210, 8, Color::Yellow);
  drawText(210, 55, 1, "USED      TOTAL");
  drawText(254, 70, 1, "GB");
  drawText(304, 70, 1, "GB");
  gfx->drawFastHLine(210, 91, 101, Color::LightGrey);
  drawText(210, 96, 1, "Slot#2 Temp:   " DEGREES "C");
  drawText(210, 106, 1, "Slot#4 Temp:   " DEGREES "C");

  gfx->drawRoundRect(202, 123, 117, 114, 8, Color::Yellow);
  drawText(210, 130, 1, "C:\\   VRM   MB");
  gfx->drawFastHLine(210, 150, 101, Color::LightGrey);
  drawText(210, 155, 1, "Intake :     RPM");
  drawText(210, 165, 1, "Exhaust:     RPM");
  drawText(210, 175, 1, "Rear   :     RPM");
  drawText(210, 185, 1, "Pump   :     RPM");
  drawPicture(WaterCoolingPicture, 210, 195, Color::Cyan);
  drawText(255, 198, 1, "Water");
  drawText(279, 215, 1, DEGREES "C");
  drawText(302, 200, 1, "RX");
  gfx->drawCircle(306, 222, 8, Color::White);
}

static void drawIndicator(bool isOn) {
  gfx->fillCircle(306, 222, 7, isOn ? Color::Red : Color::Black);
}

static void drawGpuMemory() {
  char text[24];
  char used[8] = "--", total[8] = "--";
  if (!gpuMemoryUsed.isMissing())
    formatNumber(gpuMemoryUsed.number() / 1024, 2, used, sizeof(used));
  if (!gpuMemoryTotal.isMissing())
    formatNumber(gpuMemoryTotal.number() / 1024, 0, total, sizeof(total));
  snprintf(text, sizeof(text), "%sGB / %sGB", used, total);
  gpuMemoryBox.draw(text);
}

static void drawMemory() {
  char used[8] = "--", total[8] = "--";
  if (!memoryUsed.isMissing()) {
    float amount = memoryUsed.number();
    formatNumber(amount, amount < 99.95 ? 1 : 0, used, sizeof(used));
    if (!memoryFree.isMissing())
      formatNumber(amount + memoryFree.number(), 0, total, sizeof(total));
  }
  memoryUsedBox.draw(used);
  memoryTotalBox.draw(total);
}

static void drawValues() {
  cpu.drawValues();
  cpuClockBox.draw(cpuClock);
  cpuPowerBox.draw(cpuPower);

  gpu.drawValues();
  drawGpuMemory();
  gpuMemoryClockBox.draw(gpuMemoryClock);
  gpuPowerBox.draw(gpuPower);
  gpuClockBox.draw(gpuClock);

  drawMemory();
  memorySlot2Box.draw(memorySlot2);
  memorySlot4Box.draw(memorySlot4);

  driveTemperatureBox.draw(driveTemperature, DEGREES "C");
  vrmTemperatureBox.draw(vrmTemperature, DEGREES "C");
  boardTemperatureBox.draw(boardTemperature, DEGREES "C");

  intakeFanBox.draw(intakeFan);
  exhaustFanBox.draw(exhaustFan);
  rearFanBox.draw(rearFan);
  pumpBox.draw(pump);
  waterTemperatureBox.draw(waterTemperature);
}

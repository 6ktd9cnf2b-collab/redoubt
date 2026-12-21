"""Adapt an isolated Godot 4.8 source tree for an offscreen Metal test template."""
from pathlib import Path
import sys


root = Path(sys.argv[1]).resolve()
if (root / ".git").exists():
    raise ValueError("Für die Testvorlage eine separate Kopie aus git archive verwenden")


def replace(file, before, after):
    path = root / file
    text = path.read_text()
    if text.count(before) != 1:
        raise ValueError(f"{path}: {before}")
    path.write_text(text.replace(before, after))


# Keep DisplayServerHeadless (no AppKit window). Give the existing Forward+
# compositor a primary device without a presentation surface or swapchain.
source = "servers/display/display_server_headless.cpp"
header = "servers/display/display_server_headless.h"
replace(source, '#include "display_server_headless.h"', '''#include "display_server_headless.h"
#include "drivers/metal/rendering_context_driver_metal.h"
#include "servers/rendering/renderer_rd/renderer_compositor_rd.h"
#include "servers/rendering/rendering_device.h"
static RenderingContextDriverMetal *offscreen_context = nullptr;
static RenderingDevice *offscreen_device = nullptr;''')
replace(source, "RasterizerDummy::make_current();", """if (p_rendering_driver == "metal") {
        DisplayServerHeadless *display = memnew(DisplayServerHeadless());
        display->window_set_size(p_resolution);
        display->window_set_mode(p_mode);
        offscreen_context = memnew(RenderingContextDriverMetal);
        r_error = offscreen_context->initialize();
        if (r_error != OK) { memdelete(display); return nullptr; }
        offscreen_device = memnew(RenderingDevice);
        r_error = offscreen_device->initialize(offscreen_context, DisplayServerEnums::INVALID_WINDOW_ID);
        if (r_error != OK) { memdelete(display); return nullptr; }
        RendererCompositorRD::make_current();
        return display;
    }
    RasterizerDummy::make_current();""")
replace(source, "DisplayServerHeadless::~DisplayServerHeadless() {", """DisplayServerHeadless::~DisplayServerHeadless() {
    if (offscreen_device) { memdelete(offscreen_device); offscreen_device = nullptr; }
    if (offscreen_context) { memdelete(offscreen_context); offscreen_context = nullptr; }""")
replace(header, 'drivers.push_back("dummy");', 'drivers.push_back("dummy"); drivers.push_back("metal");')
replace(header, "Vector2i size = Size2i(64, 64);", """Vector2i size = Size2i(64, 64);
    DisplayServerEnums::WindowMode mode = DisplayServerEnums::WINDOW_MODE_MINIMIZED;""")
for line in (root / header).read_text().splitlines():
    if "window_set_mode(" in line:
        replace(header, line, line.replace("{}", "{ mode = p_mode; }"))
    if "window_get_mode(" in line:
        replace(header, line, line.replace("DisplayServerEnums::WINDOW_MODE_MINIMIZED", "mode"))
    if "window_can_draw(" in line or "can_any_window_draw(" in line:
        replace(header, line, line.replace("return false;", "return mode != DisplayServerEnums::WINDOW_MODE_MINIMIZED;"))
    if "screen_get_size(" in line:
        replace(header, line, line.replace("return Size2i();", "return size;"))
replace("servers/rendering/rendering_device.cpp",
        "is_main_instance = (singleton == this) && (p_main_window != DisplayServerEnums::INVALID_WINDOW_ID);",
        "is_main_instance = singleton == this;")
compositor = "servers/rendering/renderer_rd/renderer_compositor_rd.cpp"
for line in (root / compositor).read_text().splitlines():
    if line.startswith(("void RendererCompositorRD::blit_render_targets_to_screen(",
                        "void RendererCompositorRD::set_boot_image_with_stretch(")):
        replace(compositor, line, line + "\n\treturn; // No display surface in this test template.")

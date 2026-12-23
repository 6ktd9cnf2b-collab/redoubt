shader_type spatial;
render_mode unshaded, depth_draw_never;

uniform sampler2D terrain : filter_linear, repeat_disable;
uniform vec2 height_grid;
uniform float pixel_size; // world units per UI pixel
instance uniform vec4 ring_style; // linear team or alert colour, selection
varying vec2 disk;

void vertex() {
    // Keep the four gaps on the screen axes as the camera turns.
    vec3 offset = mat3(VIEW_MATRIX) * VERTEX;
    disk = vec2(offset.x, -offset.y / VIEW_MATRIX[1].z);

    // Lift along the orthographic sight line so a steep trench lip cannot
    // move an arrow out of its gap. Recheck the ground at the shifted point.
    vec3 centre = MODEL_MATRIX[3].xyz;
    vec3 lift = INV_VIEW_MATRIX[2].xyz / INV_VIEW_MATRIX[2].y;
    vec2 size = vec2(textureSize(terrain, 0));
    for (int i = 0; i < 3; i++) {
        vec3 point = centre + VERTEX;
        vec2 uv = (point.xz * height_grid.x + height_grid.y) / size;
        float rise = textureLod(terrain, uv, 0.).r - point.y;
        if (rise <= 0.) break;
        VERTEX += lift * rise;
    }
    VERTEX.y += .022;
}

void fragment() {
    float selected = ring_style.a;
    float r = length(disk);
    float aa = max(.0006, .55 * fwidth(r));
    float line = clamp(pixel_size, .0075, .044);
    float scale = clamp(30. * pixel_size, 1., 2.);
    // Fold all four directions into one wedge. Leave a gap for each arrow.
    vec2 p = abs(disk);
    float along = max(p.x, p.y);
    float across = min(p.x, p.y);
    float radius = .451 + .018 * selected;
    float gap = (.058 + .030 * selected) * scale;
    float arc = max(abs(r - radius) - line * (1.28 + .85 * selected), gap - across);
    float arrow = 1.;
    if (selected > .5) {
        float x = along - radius;
        float back = x - .052 * scale - .41 * across;
        float sides = across - .476 * (x + .068 * scale);
        arrow = max(back, .90 * sides);
    }

    float edge = min(arc, arrow);
    float ink = max(.0032, .49 * line);
    float mask = 1. - smoothstep(-aa, aa, edge);
    float outline = 1. - smoothstep(-aa, aa, edge - ink);
    float sheen = smoothstep(-.4, .95, (radius - r) / line);
    vec3 tint = ring_style.rgb;
    vec3 paint = mix(tint * (.80 + .20 * sheen), vec3(1.), sheen * (.18 + .055 * selected));
    vec3 colour = mix(vec3(.008, .045, .089), arrow < arc ? vec3(1., .959, .83) : paint, mask);
    // Subdue friendly markers. Preserve the full red warning and the white arrows.
    float quiet = (1.-selected) * step(tint.r,tint.b);
    float opacity = mix(.66, .993, mask) * outline * (1.-.19*quiet);
    float glow = (.068 - .044*quiet + .18 * selected) * (1. - smoothstep(0., .026 + .017 * selected, arc));
    ALPHA = opacity + glow * (1. - opacity);
    ALBEDO = mix(tint, colour, opacity / max(ALPHA, .0001));
}

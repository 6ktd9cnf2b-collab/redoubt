shader_type canvas_item;

// Tiny gaps in the ink expose the paper beneath the printed marks.
// In sheet coordinates the grain stays still when the window changes size.
varying vec2 sheet;

void vertex() {
    sheet = VERTEX;
}

void fragment() {
    vec2 p = floor(sheet * 1.6);
    vec3 n = fract(p.xyx * vec3(0.113, 0.109, 0.097));
    n += dot(n, n.yzx + 31.7);
    float grain = fract((n.x + n.z) * n.y);
    COLOR.a *= 1.0 - 0.065 * grain - 0.32 * smoothstep(0.95, 1.0, grain);
}

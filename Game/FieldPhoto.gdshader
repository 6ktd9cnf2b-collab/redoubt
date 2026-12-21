shader_type canvas_item;

// Only tint the landscape print. Leave the border, caption and shadow alone.
varying vec2 paper;
void vertex() {
    paper = VERTEX;
}

void fragment() {
    if (paper.y >= 12.0 && paper.y < 154.0 && paper.x >= 12.0 && paper.x < 338.0) {
        float grey = dot(COLOR.rgb, vec3(0.30, 0.59, 0.11));
        COLOR.rgb = mix(vec3(0.10, 0.07, 0.05), vec3(0.97, 0.90, 0.78),
                        clamp((grey - 0.09) * 1.16, 0.0, 1.0));
    }
    vec2 p = floor(paper * 1.6);
    COLOR.rgb *= 0.91 + 0.09 * fract(dot(p, vec2(0.173, 0.37)) * (p.x + p.y));
}

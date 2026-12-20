shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, skip_vertex_transform;
#include "res://HeightField.gdshaderinc"

uniform vec2 anchor;
uniform vec2 extent;
uniform float span;
uniform float seconds;
uniform float storm;
varying vec2 disc;
varying float strength;

void vertex() {
    // World-space sheets wrap beyond the visible field. The three scales
    // cross-fade as the orthographic lens changes, preserving wind direction.
    vec3 seed = MODEL_MATRIX[3].xyz;
    float layer = float(INSTANCE_ID%3);
    float size = layer<.5 ? 20. : layer<1.5 ? 48. : 120.;
    float middle = smoothstep(5.,12.,span);
    float high = smoothstep(14.,32.,span);
    float weight = layer<.5 ? 1.-middle : layer<1.5 ? middle-high : high;
    float speed = .68+.69*seed.y;
    vec2 p = seed.xz*size+vec2(.94,-.47)*(seconds*speed);
    p += vec2(.23,.115)*sin(seconds*2.7+seed.z*91.);
    p = anchor+mod(p-anchor+size*.5,size)-size*.5;
    float falling = fract(seed.y*13.7-seconds*(.16+.084*seed.x));
    float altitude = falling*4.8;
    float ground = ground_at(clamp(p,vec2(-4.),extent+3.));
    vec3 centre = (VIEW_MATRIX*vec4(p.x,ground+altitude,p.y,1.)).xyz;
    float distance = clamp((53.+centre.z)/7.,.0,1.);
    float radius = (.008+.011*seed.z)*(.68+.62*distance)*(.64+.07*span);
    disc = VERTEX.xz;
    VERTEX = centre+vec3((disc.x-.43*disc.y)*radius,disc.y*radius*1.38,0.);
    strength = storm*weight*(.58+.37*distance)*smoothstep(.0,.13,falling)
               *(1.-smoothstep(.85,1.,falling));
}

void fragment() {
    ALBEDO = vec3(.97,.989,1.);
    ALPHA = strength*(1.-smoothstep(.19,.97,length(disc)));
}

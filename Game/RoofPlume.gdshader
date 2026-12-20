shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, blend_mix;

#include "res://Grain.gdshaderinc"

// Use the simulation clock so that pause freezes both the drift and the fire.
uniform vec2 flow;
varying vec3 local;
varying float sun;
varying flat float ember;
varying flat float seed;

void vertex() {
    local = VERTEX;
    seed = UV.y;
    ember = round(UV.x)==3. ? 1. : 0.;
    sun = dot(NORMAL,normalize(vec3(-.84,.49,-.41)));
    if (ember>.5) {
        float flicker = sin(8.7*flow.x+seed);
        float top = smoothstep(.003,.084,local.y);
        VERTEX.xz *= .79-.51*top;
        VERTEX.x += .046*top*flicker;
        VERTEX.y = local.y*(.76+.31*flicker)-.032;
    } else {
        float distance_up = max(0.,VERTEX.y+.56*VERTEX.x);
        float roll = distance_up*6.7-flow.x*2.35;
        float eddy = sin(roll+seed)+.43*sin(2.4*roll-seed);
        VERTEX.xz += vec2(.15,.27)*distance_up;
        VERTEX.y -= .044;
        VERTEX += NORMAL*(.019+.019*distance_up)*eddy;
        VERTEX += vec3(.022*sin(roll),.052*cos(roll),.036*sin(roll*.73))*distance_up;
    }
}

void fragment() {
    float along = .7*local.x+.66*local.y+.35*local.z;
    vec2 p = vec2(local.x-.49*local.y-.82*local.z,along-.325*flow.x)*6.7;
    p += vec2(seed,seed*.62);
    float big = surface_noise(p);
    vec2 fold = mat2(vec2(1.63,1.24),vec2(-1.24,1.63))*p+big;
    float fine = surface_noise(5.9*fold+big);
    float n = .43*big+.28*surface_noise(fold)+.18*surface_noise(fold*2.58)+.11*fine;
    float rim = smoothstep(.09,.89,dot(NORMAL,VIEW)+1.12*(n-.51)+.38*(fine-.5));
    if (ember>.5) {
        float heat = smoothstep(.17,.8,n-.58*max(0.,local.y)*10.);
        ALBEDO = mix(vec3(.47,.027,.002),vec3(2.2,.255,.014),heat);
        ALPHA = flow.y*rim*(.29+.48*n);
    } else {
        float disperse = smoothstep(.84,2.21,along+.35*(.5-n));
        float density = smoothstep(.15,.64,n)*(.84-.83*disperse);
        float light = clamp(.41+.49*sun+1.04*(n-.47)+.10*disperse,0.,1.);
        vec3 ash = mix(vec3(.016,.017,.021),vec3(.36,.344,.32),light*light);
        ash += vec3(.087,.025,.004)*(1.-smoothstep(.01,.21,local.y));
        ALBEDO = ash;
        ALPHA = rim*density*flow.y;
    }
}

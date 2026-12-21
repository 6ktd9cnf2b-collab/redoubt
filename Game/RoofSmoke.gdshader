shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, blend_mix;

#include "res://Grain.gdshaderinc"

// Simulation time (pauses with the troops), then the orthographic zoom fade.
uniform vec2 flow;
uniform bool blaze = false;
varying vec3 local;
varying flat float ember;
varying flat float clock;

void vertex() {
    // Only the cloud and the hot core of the Blender sculpture are needed.
    // The smoke lifts clear of the broken rafters before the wind bends it.
    float layer = round(UV.x);
    clock = flow.x + dot(MODEL_MATRIX[3].xz,vec2(.73,.27));
    local = VERTEX;
    ember = layer==3. ? 1. : 0.;
    if (blaze) {
        float flicker = sin(clock*8.2 + UV.y);
        float h = max(0.,local.y);
        ember = 1.;
        float curl = sin(clock*6.3 + UV.y*3.1 - h*12.);
        VERTEX.xz *= .73 - .41*smoothstep(.04,.52,h);
        VERTEX.xz += h*vec2(.21 + .14*curl,-.08+.085*flicker);
        VERTEX.y = h*(1.41+.36*flicker+.16*curl) - .18;
        if (layer!=3.) VERTEX = vec3(0.);
    } else if (layer==1.) {
        float h = max(0.,local.y);
        float bend = h*h;
        vec2 curl = vec2(sin(1.7*clock-6.*h),cos(1.3*clock-7.*h));
        VERTEX.xz *= .21+.57*h;
        VERTEX.xz += vec2(.32*h+.72*bend,-.12*h-.27*bend) + .076*h*curl;
        VERTEX.y = .69*local.y + .058*h*sin(2.1*clock-5.*h);
    } else if (layer==3.) {
        VERTEX *= vec3(.225,.18+.037*sin(clock*7.+UV.y),.16);
    } else {
        VERTEX = vec3(0.);
    }
}

void fragment() {
    vec2 p = vec2(local.x+.63*local.z,local.y-.31*clock)*7.2;
    float n = surface_noise(p);
    n = .56*n+.29*surface_noise(p*2.35+n)+.15*surface_noise(p*5.2);
    float facing = max(0.,dot(NORMAL,VIEW));
    float rim = smoothstep(.01,.87,facing+.59*(n-.56));
    if (blaze) {
        float fuel = n+.18-.83*local.y;
        float heat = smoothstep(.28,.67,fuel);
        ALBEDO = mix(vec3(1.34,.043,.002),vec3(4.,1.62,.16),heat);
        ALPHA = flow.y*rim*smoothstep(.18,.49,fuel);
    } else if (ember>.5) {
        ALBEDO = mix(vec3(.64,.025,.002),vec3(2.45,.49,.038),smoothstep(.31,.77,n));
        ALPHA = flow.y*rim*(.46+.47*n);
    } else {
        float density = smoothstep(.16,.76,n)*(1.-smoothstep(.49,1.27,local.y));
        ALBEDO = mix(vec3(.032,.029,.026),vec3(.39,.375,.34),n*n+.16*local.y);
        ALPHA = flow.y*rim*density*.39;
    }
}

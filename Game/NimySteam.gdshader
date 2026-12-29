shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, blend_mix;
#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

varying vec3 local;
varying flat float phase;

void vertex() {
    local=VERTEX;
    phase=fract(UV.x+.29*front_weather.z);
    float drift=phase*phase;
    VERTEX*=.123+.83*phase+.824*drift;
    VERTEX.xz+=WIND_DIRECTION*drift*2.7;
    VERTEX.z+=.151*phase*sin(11.*phase+UV.x*6.28);
    VERTEX.y+=phase*1.85-.44*drift;
}

void fragment() {
    vec2 q=vec2(local.x+.32*local.z,local.y+.64*local.z-.74*phase);
    float big=surface_noise(q*4.6);
    float vapour=.66*big+.34*surface_noise(q*14.+big);
    float rim=smoothstep(.08,.98,dot(VIEW,NORMAL)+.88*(vapour-.5));
    ALBEDO=mix(vec3(.227,.229,.23),vec3(.76,.744,.668),vapour);
    ALPHA=rim*(1.-smoothstep(.016,.986,phase))*(.31+.52*vapour);
}

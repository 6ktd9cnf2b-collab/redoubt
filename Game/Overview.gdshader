shader_type canvas_item;
render_mode unshaded,blend_disabled;
#include "res://GroundScans.gdshaderinc"
uniform sampler2D surface : repeat_disable,filter_nearest;
uniform mat4 plane;
uniform sampler2D shade : repeat_disable,filter_nearest;
uniform sampler2D sun : repeat_disable,filter_nearest;
uniform sampler2D live : repeat_disable,filter_linear;

void fragment() {
    vec2 p=(plane*vec4(UV,0.,1.)).xz;
    vec2 size=vec2(textureSize(live,0));
    vec2 ground=textureLod(surface,UV,0.).rg;
    vec2 world=p+plane[2].xz*ground.x;
    float mask=textureLod(live,(world+.5)/size,0.).r;
    // A changed edge tile must not extend into the cached hinterland
    // when the sampler clamps UVs to the board.
    vec2 edge=abs(world+.5-size*.5)-size*.5;
    mask*=1.-smoothstep(.2,1.4,max(edge.x,edge.y));
    float cloud=cloud_gap(world,front_weather.z);
    vec3 a=textureLod(shade,UV,0.).rgb;
    vec3 b=textureLod(sun,UV,0.).rgb;
    vec3 base=sqrt(mix(a*a,b*b,cloud));
    // The snapshots use the mean reflection. Restore the moving highlight
    // in the same world coordinates as the full ground shader.
    if (ground.y>0.) {
        float glint=water_ripple(rotated(world),TIME)-.5;
        base*=1.+vec3(.17,.18,.19)*ground.y*glint;
    }
    COLOR=vec4(mix(base,textureLod(TEXTURE,UV,0.).rgb,mask),1.);
}

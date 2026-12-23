shader_type canvas_item;
render_mode blend_disabled, unshaded;
#include "res://GroundScans.gdshaderinc"

uniform mat4 world_to_clip;
uniform vec2 pixels;
varying vec3 world;
uniform bool overview;
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 pattern;

void vertex() {
    // The canvas reads XY from the shared ground mesh. CUSTOM0 supplies Z.
    world = vec3(VERTEX, CUSTOM0.x);
    vec4 projected = world_to_clip * vec4(world,1.);
    VERTEX = (projected.xy * vec2(.5,-.5) + .5) * pixels;
    pattern = vec3(field_noise(world.xz*.41),0.,0.);
    if (overview) pattern.yz = vec2(field_noise(world.xz*1.25),field_noise(world.xz*2.2));
}

void fragment() {
    vec2 p = world.xz;
    vec2 other = rotated(p);
    if (overview) {
        // Keep the original basin outline and projected terrain height.
        float water = 0.;
        if (COLOR.b > .04) {
            float grain = texture(loam,p*.54+pattern.xy*.089).b;
            float earth = pattern.z*.44 + clods(p) + grain*.10;
            water = basin_water(p,COLOR.b,pattern,grain,earth,length(fwidth(p)));
        }
        COLOR = vec4(world.y,water,0.,1.);
    } else {
        // Keep the scans independent. Tracks can change their mixing ratio at
        // any time. Reserve zero alpha for the cleared area outside the mesh.
        COLOR = vec4(brightness(earth_scan(p,other,pattern.x)), brightness(grass_scan(p,other,pattern.x)),
            clods(p), world.y + 8.);
    }
}

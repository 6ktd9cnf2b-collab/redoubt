shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, fog_disabled, blend_mix;

#include "res://Grain.gdshaderinc"

uniform sampler2D opaque_depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform vec2 flow;
varying vec3 local;
varying flat vec3 ray;

void vertex() {
    local = VERTEX;
    // One world unit along the orthographic sight line in ellipsoid space.
    ray = inverse(mat3(MODELVIEW_MATRIX))*vec3(0.,0.,-1.);
}

void fragment() {
    // The Blender hull bounds a smooth falloff. Integrate 1-r² only as
    // far as the first roof, tree or patch of ground in each pixel.
    float z = textureLod(opaque_depth,SCREEN_UV,0.).x;
    vec4 end = INV_PROJECTION_MATRIX*vec4(SCREEN_UV*2.-1.,z,1.);
    float limit = VERTEX.z-end.z/end.w;
    float speed2 = dot(ray,ray);
    float mid = -dot(local,ray)/speed2;
    vec3 nearest = local+mid*ray;
    float height = max(0.,1.-dot(nearest,nearest));
    float radius = sqrt(height/speed2);
    float stop = clamp(limit-mid,-radius,radius);
    float path = height*(stop+radius) - speed2*(stop*stop*stop+radius*radius*radius)/3.;
    vec3 p = nearest+ray*((stop-radius)*.5);
    vec2 wind = vec2(.021,.017)*flow.x;
    vec2 uv = vec2(3.8*p.x-1.6*p.z,1.8*p.x+4.3*p.z+.56*p.y)-wind;
    float folds = surface_noise(uv);
    float dust = .54*folds+.30*surface_noise(2.1*uv+folds+.32*wind)
               + .16*surface_noise(5.2*uv-.73*wind);
    // Sunlit dust above the gardens, cooler in the lee of the roofs.
    float sun = smoothstep(.19,.86,dust-.31*p.x+.17*p.z);
    ALBEDO = mix(vec3(.31,.345,.39),vec3(.69,.51,.322),sun);
    ALPHA = flow.y*min(.215,path*(.013+.089*dust*dust));
}

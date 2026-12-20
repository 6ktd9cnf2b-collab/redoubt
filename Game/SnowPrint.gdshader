shader_type spatial;
render_mode cull_disabled, depth_draw_never;
#include "res://HeightField.gdshaderinc"
#include "res://Weather.gdshaderinc"

varying vec3 sky;
varying vec3 point;

void vertex() {
    point = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    // The exported mesh has flat soles. Each vertex follows the exact same
    // terrain triangle as the feet, even across a crater or steep bank.
    VERTEX.y += ground_at(point.xz)-point.y+.006;
    sky = daylight(point.xz,TIME);
}

void fragment() {
    float detail = 1.-smoothstep(.004,.021,length(fwidth(point.xz)));
    float ridge = COLOR.g;
    float tread = field_noise(point.xz*145.);
    ALBEDO = mix(vec3(.044,.067,.088),vec3(.61,.71,.79),COLOR.r*COLOR.r)
             * sky*(1.+detail*.42*(tread-.5));
    NORMAL = normalize(VIEW_MATRIX[1].xyz+vec3(-dFdx(ridge),dFdy(ridge),0.)*detail*.93);
    ROUGHNESS = .78;
    ALPHA = COLOR.b*COLOR.a;
}

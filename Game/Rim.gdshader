shader_type spatial;
#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

#include "res://HeightField.gdshaderinc"
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D soil_scan : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform float chalk;
varying vec3 world;
varying float raised;

void vertex() {
    raised = VERTEX.y;
    world = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
    world.y = ground_at(world.xz)+raised;
    VERTEX.y = world.y - MODEL_MATRIX[3].y;
}

void fragment() {
    vec2 p = world.xz + world.y*vec2(.31,.27);
    vec3 earth = texture(loam,p*1.41).rgb;
    float grit = surface_noise(p*137.);
    float fleck = smoothstep(.69,.94,earth.b);
    vec3 colour = COLOR.rgb;
    if (UV.x < 1.5) {
        colour *= mix(.81,1.13,smoothstep(.0,.03,raised));
        vec3 soil = texture(soil_scan,p*1.57).rgb;
        colour = mix(colour,soil*1.59,UV.x>.5 ? .32 : .63);
        if (UV.x>.5) colour *= chalk;
        colour += vec3(.14,.11,.08)*fleck*chalk;
    }
    ALBEDO = colour * (.37+earth.b*.96+.43*grit) * daylight(world.xz,TIME);
    float relief = earth.b + .21*grit;
    NORMAL = normalize(NORMAL + vec3(-dFdx(relief),dFdy(relief),0.)*.63);
    ROUGHNESS = mix(.62,.95,smoothstep(.0,.032,raised));
}

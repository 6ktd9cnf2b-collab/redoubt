shader_type spatial;
#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

#include "res://HeightField.gdshaderinc"
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D soil_scan : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform float chalk;
uniform sampler2D scorch : repeat_disable, filter_linear;
uniform vec2 extent;
varying vec2 strike;
uniform float burial=0.;
varying vec3 world;
varying float raised;

void vertex() {
    raised = VERTEX.y;
    world = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
    strike=textureLod(scorch,(world.xz+.5)/extent,0.).ra;
    // Unseat the crest facing the second bowl, leaving the far lip intact.
    raised*=1.-.91*smoothstep(.34,.87,strike.x);
    // A displaced debris slot has been shrunk and moved below ground.
    // Reproject only the live instances onto the current height field.
    if (MODEL_MATRIX[1].y>.01) {
        world.y = ground_at(world.xz)+raised-burial;
        VERTEX.y = world.y - MODEL_MATRIX[3].y;
    }
}

void fragment() {
    vec2 p = world.xz + world.y*vec2(.31,.27);
    vec3 earth = texture(loam,p*1.41).rgb;
    // Fade grain before it sparkles while panning at overview scale.
    float fine = somme_ridge ? 1.-smoothstep(.004,.019,length(fwidth(p))) : 1.;
    float grit = mix(.5,surface_noise(p*137.),fine);
    float fleck = smoothstep(.69,.94,earth.b);
    float crest = smoothstep(-.003,.027,raised);
    vec3 colour = COLOR.rgb;
    if (UV.x < 1.5) {
        // Damp clay at the foot of the clods, broken chalk on the crowns.
        vec3 soil = texture(soil_scan,p*1.57).rgb;
        if (somme_ridge) {
            if (UV.x>.5) colour = mix(colour,soil*1.62,.24)*chalk;
            else colour = mix(colour,soil*1.11,.48);
            colour += vec3(.19,.16,.12)*fleck*chalk;
            colour *= mix(.55,1.29,crest);
        } else {
            colour *= mix(.81,1.13,smoothstep(.0,.03,raised));
            colour = mix(colour,soil*1.59,UV.x>.5 ? .32 : .63);
            if (UV.x>.5) colour *= chalk;
            colour += vec3(.14,.11,.08)*fleck*chalk;
        }
    }
    float fresh=strike.y*smoothstep(.015,.16,strike.x);
    colour*=1.+fresh*mix(-.36,.41*chalk,crest);
    ALBEDO = colour * (.37+earth.b*.96+.43*grit) * landscape_light(world.xz,CAMERA_VISIBLE_LAYERS);
    float relief = earth.b + .21*grit;
    NORMAL = normalize(NORMAL + vec3(-dFdx(relief),dFdy(relief),0.)*(somme_ridge ? .23+.46*fine : .63));
    ROUGHNESS = somme_ridge ? mix(.48,.92,crest) : mix(.62,.95,smoothstep(.0,.032,raised));
    ROUGHNESS-=.19*fresh*(1.-crest);
}

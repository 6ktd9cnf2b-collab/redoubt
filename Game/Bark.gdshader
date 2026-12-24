shader_type spatial;
render_mode cull_disabled;
#include "res://Weather.gdshaderinc"

uniform sampler2D bark : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D scorch : repeat_disable, filter_linear;
uniform vec2 extent;
varying flat vec2 injury;
varying vec3 local;
varying flat float phase;

void vertex() {
    local = VERTEX;
    injury=textureLod(scorch,(MODEL_MATRIX[3].xz+.5)/extent,0.).rb;
    float broken=injury.x*smoothstep(.22,.91,local.y);
    // Keep the stump at its rule cell. A splintered crown never blocks
    // an adjacent passage and only actual visible flames leave charcoal.
    // A snapped bough droops on one side before the crown is stripped.
    float split=smoothstep(.32,.68,injury.x)*smoothstep(.05,.29,length(local.xz));
    VERTEX.y*=1.-.83*broken;
    VERTEX.y-=.23*split*smoothstep(.19,.62,local.y);
    if (UV.x>2.5 && injury.x>.51) VERTEX=vec3(0.);
    VERTEX.xz*=1.-.57*broken;
    phase = dot(MODEL_MATRIX[3].xz,vec2(4.36,8.52));
    if (UV.x > 2.5) {
        float breeze = wind_gust(MODEL_MATRIX[3].xz,TIME) + .28*sin(3.*TIME+phase+VERTEX.y*3.);
        if (injury.x<=.51) VERTEX.xz += wind_offset(MODEL_MATRIX,.0076*(breeze+.46));
    }
}

void fragment() {
    if (!FRONT_FACING) NORMAL = -NORMAL;
    vec3 tint = COLOR.rgb*(1.-.83*injury.y);
    float close = 1. - smoothstep(.006,.026,length(fwidth(local)));
    if (UV.x > 2.5) {
        BACKLIGHT = tint*.59;
        tint *= .93+.12*sin(phase+local.y*9.);
    } else if (UV.x > 1.5) {
        float rings = sin(321.*length(local.xz)+8.*local.y);
        tint = mix(tint,vec3(.46,.252,.098),.46)*(.85+.13*close*rings);
    } else {
        float grain = texture(bark,UV+fract(phase)).b;
        float patch = field_noise(vec2(local.x+local.z,local.y)*9.+phase);
        float fissure = smoothstep(.21,.69,grain);
        tint *= (.32+1.07*fissure+.39*patch);
        tint = mix(tint, vec3(.154,.151,.078),smoothstep(.74,.96,patch)*.49);
        float torn=smoothstep(.34,.67,injury.x)*smoothstep(.23,.7,local.y);
        tint=mix(tint,vec3(.47,.27,.11),torn*smoothstep(.26,.65,grain)*(1.-injury.y));
        float relief = grain+.21*patch;
        NORMAL = normalize(NORMAL + vec3(-dFdx(relief),dFdy(relief),0.)*close*1.15);
    }
    ALBEDO = tint * landscape_light(NODE_POSITION_WORLD.xz,CAMERA_VISIBLE_LAYERS);
    EMISSION = ALBEDO*.086;
    if (UV.x>3.5) {
        // Thin, sunlit tips of the surviving orchard leaves.
        EMISSION += tint*vec3(.89,.59,.19)*smoothstep(.67,1.34,local.y);
    }
    ROUGHNESS = .93;
}

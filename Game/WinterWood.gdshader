shader_type spatial;
render_mode cull_disabled;
#include "res://Weather.gdshaderinc"

uniform sampler2D bark : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D slate : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D drift : repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 point;
varying vec3 sky;

void vertex() {
    point = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    sky = daylight(point.xz,TIME);
    // Snow-laden needles barely move. Rocks, trunks and snow stay fixed.
    if (UV.x>1.5 && UV.x<2.5) {
        VERTEX.xz += wind_offset(MODEL_MATRIX,.0032*(wind_gust(MODEL_MATRIX[3].xz,TIME)+.46));
    }
}

void fragment() {
    if (!FRONT_FACING) NORMAL = -NORMAL;
    float close = 1.-smoothstep(.004,.028,length(fwidth(point)));
    vec2 side = vec2(point.x+.71*point.z,point.y)*2.44;
    vec3 grain = texture(bark,side).rgb;
    float relief = grain.b;
    vec3 tint = COLOR.rgb;
    ROUGHNESS = .94;
    if (UV.x>2.5) {
        vec3 rock = texture(slate,point.xz*1.79+point.y*vec2(.66,2.1)).rgb;
        relief = rock.b;
        tint *= .44+1.23*relief;
        ROUGHNESS = .65;
    } else if (UV.x>1.5) {
        float tips = field_noise(point.xz*111.);
        tint *= .79+.29*grain.b+.68*(tips-.5)*close;
        BACKLIGHT = tint*.36;
    } else if (UV.x>.5) {
        relief = texture(drift,point.xz*1.8).b;
        tint *= .83+.28*relief;
        ROUGHNESS = .86;
    } else {
        tint *= .41+1.17*grain.b;
    }
    NORMAL = normalize(NORMAL+vec3(-dFdx(relief),dFdy(relief),0.)*close*.77);
    ALBEDO = tint*sky;
}

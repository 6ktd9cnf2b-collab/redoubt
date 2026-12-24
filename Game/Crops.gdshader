shader_type spatial;
render_mode cull_disabled;
#include "res://Weather.gdshaderinc"
#include "res://HeightField.gdshaderinc"
uniform sampler2D scorch : repeat_disable, filter_linear;
uniform vec2 extent;
varying vec3 sun;

void vertex() {
    vec3 p=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec3 wear=textureLod(scorch,(p.xz+.5)/extent,0.).rgb;
    float standing=1.-.91*smoothstep(.04,.77,max(wear.x,wear.y));
    if (MODEL_MATRIX[1].y>.01 && UV.x>13.) {
        float h=VERTEX.y;
        VERTEX.xz+=wind_offset(MODEL_MATRIX,max(h,0.)*(.13*wind_gust(p.xz,TIME)+.48*(1.-standing)));
        VERTEX.y=(ground_at(p.xz)-MODEL_MATRIX[3].y)/MODEL_MATRIX[1].y+h*standing;
    }
    if (UV.x<13.) {
        VERTEX.xz+=wind_offset(MODEL_MATRIX,.36*wear.x*max(0.,VERTEX.y));
        VERTEX.y*=1.-.97*smoothstep(.08,.81,wear.x);
    }
    sun=daylight(p.xz,TIME)*(1.-.43*wear.x)*(1.-.82*wear.b);
}

void fragment() {
    if (!FRONT_FACING) NORMAL=-NORMAL;
    ALBEDO=COLOR.rgb*sun;
    BACKLIGHT=ALBEDO*(UV.x>13. ? .46 : .06);
    ROUGHNESS=.89;
}

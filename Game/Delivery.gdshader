shader_type spatial;
#include "res://Weather.gdshaderinc"
uniform float step_phase;
uniform float roll;
varying vec3 tint;

void vertex() {
    int part=int(round(UV.y));
    if (part==4) {
        float a=-roll/.139;
        vec2 hub=vec2(-.32,.145);
        VERTEX.xy=hub+mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)))*(VERTEX.xy-hub);
    } else if (part==1) {
        VERTEX.y+=.007*cos(2.*step_phase);
    } else if (part>1) {
        float offset=part<4 ? (part==2 ? 0. : PI) : float(part-5)*PI*.5;
        float stride=step_phase+offset;
        float hip=part<4 ? .179 : .245;
        float bend=clamp(1.-VERTEX.y/hip,0.,1.);
        VERTEX.x+=sin(stride)*bend*(part<4 ? .084 : .119);
        VERTEX.y+=max(0.,cos(stride))*.054*bend;
    }
    tint=daylight(MODEL_MATRIX[3].xz,TIME)*COLOR.rgb;
}

void fragment() {
    ALBEDO=tint;
    EMISSION=tint*.12;
    ROUGHNESS=.84;
}

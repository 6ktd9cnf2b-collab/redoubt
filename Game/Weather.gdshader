shader_type canvas_item;
render_mode unshaded;
uniform float phase;
uniform bool rain;

float hash(vec2 p) {
    vec3 q = fract(vec3(p.xyx)*vec3(.1031, .1030, .0973));
    q += dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}

float drops(vec2 p, float speed) {
    p.x += p.y*.23;
    p.y -= speed*phase;
    p /= vec2(25.,67.);
    float seed = hash(floor(p));
    vec2 d = fract(p)-vec2(.1+.8*seed,.5);
    return (1.-smoothstep(.005,.042,abs(d.x)))*(1.-smoothstep(.01,.15,abs(d.y)))*seed;
}

void fragment() {
    vec2 p = FRAGCOORD.xy;
    if (rain) {
        float wet = drops(p,458.) + drops(p*1.53+19.,349.);
        COLOR=vec4(mix(vec3(.15,.23,.31),vec3(.80,.89,.94),min(1.,wet*3.)), .09+wet*.28);
    } else {
        float mist = sin(p.y*.025 + sin(p.x*.008-phase*.63) + phase*.34);
        COLOR=vec4(.76,.82,.83,.21+mist*.044);
    }
}

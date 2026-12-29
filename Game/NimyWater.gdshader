shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

// The water is opaque. Only the atmosphere and the public bridge spans
// are reflected, no second camera that could disclose a hidden unit.
uniform float canal_y;
uniform float edge;
uniform vec3 axes;
uniform vec3 spans;
uniform float pivot;
varying vec3 world;

void vertex() {
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}

float band(vec2 p, vec2 half_size) {
    vec2 gap=abs(p)-half_size;
    return 1.-smoothstep(-.036,.23,max(gap.x,gap.y));
}

void fragment() {
    vec2 p=world.xz-vec2(0.,canal_y);
    float t=front_weather.z;
    vec2 current=vec2(p.x-.061*t,p.y+.024*t);
    float swell=surface_noise(current*vec2(.72,2.1));
    float wave=surface_noise(current*vec2(3.1,13.)+swell*1.35);
    float fine=1.-smoothstep(.012,.069,length(fwidth(p)));
    vec2 at=p*vec2(6.14,31.)+vec2(.21,-.37)*t+wave*1.21;
    float riffle=surface_noise(at);
    float crease=surface_noise(at*vec2(2.16,-2.61)+vec2(.31,-.23)*t);
    float chop=sin(41.*current.y+2.81*wave+5.23*swell+4.46*riffle+1.41*crease+.14*t);
    float slope=(wave-.5)*.11+fine*((riffle-.5)*.24+.043*chop+.081*(crease-.5));
    vec3 n=normalize(vec3(.057*(swell-.5)+.41*slope,1.,slope));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    float distance_out=max(-.5-p.x,p.x-edge);
    float shore=1.-smoothstep(1.71,2.52,abs(p.y)+.066*wave);
    vec3 incoming=(INV_VIEW_MATRIX*vec4(-VIEW,0.)).xyz;
    vec3 ray=reflect(incoming,n);
    float glitter=pow(max(0.,dot(ray,normalize(vec3(-.21,.79,.55)))),38.);
    vec2 offset=incoming.xz*.49+vec2(wave-.5,slope)*vec2(.155,.64);
    vec2 q=p+offset;
    float shade=band(q-vec2(axes.x,0.),vec2(.48,2.49))*spans.x;
    shade=max(shade,band(q-vec2(axes.y,0.),vec2(1.,2.49))*spans.y);
    float a=spans.z;
    mat2 turn=mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)));
    q=turn*(q-vec2(axes.z,pivot))+vec2(0.,pivot);
    shade=max(shade,band(q,vec2(.97,2.49))*step(0.,a));
    float bank_light=1.-smoothstep(.005,.126,abs(abs(p.y)+.021*wave-2.37));
    vec3 sky=mix(vec3(.143,.24,.286),vec3(.39,.515,.595),.28+.46*swell+.26*wave);
    vec3 silt=mix(vec3(.041,.077,.046),vec3(.029,.092,.098),shore);
    float fresnel=pow(1.-clamp(dot(NORMAL,VIEW),0.,1.),2.);
    vec3 colour=mix(silt,sky,(.116+.38*fresnel+.066*wave+.023*riffle)*(.66+.34*shore));
    colour*=.82+.34*wave+fine*(.22*(riffle-.5)+.123*chop);
    colour*=1.-.5*shade;
    colour+=vec3(.208,.225,.176)*bank_light*(.23+.46*riffle);
    colour+=vec3(.33,.282,.235)*glitter*(1.-shade)*(.15+.65*riffle);
    float crest=smoothstep(.59,.86,.54*riffle+.23*crease+.23*wave+.13*chop);
    colour+=vec3(.081,.095,.092)*crest*fine*(1.-shade);
    colour*=mix(1.,.51,smoothstep(0.,25.,distance_out));
    ALBEDO=colour*landscape_light(world.xz,CAMERA_VISIBLE_LAYERS);
    SPECULAR=.21;
    METALLIC=.018;
    ROUGHNESS=.402+.128*shade+.082*wave;
}

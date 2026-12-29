shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
#include "res://Weather.gdshaderinc"
#include "res://HeightField.gdshaderinc"

#include "res://Outskirts.gdshaderinc"

uniform vec2 extent;
uniform sampler2D soil : repeat_enable, filter_linear_mipmap;
uniform bool winter;
uniform bool scarred;
uniform vec3 eye;
uniform vec4 mist : source_color;
uniform vec4 fog_depth=vec4(47.,82.,.87,0.);
varying vec2 point;
varying vec3 light;
varying float distance_out;
varying float haze;

void vertex() {
    float depth=VERTEX.z;
    distance_out=depth*length(MODEL_MATRIX[2].xyz);
    VERTEX.x*=1.+2.*distance_out/length(MODEL_MATRIX[0].xyz);
    point=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
    vec2 edge=clamp(point,vec2(-5.4),extent+4.4);
    float h=ground_at(edge);
    float rolling=field_noise(point*.096)+.43*field_noise(point*.22);
    // Start just beneath the outer bevel. The rising slope hides the end
    // of the fine terrain, even when the map is viewed from behind.
    VERTEX.y=h+mix(-.27,.17,smoothstep(.0,.83,distance_out))
        +smoothstep(1.,9.,distance_out)*(rolling-.69)*(winter ? 2.5 : 1.28);
    if (nimy.x>0.) {
        float bank=abs(point.y-nimy.x);
        float canal=-.83+.83*smoothstep(1.95,2.88,bank);
        VERTEX.y=mix(canal,VERTEX.y,smoothstep(2.88,3.8,bank));
        VERTEX.y=mix(-.13,VERTEX.y,smoothstep(.97,1.58,abs(point.x-nimy.y)));
    }
    light=landscape_light(point,CAMERA_VISIBLE_LAYERS)*mix(1.,.64+.46*rolling,smoothstep(1.,9.,distance_out));
    // The cropped field camera moves vertically relative to the window.
    // Keep depth fog anchored at the window camera for both exposures.
    float depth_fog=smoothstep(fog_depth.x,fog_depth.y,length(vec3(point.x,VERTEX.y,point.y)-eye));
    haze=pow(depth_fog,fog_depth.z)*fog_depth.w*(1.-smoothstep(0.,39.,distance_out));
    // The orthographic near plane can cross the foreground outside the
    // playable map during a turn. Only clamp depth on the distant strips.
    POSITION=PROJECTION_MATRIX*MODELVIEW_MATRIX*vec4(VERTEX,1.);
    POSITION.z=clamp(POSITION.z,.0001,.9999);
}

void fragment() {
    ALBEDO=mix(distant_field(soil,point,light,distance_out,winter,scarred),mist.rgb,haze);
}

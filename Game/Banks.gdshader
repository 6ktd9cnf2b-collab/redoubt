shader_type spatial;
uniform bool timber;
uniform sampler2D surface_map : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
varying vec3 local;
varying vec3 pigment;
varying vec2 soil_uv;
varying flat float phase;
varying vec3 sky;
#include "res://Weather.gdshaderinc"

void vertex() {
    pigment = COLOR.rgb;
    local = VERTEX;
    vec3 world = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
    // Let damp patches cross the joints between neighbouring boards. The
    // oblique projection keeps the loam visible on upright timbers too.
    soil_uv = world.xz * 1.41 + world.y * vec2(.93,.81);
    phase = dot(MODEL_MATRIX[3].xz,vec2(8.13,11.38));
    sky = landscape_light(MODEL_MATRIX[3].xz,CAMERA_VISIBLE_LAYERS);
}

void fragment() {
    float pixel = length(fwidth(local));
    float close = 1. - smoothstep(.018, .15, pixel);
    float shade = .91 + .23 * local.y;
    float soil = texture(loam,soil_uv).b - .5;
    float mud;
    vec3 dye = pigment;
    float wet = 0.;
    float metal = 0.;
    float relief;
    if (timber) {
        // Each Blender component supplies its own grain direction. The
        // horizontal faces of the steps share the grain of their front edge.
        vec2 plank = UV.x < .5 ? vec2(local.y,local.x+.51*local.z)
                              : vec2(local.x,local.z+.77*local.y);
        vec2 uv = plank*vec2(1.48,2.1) + vec2(phase*.173,phase*.24);
        vec3 wood = texture(surface_map,uv).rgb - .5;
        metal = 1.-step(.35,abs(UV.x-2.));
        float tie = step(2.5,UV.x);
        float board = 1.-step(.5,abs(UV.y-1.));
        float tread = (1.-step(.5,abs(UV.y-2.)))*step(.5,UV.x)*(1.-step(1.5,UV.x));
        // Dark waterline on the walls. On the floor the centre is worn
        // clean by boots while soil builds up along the edges of the walk.
        float line = local.y + .082*wood.b + .21*soil;
        float flank = smoothstep(.065,.245,abs(local.x)-.08*soil);
        wet = mix(1.-smoothstep(-.05,.205,line),.44+.43*flank,board);
        mud = mix(1.-smoothstep(-.035,.112,line),flank,board);
        mud *= .86*(1.-metal);
        float scuff = tread*(1.-smoothstep(.052,.15,abs(local.x)));
        float bleach = smoothstep(.24,.43,line) * (1.-metal);
        dye = mix(dye,vec3(.39,.326,.237),.24*bleach);
        float grit = wood.b*1.95 + wood.g*.65 + wood.r*.28;
        shade = 1.06 + grit*close - .30*wet + .34*scuff;
        shade += .18*(1.-smoothstep(.001,.004,pixel))*tie*cos(1048.*(local.x+.61*local.y));
        shade = mix(shade,1.18+wood.b,metal);
        if (UV.y>3.5) {
            // Only the runners touch the mud. The raised lid is dry and worn.
            mud *= .35*(1.-smoothstep(.0,.034,local.y));
            wet *= .43;
            shade *= 1.21+.28*smoothstep(.094,.139,local.y);
        } else if (UV.y>2.5) {
            // The sawn ends catch the light above the dark wet footing.
            float cap = smoothstep(.374,.434,local.y);
            float rings = sin(195.*plank.y+wood.r*9.+phase);
            shade *= 1.26-.26*cap+.14*close*rings;
            shade *= 1.+cap*(1.15*soil+.18*sin(phase));
            dye *= vec3(1.13,1.06,.96);
        }
        relief = wood.b*(1.16-.93*metal);
    } else {
        vec2 uv = vec2(local.z,local.x+.66*local.y) + vec2(.11,.29)*phase;
        vec3 folds = texture(surface_map,uv*.51).rgb - .5;
        uv = uv*1.29 + folds.rg*.072;
        vec3 cloth = texture(surface_map,uv).rgb - .5;
        float seam = abs(local.y-.042*local.x*local.z);
        float thread = smoothstep(.1,.8,cos(local.z*112.+phase))*(1.-smoothstep(.009,.032,pixel));
        float stain = smoothstep(-.29,.29,soil+.41*folds.b);
        shade += .09*sin(phase)+1.08*cloth.b+.34*cloth.r+.67*folds.b;
        shade *= .75+.44*stain;
        shade *= .78+.22*smoothstep(.0,.24,.52-abs(local.z));
        shade -= (.32-.51*thread*close)*(1.-smoothstep(.008,.045,seam));
        wet = (1.-smoothstep(-.39,.24,local.y+cloth.b*.31+soil*.41))*.68;
        mud = wet*(1.-stain);
        relief = cloth.b+folds.b*.69+.18*thread*exp(-seam*22.);
    }
    relief = mix(relief,soil,mud);
    NORMAL = normalize(NORMAL+vec3(-dFdx(relief),dFdy(relief),0.)*close*.72);
    ALBEDO = mix(dye*max(.08,shade),vec3(.091,.067,.045)*(1.+soil),mud) * sky;
    METALLIC = .55*metal;
    ROUGHNESS = .92 - wet*.46 - .24*metal;
}

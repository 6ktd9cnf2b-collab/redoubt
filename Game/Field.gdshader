shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
#include "res://Weather.gdshaderinc"

// Per-instance motion leaves the earthwork, timber and ground winch stationary.
uniform sampler2D wood_map : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D cloth_map : repeat_enable, filter_linear_mipmap_anisotropic;
uniform bool concrete;
uniform sampler2D stone_map : repeat_enable, filter_linear_mipmap_anisotropic;
uniform bool gold_team;
uniform bool open_windows;
#include "res://Ensign.gdshaderinc"
#include "res://Subsidence.gdshaderinc"
#include "res://Ordnance.gdshaderinc"
instance uniform float damage = 0.;
instance uniform float swivel = 0.;
instance uniform float collapse = 0.;
varying vec3 local;
varying vec3 dye;
varying vec2 weave;
varying flat float finish;
varying flat float airframe;

void vertex() {
    local = VERTEX;
    dye = COLOR.rgb;
    weave = UV2;
    finish = UV.x;
    if (finish>24.5) {
        if (ensign!=1) VERTEX = vec3(0.);
        finish = 1.;
    }
    int group = int(UV.y + .5);
    airframe = group == 4 || group == 5 ? 1. : 0.;
    if (group == 7) fly_flag(VERTEX,NORMAL,dye.rg,1.,wind_gust(MODEL_MATRIX[3].xz,TIME));
    // Muzzle meshes use the same paint index as illuminated windows.
    if (group == 13 || group == 18) finish = group == 13 ? 25. : 26.;
    if (group == 8 && open_windows) VERTEX = vec3(0.);
    if (group == 5) {
        mat2 spin = mat2(vec2(cos(swivel), sin(swivel)), vec2(-sin(swivel), cos(swivel)));
        VERTEX.xy = spin * VERTEX.xy;
        NORMAL.xy = spin * NORMAL.xy;
    }
    if (group == 6) {
        VERTEX.z += .135 * sin(drift.x * .63) * max(0., local.x - .345);
        VERTEX.y += .044 * sin(drift.y) * max(0., local.x - .345);
    }
    if (group == 9) {
        vec2 hub = vec2(drift.y, -.033);
        float c = cos(drift.x), s = sin(drift.x);
        mat2 roll = mat2(vec2(c, -s), vec2(s, c));
        VERTEX.yz = hub + roll * (VERTEX.yz - hub);
        NORMAL.yz = roll * NORMAL.yz;
    }
    if (concrete && group>=30) {
        // Whole slabs, arches and their rubble share the damage of this work.
        if (group>=38) {
            if (damage<.18+.19*float(group-38)) VERTEX=vec3(0.);
        } else if (group>=35) {
            if (damage>=.18+.19*float(group-35)) VERTEX.y-=.42+.07*sin(5.*local.x);
        } else if (group>=33) {
            if (damage<.18+.19*float(group-33)) VERTEX=vec3(0.);
        } else if (damage>=.18+.19*float(group-30)) {
            float fall=group==30 ? .54 : .78;
            VERTEX.z+=.32*max(0.,VERTEX.y);
            VERTEX.y*=1.-fall+.11*sin(8.*local.x);
        }
    } else if (group >= 10) operate_weapon(VERTEX,NORMAL,group,COLOR.a);
    if (group == 1 || group >= 9) {
        mat2 spin = mat2(vec2(cos(swivel), -sin(swivel)), vec2(sin(swivel), cos(swivel)));
        VERTEX.xz = spin * VERTEX.xz;
        NORMAL.xz = spin * NORMAL.xz;
    }
    if (group == 2) {
        VERTEX.y += collapse * (.81 * (2.37 - local.y) + .14 * local.z + .052 * sin(local.z * 26.));
        VERTEX.xz *= 1. - collapse * .37;
        VERTEX += drift;
    }
    if (group == 3)
        VERTEX += (drift + vec3(0., collapse * .77, 0.)) * clamp((VERTEX.y - .15) / 1.27, 0., 1.);
    cave_in(VERTEX,group == 7);
}

float hash(vec3 p) {
    p = fract(p * vec3(.1031, .11369, .13787));
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}

float noise(vec3 p) {
    vec3 i = floor(p);
    vec3 f = smoothstep(vec3(0.), vec3(1.), fract(p));
    vec3 x = vec3(1,0,0), y = vec3(0,1,0), z = vec3(0,0,1);
    float a = mix(mix(hash(i),hash(i+x),f.x), mix(hash(i+y),hash(i+x+y),f.x),f.y);
    float b = mix(mix(hash(i+z),hash(i+x+z),f.x), mix(hash(i+y+z),hash(i+x+y+z),f.x),f.y);
    return mix(a,b,f.z);
}

// Shared paint stencil. Each surface supplies its own projection.
vec3 insignia(vec3 cloth, bool british, vec2 uv, float aa, float wear) {
    vec3 white = vec3(.87,.824,.695);
    if (british) {
        float r = length(uv);
        vec3 badge = mix(vec3(.019,.051,.155), white, stripe(r - .164, aa));
        badge = mix(badge, vec3(.51,.029,.016), stripe(r - .082, aa));
        return mix(cloth, badge, wear * stripe(r - .246, aa));
    }
    vec2 q = abs(uv);
    float extent = max(q.x, q.y), inner = min(q.x, q.y);
    float edge = max(extent - .211, inner - .043 - 1.91 * extent * extent);
    vec3 badge = mix(white, vec3(.012,.014,.013), stripe(edge, aa));
    return mix(cloth, badge, wear * stripe(edge - .018, aa));
}

void fragment() {
    int m = int(finish + .5);
    float px = max(.0001, length(fwidth(local)));
    float close = 1. - smoothstep(.003, .027, px);
    float broad = noise(local * 17.);
    float grit = mix(.5, noise(local * 124.), close);
    float thread = mix(.5, hash(floor(local * 731.)), 1. - smoothstep(.0008, .005, px));
    vec3 base = dye;
    float rough = .87;
    float metal = 0.;
    float relief = (grit - .5) * .61 + (thread - .5) * .23;
    float fade = .74 + .28 * broad + .21 * grit + .12 * thread;
    if (m == 23) {
        base = flag_colour(dye.rg, min(.038,px*1.12));
        float cloth = texture(cloth_map,dye.rg*vec2(3.,1.5)).b - .5;
        fade = .99 + .43*cloth + .06*(thread-.5);
        relief = .5*cloth;
        EMISSION = .106*base;
    } else if (m == 24) {
        base = gold_team ? vec3(.65,.231,.036) : vec3(.067,.321,.544);
    } else if (m == 0) {
        float grain = noise(vec3(local.x * 26., local.y * 359., local.z * 148.) + broad * 1.6);
        float wood = texture(wood_map,vec2(local.x+.28*local.y,local.z+local.y)*1.57).b - .5;
        fade *= .65 + .72 * grain + wood * close;
        relief += wood*.91;
        relief += grain * .36;
        rough = .73;
    } else if (m == 1) {
        float edge = min(weave.x, 1. - weave.x);
        float hem = 1. - smoothstep(.0, .08, abs(weave.y));
        float folds = sin(local.z * 149. + 2. * grit + 3. * broad + local.x * 126.);
        float fiber = sin(local.x * 773. + local.z * 361.) * sin(local.y * 926. + local.z * 319.);
        float detail = 1. - smoothstep(.0008,.005, px);
        float stain = smoothstep(.37,.84, .64 * broad + .36 * grit);
        fade *= .89 + .09 * folds * close + .12 * detail * fiber + .42 * (thread - .5);
        if (edge > 0.) {
            fade *= .73 + .27 * smoothstep(.015,.16,edge) - hem * .31;
            relief += .24 * hem;
        }
        base = mix(base, vec3(.092, .058, .026), stain * .41);
        float linen = texture(cloth_map,vec2(local.x+local.y,local.z-local.y)*4.7).b - .5;
        fade += .61*linen*close;
        relief += folds * .18 + .12 * fiber * detail + .56*linen;
    } else if (m == 2 || m == 3) {
        float chip = smoothstep(.71,.95, grit * .54 + thread * .32 + broad * .14);
        vec3 oxide = vec3(.203, .098, .049);
        base = mix(base, oxide, smoothstep(.57, .81, .59 * broad + .41 * grit) * .54);
        base = mix(base, vec3(.39,.342,.26), chip * .78);
        float scratches = noise(local * vec3(44., 471., 281.));
        base += vec3(.056,.05,.039) * close * smoothstep(.71, .97, scratches);
        rough = .34 + .21 * grit + .16 * broad;
        metal = m == 2 ? .35 : .64;
        relief *= .36;
    } else if (m == 4) {
        fade *= .34 + .73 * grit + .56 * thread;
    } else if (m == 6) {
        float row = sin(789. * local.y + sin(local.x * 204. + local.z * 188.));
        fade *= .87 + .31 * row * close;
        relief += .25 * row;
    } else if (m == 15 || m == 16) {
        // Stretcher bond, recessed lime mortar and fragments of broken render.
        // A stable offset per wall keeps adjacent houses and ruins from
        // repeating the same chipped edge or runoff streak.
        float wall = fract(dot(NODE_POSITION_WORLD.xz,vec2(.371,.619)));
        vec2 face = vec2(local.x + local.z, local.y);
        vec2 joint = face / vec2(.071, .026) + .061 * (grit - .5);
        joint.x += .5 * mod(floor(joint.y), 2.);
        vec2 edge = abs(fract(joint) - .5);
        float mortar = stripe(min((.5 - edge.x) * .071, (.5 - edge.y) * .026) - .00167, px * .44);
        float block = hash(vec3(floor(joint), 2.71+wall));
        float lime = broad * .74 + grit * .21 + thread * .05
            - .17 * damage - .12 * (1.-smoothstep(.05,.4,local.y)) + .12*(wall-.5);
        float plaster = m == 16 ? smoothstep(.389,.433,lime) : 0.;
        vec3 clay = m == 15 ? base : vec3(.32,.106,.055);
        clay *= .71 + .56 * block;
        mortar = mix(mortar, .14, smoothstep(.002,.016,px));
        base = mix(mix(clay, vec3(.452,.364,.266), mortar * .83), base, plaster);
        float rain = noise(vec3(face.x * 91.,face.y * 6.,9.2+wall*4.));
        float damp = 1.-smoothstep(.028,.168,face.y+.12*(rain-.5)+.07*(broad-.5));
        float soot = smoothstep(.38,.72,.69*rain+.31*broad) * min(1.,damage*1.8);
        base *= mix(vec3(1.),vec3(.55,.65,.63),damp);
        base = mix(base,vec3(.036,.030,.024),soot*.6);
        fade *= (.66 + .33 * rain + .28 * broad) * (.8 + .35 * grit);
        relief = .51 * relief + .54 * plaster - .46 * mortar * (1. - plaster);
        if (m == 16 && damage > 0.) {
            // A chalky lip catches light above the recessed, flaking edge.
            float lip = (1.-smoothstep(.008,.04,abs(lime-.432)))*close;
            float pit = (1.-smoothstep(.009,.051,abs(lime-.377)))*close;
            float split = abs(local.x-.146+.28*(wall-.5)+.32*(local.y-.213)+.039*(broad-.5)+.011*(grit-.5));
            float crack = stripe(split-.0034,px*.62)*smoothstep(.061,.191,local.y);
            fade *= 1.+.49*lip-.32*pit-.64*crack;
            relief += .27*lip-.19*pit-.52*crack;
        }
        rough = .95 - .23*damp;
    } else if (m == 17 || m == 18) {
        float streak = noise(local * vec3(137., 13., 15.));
        float moss = smoothstep(.57,.84, .64 * broad + .36 * grit);
        if (m == 18) {
            float groove = sin(local.x * 223.);
            fade *= .90 + .21 * close * groove + .21 * streak;
            base = mix(base,vec3(.244,.094,.035),moss * .67);
            relief = relief * .28 + groove * close * .59;
            metal = .41;
            rough = .54;
        } else {
            base = mix(base, vec3(.134,.147,.059), moss * .39);
            // The broken edges of the eight stepped courses in scenery.py
            // run along these same mortar joints, also in the distant mesh.
            vec2 tile = vec2(local.x/.064,abs(local.z)/.045);
            tile.x += .5*mod(floor(tile.y),2.);
            vec2 edge = (.5-abs(fract(tile)-.5))*vec2(.064,.045);
            float detail = 1.-smoothstep(.013,.041,px);
            float joint = stripe(min(edge.x,edge.y)-.0021,px*.4);
            float fired = hash(vec3(floor(tile),.37));
            float wear = smoothstep(.58,.85,grit*.45+streak*.55);
            fade *= .66+.31*streak+.26*grit+detail*(.49*(fired-.5)-.44*joint);
            base = mix(base,vec3(.33,.263,.173),wear*.24);
            relief += (.21*fired-.42*joint)*detail;
            rough = .71+.17*wear;
        }
    } else if (m == 19) {
        float grain = noise(vec3((local.x+local.z)*17., local.y*462.+broad*3.1, 2.4));
        float knot = smoothstep(.63,.91,.7*grit+.3*broad);
        base = mix(base,vec3(.111,.061,.028),knot*.78);
        fade *= .56 + .81 * grain + .13 * thread;
        relief += grain * .45;
    } else if (m == 20) {
        float dirt = smoothstep(.55,.78,broad*.61+grit*.39);
        base = mix(base,vec3(.096,.073,.051),dirt*.58);
        rough = .23 + dirt*.41;
        relief *= .13;
    } else if (m == 21) {
        fade *= .61 + .64 * grit + .21 * thread;
    } else if (m == 25 || m == 26) {
        // The modelling pass grades each ray from 1 at the bore to .37
        // at the tip. Retain the amber fringe around the white-hot core.
        float heat = smoothstep(.39,1.,dye.r);
        vec3 core = m == 25 ? vec3(2.4,1.66,.86) : vec3(2.9,1.62,.66);
        base *= .18;
        EMISSION = mix(vec3(.86,.119,.012),core,heat*heat);
        rough = .42;
    } else if (m == 22) {
        EMISSION = vec3(.67,.319,.082) * (1. - damage);
        rough = .38;
    } else if (m == 14) {
        float tracks = abs(abs(local.z - .228) - .056);
        float wheels = 1. - smoothstep(.004, .028, tracks + .009 * grit);
        float grass = noise(local * vec3(24., 83., 204.));
        base = mix(base, vec3(.19,.109,.055), wheels * .86);
        fade *= .42 + .83 * grass + .31 * grit + .29 * thread;
        relief += .48 * grass;
    } else if (m >= 9) {
        bool blue = m == 9 || m == 11;
        if (m == 9 || m == 10) {
            float x = abs(local.x);
            bool upper = local.y > 0.;
            float z = local.z + (upper ? .198 : .123) - (blue ? 0. : .029) * x;
            float ribs = smoothstep(.79,.99,cos(x*108.33));
            float seam = stripe(abs(z - .088) - .0016, px) * smoothstep(.34,.37,x);
            float stitch = sin(1000.*z) * ribs * close;
            fade *= .958 + .09 * ribs * close - .49 * seam + .054 * stitch;
            relief = relief * .38 + .13 * ribs;
            float scale = upper ? 1.88 : 2.08;
            base = insignia(base, blue, vec2(x - (upper ? .651 : .57), z) * scale,
                min(.046, px * scale * .55), .91 + .085 * grit);
        } else if (m == 11 || m == 12) {
            bool tail = local.y > .05 && local.z > .526;
            float k = tail ? 3.84 : 3.39;
            vec2 uv = tail ? local.zy - vec2(.658,.114) : local.zy - vec2(.265,0.);
            float seams = smoothstep(.97,.997,cos(54. * local.z));
            if (!blue && !tail) {
                fade *= .76 + .41 * noise(local * vec3(146.,224.,21.) + grit) - .22 * seams * close;
            }
            base = insignia(base, blue, uv*k, min(.06,px*k*.55), .93 + .065 * grit);
        } else {
            if (local.z < .624) base = vec3(.019,.051,.155);
            if (local.z > .686) base = vec3(.51,.029,.016);
        }
        rough = .59 + .16 * grit;
        relief *= .54;
    } else if (m >= 7) {
        float angle = atan(local.y - 2.37 + .161 * local.z, local.x);
        float seam = pow(abs(cos(10. * angle)), 68.);
        float wrinkles = sin(angle * 74. + 2.4 * broad + local.z * 21.) * close;
        float a = atan(local.y - 2.37 + .161 * local.z, abs(local.x) + .00001);
        base = insignia(base, m == 7, vec2(local.z + .069, (a - .49) * .361), min(.038, px * .6), .87 + .117 * grit);
        fade *= .91 - .21 * seam + .043 * wrinkles + .19 * (thread - .5);
        relief = .32 * relief + .13 * seam + .03 * wrinkles;
        rough = .77;
        RIM = .12;
        RIM_TINT = .89;
    }
    if (carpathians && (m==17 || m==18 || m==21)) {
        // Broken roof courses expose the dark rafters. The flag keeps its
        // own fabric and lighting even where the roof falls away.
        float facing = dot(NORMAL,VIEW_MATRIX[1].xyz);
        float snow = smoothstep(.29,.69,facing+.17*(grit-.5)-.28*damage);
        snow *= smoothstep(.14,.46,broad+.2*grit-.37*damage);
        base = mix(base,vec3(.62,.705,.79),snow);
        fade = mix(fade,.86+.13*broad+.09*grit,snow);
        relief = mix(relief,.38*grit+.18*thread,snow);
        metal *= 1.-snow;
        rough = mix(rough,.88,snow);
    }
    if (concrete && (m == 15 || m == 16 || m == 0)) {
        float pits = texture(stone_map,local.xz*.87+local.y*vec2(.73,.41)).b-.5;
        float scar = smoothstep(.72-damage*.51,.98-damage*.48,broad+.4*pits);
        base = mix(base,vec3(.049,.039,.028),.85*scar);
        fade *= 1.+.87*pits;
        relief += pits-.62*scar;
    }
    if (damage > .0 && (!concrete || m != 23)) {
        float falloff = distance(local,vec3(.244,.419,.146)) - .19 * broad - .058 * grit;
        float scorch = 1. - smoothstep(.07 + .24 * damage, .25 + .53 * damage, falloff);
        float carbon = clamp(scorch * (.28 + damage) + damage * (.22 - .28 * grit), 0., 1.);
        base = mix(base, vec3(.029,.022,.017) + .035 * base, carbon * .85);
        rough = mix(rough,.94,carbon);
    }
    float soil = (1. - smoothstep(.044,.156,local.y)) * (1. - grit);
    ALBEDO = mix(base * fade, vec3(.072,.048,.03), soil * .52 * (1. - airframe));
    ALBEDO *= landscape_light(NODE_POSITION_WORLD.xz,CAMERA_VISIBLE_LAYERS);
    ROUGHNESS = rough;
    METALLIC = metal;
    NORMAL = normalize(NORMAL + vec3(-dFdx(relief), dFdy(relief), 0.) * .57 * close);
}

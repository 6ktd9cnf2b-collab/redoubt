shader_type spatial;
render_mode cull_disabled;
#include "res://GroundScans.gdshaderinc"

#include "res://Fields.gdshaderinc"
uniform vec2 extent;
uniform sampler2D relief : repeat_disable, filter_nearest;
uniform bool reuse_relief;
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D sward : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D scorch : repeat_disable, filter_linear;
uniform float chalk;
uniform vec4 mine;
uniform vec2 torn_centre=vec2(-100.);
uniform vec2 cart_start=vec2(-100.);
uniform vec4 field_area = vec4(0.,0.,1.,1.);
varying vec3 world;
varying vec3 sky;
varying vec3 pattern;
varying float forefield;

void vertex() {
    world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    // These patterns are much broader than the 1/8-cell terrain mesh.
    shoulder = textureLod(landform,(world.xz+.5)/extent,0.);
    sky = daylight(world.xz,TIME);
    pattern = vec3(field_noise(world.xz * .41),field_noise(world.xz * 1.25),field_noise(world.xz * 2.2));
    // Broaden the torn ground across the approach. Keep both ends
    // of the scar soft and stop short of the road and the garden wall.
    forefield = 0.;
    if (pozieres_trenches) {
        vec2 d = abs(world.xz-torn_centre);
        forefield = (1.-smoothstep(4.6,7.1,d.x))*(1.-smoothstep(2.4,4.85,d.y));
    }
}

void fragment() {
    // Keep geometry and depth under the panels for shadows and SSAO.
    if (any(lessThan(SCREEN_UV,field_area.xy)) || any(greaterThan(SCREEN_UV,field_area.zw))) {
        ALBEDO = vec3(.12);
        ROUGHNESS = .95;
    } else {
        vec2 p = world.xz;
        float footprint = length(fwidth(p));
        float fine = 1.0 - smoothstep(.008,.044,footprint);
        // Signed slopes baked from clay clods. One material lookup also
        // provides the fine grain and the depth of water collecting in cracks.
        vec3 clay = texture(loam,p*.54 + pattern.xy*.089).rgb;
        float grain = clay.b;
        // The 2D pass has no depth test. On steep, overlapping faces use
        // the live surface instead of the wrong side of a trench or crater.
        // Allow one half-float step at this height before rejecting a face.
        vec4 saved = reuse_relief ? textureLod(relief,SCREEN_UV,0.) : vec4(0.);
        bool hit = reuse_relief && abs(saved.a - (world.y + 8.)) < .01;
        // The two noise layers in clods have a combined mean of .23.
        float lumps = hit ? saved.b : clods(p);
        float earth = pattern.z*.44 + (somme_ridge ? mix(.23,lumps,fine) : lumps) + grain*.10;
        float mud = smoothstep(0.13, 0.89, COLOR.g + (earth - 0.5) * 1.07);
        float grass = (somme_ridge ? smoothstep(.15,.64,COLOR.a + (earth-.5)*.88)
                                   : smoothstep(.21,.71,COLOR.a + (earth-.5)*1.12)) * (1.0 - mud);
        vec3 wear = texture(scorch,(p+.5)/extent).rgb;
        float trail = smoothstep(.034,.65,wear.g*(.68+grain*.7));
        grass *= 1. - trail*.91;
        vec2 other = rotated(p);
        float patch = pattern.x;
        vec3 scan = earth_scan(p,other,patch);
        vec3 field = grass_scan(p,other,patch);
        vec3 thatch = texture(sward,p*1.31+pattern.xy*.082).rgb;
        float luma = hit ? mix(saved.r,saved.g,grass) : brightness(mix(scan,field,grass));
        vec3 soil;
        float rut = 0.;
        float wet;
        float pool = 0.;
        float track_water = 0.;
        float furrow = 0.;
        float spoil;
        if (somme_ridge) {
            // Dry straw on the sparse edges, cooler moss in the thick turf.
            // Keep the large colour masses when the individual blades fade out.
            float lush = smoothstep(.35,.8,COLOR.a + (patch-.5)*.34);
            vec3 turf = field * mix(vec3(1.55,1.19,.76),vec3(.51,.89,.62),lush);
            turf *= 1.+(thatch.b-.5)*fine*1.41;
            // Root shadows persist as the middle-distance clumps taper off.
            float verge = UV2.x*(1.-trail);
            turf *= 1.-verge*(.34+.48*(.5-thatch.b));
            grass = mix(grass,1.,verge*.55);
            soil = mix(scan + vec3(.013,.012,.011),turf,grass);

            // UV.x is distance to the road centre. Keep the two wheel tracks
            // aligned with their sculpted grooves while breaking up the edges.
            pool = smoothstep(.06,.64,COLOR.b);
            wet = pool;
            if (COLOR.r > 0.) {
                float road = smoothstep(.12,.83,COLOR.r*(.55+earth));
                float bend = pozieres_trenches && abs(p.x-cart_start.x)<1.6 ? smoothstep(cart_start.y,cart_start.y+4.,p.y) : 0.;
                float lane = UV.x + (pattern.y-.5)*.055 + (grain-.5)*.037;
                float spread = .047 + .043*pattern.z + min(.043,.5*footprint) + .032*bend;
                float wheel = abs(lane-(.194+.022*bend));
                rut = road*(1.-smoothstep(.009,spread,wheel));
                vec3 dust = vec3(.153,.118,.083) + scan*1.08;
                // Raised, scuffed edges catch light beside the compacted clay.
                dust *= 1.+.22*(1.-smoothstep(.0,.045,abs(wheel-spread)));
                soil = mix(soil,dust,road);
                soil *= 1.-rut*(.33+.31*pattern.y);
                wet = max(wet,rut*smoothstep(.35,.8,pattern.y+.48*(.5-grain)));
                if (bend>0.) {
                    // Long streaks of damp clay, separated by a raised, grittier
                    // strip. Pool in short hollows, independently in each rut.
                    float streak = surface_noise(p*vec2(37.,3.8));
                    float hollow = surface_noise(p*vec2(3.7,2.48));
                    float churn = surface_noise(p*vec2(13.,6.1));
                    float run = abs(lane-(.194+.022*bend)+.024*(streak-.5));
                    float bank = 1.-smoothstep(.085,.21,run);
                    float lip = 1.-smoothstep(.012,.049,abs(run-.089));
                    float deep = 1.-smoothstep(.026,.078,run);
                    float wash = bend*road*(1.-mud);
                    vec3 ochre = vec3(.083,.056,.037) + scan*1.03;
                    vec3 clay_track = mix(ochre,vec3(.039,.025,.018)+scan*.56,bank*(.48+.43*hollow));
                    clay_track *= .77+.55*streak+.35*lip-.24*deep;
                    clay_track *= 1.-.24*(1.-smoothstep(.007,.032,run));
                    clay_track += vec3(.16,.137,.109)*smoothstep(.63,.91,grain)*(1.-deep);
                    soil = mix(soil,clay_track,wash);
                    wet = max(wet,wash*bank*(.45+.53*hollow));
                    // Use the road's UV distance, so pools follow the sculpted
                    // curve. The filter keeps narrow flooded edges from flickering.
                    float depth = .29*(hollow-.62)+.092*(churn-.5)+.058*(.5-grain);
                    float edge = max(.012,.64*footprint);
                    float waterline = min(.087,depth)-run;
                    float silt = smoothstep(.0,.051,waterline);
                    track_water = wash*smoothstep(-edge,edge,waterline)*(.62+.38*silt);
                }
            }
            soil = mix(soil,vec3(.018,.014,.013)+scan*.66,mud);
            soil *= 1.-.33*wet;
            // Only excavated ground exposes chalk. Leave patches of wet earth
            // between the broken seams instead of drawing a solid pale outline.
            spoil = smoothstep(.29,.93,UV.y*(.24+earth+.53*grain));
            vec3 chalk_earth = vec3(.456,.387,.301)+scan*.92;
            soil = mix(soil,chalk_earth,spoil*chalk*(.48+.48*patch));
            if (forefield>0.) {
                // Ripped strips of turf, dark seams in the clay and small
                // flakes of dry chalk. Keep standing water and ruts intact.
                float area = forefield*(1.-COLOR.r)*(1.-pool);
                vec2 drag = other*vec2(3.4,5.25)+pattern.yz*1.48+pattern.xy*.91;
                float tear = surface_noise(drag);
                float flake = surface_noise(p*15.3+drag.yx*.86);
                float bed = .44*tear+.23*flake+.23*pattern.y+.10*grain;
                float turned = smoothstep(.42,.675,bed+.17*(earth-.5)+.16*mud);
                float sod = smoothstep(.27,.75,thatch.b+.52*(flake-.5));
                vec3 torn = mix(vec3(.037,.022,.015)+scan*.46,vec3(.134,.084,.047)+scan,grain);
                torn *= .63+.51*flake+.39*grain;
                float chips = smoothstep(.66,.88,grain+.25*(flake-.5));
                torn += vec3(.38,.32,.239)*chips*(.23+.72*spoil);
                float cut = area*turned;
                soil *= 1.+area*((sod-.51)*.85+(flake-.5)*.49);
                soil = mix(soil,torn,cut*(.87-.46*spoil));
                grass *= 1.-cut;
                furrow = area*(.66*(sod-.46)-.42*turned+1.23*(grain-.48)+.57*(flake-.5));
            }
            soil *= 1.-.35*trail;
        } else {
            soil = mix(scan * 1.28, vec3(.152, .113, .078), .19);
            vec3 turf = field * mix(vec3(1.36,1.13,.91),vec3(.73,1.13,.67),smoothstep(.38,.85,COLOR.a));
            turf *= 1.+(thatch.b-.5)*fine*1.22;
            soil = mix(soil, turf, grass);
            // A common distance field for both lanes of the main road and the byways.
            float track = (pattern.y - .5) * .083;
            rut = 1.0 - smoothstep(.01, .072, abs(UV.x + track - .194));
            float road = smoothstep(.22, .72, COLOR.r + (earth - 0.5) * 0.75);
            soil = mix(soil, (vec3(.219, .168, .112) + scan * .86) * (1.0 - .44 * rut), road);
            rut *= road;
            wet = smoothstep(.10,.59,COLOR.b+.17*(grain-.5));
            soil = mix(soil, (vec3(.018, .013, .012) + scan * .72)*(1.-wet*.41), mud * .94);
            spoil = smoothstep(.4,.96,UV.y + (grain-.52)*.69 + (earth-.52)*1.62);
            soil = mix(soil,vec3(.324,.267,.198)+scan*1.39,spoil*chalk*(.46+.47*patch));
            soil *= 1. - .27*trail;
        }
        float mark = wear.r;
        float strike = smoothstep(.09,.64,mark * (.74+earth*.57));
        soil = mix(soil, (.21 + (1.-mark)*.92)*scan + vec3(.009,.009,.008), strike);
        if (mark > .012) {
            // Exposed subsoil at the rim, dark damp loam inside. Use the same
            // stamp in every detail level, including the cached relief pass.
            float lip = smoothstep(.02,.23,mark) * (1.-smoothstep(.26,.65,mark));
            float chips = smoothstep(.19,.81,earth+.57*(grain-.5));
            soil = mix(soil,vec3(.39,.30,.195)+scan*.63,lip*(.29+.48*chips));
            soil *= 1.-.33*smoothstep(.55,.95,mark);
        }
        float flecks = smoothstep(.56,.93,grain)*.38;
        float exposed = (1.-grass*.81)*fine;
        float low = smoothstep(.54,.91,1.-grain)*exposed;
        soil *= .61+.59*earth+.17*grain+flecks*.56;
        soil *= 1.+(grain-.5)*exposed*1.15;
        soil = mix(soil,vec3(.039,.032,.027),low*.73);
        // Keep broad slopes legible under the moving clouds. A subtle change
        // from damp low ground to lighter crests follows the mesh in every view.
        soil *= mix(vec3(.81,.85,.89), vec3(1.11,1.08,1.03), smoothstep(.15,2.8,world.y));

        // The wet basin is part of the sculpt. Resolve its shoreline per
        // pixel so the surface doesn't inherit the grid's triangular corners.
        float puddle = 0.;
        float ripple = 0.;
        vec3 up = mat3(VIEW_MATRIX)*vec3(0.,1.,0.);
        if (COLOR.b > .04 || track_water>0.) {
            if (pozieres_trenches) {
                // Follow the irregular waterline baked into the Blender bowls.
                float level = COLOR.b+.21*(grain-.5)+.19*(earth-.5);
                float shore = .067+min(.16,footprint*2.7);
                puddle = smoothstep(.47-shore,.47+shore,level);
                pool = smoothstep(.09,.5,COLOR.b);
            } else {
                vec2 d = fract(p+.5)-.5;
                float shape = field_hash(floor(p+.5))-.5;
                d += (pattern.xy-.5)*.043;
                d.x += .63*shape*d.y;
                float radius = (somme_ridge ? .119 : .099) + .06*patch + .061*shape + .064*(earth-.5) + .044*(grain-.5);
                float basin = length(d*vec2(1.+shape*.28,1.-shape*.35)) + .082*(.54-COLOR.b);
                float edge = somme_ridge ? max(.009,footprint*.55) : .013;
                puddle = 1.-smoothstep(radius-edge,radius+edge,basin);
            }
            ripple = surface_noise(other * vec2(47.,109.) + vec2(.73,.2)*TIME);
            if (somme_ridge) {
                track_water *= 1.-strike;
                puddle = max(puddle*pool,track_water);
                pool = max(pool,track_water);
                ripple = (ripple-.5)*fine;
            }
        }
        float rain=front_weather.x;
        if (rain>0.) {
            float level_ground=smoothstep(.957,.998,dot(NORMAL,up));
            float basin=(1.-shoulder.r)*level_ground*(1.-grass)*(1.-COLOR.r);
            float water=smoothstep(.39,.73,basin*(1.16-.74*grain)+COLOR.b*.4);
            puddle=max(puddle,water*rain*.85);
            soil*=1.-rain*(.16+.29*(1.-grass));
            wet=max(wet,rain*(1.-grass*.46));
        }
        if (somme_ridge) {
            // The reflective surface is level, even on a sloping crater wall.
            float grazing = 1.-clamp(dot(up,VIEW),0.,1.);
            float reflection = (.16+.64*grazing*grazing+.12*ripple)*(.36+.64*pool);
            reflection += track_water*(.13*(grain-.84)+.17*ripple);
            if (pozieres_trenches) {
                // The muddy rim reflects less sky than the open water.
                float depth = smoothstep(.44,.94,COLOR.b);
                reflection *= mix(.59+.33*depth,1.,track_water);
            }
            soil = mix(soil,mix(vec3(.05,.042,.032),vec3(.49,.64,.78),reflection),puddle);
            ROUGHNESS = mix(clamp(.94-.26*mud-.25*rut-.32*low-.31*wet-.19*trail,.26,.98),.18,puddle);
        } else {
            float reflection = pow(1.0-clamp(dot(NORMAL,VIEW),0.,1.),3.);
            vec3 water = mix(vec3(.036,.038,.027),vec3(.49,.61,.72),.048+reflection+.092*ripple);
            soil = mix(soil,water,puddle);
            ROUGHNESS = mix(clamp(.93-.31*mud-.18*rut-.42*low-.16*wet,.25,.98),.19,puddle);
        }
        vec2 margin = abs(p + .5 - extent * .5) - extent * .5;
        float border = max(margin.x, margin.y);
        float light = 1.0 - 0.77 * smoothstep(0.0, 1.28, border);
        float plough=0.;
        if (shaped) {
            float clear=(1.-max(max(mud,COLOR.r*.84),max(mark,trail)))*(1.-puddle);
            soil=cultivate(soil,p,extent,clear,grain,pattern.y,plough)*slope_light(shoulder);
        }
        if (mine.w>0.) {
            float radius=length(p-mine.xy);
            float rim=smoothstep(mine.z-.18,mine.z+.14,radius);
            float limit=1.-smoothstep(mine.w-.45,mine.w+.37,radius+.32*(pattern.z-.5));
            soil=mix(soil,soil*.50+(scan+.19)*vec3(.92,.84,.68)*(.64+.55*grain),rim*limit*.84);
            soil*=.49+.51*rim;
        }
        vec3 lit=soil*sky*light*(1.-wear.b*.77);
        ALBEDO=mix(lit,vec3(.38,.43,.48),front_weather.y*(.06+.14*(1.-shoulder.r)));
        // Screen-space slope of continuous world detail, fading before subpixel aliasing.
        float relief_detail = somme_ridge ? .31*spoil-.31*rut : .25*spoil-.19*rut;
        float grit = mix(grain*.47 + earth*1.1 + luma*2.7 + plough*.57 + relief_detail + furrow - .35*trail - 1.37*mark,
            .18*ripple,puddle);
        vec2 slope = (mix(clay.rg,thatch.rg,grass)*2.-1.) * fine * (1.-puddle);
        vec3 detail = mat3(VIEW_MATRIX)*vec3(slope.x,0.,slope.y);
        NORMAL = mix(NORMAL,up,puddle);
        NORMAL = normalize(NORMAL + detail*(somme_ridge ? 1.06 : .91)
            + vec3(-dFdx(grit), dFdy(grit), .0) * mix(.09, .43, fine));
    }
}

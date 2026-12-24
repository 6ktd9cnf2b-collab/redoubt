shader_type spatial;
render_mode cull_disabled;
#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

#include "res://Fields.gdshaderinc"
#include "res://Outskirts.gdshaderinc"
uniform vec2 extent;
uniform vec4 field_area = vec4(0.,0.,1.,1.);
uniform sampler2D drift : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D slate : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D loam : repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D scorch : repeat_disable, filter_linear;
varying vec3 world;
varying vec3 sky;
varying vec3 cover;

void vertex() {
    world = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    shoulder = textureLod(landform,(world.xz+.5)/extent,0.);
    sky = daylight(world.xz,TIME);
    cover = vec3(field_noise(world.xz*.19),field_noise(world.xz*.73),field_noise(world.xz*1.73));
}

void fragment() {
    if (any(lessThan(SCREEN_UV,field_area.xy)) || any(greaterThan(SCREEN_UV,field_area.zw))) {
        ALBEDO = vec3(.12);
        ROUGHNESS = .95;
    } else {
        vec2 p = world.xz;
        float px = length(fwidth(p));
        float close = 1.-smoothstep(.007,.057,px);
        vec2 wind = mat2(vec2(.95,.31),vec2(-.31,.95))*p;
        // The large, wind-aligned crests carry finer cross-cutting ridges.
        vec3 snow = texture(drift,wind*.236+cover.yz*.087).rgb;
        vec3 crust = texture(drift,wind*.713+cover.xy*.163).rgb;
        vec3 mud = texture(loam,p*.86+cover.yz*.07).rgb;
        vec3 rock = texture(slate,p*.47+world.y*vec2(.17,.61)).rgb;
        float powder = .57*snow.b+.43*crust.b;
        float grit = surface_noise(p*84.)-.5;
        float speck = (powder-.5)*.51 + (cover.z-.5)*.21 + (mud.b-.5)*.33;
        float rough = 1.-dot(NORMAL,VIEW_MATRIX[1].xyz);
        float bank = smoothstep(.028,.103,rough+speck*.039);
        float stone = bank*smoothstep(.35,.76,rock.b+cover.y*.37-.17);
        float forest = smoothstep(.07,.93,COLOR.a+speck);
        vec4 wear = texture(scorch,(p+.5)/extent);
        float shot=wear.r;
        float earth = smoothstep(.09,.8,max(shot,COLOR.g)+speck);
        // Vertex colours store the actual cost masks for road and footpath.
        float road = smoothstep(.13,.82,COLOR.r+.7*speck);
        float path = smoothstep(.17,.78,COLOR.b+.69*speck)*(1.-road);
        float lane = UV.x+.038*(snow.b-.5)+.043*(mud.b-.5);
        float width = .052+min(.061,px*.4);
        float offset = abs(lane-.194);
        float wheel = road*(1.-smoothstep(.011,width,offset));
        float lip = road*(1.-smoothstep(.003,width*.61,abs(offset-width)));
        float piled = 1.-smoothstep(.006,.17,abs(lane-.52));
        float slush = smoothstep(.31,.72,mud.b+.27*cover.z-.12+.27*wheel);
        float tone = .32*cover.x+.22*cover.y+.46*powder;
        vec3 colour = mix(vec3(.233,.341,.461),vec3(.691,.729,.752),
                          smoothstep(.12,.83,tone-.13*bank+.12*piled+.016*world.y));
        colour *= 1.+.067*close*grit+.18*(crust.b-.5);
        colour = mix(colour,vec3(.11,.107,.115)*(.44+rock.b*1.31),stone*.91);
        vec3 clay = mix(vec3(.052,.036,.027),vec3(.236,.176,.129),mud.b);
        vec3 needles = mix(vec3(.053,.056,.054),clay,.68);
        colour = mix(colour,needles,forest*(.58+.38*slush));
        // A broad compressed lane with two narrow troughs of dark slush.
        vec3 compacted = mix(vec3(.166,.177,.182),vec3(.404,.452,.493),snow.b);
        colour = mix(colour,compacted*(.79+.41*powder),path);
        vec3 track = mix(compacted,clay,.18+.57*slush);
        track *= .68+.54*mud.b+.24*lip;
        track = mix(track,clay*(.38+.35*mud.b),wheel);
        colour = mix(colour,track,road);
        colour = mix(colour,clay*(1.-.68*shot),earth);
        float ejecta = smoothstep(.02,.23,shot) * (1.-smoothstep(.26,.65,shot));
        colour = mix(colour,clay*(1.3+.6*powder),.6*ejecta);
        colour=mix(colour,vec3(.76,.83,.94)*(.57+.6*powder),wear.a*ejecta*.84);
        colour*=1.-(.13+.51*wear.a)*smoothstep(.39,.73,shot);
        colour+=vec3(.12,.15,.18)*(1.-wear.a)*ejecta*powder;
        vec2 edge = abs(p+.5-extent*.5)-extent*.5;
        float border=max(edge.x,edge.y);
        float rim = .74*smoothstep(-.04,.43,border)+.26*smoothstep(.43,4.,border);
        if (shaped) {
            float drift_mask=texture(plots,(p+.5)/extent).b;
            colour*=mix(vec3(1.),slope_light(shoulder),.69);
            colour+=vec3(.062,.065,.073)*drift_mask*powder*(1.-max(road,path));
            colour=mix(colour,vec3(.22,.29,.34),wheel*road*.35);
        }
        ALBEDO = mix(colour*sky,vec3(.46,.51,.56),front_weather.w*(.08+.16*(1.-shoulder.r)))*(1.-.79*rim);
        ALBEDO+=vec3(.16,.131,.086)*(1.-smoothstep(.0,max(.016,.54*px),abs(border)));

        vec2 slope = mix((snow.rg-.5)*1.42+(crust.rg-.5)*.91,(rock.rg-.5)*1.47,stone);
        float dirt = max(max(road,earth),max(path*.44,forest*.63));
        slope = mix(slope,(mud.rg-.5)*1.13,dirt);
        vec3 bump = mat3(VIEW_MATRIX)*vec3(slope.x,0.,slope.y);
        float depth = powder+.29*lip-.71*wheel-.23*shot+.32*stone+.08*grit;
        NORMAL = normalize(NORMAL+bump*(.31+.69*close)+vec3(-dFdx(depth),dFdy(depth),0.)*close*.54);
        ROUGHNESS = clamp(.89-.15*path-.22*stone-.13*dirt-.29*wheel+.082*(crust.b-.5),.32,.96);
        if (shaped && border>1.8) {
            float fade=smoothstep(1.8,4.4,border);
            ALBEDO*=1.-fade;
            SPECULAR=.5*(1.-fade);
            EMISSION=fade*distant_field(drift,p,sky,0.,true,false);
        }
    }
}

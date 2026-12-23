uniform bool shaped;
uniform sampler2D landform : filter_linear, repeat_disable;
uniform sampler2D plots : filter_nearest, repeat_disable;
uniform sampler2D furrows : filter_linear_mipmap, repeat_enable;
varying vec4 shoulder;

vec3 slope_light(vec4 face) {
    float h=face.r-.5;
    float sun=dot(face.gb-.5,vec2(.55,.29));
    return vec3(1.)+h*vec3(.39,.27,.12)+sun*.42+face.a*vec3(.0,.06,.025);
}

// Ids match GroundCover + 1 in Fields.Encode. Preserve detail in the actual
// scans, varying tint and the direction of cultivation independently.
vec3 cultivate(vec3 base,vec2 p,vec2 extent,float clear,float grain,float noise,out float ridge) {
    ridge=0.;
    vec2 cell=p+.5+.19*(vec2(noise,grain)-.5);
    vec4 spec=texture(plots,cell/extent);
    int id=int(round(spec.r*255.));
    if (id==0) return base;
    float a=spec.g*6.283185;
    vec2 across=vec2(-sin(a),cos(a));
    float size=max(.15,spec.a*4.);
    vec2 field=vec2(dot(p,vec2(across.y,-across.x)),dot(p,across))/size;
    float quality=spec.b*(.81+.28*noise);
    vec3 dye=vec3(1.);
    if (id>=10) {
        float edge=abs(dot(fract(cell)-.5,across));
        quality*=1.-smoothstep(.06*size,.38*size,edge);
        if (id==12) dye=vec3(.44,.55,.49);
        else if (id==14 || id==15) dye=vec3(1.63,1.56,1.18);
        else dye=vec3(.71,1.22,.62);
    } else if (id==1) dye=vec3(.84,1.22,.69);
    else if (id<=4) {
        vec3 row=texture(furrows,field).rgb;
        float lines=(id==4 ? row.r : row.b)-.5;
        ridge=lines*quality*clear;
        dye=id==4 ? vec3(.95,.61,.43) : (id==3 ? vec3(1.94,1.53,.62) : vec3(1.04,1.39,.51));
        dye*=1.+lines*(id==4 ? 1.06 : .55)+.23*(row.g-.5);
    } else if (id==5 || id==6) dye=vec3(.60,.88,.57);
    else if (id==7) dye=vec3(1.65,1.54,1.41);
    else if (id==8) dye=vec3(.90,.73,.60);
    return base*mix(vec3(1.),dye,clamp(clear*quality,0.,1.));
}

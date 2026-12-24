// Both meshes sample the same unlit field at their shared edge.
vec3 distant_field(sampler2D soil, vec2 point, vec3 light, float distance_out, bool winter, bool scarred) {
    vec2 uv=point*mat2(vec2(.8,.6),vec2(-.6,.8));
    float clods=texture(soil,uv*.32).b;
    float fields=texture(soil,point*.039).b;
    vec3 fallow=scarred ? vec3(.064,.046,.032) : vec3(.068,.056,.031);
    vec3 crop=scarred ? vec3(.043,.036,.027) : vec3(.033,.048,.022);
    vec3 colour=winter ? vec3(.158,.191,.221) : mix(fallow,crop,smoothstep(.34,.66,fields));
    colour*=light*(.67+.51*clods+.17*fields);
    vec3 haze=winter ? vec3(.0296,.0467,.0704) : vec3(.0144,.0194,.0176);
    float fade=smoothstep(.5,40.,distance_out+(fields-.5)*6.);
    return mix(colour,haze,fade);
}

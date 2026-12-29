uniform vec3 nimy=vec3(-1.);

// Both meshes sample the same unlit field at their shared edge.
vec3 distant_field(sampler2D soil, vec2 point, vec3 light, float distance_out, bool winter, bool scarred) {
    vec2 uv=point*mat2(vec2(.8,.6),vec2(-.6,.8));
    float clods=texture(soil,uv*.32).b;
    float fields=texture(soil,point*.039).b;
    vec3 fallow=scarred ? vec3(.064,.046,.032) : vec3(.068,.056,.031);
    vec3 crop=scarred ? vec3(.043,.036,.027) : vec3(.033,.048,.022);
    vec3 colour=winter ? vec3(.158,.191,.221) : mix(fallow,crop,smoothstep(.34,.66,fields));
    if (nimy.x>0.) {
        // Keep the road, rails and towpaths legible beyond the board.
        float route=min(abs(point.x-nimy.z),.49+abs(abs(point.y-nimy.x)-4.));
        float rail=abs(abs(point.x-nimy.y)-.5);
        vec3 track=mix(vec3(.073,.058,.049),vec3(.041,.032,.029),smoothstep(.07,.17,rail));
        track+=.061*(1.-smoothstep(.0,.051,abs(rail-.188)));
        float strength=1.-smoothstep(1.,23.,distance_out);
        colour=mix(colour,vec3(.114,.087,.063),strength*(1.-smoothstep(.87,1.15,route)));
        colour=mix(colour,track,strength*(1.-smoothstep(.48,.53,rail)));
    }
    colour*=light*(.67+.51*clods+.17*fields);
    vec3 haze=winter ? vec3(.0296,.0467,.0704) : vec3(.0144,.0194,.0176);
    float fade=smoothstep(.5,40.,distance_out+(fields-.5)*6.);
    return mix(colour,haze,fade);
}

// Sample the same moving cloud cover for ground, vegetation, banks and models.
// World coordinates keep the patches fixed to the landscape as the camera turns.
float field_hash(vec2 p) {
    vec3 n = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
    n += dot(n, n.yzx + 33.33);
    return fract((n.x + n.y) * n.z);
}

float field_noise(vec2 p) {
    vec2 grid = floor(p);
    vec2 w = smoothstep(vec2(0.), vec2(1.), fract(p));
    return mix(mix(field_hash(grid), field_hash(grid + vec2(1,0)), w.x),
               mix(field_hash(grid + vec2(0,1)), field_hash(grid + vec2(1,1)), w.x), w.y);
}

global uniform bool somme_ridge;
global uniform float map_ink;

vec3 daylight(vec2 point, float seconds) {
    if (somme_ridge) {
        // Slanted banks of cloud. One field is shared by the roof, the
        // infantry and the ground they cross, even when the camera turns.
        vec2 p = vec2(dot(point, vec2(.076,-.049)),dot(point, vec2(.076,.124)));
        float gap = smoothstep(.16, .79, field_noise(p + vec2(.017,-.011)*seconds));
        vec3 sun = mix(vec3(.48,.57,.72),vec3(1.34,1.26,1.14),gap);
        return mix(sun,vec3(1.37,1.39,1.41),map_ink);
    }
    float cloud = smoothstep(.18, .79, field_noise(point * .123 + vec2(.018,-.004) * seconds));
    return mix(vec3(.67,.73,.81), vec3(1.15,1.12,1.06),cloud);
}

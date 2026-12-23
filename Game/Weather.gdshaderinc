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

// x wet soil, y haze, z unpaused simulation time, w snowstorm.
global uniform vec4 front_weather;
global uniform bool somme_ridge;
global uniform bool pozieres_trenches;
global uniform bool carpathians;

const vec3 SHADE = vec3(.67,.73,.81);
const vec3 SUN = vec3(1.15,1.12,1.06);

float cloud_gap(vec2 point, float seconds) {
    return smoothstep(.18,.79,field_noise(point*.123+vec2(.018,-.004)*seconds));
}

// Match the direction of Explosion.WindX/WindY in map coordinates.
const vec2 WIND_DIRECTION = vec2(.935,-.353);
float wind_gust(vec2 root, float seconds) {
    return sin(dot(root,WIND_DIRECTION) * .54 - seconds*1.76);
}

// Rotate the wind back into each instance's local axes.
vec2 wind_offset(mat4 model, float amount) {
    vec3 sway = vec3(WIND_DIRECTION.x,0.,WIND_DIRECTION.y) * amount;
    return vec2(dot(sway,normalize(model[0].xyz)),dot(sway,normalize(model[2].xyz)));
}

vec3 clouds(vec2 point, float seconds) {
    if (somme_ridge) {
        // Slanted banks of cloud. One field is shared by the roof, the
        // infantry and the ground they cross, even when the camera turns.
        vec2 p = vec2(dot(point, vec2(.076,-.049)),dot(point, vec2(.076,.124)));
        float gap = smoothstep(.16, .79, field_noise(p + vec2(.017,-.011)*seconds));
        vec3 sun = mix(vec3(.48,.57,.72),vec3(1.34,1.26,1.14),gap);
        if (pozieres_trenches) {
            // Narrow openings in the low cloud run along the sun's azimuth.
            // The broad cloud layer underneath keeps the bands irregular.
            vec2 along = vec2(dot(point,vec2(.18,.09)),dot(point,vec2(-.425,.85)));
            float opening = field_noise(along+vec2(16.65,8.06)+vec2(.013,-.024)*seconds);
            float shaft = smoothstep(.40,.87,.72*opening+.28*gap);
            sun = mix(vec3(.35,.435,.56),vec3(1.52,1.32,1.12),shaft);
        }
        return sun;
    }
    return mix(SHADE,SUN,cloud_gap(point,seconds));
}

vec3 daylight(vec2 point, float seconds) {
    vec3 light_band=clouds(point,front_weather.z);
    float cover=front_weather.x*.58+front_weather.y*.73;
    return mix(light_band,vec3(.69,.78,.85),min(.91,cover));
}

// Only the terrain cameras in Overview use a single exposure layer.
vec3 landscape_light(vec2 point, uint layers) {
    if (layers == 2u) return SHADE;
    if (layers == 4u) return SUN;
    return daylight(point,front_weather.z);
}

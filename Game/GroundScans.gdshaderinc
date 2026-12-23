#include "res://Weather.gdshaderinc"
#include "res://Grain.gdshaderinc"

uniform sampler2D soil_scan : source_color, repeat_enable, filter_linear_mipmap_anisotropic;
uniform sampler2D meadow_scan : source_color, repeat_enable, filter_linear_mipmap_anisotropic;

float clods(vec2 p) {
    return surface_noise(p * 10.) * .28 + surface_noise(p * 28.) * .18;
}

vec2 rotated(vec2 p) {
    return mat2(vec2(.8, .6), vec2(-.6, .8)) * p;
}

// Use exactly the same sampling footprints for colour and relief.
vec3 earth_scan(vec2 p, vec2 other, float patch) {
    return mix(texture(soil_scan, p * .61).rgb,
        texture(soil_scan, other * .35 + vec2(.37, .1)).rgb, smoothstep(.18, .79, patch));
}

vec3 grass_scan(vec2 p, vec2 other, float patch) {
    return mix(texture(meadow_scan, other * .93).rgb,
        texture(meadow_scan, p * 1.28 + vec2(.43, .81)).rgb, smoothstep(.32, .75, patch));
}

float brightness(vec3 scan) {
    return dot(scan,vec3(.23,.64,.13));
}

float basin_water(vec2 p, float basin_depth, vec3 pattern, float grain, float earth, float footprint) {
    vec2 d = fract(p+.5)-.5;
    float shape = field_hash(floor(p+.5))-.5;
    d += (pattern.xy-.5)*.043;
    d.x += .63*shape*d.y;
    float radius = (somme_ridge ? .119 : .099) + .06*pattern.x + .061*shape + .064*(earth-.5) + .044*(grain-.5);
    float basin = length(d*vec2(1.+shape*.28,1.-shape*.35)) + .082*(.54-basin_depth);
    float edge = somme_ridge ? max(.009,footprint*.55) : .013;
    return 1.-smoothstep(radius-edge,radius+edge,basin);
}

float water_ripple(vec2 other, float seconds) {
    return surface_noise(other * vec2(47.,109.) + vec2(.73,.2)*seconds);
}

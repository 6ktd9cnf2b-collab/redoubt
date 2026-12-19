uniform sampler2D terrain : filter_nearest, repeat_disable;
uniform vec2 height_grid;

// Project the scattered clay and broken turf onto the two ground triangles.
// Using the exact diagonal also seats debris where neighbouring bowls meet.
float ground_at(vec2 point) {
    vec2 p = point*height_grid.x + height_grid.y - .5;
    ivec2 cell = ivec2(floor(p));
    vec2 f = fract(p);
    ivec2 middle = f.x>f.y ? ivec2(1,0) : ivec2(0,1);
    return texelFetch(terrain,cell,0).r*(1.-max(f.x,f.y))
        + texelFetch(terrain,cell+middle,0).r*abs(f.x-f.y)
        + texelFetch(terrain,cell+ivec2(1),0).r*min(f.x,f.y);
}

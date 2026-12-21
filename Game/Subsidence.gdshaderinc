// Only the departing Blender mesh sinks. The permanent ruin is already
// underneath. Collapse the cloth to a point as soon as the owner loses it.
instance uniform float subsidence = 0.;

void cave_in(inout vec3 p, bool flag) {
    if (subsidence <= 0.) return;
    if (flag) {
        p = vec3(0.);
        return;
    }
    // Start at one eave. The roof folds before the frame gives way.
    float delay = .25 * smoothstep(-.55,.55,p.x + .37*p.z);
    float t = clamp((subsidence-delay)/.75,0.,1.);
    float lift = max(0.,p.y);
    p.xz *= 1. - .27*t*lift;
    p.x -= .21*t*t*lift;
    p.y -= (lift + .13)*t*t + .13*t*lift;
}

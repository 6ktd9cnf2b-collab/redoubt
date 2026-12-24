// UV.y is assigned by art/ordnance.py. A zero vector is the resting
// pose used by the build palette. Animation time follows the simulation.
instance uniform vec4 firing = vec4(0.);
instance uniform vec3 bore = vec3(0.);
instance uniform vec4 crew = vec4(0.);

mat2 turn_part(float a) {
    return mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)));
}

void operate_weapon(inout vec3 p, inout vec3 n, int part, float weight) {
    float age = firing.x - 1.;
    if (part <= 15) {
        if (age < 0.) {
            if (part == 13 || part == 12) p = vec3(0.);
            return;
        }
        float shot = age * 9.;
        float t = fract(shot);
        if (part == 10) p.z += crew.x;
        if (part == 11 || part == 15) {
            // Both wrists share the translation of the belt. The elbow
            // and then shoulder absorb progressively less of the pull.
            vec3 feed = vec3(-.011*crew.z,.015*crew.w*smoothstep(.03,.16,p.x),crew.x);
            p += feed * (part == 11 ? 1. : weight);
        }
        if (part == 12) {
            float angle = t * 5.;
            p.xy = turn_part(angle)*(p.xy - vec2(0.,.303)) + vec2(-.105*t,.303-.247*t*t);
            p.z -= .082*t;
        }
        if (part == 13) {
            vec3 tip = vec3(0.,.344,-.384);
            float light = (1.-smoothstep(.16,.29,t)) * (.88 + .19 * sin(7.23 * floor(shot)));
            p = tip + (p-tip)*light*vec3(7.5,7.5,9.);
        }
        if (part == 14) p.z += mix(crew.y,crew.x,weight)*smoothstep(.20,.29,p.y);
        return;
    }

    // The cradle elevates with the tube but does not recoil. The block
    // opens after the return stroke and closes behind the incoming round.
    float cycle = firing.w;
    float push = clamp(-crew.x/.128,0.,1.);
    if (part <= 19) {
        vec2 pivot = vec2(drift.z,-.033);
        if (part == 18) {
            if (age < 0. || age > .085) {
                p = vec3(0.);
                return;
            }
            p = bore + (p-bore)*vec3(6.7,6.7,9.)*(1.-smoothstep(.023,.085,age));
        }
        if (part <= 17) {
            float recoil = smoothstep(0.,.074,age)-smoothstep(.084,.42,age);
            p.yz -= normalize(bore.yz-pivot)*recoil*.071;
            if (part == 17) p.x += .093*crew.w;
        }
        mat2 raise = turn_part(firing.y);
        p.yz = pivot+raise*(p.yz-pivot);
        n.yz = raise*n.yz;
    } else if (part == 20 || part == 21) {
        float stride = (part==20 ? 1. : -1.)*sin(drift.x*3.)*firing.z;
        p.yz += vec2(max(0.,stride)*.034,stride*.074)*(1.-smoothstep(.025,.25,p.y));
    } else if (part == 22 || part == 23) {
        vec3 move = crew.xyz;
        if (part == 23) {
            if (cycle<.29 || cycle>.68) p = vec3(0.);
            else p += move;
        } else {
            p += move*weight;
        }
    } else if (part == 24 || part == 25) {
        vec2 axle = vec2(drift.z-.052,.059);
        float angle = 7.*firing.y+.66*push;
        if (part == 24) {
            p.yz = axle + turn_part(angle)*(p.yz-axle);
            n.yz = turn_part(angle)*n.yz;
        } else {
            vec2 handle = vec2(0.,.044);
            p.yz += (turn_part(angle)*handle-handle)*(1.-smoothstep(.015,.092,length(p.yz-axle-handle)));
        }
    } else if (part == 26 && firing.z > 0.) {
        p = vec3(0.);
    }
}

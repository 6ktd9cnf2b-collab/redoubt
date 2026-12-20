# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Blender source for the Somme landscape. Geometry uses the game's X, up, Z.
Grass is modelled in figure centimetres. Other assets use board coordinates.
"""
from math import atan2, cos, exp, hypot, pi, sin, tau
from pathlib import Path
from random import Random
import sys
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from workshop import Model, export, linear
from gardens import garden_wall, rubble

UP = Vector((0, 1, 0))


def ray(a):
    return Vector((cos(a), 0, sin(a)))


def grass(name, count, segments, limit, seed):
    """The small horizontal spread keeps roots together even on a slope."""
    m = Model(name)
    rng = Random(seed)
    ear = name == "Ears"
    for i in range(count):
        a = i*2.4 + rng.uniform(-.51, .51)
        out = ray(a)
        foot = out*rng.uniform(.25, 1.65 if ear else 3.8)
        lean = rng.uniform(1.7, 4.3) if ear else rng.uniform(4.2, 9.4)
        height = limit if i == 0 else limit*rng.uniform(.34, .94)
        width = rng.uniform(.13, .18) if ear else rng.uniform(.22, .43)
        twist = rng.uniform(-.95, .95)
        colour = (1, .95, .79) if ear else (rng.uniform(.8, 1), 1, rng.uniform(.72, 1))
        previous = None
        for j in range(segments+1):
            t = j/segments
            across = ray(a+pi*.5+twist*t)
            point = (foot + UP*height*(t+(.07 if ear else .32)*sin(pi*t))
                     + out*(lean*t*(t if ear else .39+.61*t)) + across*(.84*twist*t))
            if j == segments:
                tip = m.vertex(point, colour)
                m.face((*previous, tip), (0, 0))
            else:
                edge = across*width*(1-.64*t)
                pair = [m.vertex(point+edge*s, colour, .89+.11*s) for s in (-1, 1)]
                if previous:
                    m.face((*previous, *reversed(pair)), (0, 0), True)
                previous = pair
        if ear:
            # Alternate the husks around the top third of the stalk.
            for j in range(8):
                t = .70+j*.035
                base = (foot + UP*height*(t+.07*sin(pi*t)) + out*(lean*t*t)
                        + ray(a+pi*.5+twist*t)*(.84*twist*t))
                wing = ray(a+j*2.4)
                edge = UP.cross(wing)*.31
                tip = base + wing*.81 + UP*(1.02-.035*j) + out*.37
                m.face([m.vertex(base-edge, colour), m.vertex(base+edge, colour),
                        m.vertex(tip, (1, 1, .93))], (1, 0))
    assert max(p[2] for p in m.points) <= limit+.001
    m.finish()


def verge(flowering):
    """A low rosette under arched leaves or a few spent flower heads."""
    m = Model("MeadowFlower" if flowering else "BentGrass")
    rng = Random(2319 if flowering else 4261)
    for i in range(10 if flowering else 16):
        a = i*2.4 + rng.uniform(-.45, .45)
        out, across = ray(a), ray(a+pi/2)
        foot = out*rng.uniform(.25, 3.4)
        long = not flowering and i % 3 != 0
        h = rng.uniform(11, 18.1) if long else rng.uniform(4.5, 10.2)
        reach = rng.uniform(5, 12.5)
        w = rng.uniform(.44, .89) if long else rng.uniform(1.05, 2.25)
        crease = foot + UP*h*.77 + out*(reach*.38)
        tip = foot + UP*(h if long else h*.37) + out*reach + across*rng.uniform(-2, 2)
        tint = (1, .9, .64) if long and i % 2 else (.68, .92, .54)
        base = [m.vertex(foot+across*w*s*.36, tint, .32) for s in (-1, 1)]
        fold = [m.vertex(crease+across*w*s, tint, .78+.21*s) for s in (-1, 1)]
        end = m.vertex(tip, tint)
        m.face((*base, *reversed(fold)), (0, 0), True)
        m.face((*fold, end), (0, 0), True)
    if flowering:
        for i in range(3):
            angle = i*2.4
            point = UP*(18.1-2.7*i) + ray(angle)*(3.1+2.4*i)
            edge = ray(angle+pi/2)*.24
            m.face([m.vertex(p, (.68, .78, .35)) for p in
                    (-edge, edge, point+edge*.65, point-edge*.65)], (0, 0))
            for j in range(5):
                outer = point + ray(angle+j*tau/5)*1.58 + UP*(.4*sin(j+angle))
                wing = ray(angle+j*tau/5+pi/2)*.9
                m.face([m.vertex(point, (1, .48, .05)), m.vertex(outer-wing, (1, .89, .64)),
                        m.vertex(outer+wing, (1, .94, .72))], (2, 0))
    m.finish()


def scrub(level):
    """Low, woody shoots at the edges of the gardens, in centimetres."""
    m = Model(f"ScrubL{level}")
    for i in range(13):
        rng = Random(899+i)
        a = i*2.4+rng.uniform(-.31, .31)
        out, across = ray(a), ray(a+pi/2)
        reach = rng.uniform(19, 39)
        start = out*4 - UP*4
        top = UP*(69-.93*reach) + out*reach
        elbow = top*.61+across*rng.uniform(-6, 6)
        for root, tip in ((start, elbow), (elbow, top)):
            m.face([m.vertex(p, linear("816540")) for p in (root-across, root+across,
                    tip+across*.52, tip-across*.52)], (3, 0))
        # Keep the outline and change only the number of leaf pairs.
        for j in range((2, 4, 7)[level]):
            t = (.86, .32, .62, .08, .74, .48, .21)[j]
            node = elbow.lerp(top,t)
            for side in (-1, 1):
                axis = ray(a+side*(1.3+.38*sin(4*j+i)))
                tip = node + axis*rng.uniform(8, 15) + UP*rng.uniform(-5, 6)
                edge = UP.cross(axis)*rng.uniform(3.2, 5.2)
                mid = node.lerp(tip,.48)+UP*rng.uniform(1, 4)
                colour = linear(rng.choice(("899043","b79f50","757c33","606a31","cac169","acb256")))
                m.face([m.vertex(p, colour, light) for p, light in
                        ((node,.25),(mid-edge,.71),(tip,1.22),(mid+edge,.95))], (3, 0))
        if i%3==1:
            for j in range(4+level):
                wing = ray(a+j*2.4)
                edge = wing.cross(UP)*1.6
                p = top + wing*3.4 + UP*(1.6*sin(i+j))
                m.face([m.vertex(v, linear("e5c777")) for v in (top, p-edge, p+edge)], (3, 0))
    m.finish()


def smooth(a, b, x):
    u = min(1, max(0, (x-a)/(b-a)))
    return u*u*(3-2*u)


def radius(style, angle):
    t = angle + style*1.72
    if style>=3:
        # Two older, slumped bowls in front of C. Keep the apron inside
        # the same two-cell stamp as the impact craters.
        return (.579 + .051*cos(2*t) + .029*sin(3*t) + .028*cos(5*t-.8)
                + .014*sin(11*t) + .012*cos(17*t+style))
    return (.512 + .035*style + .044*sin(2*t) + .026*cos(3*t+.47)
            + .024*sin(6*t) + .014*cos(9*t+style))


def bowl(style):
    """A signed height stamp. The game samples it into the continuous terrain.
    A depth of -1 is the playable floor. RGB stores mud, spoil and standing water.
    """
    m = Model(f"Bowl{style}")
    n = 33
    for j in range(n):
        for i in range(n):
            x, z = (i-16)/16, (j-16)/16
            a = atan2(z, x)
            r = hypot(x, z)/radius(style, a)
            ribs = .5*sin(13*a+style+1.7*r) + .35*cos(9*a-2*r) + .15*cos(23*a+style)
            bottom = 1-smooth(.34, 1.01, r)
            # Uneven collapse towards one side and short radial runnels.
            lip = exp(-((r-1.01)/.237)**2) * (1-smooth(1.2, 1.49, r))
            mass = .32 + .115*sin(3*a+style) + .092*cos(a-style) + .135*ribs
            y = -bottom + lip*mass + .109*ribs*bottom*(1-bottom)*4
            mud = 1-smooth(.78, 1.48, r+.074*ribs)
            spoil = smooth(.46, 1.01, r)*(1-smooth(1.04, 1.42, r))*(.77+.22*ribs)
            puddle = 1-smooth(.12, .67, r+.045*ribs)
            if style>=3:
                # Wider flat bed, scoured wall, and a low breach in one rim.
                slip = .5+.5*cos(a+style)
                bottom = 1-smooth(.41, 1.07-.12*slip, r)
                y = -bottom + lip*mass*(.88-.62*slip) + .49*ribs*bottom*(1-bottom)
                spoil *= .72-.38*slip
                mud = 1-smooth(.88,1.53,r+.1*ribs)
                puddle = 1-smooth(.21,.60,r+.071*ribs+.045*sin(3*a+style))
            m.vertex((x, max(-1, y), z), (mud, spoil, puddle))
            if i and j:
                k = j*n+i
                m.face((k-n-1, k-1, k, k-n), (0, 0), True)
    m.finish()


def clod(m, center, size, angle, dye, n, seed, material):
    """Broken angular chunks with a broad buried base and chipped crest."""
    rng = Random(seed)
    ribs = [rng.uniform(.73, 1.23) for _ in range(n)]
    rings = []
    x, y, z = size
    for height, scale, light in [(-.72, .79, .46), (.1, 1, .86), (.77, .53, 1.13)]:
        row = []
        for i in range(n):
            a = tau*i/n
            r = ribs[i]*scale
            v = ray(angle)*((cos(a)*r+.17*height)*x) + ray(angle+pi*.5)*(sin(a)*z*r)
            v.y = (height+rng.uniform(-.23, .23))*y
            row.append((center+v, light*rng.uniform(.83, 1.17)))
        rings.append(row)
    m.loft(rings, linear(dye), (material, 0), False)


def spoil(style, lod):
    """Broken sod, thrown clay, and a narrow strip of excavated chalk.
    Local X follows the scar or the bank. Positive Z faces away from the trench.
    """
    m = Model(f"Spoil{style}L{lod}")
    rng = Random(7654+style)
    bank = style == 2
    for i in range((8, 24, 49)[lod]):
        # A few overhanging slabs, then successively smaller chips in their lee.
        t = rng.uniform(-1, 1)
        side = rng.uniform(-1, 1)
        if bank:
            p = Vector((.21*t, 0, .068*side + .025*sin(4*t)))
            if i>=6:
                p.z += .19*rng.random()**2
        else:
            reach = .26 if style==0 else .39
            p = Vector((reach*t, 0, .072*sin(t*3)+side*(.14-.06*t*t)))
        r = rng.uniform(.048,.104) if i<5 else rng.uniform(.012,.049) if i<19 else rng.uniform(.004,.023)
        if bank:
            r *= .63 if i<6 else .79
        chalk = rng.random() < (.07,.22,.33)[style]
        turf = style==0 and i<4
        colours = ('756738','8f8045','645734') if turf else (
            ('dbcaad','b1a789','aa9475') if chalk else ('6a4930','876444','423127','664e3e','937355'))
        tilt = rng.uniform(-.62,.62) + (.46 if style==1 else 0)
        size = (r, r*rng.uniform(.27,.55), r*rng.uniform(.41,.90))
        clod(m, p, size, tilt, rng.choice(colours), (4,5,8)[lod], 731*i+91, 2 if turf else int(chalk))
        if turf:
            # A fringe of straw folded against the detached sod.
            straw = Random(i+519)
            for j in range((2,6,12)[lod]):
                root = p + ray(2.4*j)*.57*r
                v = ray(tilt+straw.uniform(-.81,.81))
                across = v.cross(UP)*.006
                tip = root + v*straw.uniform(.04,.13) + UP*straw.uniform(.022,.061)
                bend = (root+tip)*.5 + UP*.021
                dye = linear('b19657' if j%2 else '91834f')
                base = [m.vertex(root+across*s,dye,.46) for s in (-1,1)]
                knee = [m.vertex(bend+across*s*.68,dye,.92) for s in (-1,1)]
                m.face((*base,*reversed(knee)), (2,0))
                m.face((*knee,m.vertex(tip,dye)), (2,0))
    m.finish()


def ejecta(style, lod):
    """Clay plates, loose chalk, broken turf and small splinters on the rim."""
    m = Model(f"Rim{style}L{lod}")
    rng = Random(4924+style)
    n = (5, 6, 9)[lod]
    count = (54, 124, 222) if style>=3 else (23, 57, 134)
    for i in range(count[lod]):
        a = i*2.4+rng.uniform(-.51, .51)
        r = radius(style, a)
        spread = rng.uniform(-.06, .105) if i < 20 else rng.uniform(-.135, .30)
        p = ray(a)*(r+spread)
        wide = rng.uniform(.033, .098) if i < 20 else rng.uniform(.012, .049)
        if style>=3:
            p = ray(a)*(r+rng.uniform(-.20,.32))
            wide *= .85 if i<20 else 1.19
        if i >= count[1]:
            wide *= .49
        chalk = i%9 == 4 or i%13 == 3
        dye = "b9ac8e" if chalk else rng.choice(("745338", "644833", "48382c", "896c48", "52412f"))
        size = (wide*rng.uniform(.43, .81), wide*rng.uniform(.26, .64), wide)
        clod(m, p, size, a+rng.uniform(-.56, .56), dye, n, i+400*style, int(chalk))
    for i in range(3+lod):
        a = .45+style*2.1+i*2.36
        at = ray(a)*(radius(style, a)+.16)
        clod(m, at, (.09+.054*cos(a), .013, .011), a+.58,
             "755033" if i%2 else "98734b", 5, i+37, 2)
    m.finish()


class Tree(Model):
    """Sweep the bark along bent limbs. Caps and leaves have their own finish."""
    def __init__(self, style, lod):
        super().__init__(f"Tree{style}L{lod}")
        self.lod = lod
        self.bark = {}

    def limb(self, joints, dye, seed, tip=False, trunk=False):
        rng = Random(seed)
        n = (8, 15, 26)[self.lod] if trunk else (4, 6, 9)[self.lod]
        tint = linear(dye)
        shade = linear("bf935c")
        prev = None
        distance = .08
        axis = ray(seed)
        if self.lod and len(joints)>2:
            # Interpolate between the same branch junctions at every level.
            curve = []
            steps = (1, 2, 4)[self.lod] if trunk or tip else 2
            for i, ((a, r), (b, s)) in enumerate(zip(joints, joints[1:])):
                before, after = joints[max(0, i-1)][0], joints[min(i+2, len(joints)-1)][0]
                for j in range(steps):
                    t = j/steps
                    p = a.lerp(b, t*t*(3-2*t))
                    p += ((b-before)*(1-t)-(after-a)*t)*(.5*t*(1-t))
                    curve.append((p, r+(s-r)*t))
            joints = curve+[joints[-1]]
        for k, (p, width) in enumerate(joints):
            if k:
                distance += (p-joints[k-1][0]).length
            tangent = (joints[min(len(joints)-1, k+1)][0]-joints[max(0, k-1)][0]).normalized()
            across = tangent.cross(axis).normalized()
            axis = across.cross(tangent).normalized()
            ids = []
            for j in range(n):
                t = j*tau/n
                flute = .104*cos(5*t+distance*3+seed) + .059*sin(11*t+distance*2)
                v = p + (axis*cos(t)+across*sin(t))*width*(1+flute+rng.uniform(-.042, .042))
                level = .92+flute*1.89+rng.uniform(-.16, .16)
                if tip and k==len(joints)-1:
                    v += tangent*width*(.31*sin(t*3)+.55*cos(t)+rng.uniform(-.33,.33))
                if trunk:
                    level *= .63+.38*smooth(-.04, .37, p.y)
                index = self.vertex(v, tint, level)
                self.bark[index] = (j/n, distance*1.32)
                ids.append(index)
            if prev:
                for j in range(n):
                    self.face((prev[j-1], prev[j], ids[j], ids[j-1]), (0, 0), True)
            else:
                self.face(ids[::-1], (2, 0))
            prev = ids
        self.face(ids, (2, 0))
        if not tip:
            return
        # The torn crown exposes fibres of different lengths around a hollow.
        p, w = joints[-1]
        for j in range(10 if trunk else 5):
            t = j*2.4+seed
            out = axis*cos(t)+across*sin(t)
            side = out.cross(tangent)
            a = p + out*w*.59 - tangent*w*.73
            b = a+tangent*w*rng.uniform(1.11, 3.32)+out*w*rng.uniform(-.47, .56)
            base = [self.vertex(a+out*(w*x)+side*(w*z), shade, .68)
                    for x, z in ((.33, -.28), (.33, .3), (-.36, 0))]
            top = self.vertex(b, shade, rng.uniform(.86, 1.24))
            self.face(base, (2, 0))
            for s in range(3):
                self.face((base[s-1], base[s], top), (2, 0))

    def tuft(self, at, seed):
        # Sparse surviving foliage. Keep the same outline at each zoom.
        rng = Random(seed)
        for _ in range((12, 27, 49)[self.lod]):
            a = rng.uniform(0, tau)
            out = ray(a)
            stem = at+out*rng.uniform(.006, .113)+UP*rng.uniform(-.071, .079)
            extent = (1.43, 1.11, 1)[self.lod]
            edge = (out.cross(UP)+UP*rng.uniform(-.47, .47))*rng.uniform(.012, .023)*extent
            end = (out*rng.uniform(.032, .077)+UP*rng.uniform(-.039, .05))*extent
            dye = linear(rng.choice(("87954a", "566632", "8f903b", "7c813b", "636f2b")))
            mid = stem+.47*end + UP*.008
            v = [self.vertex(p, dye, bright) for p, bright in
                 [(stem, .49), (mid+edge, 1), (stem+end, 1.24), (mid-edge, .89)]]
            if self.lod:
                centre = self.vertex(mid+UP*.011, dye, 1.09)
                for k in range(4):
                    self.face((v[k-1], v[k], centre), (3, 0))
            else:
                self.face(v, (3, 0))

    def finish(self):
        super().finish()
        mesh = bpy.data.objects[self.name].data
        coords = mesh.uv_layers.active.data
        for face in mesh.polygons:
            if coords[face.loop_start].uv.x > 1:
                continue
            seam = max(self.bark[v][0] for v in face.vertices)-min(self.bark[v][0] for v in face.vertices) > .5
            for loop in face.loop_indices:
                u, v = self.bark[mesh.loops[loop].vertex_index]
                coords[loop].uv = (1 if seam and u == 0 else u, 1-v)


def orchard(style, lod):
    """A low fork with open scaffolds, and a second tree torn across the crown."""
    m = Tree(style, lod)
    broken = style == 6
    fork = Vector((-.059, .54, .032))
    heart = Vector((.064, .817, -.011))
    m.limb([(UP*-.116, .103), (UP*.035, .09), (Vector((.021,.23,-.01)), .064),
            (fork,.058), (heart,.041), (Vector((.019,1.005,.041)),.028)],
           '644732', 827, True, True)
    for i in range(6):
        d = ray(2.4*i)
        m.limb([(UP*.134,.038), (d*.09+UP*.04,.028),
                (d*.216+UP*.008,.014), (d*.33-UP*.045,.005)], '624933', 155+i)

    def spray(start, end, seed):
        # Alternate clusters about a thin woody shoot. Keep their centres
        # across LODs, varying the count and fold of the individual leaves.
        rng = Random(seed)
        m.limb([(start,.0049),(end,.0016)], '785b37', seed)
        for i in range((7,13,22)[lod]):
            t = rng.uniform(.16,1)
            node = start.lerp(end,t)
            a = i*2.4+seed
            length = rng.uniform(.048,.092)*(1.27,1.1,1)[lod]
            vec = (ray(a)+UP*rng.uniform(-.72,.87))*length
            side = (ray(a+pi/2)+UP*rng.uniform(-.65,.65))*length*.239
            shoulder = node+vec*.64
            hue = rng.choice(('978031','c7a84b','a59e49','85873a','c8af56','697331','858934'))
            dye = linear(hue)
            ids = [m.vertex(p,dye,v) for p,v in ((node+vec*.19,.47),(shoulder+side,.97),
                   (node+vec,1.29),(shoulder-side,.8))]
            if lod==2:
                mid = m.vertex(shoulder+UP*.011,dye,1.14)
                for j in range(4):
                    m.face((ids[j-1],ids[j],mid),(4,0))
            else:
                m.face(ids,(4,0))

    rng = Random(31+style)
    for i in range(8):
        a = i*2.4+rng.uniform(-.27,.27)
        out, side = ray(a), ray(a+pi/2)
        base = fork if i<4 else heart
        lost = i in ((0,2,4,5,7) if broken else (3,6))
        arm = base+out*rng.uniform(.135,.249)+UP*rng.uniform(.1,.24)
        elbow = arm + out*rng.uniform(.135,.224) + side*.063*sin(i) + UP*rng.uniform(.03,.175)
        tip = elbow + out*rng.uniform(.067,.18) + UP*rng.uniform(.13,.25)
        joints = [(base,.041),(arm,.027),(elbow,.018)]
        if not lost:
            joints.append((tip,.008))
        m.limb(joints,'604534',771+i,lost)
        if lost:
            continue
        for k, origin in enumerate([arm, elbow, tip]):
            v = origin+side*((-1)**k)*rng.uniform(.09,.24)+out*rng.uniform(-.06,.095)
            v += UP*rng.uniform(.086,.29)
            m.limb([(origin,.012),(origin.lerp(v,.55)+out*.04,.008),(v,.003)],'604537',820+i*3+k)
            for j in range(4):
                spur = ray(a+1.53*j)*rng.uniform(.105,.191)+UP*rng.uniform(-.085,.15)
                p = v if j<2 else origin.lerp(v,.55)+out*.04
                seed = 1261+17*i+5*k+j
                if (seed%4 and not broken) or (broken and seed%5==1):
                    spray(p,p+spur,seed)
                else:
                    m.limb([(p,.005),(p+spur,.0019)],'644631',seed)
    m.finish()


def tree(style, lod):
    m = Tree(style, lod)
    rng = Random(518+style)
    h = (1.41, 1.09, .76, 1.49)[style]
    tilt = ray(style*1.7)
    foot = Vector((0, -.131, 0))
    knee = UP*(h*.22) + tilt*.016
    elbow = UP*(h*.50) - tilt*(.04+style*.024)
    fork = UP*(h*.77) - tilt*.052
    top = UP*h + tilt*(.11-.064*style)
    m.limb([(foot, .171), (UP*.023, .145), (UP*.116, .119), (knee, .103),
            (elbow, .084), (fork, .071), (top, .053)], "614b38", 87+style, True, True)
    roots = Random(247+style)
    for i in range(6):
        out = ray(2.4*i+roots.uniform(-.52, .52))
        side = out.cross(UP)
        middle = out*roots.uniform(.16,.26)+side*roots.uniform(-.05,.05)
        bend = middle+out*.084+side*roots.uniform(-.086,.086)
        end = bend+out*roots.uniform(.062,.178)+side*roots.uniform(-.074,.074)-UP*.069
        m.limb([(out*.049+UP*roots.uniform(.1,.26), .046), (UP*.056+out*.114, .054),
                (middle+UP*.019, .032), (bend, .018), (end, .005)], "54402f", i+51)
        if lod:
            m.limb([(middle+UP*.019, .019), (middle-side*.093, .011),
                    (middle+out*.083-side*.15-UP*.035,.004)], "594534", i+85)
    for i in range((6, 5, 3, 8)[style]):
        a = i*2.4+rng.uniform(-.52, .52)
        out = ray(a)
        side = out.cross(UP)
        base = rng.choice((knee.lerp(elbow, .68), elbow, fork, fork.lerp(top, .62)))
        span = rng.uniform(.23, .42)
        shoulder = base + out*span*.54 + UP*rng.uniform(.07, .27)
        bend = shoulder + out*span*.46 + side*rng.uniform(-.13, .13) + UP*rng.uniform(-.07, .23)
        end = bend + out*rng.uniform(.041, .16)+UP*rng.uniform(.09, .24)
        broken = (i+style)%3 == 0
        joints = [(base, .051), (shoulder, .039), (bend, .024)]
        if not broken:
            joints.append((end, .011))
        m.limb(joints, "594535", i+7, broken)
        if broken:
            continue
        for k in range(3):
            p = (shoulder, bend, end)[k]
            d = out*rng.uniform(.021, .142)+side*rng.uniform(-.2, .2)
            v = p+d + UP*rng.uniform(.05, .26)
            seed = i*100+k*9
            m.limb([(p, .017), (p.lerp(v, .58)+UP*.037, .011), (v, .004)], "49382b", seed+91)
            if lod:
                for s in (-1, 1):
                    end1 = v + out*.047+side*(.071*s)+UP*(.08+.063*cos(seed+s))
                    m.limb([(p.lerp(v, .58)+UP*.037, .007), (end1, .002)], "504131", seed+54+s)
            if style == 3:
                m.tuft(v, seed+39)
                if k != 0:
                    m.tuft(p, seed+13)
    m.finish()


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    grass("Turf", 5, 2, 17, 187)
    grass("Blades", 9, 3, 19, 731)
    grass("Ears", 2, 4, 26, 229)
    verge(False)
    verge(True)
    for level in range(3):
        scrub(level)
    pebble = Model("Flint")
    clod(pebble, Vector((0, 0, 0)), (.51, .49, .43), .34, "ffffff", 6, 42, 0)
    pebble.finish()
    for style in range(3):
        bowl(style)
        for lod in range(3):
            ejecta(style, lod)
            spoil(style, lod)
            rubble(style, lod)
    for style in (3,4):
        bowl(style)
        for lod in range(3):
            ejecta(style, lod)
    for style in range(4):
        for lod in range(3):
            tree(style, lod)
            garden_wall(style, lod)
    for style in (5,6):
        for lod in range(3):
            orchard(style, lod)
    export("Landscape.glb")

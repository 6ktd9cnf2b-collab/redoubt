# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Uschok winter models and Cycles bakes. Coordinates are X, up, Z."""
from math import atan2, cos, hypot, pi, sin, tau
from pathlib import Path
from random import Random
import sys
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from bake import bake
from scenery import Scene, IRON, SHARD, TILE
from workshop import Model, export, linear

UP = Vector((0, 1, 0))
BARK, FROST, FIR, STONE = range(4)


def ray(a):
    return Vector((cos(a), 0, sin(a)))


def bough(m, root, tip, radius, end, dye, sides):
    axis = (tip-root).normalized()
    a = axis.cross(Vector((1, 0, 0)) if abs(axis.x)<.8 else UP).normalized()
    b = axis.cross(a)
    circle = [a*cos(t*tau/sides)+b*sin(t*tau/sides) for t in range(sides)]
    m.loft([[(p+d*w, .91+.18*d.y) for d in circle] for p, w in
            ((root, radius), (tip, end))], linear(dye), (BARK, 0))


def fir(level):
    """Snow rests in pillows above the drooping, notched fans of needles."""
    m = Model(f'FirL{level}')
    bough(m, -UP*.19, UP*1.22, .051, .009, '51392c', (6, 9, 14)[level])
    for i in range(53):
        rng = Random(378+i)
        t = i/53
        a = i*2.399 + rng.uniform(-.24, .24)
        length = (.40-.33*t**1.5)*rng.uniform(.8, 1.12)
        root = UP*(.34+.87*t)
        out, across = ray(a), ray(a+pi/2)
        bend = rng.uniform(-.12, .12)
        droop = rng.uniform(.26, .47)-.48*t

        def point(u):
            return root + length*(out*u + across*(bend*u*u) - UP*(droop*u+.09*sin(u*pi)))

        if level:
            bough(m, root, point(.74), .013, .004, '634f37', 4)
        width = length*rng.uniform(.25, .42)
        tint = linear(rng.choice(('20443c', '28504a', '325449', '234435')))
        for cap in (False, True):
            if cap and i%7 in (1, 5):
                continue
            rows = []
            n = (3, 5, 9)[level]
            for j in range(n):
                u = j/(n-1)
                f = u*(.84 if cap else 1)
                centre = point(f)
                spread = .081 + .919*sin((.13+.87*u)*pi)
                notch = 1 if cap or j%2 else .65
                w = width*spread*notch*(.82 if cap else 1)
                row = []
                for k in (-1, 0, 1):
                    h = 0 if k else .13*length*spread
                    if cap:
                        h += (.016 if k else .044)*spread + .004
                    pos = centre + k*w*across + UP*h + out*(abs(k)*w*.45)
                    row.append(m.vertex(pos, linear('d8e6ee') if cap else tint, .87 if k else 1.02))
                if rows:
                    for k in range(2):
                        m.face((rows[-1][k], row[k], row[k+1], rows[-1][k+1]),
                               (FROST if cap else FIR, 0), cap)
                rows.append(row)
        if level == 2:
            for j in range(7):
                pos = point(.14+.096*j)
                for k in (-1, 1):
                    tip = pos + (out*.44 + across*k - UP*.23)*width*(1-.05*j)
                    m.face([m.vertex(p, tint) for p in (pos, tip, pos+out*.05)], (FIR, 0))
    m.finish()


def beech(level):
    m = Model(f'BeechL{level}')
    trunk = [UP*y + ray(i*2.3)*.024 for i, y in enumerate((-.22, .24, .55, .81, 1.04))]
    for i, (start, end) in enumerate(zip(trunk, trunk[1:])):
        bough(m, start, end, .074-.016*i, .056-.015*i, '605855', (6, 9, 13)[level])
    for i in range(12):
        rng = Random(101+i)
        a = 2.4*i
        pt = trunk[1+i//5]
        for j in range(3):
            direction = ray(a+rng.uniform(-.45, .45))
            tip = pt+direction*(.18-.009*i-.014*j)+UP*rng.uniform(.069, .177)
            bough(m, pt, tip, .033-.009*j, .021-.008*j, '564941', (4, 6, 8)[level])
            if j < 2:
                m.bar((pt+tip)*.5+UP*(.036-.009*j), ((tip-pt).length*.89, .017, .042-.012*j),
                      'cfdae4', (FROST, 0), yaw=-atan2(tip.z-pt.z, tip.x-pt.x),
                      roll=atan2(tip.y-pt.y,hypot(tip.x-pt.x,tip.z-pt.z)), edge=.006 if level else 0)
            for k in range(1+level):
                fork = pt.lerp(tip, .22+k*.29)
                twig = fork+UP*.11+ray(a+(-1)**(j+k))*.095
                bough(m, fork, twig, .013, .005, '493931', 4)
                if level==2:
                    bough(m, twig, twig+UP*.082+direction*.05, .006, .002, '523d31', 3)
            pt = tip
    m.finish()


def outcrop(level):
    m = Model(f'ScreeL{level}')
    for i in range(5):
        rng = Random(377+i)
        centre = ray(2.4*i)*i*.052
        extent = .24-.038*i
        n = (5, 8, 13)[level]
        colour = linear(rng.choice(('675b55', '524e4f', '665e58')))
        directions = [ray(k*tau/n)*rng.uniform(.79, 1.2) for k in range(n)]
        for cap in (False, True):
            sections = ((.61, .81), (.82, .72), (.87, .31)) if cap else ((-1, 1), (.43, .95), (.68, .69))
            m.loft([[(centre + extent*(d*w+UP*(h+d.x*.19)), .83+.22*h)
                     for d in directions] for h,w in sections], linear('c8d6e0') if cap else colour,
                   (FROST if cap else STONE, 0), cap)
    m.finish()


def hut(level, style, loss):
    """Keep opening positions aligned with Garrison.Window for all four types."""
    m = Scene(f'LogHut{style}L', level, loss)
    wood = ('765039', '855635', '603f2c', '704833')[style]
    trim = ('c7a781', 'bfa280', 'bb9668', 'ccc0a5')[style]
    shutters = ('4c594f', '4c5f65', None, '664032')[style]
    rise = (.256, .219, .288, .238)[style]
    height = .486 if loss<3 else .423
    m.bar((0,-.074,0), (.833,.232,.649), '6c6259', SHARD)
    if loss<4:
        # A shell opening looks into the dark loft. Keep the centre below
        # the eaves so broken roof boards reveal the beams underneath.
        m.bar((0,.068,0), (.774,.126,.579), '483121')
        for side in (-1, 1):
            m.bar((side*.376,height/2,0), (.018,height,.562), wood)
            m.bar((0,height/2,side*.277), (.749,height,.021), wood)
        if loss:
            for i in range(5):
                m.bar((.16-i*.12,height-.037,.012), (.045,.043,.571), '4e321f',
                      pitch=.33 if i==0 and loss>1 else 0)
        for i in range(10):
            y = height*(i+.5)/10
            for s in (-1, 1):
                m.bar((s*.387,y,0), (.017,height/10*.97,.602), wood, edge=.007 if level else 0)
                m.bar((0,y,s*.286), (.796,height/10*.96,.015), wood, edge=.006 if level else 0)
                if level:
                    for end in (-1, 1):
                        m.bar((s*.398,y,end*.275), (.053,.043,.045), '997552', edge=.009)
        for s in (-1, 1):
            m.window(s*.395,.306,0,s*pi/2,.161,.188,trim,shutters,True,loss>=2 and s==1)
            m.window((.113 if style==2 else .244)*s,.307,.297,0,.137,.187,trim,shutters,True,loss>=2)
            if loss<2 or s<0:
                m.gable(.367*s,height,0,.044,.289,rise,wood,0)
                m.window(.391*s,height+.067,0,s*pi/2,.068,.071,trim)
        m.window(0,.307,-.295,pi,.159,.18,trim,shutters,True)
        x = -.245 if style==2 else 0
        m.bar((x,.212,.301), (.144,.364,.02), '462e20')
        m.bar((x,.071,.366), (.204,.054,.123), '75635b', SHARD)
        for s in (-1, 1):
            m.bar((x+s*.077,.213,.314), (.02,.377,.027), trim)
            m.bar((x,.2+s*.113,.319), (.14,.014,.014), '241d18', IRON)
        if level:
            for i in range(5):
                m.bar((x+(i-2)*.027,.211,.312), (.025,.344,.008), '745132')
        for s in (-1, 1):
            pitch = s*atan2(rise,.353)
            length = hypot(rise,.353)
            count = (6, 12, 21)[level]
            for i in range(count):
                u = (i+.5)/count
                if u>1-loss*(.21 if s==1 else .09)+.056*sin(37*u):
                    continue
                damage = min(1,max(0, (u+.23*loss-1)*5))
                span = 1-damage*(.12+.55*abs(sin(i*2+s)))
                pos = Vector(((u-.5)*.903,height+rise*(1-span*.5),.1765*s*span))
                m.bar(pos, (.908/count,.043,length*span), '594435', pitch=pitch)
                if damage<.65:
                    m.bar(pos+UP*(.034+.004*sin(u*32)), (.938/count,.039,length*span+.015),
                          'cbd9e2', TILE, pitch=pitch, edge=.01 if level else 0)
            for k in range(6-loss):
                x = -.409+.161*k
                m.link((x,height-.023,.359*s),(x,height+rise-.024,0),.038,'58402e')
        if loss<2:
            m.chimney(-.254,height+rise+.09,-.103)
    if loss:
        rng = Random(193+style)
        for i in range(6*loss):
            pos = (rng.uniform(.05,.35) if loss<4 else rng.uniform(-.31,.31), .044+.002*i,
                   rng.uniform(.28,.35) if loss<4 else rng.uniform(-.24,.24))
            m.bar(pos, (.289,.036,.055), rng.choice(('372622','543829','866147')),
                  yaw=rng.uniform(-pi,pi), roll=rng.uniform(-.18,.18), edge=.007 if level else 0)
            if level==2:
                m.bar(Vector(pos)+UP*.022, (.096,.015,.022), 'ad8158',
                      yaw=rng.uniform(-pi,pi), roll=rng.uniform(-.31,.31))
        if loss==4:
            for i in range(7):
                length = .32+.033*i
                m.bar((-.38+length*.5,.065+.031*(6-i),-.287), (length,.034,.036),
                      '4a3528', edge=.007 if level else 0)
    m.finish()


def verge(level):
    """Split posts flank the road. Heavier logs reinforce the shelters."""
    m = Model(f'PostL{level}')
    m.bar((0,.065,0), (.068,.47,.064), '664c35', (BARK,0), edge=.008 if level else 0)
    m.bar((0,.30,0), (.077,.024,.072), 'd6dfe8', (FROST,0), edge=.007 if level else 0)
    if level:
        m.bar((0,.233,0), (.069,.039,.065), 'a3917c', (BARK,0))
    if level==2:
        m.bar((0,.225,.033), (.009,.08,.008), '5e4536', (BARK,0), roll=.05)
    m.finish()
    m = Model(f'LogsL{level}')
    n = (5,8,13)[level]
    for i in range(4):
        y = .051*i-.031
        bough(m,Vector((-.38,y,0)),Vector((.37-.054*i,y,0)),.033,.031,'654934',n)
    m.bar((-.084,.144,0), (.611,.028,.064), 'd0dbe6', (FROST,0), edge=.009 if level else 0)
    for x in (-.32,.16):
        bough(m, Vector((x,-.12,.041)),Vector((x,.191,.054)),.029,.026,'533e2c',n)
        m.bar((x,.19,.054), (.047,.018,.047), 'cddae8', (FROST,0), roundness=n)
    m.finish()


def footprints(level):
    """One stride sequence along +Z. Colour stores shade, height and opacity."""
    m = Model(f'BootsL{level}')
    for step in range(6):
        foot = (-1)**step
        x = foot*.052 + .023*sin(step*.81)
        z = (step+.5)/6
        for heel in ((False, True) if level else (False,)):
            last = None
            n = (6, 10, 16)[level]
            for radius, shade, depth, alpha in ((.39,.17,.1,.97),(.79,.34,.2,.91),
                                                (1,.81,.82,.79),(1.26,.91,.66,0)):
                ring = []
                for k in range(n):
                    t = tau*k/n
                    u = radius*.037*cos(t)*(.85 if heel else 1+.17*sin(t))
                    v = radius*sin(t)*(.064 if not level else .019 if heel else .041)
                    if level:
                        v += -.041 if heel else .025
                    ring.append(m.vertex((x+u+foot*v*.1,0,z+v),(shade,depth,alpha)))
                if last:
                    for k in range(n):
                        m.face((last[k-1],last[k],ring[k],ring[k-1]),(0,0))
                else:
                    m.face(ring,(0,0))
                last = ring
    m.finish()


def flake():
    m = Model('Snowflake')
    center = m.vertex((0, 0, 0), (1, 1, 1))
    ring = [m.vertex(ray(i*tau/8), (.81,.89,.98)) for i in range(8)]
    for i in range(8):
        m.face((center, ring[i-1], ring[i]), (0,0))
    m.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        fir(lod)
        beech(lod)
        outcrop(lod)
        verge(lod)
        footprints(lod)
        for variant in range(4):
            for state in range(5):
                hut(lod, variant, state)
    flake()
    export('Winter.glb')
    for tile in ('Drift', 'Slate'):
        bake(tile, 1024)

# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Brick garden boundaries at Pozières. Exported by landscape.py."""
from math import cos, sin, tau
from random import Random
from scenery import Scene, BRICK, LIME, SHARD, IRON
from workshop import linear


def garden_wall(style, level):
    """Broken runs, one tile long. The silhouette is shared across LODs."""
    m = Scene(f"Garden{style}L", level)
    courses = (
        (8, 8, 8, 7, 5, 6, 4, 1, 2, 1, 0, 0),
        (2, 1, 0, 0, 1, 3, 3, 5, 6, 5, 7, 7),
        (0, 1, 2, 5, 6, 4, 3, 2, 1, 1, 0, 0),
        (6, 5, 5, 4, 1, 0, 0, 0, 0, 1, 2, 3),
    )[style]
    rng = Random(247+style)
    stone = ('c8ae87', 'c5b493', 'b68d68', 'd4c197')[style]
    bricks = ('9c5130', 'b25e37', '85452e', 'be7350', 'ad644a', '77422f')
    # Bury the footing in the slope. A break goes right down to the ground.
    for i, count in enumerate(courses):
        if not count:
            continue
        x = (i-5.5)/12
        top = .034*count
        depth = .101+rng.uniform(-.009, .009)
        # A sloping fracture through the mortar, with chipped corners in
        # front and behind. Keep these profiles stable at all zoom levels.
        chip = Random(839*i+style)
        fall = chip.uniform(-.025,.025)
        rings = []
        for s in (-1, 1):
            z = s*depth/2
            rings.append([((x-.042,-.13,z),.47), ((x+.042,-.13,z),.47),
                          ((x+.042,top+fall-.022,z),.74), ((x+.022,top+fall,z),1.18),
                          ((x-.029,top-fall+chip.uniform(-.013,.018),z),1.04),
                          ((x-.042,top-fall-.016,z),.83)])
        m.loft(rings, linear(stone), LIME, False)
        width = chip.uniform(.046,.092)
        m.bar((x, top+.008, chip.uniform(-.029,.025)), (width, .031, depth*.86),
              rng.choice(bricks), SHARD, pitch=chip.uniform(-.45,.32),
              roll=fall*17, yaw=chip.uniform(-.44,.43), edge=.007 if level else 0)
        if level:
            m.bar((x+.017,top+.018,.035), (.041,.029,.042), 'd6bd91', SHARD,
                  pitch=.51*sin(i), yaw=i*2.7, roll=fall*14, edge=.007)
            for side in (-1, 1):
                for row in range(count):
                    if (i*3+row*7+style*5)%11 >= (6 if m.fine else 3):
                        continue
                    dx = .018*(row%2)
                    m.bar((x+dx, .017+row*.034, side*depth*.49), (.078, .029, .018),
                          bricks[(i+2*row+style)%6], SHARD, roll=.04*sin(i+row),
                          edge=.003 if m.fine else 0)
        if count>=7 and i not in (0,1,10,11):
            m.bar((x, top+.034, 0), (.093, .032, .139), 'bcab8c', SHARD,
                  pitch=.17*sin(i), roll=-.19, edge=.006 if level else 0)
    if style in (0, 1):
        x = -.421 if style==0 else .418
        h = .401 if style==0 else .349
        m.bar((x, h/2-.055, 0), (.152, h+.11, .172), 'ab6442', BRICK)
        m.bar((x, h-.017, 0), (.172, .032, .195), 'a49176', SHARD)
        if style==0:
            m.bar((x+.008, h+.018, -.003), (.179, .039, .198), 'cabb98', SHARD,
                  roll=.063, yaw=.09, edge=.008 if level else 0)
        else:
            for j in range(3):
                m.bar((x+.032*(j-1),h+.011,.042*sin(j*4)), (.063,.037,.106),
                      bricks[j], SHARD, yaw=.22*j, roll=.34*sin(2*j), edge=.005 if level else 0)
        if level:
            for y in (.108, .288):
                m.bar((x, y, .093), (.109, .021, .016), '483c2e', IRON)
                m.bar((x-.036, y+.012, .108), (.019, .042, .022), '7b5230', IRON)
    if style==3:
        # A splintered gate still hangs from one side of the opening.
        m.link((-.311, .186, .082), (.089, .022, .155), .028, '6f4a32', depth=.042)
        if level:
            for i in range(5):
                m.bar((-.276+i*.069, .103-i*.018, .112+i*.012),
                      (.047, .244-.03*i, .022), '947756', roll=-.28-i*.09)
    m.finish()


def rubble(style, level):
    """Broken wall, fallen rafters and a thin scatter of chips, in tiles."""
    m = Scene(f"Debris{style}L", level)
    rng = Random(737+style)
    lime = ('c4b28e','9e8264','d3b99a','8a7058','ab9988')
    brick = ('9c573a','ad6a48','78402f','9c644a','714234')
    # The long axis follows the foot of the wall. Rim.gdshader seats each
    # fragment on the actual terrain. Material zero blends with the soil.
    h = (.097,.063,0)[style]
    if h:
        n = (8,12,16)[level]
        base = []
        for y,scale,light in ((-.035,1,.49),(.009,.84,.64),(h,.23,.85)):
            edge = []
            for j in range(n):
                a = tau*j/n
                r = scale*(1+.183*sin(5*a+style)+.076*sin(7*a))
                edge.append(((.374*r*cos(a),y,.206*r*sin(a)),light))
            base.append(edge)
        m.loft(base,linear('987760'),0,False)
    for i in range((12,32,65)[level] if h else (6,15,28)[level]):
        a = i*2.4+rng.uniform(-.6,.6)
        r = rng.random()**.59
        x,z = (.435*r*cos(a),.282*r*sin(a)) if h else (.267*r*cos(a),.117*r*sin(a))
        y = max(0,1.13-1.54*r)*h
        scale = (.65 if i<12 else .47 if i<32 else .30) if h else .32
        size = scale*rng.uniform(.064,.135)
        # A few broken red stretchers amongst porous, pale lime fragments.
        if i%3==0:
            m.bar((x,y+size*.12,z),(size,size*.44,size*.58),rng.choice(brick),SHARD,
                  pitch=.51*sin(i),yaw=a,roll=rng.uniform(-.88,.93),edge=.005 if level else 0)
        else:
            n = 4+level
            rings = []
            for high,wide,light in ((-.25,1,.5),(.34,.71,1.08)):
                rings.append([((x+size*.57*wide*cos(t),
                                y+size*(high+.14*sin(3*t+i)),
                                z+size*.46*wide*sin(t)),light)
                              for t in (a+tau*j/n for j in range(n))])
            m.loft(rings,linear(rng.choice(lime)),SHARD,False)
    if style==0:
        # Three bonded courses have toppled together.
        for j in range(3):
            for k in range(3-j):
                m.bar((-.167+.079*k+.03*j, .081+.032*j,.027+j*.021),
                      (.077,.031,.067),brick[(k+j)%5],SHARD,pitch=.41,roll=.1,
                      edge=.004 if level else 0)
    elif style==1:
        m.link((-.33,.008,.176),(.214,.121,-.055),.043,'684730',2,depth=.057)
        m.link((-.245,.098,-.088),(.348,.019,.138),.035,'92653d',2,depth=.046)
        for j in range(2+level):
            m.link((.202,.116,-.046-.006*j),(.263+.021*sin(j*4),.114+.01*j,-.06-.009*j),
                   .012,'d8af7f',2)
    m.finish()

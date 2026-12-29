# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Canal miniatures for Redoubt. blender -b --factory-startup --python art/nimy.py -- --proof

The canal follows X. The deck is at Y = 0, water at -.37, both banks at
Z = +/-2.5. The two leaves of the lift bridge hinge on the abutments.
"""
from pathlib import Path
from math import cos, sin, tau, pi
from random import Random
import sys
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from scenery import Scene, IRON, BRICK, TILE, GLASS, ZINC, PAINT, SHARD, LIME, CORD
from canopy import spray
from landscape import Tree, UP, ray
from workshop import OUT, export, linear

TIMBER = ('987048', '9c7348', '8c6342', 'a3805a', '886548')
PIVOT = 1.19
STEEL = '525c5f'
RUST = '794638'
TRIM = 'b6ad89'
STONE = 'a6957b'


def post(m, x, z, y=0):
    m.bar((x, y+.029, z), (.108, .058, .108), STEEL, IRON, roundness=m.n)
    m.bar((x, y+.105, z), (.074, .131, .074), '473b31', IRON, roundness=m.n)
    m.bar((x, y+.163, z), (.109, .032, .109), RUST, IRON, roundness=m.n)


def support(level, index):
    m = Scene(f'NimyFoot{index}L', level)
    width = (1.13, 2.12, 2.08)[index]
    for s in (-1, 1):
        m.bar((0, -.38, s*2.52), (width, .68, .3), '8b5a46', BRICK)
        m.bar((0, -.076, s*2.56), (width+.036, .153, .22), STONE, SHARD,
              edge=.01 if level else 0)
        for t in (-1, 1):
            x = t*(width/2+.084)
            m.bar((x, -.321, s*2.49), (.16, .722, .44), '8a624c', BRICK)
            m.bar((x, .062, s*2.49), (.187, .063, .481), 'b8a783', SHARD)
            if level:
                post(m, x, s*2.44, .092)
            if m.fine:
                for k in range(5):
                    m.bar((x, -.32+.078*k, s*2.27), (.166, .074, .053),
                          ('877b66', '9d8976')[k % 2], SHARD, edge=.003)
        if index == 0:
            # Square posts with iron collars at the two hinge pins.
            for x in (-.489, .489):
                m.bar((x, .293, 2.45*s), (.079, .85, .078), '48625a', PAINT)
                m.bar((x, .54, 2.45*s), (.092, .066, .096), STEEL, IRON)
                m.link((x, .05, 2.79*s), (x, .42, 2.46*s), .045, STEEL, IRON)
                if level:
                    m.lamp(x, .755, 2.45*s)
                    m.link((x-.086, .071, 2.45*s), (x+.086, .071, 2.45*s), .074,
                           '504335', IRON, sides=m.n)
            # V-shaped lock gates with mitre posts below deck level.
            for t in (-1, 1):
                a, b = Vector((t*3, -.295, 2.49*s)), Vector((t*3+.68, -.295, 0))
                m.link(a, b, .34, '624833', depth=.092)
                for k in range(7+5*level):
                    p = a.lerp(b, (k+.5)/(7+5*level))
                    m.bar(p, (.17, .466, .086), ('4d4136','6c4a34')[k % 2])
                for dy in (-.117, .132):
                    d = Vector((0, dy, 0))
                    m.link(a+d, b+d, .053, '3b4842', IRON, depth=.208)
        if index == 1 and level:
            # Bearings below the pair of independent iron decks.
            for x in (-.92, -.09, .09, .92):
                m.bar((x, -.245, s*2.39), (.15, .16, .231), '4c4a40', IRON)
    if index == 2:
        # Keep the southern pivot visible when the span is turned away.
        m.bar((0, -.45, PIVOT), (1.04, .589, 1.04), '8a6248', BRICK, roundness=m.n*2)
        m.bar((0, -.206, PIVOT), (1.136, .097, 1.136), STONE, SHARD, roundness=m.n*2)
        m.bar((0, -.135, PIVOT), (.909, .064, .909), '686054', IRON, roundness=m.n*2)
        if level:
            for i in range(15+level*5):
                phi = tau*i/(15+level*5)
                m.bar((.463*sin(phi), -.132, PIVOT+.463*cos(phi)), (.044, .049, .045),
                      STEEL, IRON, yaw=phi)
    m.finish()


def sleepers(m, x, z, length):
    n = round(length*6)
    for k in range(n):
        pos = z+length*((k+.5)/n-.5)
        m.bar((x, -.053, pos), (.752, .058, .074), ('644736', '634f3c', '77563e')[k % 3],
              edge=.004 if m.fine else 0)
        if m.fine:
            for t in (-1, 1):
                m.bar((x+t*.188, -.023, pos), (.103, .009, .067), '614538', IRON)
                for d in (-1, 1):
                    m.bar((x+t*.188+d*.037, -.016, pos), (.014, .014, .015), '53453a', IRON)
    for t in (-1, 1):
        m.bar((x+t*.188, -.011, z), (.037, .033, length), 'a0917d', IRON)
        if m.level:
            m.bar((x+t*.188, -.021, z), (.058, .014, length), '6a4633', IRON)


def railings(m, x, z, length, style, height):
    tone = ('4c6257', '62564a', '486069')[style]
    count = round(length*(1.9 if not m.level else 3.2))
    w = .032 if not m.level else .023
    for i in range(count+1):
        pos = z+length*(i/count-.5)
        m.bar((x, height*.43, pos), (w, 1.23*height, w), tone, PAINT)
        if m.level and i<count:
            m.link((x, .02 if i%2 else height, pos), (x, height if i%2 else .02, pos+length/count),
                   .013, tone, PAINT)
        if m.fine:
            m.bar((x, .029, pos), (.049, .062, .046), '605441', IRON)
            for s in (-1, 1):
                m.bar((x+s*.013, height, pos), (.026, .019, .018), TRIM, IRON, roundness=6)
    m.bar((x, height, z), (w, w, length+.033), TRIM, PAINT, edge=.004 if m.fine else 0)
    if style == 1 or m.level:
        m.bar((x, height*.41, z), (.024, .031, length), tone, PAINT)


def counterweight(m, width, p, depth, side, tint):
    rings = []
    half = width/2
    for i in range(5):
        z = p+depth*(i*.25-.5)
        edge = min(half, ((2.49-side*PIVOT)**2-(z-PIVOT)**2)**.5)
        rings.append([((x*edge, y, z), .91 if y<0 else 1)
                      for x,y in ((-1,-.114), (1,-.114), (1,.004), (-1,.004))])
    m.loft(rings, linear(tint), 0, False)
    if m.level:
        for i in (-1, 1):
            edge = [(ring[i][0][0], -.084, ring[i][0][2]) for ring in rings]
            for a,b in zip(edge, edge[1:]):
                m.link(a,b,.021,STEEL,IRON,depth=.062)


def deck(m, index, s):
    width = (.94, 2, 1.932)[index]
    h = (.261, .285, .238)[index]
    z = 1.247*s
    if index == 1:
        # Two separate plate girders. The present tall truss postdates 1914.
        for x in (-.5, .5):
            m.bar((x, -.115, z), (.992, .086, 2.494), STEEL, IRON)
            sleepers(m, x, z, 2.494)
            for d in (-1, 1):
                side = x+d*.451
                outer = x*d > 0
                top = .163 if outer else .059
                m.bar((side, (top-.24)/2, z), (.064, top+.24, 2.494), '506067', PAINT)
                for y in (top, -.227):
                    m.bar((side, y, z), (.112, .029, 2.494), '978c77' if y>0 else STEEL, IRON)
                if m.level:
                    for k in range(8):
                        p = (k+.5)*s*2.494/8
                        m.bar((side, (top-.226)/2, p), (.102, top+.208, .035), '6b7b7b', PAINT)
                        if m.fine:
                            for y in (-.19, -.129, -.065, .005, top-.033):
                                m.bar((side+d*.051, y, p), (.017, .017, .017), TRIM, IRON, roundness=6)
                            if outer:
                                m.bar((side-d*.054, .112, p), (.011, .018, .018), TRIM, IRON)
    else:
        # Round the swing bridge ends about their actual pin. The short
        # counterweight end otherwise sweeps through the quay mid-turn.
        length = 2.49 if index == 0 else 2.06 if s > 0 else 2.35
        z = s*length/2
        m.bar((0, -.072, z), (width, .083, length), '5b4332')
        for d in (-1, 1):
            m.bar((d*(width/2-.063), -.117, z), (.086, .167, length), '4e5551', IRON)
            if m.level:
                m.bar((d*(width/2-.063), -.199, z), (.113, .017, length), '67594a', IRON)
        count = (13, 21, 28)[m.level]
        for k in range(count):
            p = (k+.5)*s*2.49/count
            tint = TIMBER[(3*k+int(s))%5]
            if index == 2 and abs(p)+1.245/count>length:
                counterweight(m, width, p, 2.49/count-.003, s, tint)
                continue
            m.bar((0, -.016, p), (width, .039, 2.49/count-.003), tint,
                  edge=.003 if m.fine else 0)
            if m.fine:
                for d in (-1, 1):
                    m.bar((d*(width/2-.066), .005, p), (.014, .006, .014), STEEL, IRON, roundness=7)
        if index == 2:
            for t in (-1, 1):
                m.bar((t*.742, .022, z), (.072, .058, length), '867563')
                m.bar((t*.271, .007, s*1.221), (.128, .016, 2.442), '846044')
    for d in (-1, 1):
        railings(m, d*(width/2-.016), z, 2*abs(z)-.059, index, h)


def span(level, index, half=False):
    m = Scene(f'NimySpan{index}L', level)
    if not half:
        deck(m, index, -1)
    deck(m, index, 1)
    m.finish()


def rails(level):
    m = Scene('NimyRailsL', level)
    rng = Random(23)
    for x in (-.5, .5):
        m.bar((x, -.118, 0), (.965, .116, 1), '756d62', SHARD)
        sleepers(m, x, 0, 1)
        for _ in range((5, 28, 89)[level]):
            w = rng.uniform(.025, .065)
            m.bar((x+rng.uniform(-.478, .478), -.058, rng.uniform(-.49, .49)),
                  (w, w*.64, w*.81), rng.choice(('7b7869', 'a49789', '61594a')), SHARD,
                  pitch=rng.random(), yaw=rng.random())
    m.finish()


def barge(level):
    m = Scene('NimyBargeL', level)
    rng = Random(1914)
    m.bar((0, -.046, 0), (2.26, .144, .72), '372e28')
    for s in (-1, 1):
        m.bar((0, .051, s*.339), (2.21, .22, .052), '53392c')
        m.bar((0, .175, s*.339), (2.26, .034, .064), '2e2822', IRON)
        for t in (-1, 1):
            m.bar((1.195*t, .084, s*.233), (.383, .201, .051), '674531', yaw=t*s*.65)
        m.bar((s*1.336, .082, 0), (.062, .207, .265), '453426')
        for i in range(3+3*level):
            m.bar(((i/(2+3*level)-.5)*2, .084, s*.315), (.042, .209, .038), '37251e')
    m.bar((.89, .176, 0), (.407, .193, .621), '494038')
    for _ in range(4+10*level):
        m.bar((rng.uniform(-1, .6), .052+rng.random()*.086, rng.uniform(-.229, .229)),
              (.483, .049, .054), rng.choice(('342a24', '64412b', '292421')),
              yaw=rng.random()*pi, roll=rng.uniform(-.24, .24))
    m.finish()


def locomotive(level):
    m = Scene('NimyEngineL', level)
    # A short tank shunter. The two running rails share the gauge above.
    m.bar((0, .279, 0), (.696, .114, 2.024), '393732', IRON)
    m.bar((0, .368, 0), (.785, .064, 2.122), '282924', IRON)
    m.bar((0, .597, -.25), (.497, 1.408, .497), '363b36', IRON, pitch=pi/2, roundness=m.n*2)
    for s in (-1, 1):
        m.bar((0, .316, 1.058*s), (.793, .135, .068), '8c3523', PAINT)
        for x in (-.24, .24):
            m.bar((x, .316, 1.122*s), (.069, .103, .069), STEEL, IRON, pitch=pi/2, roundness=m.n)
            m.bar((x, .316, 1.178*s), (.133, .036, .133), STEEL, IRON, pitch=pi/2, roundness=m.n)
        m.bar((s*.286, .504, .041), (.143, .351, .964), '3e5242', PAINT)
        m.bar((s*.334, .718, .654), (.062, .678, .649), '384c42', PAINT)
        m.bar((s*.369, .88, .588), (.019, .232, .232), '98845c', IRON)
        m.bar((s*.38, .88, .588), (.021, .199, .194), '253235', GLASS)
        if level:
            m.bar((s*.358, .654, .051), (.016, .017, .924), 'b6a36b', PAINT)
            m.lamp(s*.287, .467, -.976)
            m.link((s*.371, .71, -.037), (s*.371, .71, -.723), .018, TRIM, IRON)
        for z in (-.617, -.186, .245):
            m.bar((.196*s, .173, z), (.337, .078, .337), '322c28', IRON, roll=pi/2, roundness=m.n*2)
            m.bar((.241*s, .173, z), (.274, .015, .274), '8b4232', PAINT, roll=pi/2, roundness=m.n)
            for i in range(3+level*2):
                phi = pi*i/(3+level*2)
                m.link((s*.256, .173-.14*sin(phi), z-.14*cos(phi)),
                       (s*.256, .173+.14*sin(phi), z+.14*cos(phi)), .019, '413d34', IRON)
        m.bar((.287*s, .141, -.232), (.036, .043, 1.081), 'aea282', IRON)
    m.bar((0, .713, .675), (.614, .617, .596), '28302a', IRON)
    m.bar((0, 1.051, .669), (.828, .067, .817), '282926', IRON, edge=.017)
    m.bar((0, .914, -.703), (.141, .342, .141), '262925', IRON, roundness=m.n)
    m.bar((0, 1.079, -.703), (.193, .044, .193), '4a4432', IRON, roundness=m.n)
    m.bar((0, .866, -.114), (.194, .121, .194), '81734e', IRON, roundness=m.n)
    m.bar((0, .598, -.965), (.448, .056, .448), '242720', IRON, pitch=pi/2, roundness=2*m.n)
    if level:
        for i in range(3):
            m.bar((0, .597, -.514+.373*i), (.508, .033, .508), '847851', IRON,
                  pitch=pi/2, roundness=2*m.n)
    if m.fine:
        for i in range(19):
            p = tau*i/19
            m.bar((.201*cos(p), .598+.201*sin(p), -.998), (.019, .019, .023), STONE, IRON)
    m.finish()


def damaged(level, index):
    m = Scene(f'NimyBroken{index}L', level)
    width = (.94, 1.99, 1.89)[index]
    rng = Random(index+1914)
    for s in (-1, 1):
        if index == 1:
            # The two decks fail separately. Rails curl up at the break
            # while the disconnected sleepers drop below the waterline.
            for d in (-1, 1):
                length = 1.49 if s*d<0 else .86
                x = .5*d
                for t in (-1, 1):
                    edge = x+t*.444
                    p = Vector((edge, .1 if d*t>0 else .026, 2.48*s))
                    q = Vector((edge+t*.026, -.31, (2.49-length)*s))
                    m.link(p, q, .079, '54483f', IRON, depth=.057)
                    for y in (-.03, -.11, -.18):
                        m.link(p+Vector((0,y,0)), q+Vector((0,y,0)), .09, '605446', IRON)
                    if level:
                        for k in range(3+level):
                            at = p.lerp(q, (k+.2)/(3+level))
                            m.bar(at-Vector((0,.118,0)), (.114, .244, .038), '826550', IRON)
                    rail = x+t*.188
                    points = [(rail, .002, s*2.5), (rail, -.035, s*2.22),
                              (rail-.082*d, -.101, (2.67-length)*s),
                              (rail+.185*t, .216 if t==s else -.302, s*(1.93-length))]
                    for a, b in zip(points, points[1:]):
                        m.link(a, b, .053, '877467', IRON, depth=.037)
                for k in range(4+level):
                    w = length*(k+.294)/(4+level)
                    m.bar((x, -.054-.337*w/length, (2.49-w)*s), (.765, .062, .091),
                          '5f4939', roll=rng.uniform(-.175,.135), yaw=.133*cos(k*8))
            continue
        reach = .882
        m.bar((0, -.252, s*(2.49-.5*reach)), (width, .084, reach), '43382c', pitch=-s*.32)
        for t in (-1, 1):
            x = t*(width/2-.046)
            m.link((x, .165, s*2.48), (x, -.42, s*.78), .047, '494a42', IRON)
            for k in range(3+level):
                q = k/(3+level)
                m.link((x, .16-.58*q, s*(2.48-1.7*q)),
                       (x+t*.035, -.08-.48*q, s*(2.53-1.74*q)), .023, '624737', IRON)
        for k in range(5+3*level):
            z = rng.uniform(.882, 2.48)
            m.bar((rng.uniform(-.27, .27), -.107-(2.48-z)*.18, s*z),
                  (width*rng.uniform(.31, .75), .056, .112), rng.choice(('5c4231', '49382d', '332e28')),
                  yaw=rng.uniform(-.61, .61), roll=rng.uniform(-.24, .24))
        for i in range(5+level*3):
            x = width*((i+.5)/(5+level*3)-.5)
            end = 2.23-rng.uniform(.39, 1.33)
            m.link((x, -.024, 2.49*s), (x+.043, -.27+.14*sin(i), end*s),
                   .89*width/(5+level*3), TIMBER[i%5], depth=.053)
    m.finish()


def marker(level):
    m = Scene('NimyChargeL', level)
    # Red and ivory markers on the bank are visible above the parapets.
    m.crate(0, .068, 0)
    m.bar((0, .209, 0), (.027, .401, .027), '675344')
    m.bar((0, .353, 0), (.186, .168, .021), 'bd3925', PAINT)
    m.bar((0, .374, 0), (.037, .081, .029), 'fff1b7', PAINT)
    m.bar((0, .309, 0), (.037, .033, .029), 'fff1b7', PAINT)
    if level:
        for s in (-1, 1):
            m.bar((s*.092, .353, 0), (.015, .171, .029), '4f4138', IRON)
        m.link((0, .1, 0), (-.23, .008, -.13), .009, '312921', CORD)
    if m.fine:
        m.lamp(.126, .059, 0)
    m.finish()


def quay(level):
    m = Scene('NimyQuayL', level)
    # Length four spans a single module of quay, including a mooring bollard.
    m.bar((0, -.36, 0), (4, .687, .147), '836044', BRICK)
    count = (4, 9, 14)[level]
    for i in range(count):
        x = -2+(i+.5)*4/count
        m.bar((x, -.036, 0), (4/count-.005, .103, .213),
              ('988870', 'a2957a', '948777')[i % 3], SHARD, edge=.007 if level else 0)
    for s in (-1, 1):
        m.bar((s*1.515, -.288, .083), (.114, .558, .102), '514331')
        if level:
            for y in (-.11, -.279):
                m.bar((s*1.515, y, .083), (.125, .045, .117), '544738', IRON)
    post(m, -.76, -.005, .014)
    m.finish()


def wall(level):
    m = Scene('NimyWallL', level)
    m.bar((0, .057, 0), (1, .213, .062), '974632', BRICK)
    m.bar((0, .167, 0), (1, .033, .079), 'b8a885', SHARD)
    for s in (-1, 1):
        x = .463*s
        m.bar((x, .1, 0), (.072, .28, .09), '854a38', BRICK)
        m.bar((x, .237, 0), (.082, .029, .104), STONE, SHARD)
        if level:
            for i in range(3):
                m.bar((0, .039+i*.049, s*.031), (.863, .008, .004), 'b79a83', LIME)
                if m.fine:
                    for k in range(6):
                        m.bar(((k-2.7+.45*(i%2))*.142, .063+i*.049, s*.031),
                              (.008, .044, .003), 'b79274', LIME)
    m.finish()


def vegetable_plot(level):
    m = Scene('NimyPlotL', level)
    rng = Random(23)
    for s in (-1, 1):
        x = s*.231
        m.bar((x, .011, 0), (.303, .082, .731), '754d33')
        for d in (-1, 1):
            m.bar((x+d*.153, .031, 0), (.021, .091, .758), 'a4815b')
            m.bar((x, .031, d*.371), (.313, .091, .023), '886748')
        for k in range(4):
            z = (k-1.5)*.168
            for t in (-1, 1):
                at = x+.069*t
                m.bar((at, .091, z), (.10, .086, .11), '6e843d' if s>0 else '788641', yaw=rng.uniform(-1,1))
                if level:
                    for i in range(2+level):
                        a = tau*(i+z)/(2+level)
                        m.bar((at+.034*sin(a), .109, z+.036*cos(a)), (.087, .016, .093),
                              ('8b9b52', '607a45', '839e55')[i%3], yaw=a, pitch=-.66)
    m.finish()


def telegraph(level):
    m = Scene('NimyMastL', level)
    m.bar((0, .6, 0), (.062, 1.465, .062), '714c32', roundness=m.n)
    m.bar((0, .091, 0), (.072, .361, .072), '3f3429', roundness=m.n)
    m.bar((0, 1.238, 0), (.491, .046, .044), '655035')
    for s in (-1, 1):
        m.link((0, 1.077, 0), (.175*s, 1.24, 0), .017, STEEL, IRON)
        if level:
            for dx in (.101, .212):
                m.bar((s*dx, 1.287, 0), (.049, .066, .049), 'e5ddb9', GLASS, roundness=m.n)
                if m.fine:
                    m.bar((s*dx, 1.279, 0), (.053, .016, .053), 'abbaa6', LIME, roundness=m.n)
    m.finish()
    m = Scene('NimyCableL', level)
    for x in ((-.212,.212) if not level else (-.212,-.101,.101,.212)):
        n = (2, 4, 8)[level]
        def point(i):
            u = i/n
            return (x, 1.307-.37*u*(1-u), (u-.5)*3)
        for i in range(n):
            m.link(point(i), point(i+1), (.014,.01,.007)[level], '42372c', IRON)
    m.finish()


def summer_tree(level, style):
    """Unbroken orchard and avenue trees in August, before a long bombardment."""
    m = Tree(14+style, level)
    palette = ('73853b', '6f8a48', '55692e', '839745', '959e50') if style==0 else (
        '658049', '60813e', '586e36', '80954b', '93a550')
    rng = Random(2308+style)
    top = 1.21+style*.493
    fork = Vector((.035, .536+.172*style, -.041))
    heart = Vector((-.04, top, .064))
    m.limb([(-UP*.105, .094), (UP*.139, .069), (fork, .048), (heart,.025)],
           '5c4733', 1914+style, trunk=True)
    for i in range(12):
        axis = ray(2.4*i)
        start = fork.lerp(heart, i/14)
        spread = (.338-.131*style)*(1-.55*(i/12)**3)
        end = start+axis*spread+UP*(rng.uniform(.23,.36)+style*.071)
        m.limb([(start, .023), (start.lerp(end,.47)-UP*.046, .016), (end,.006)],
               '68573d', 59+i)
        # A shaded, irregular mass supports the individual sunlit leaves.
        n = (5, 6, 8)[level]
        rings = []
        shade = Random(61*i+style)
        for height, radius in ((-.143,.068), (-.034,.215), (.112,.149), (.172,.063)):
            ring = []
            for k in range(n):
                q = end+ray(k*tau/n+i)*radius*shade.uniform(.69,1.14)+UP*(height+shade.uniform(-.041,.041))
                ring.append((q, .71+height*1.93+shade.uniform(-.073,.115)))
            rings.append(ring)
        m.loft(rings, linear(palette[i%4]), (3,0))
        for j in range(2):
            across = ray(2.4*i+(j-.5)*2.12)
            spray(m, end+across*.101+UP*.079, across, 434*i+3*j+style, palette)
    m.finish()


def building(level, style, loss):
    # All firing apertures match Game/Garrison.cs, including the narrower
    # pair in the workshop doors. These are civilian buildings on either side.
    m = Scene(f'NimyHouse{style}L', level, loss)
    lock = style == 0
    colour = 'e3c9a0' if lock else 'a55239'
    material = LIME if lock else BRICK
    green = '496258' if lock else '375256'
    trim = 'f7d5a5' if lock else '948a70'
    height = .499 if lock else .643
    m.bar((0, -.018, 0), (.874, .158, .679), '80705a', SHARD)
    if loss < 4:
        h = min(height, .44 if loss == 3 else .57 if loss == 2 else .65)
        m.bar((0, h/2, 0), (.774, h, .581), colour, material)
        front = .113 if style == 2 else .244
        m.window(0, .307, -.293, pi, .159, .186, trim, opens=True)
        for s in (-1, 1):
            m.window(s*.394, .306, 0, s*pi/2, .157, .182, trim, green, True, loss>1 and s>0)
            m.window(s*front, .307, .292, 0, .135, .187, trim, green if lock else None, True,
                     loss and s>0)
            for t in (-1, 1):
                m.bar((s*.378, h*.5, t*.286), (.049, h, .047), '793c2c', BRICK)
                if level:
                    m.bar((s*.377, .09, t*.289), (.066, .112, .067), STONE, SHARD)
            if loss<2:
                m.gable(.367*s, h, 0, .046, .29, .226 if lock else .145, colour, material)
            if not lock and level and loss<2:
                for k in range(4):
                    m.window((k-1.5)*.165, h-.118, s*.293, 0 if s==1 else pi,
                             .122, .089, green, broken=loss and k==3)
            if level:
                m.bar((0, min(h-.017, .439), .309*s), (.847, .023, .044), TRIM, SHARD)
        if style != 2:
            m.bar((0, .21, .304), (.165, .379, .032), green)
            m.bar((0, .053, .362), (.214, .057, .12), STONE, SHARD)
            if level:
                m.bar((-.043, .226, .321), (.023, .018, .018), TRIM, IRON)
                m.bar((0, .313, .321), (.096, .112, .007), '364347', GLASS)
        else:
            for s in (-1, 1):
                m.bar((s*.22, .21, .304), (.021, .396, .031), green, IRON)
                m.bar((s*.107, .137, .312), (.199, .133, .036), green)
        if lock:
            for s in (-1, 1):
                count = (2, 7, 12)[level]
                for i in range(count):
                    if loss and s>0 and i/count>1-.291*loss:
                        continue
                    u = (i+.5)/count
                    m.bar((0, h+.254*(1-u), s*.354*u), (.921, .034, .435/count+.009),
                          ('4b5259', '484f53', '5e6263')[i % 3], TILE, pitch=s*.618)
                if level:
                    m.bar((s*.412, .223, .336), (.021, .463, .021), green, IRON)
            m.bar((0, h+.245, 0), (.924, .061, .054), '373c40', ZINC)
            if loss<2:
                m.chimney(-.276, h+.361, -.11)
                m.lamp(.324, .436, .355)
        else:
            m.metal_roof(0, h, 0, .926, .37, .152, '545e61', loss)
            if loss<2:
                m.bar((0, h+.17, 0), (.696, .102, .167), '414842', PAINT)
                m.bar((0, h+.236, 0), (.724, .037, .211), '596463', ZINC)
                if level:
                    for side in (-1, 1):
                        for i in range(5):
                            m.bar(((i-2)*.128, h+.182, side*.086), (.107, .066, .013), '728c91', GLASS)
            if style == 1:
                chimney(m, -.32, -.246, 1.58-.205*loss)
        if m.fine:
            for i in range(9):
                m.bar((-.343+i*.086, .11, -.301), (.081, .058, .042), '876545', SHARD, edge=.008)
    else:
        for i in range(10):
            x = -.36+.08*i
            h = .16+.079*cos(i+style)
            m.bar((x, h/2, -.259), (.079, h, .081), colour, material)
        if not lock:
            m.bar((.21, .09, .11), (.452, .041, .313), '646461', ZINC, roll=.235)
    if loss:
        m.debris(loss, seed=style, floor=.051)
    m.finish()


def chimney(m, x, z, h):
    n = m.n*2
    rings = []
    for y, r in ((0, .13), (h*.46, .104), (h, .077)):
        rings.append([((x+r*cos(a), y, z+r*sin(a)), .92-.16*y/h)
                      for a in (i*tau/n for i in range(n))])
    m.loft(rings, linear('8b4935'), BRICK)
    for k in range(4):
        r = .256-k*.025
        m.bar((x, h*(k+1)/4, z), (r, .036, r), '4a4b41', IRON, roundness=n)
    m.bar((x, h+.019, z), (.138, .023, .138), '26251e', SHARD, roundness=n)


def water():
    m = Scene('NimyWater', 0)
    corners = [m.vertex((x, 0, z), linear('567e82'))
               for x, z in ((-.5, -.5), (-.5, .5), (.5, .5), (.5, -.5))]
    m.face(corners, 0)
    m.finish()


def steam(level):
    m = Scene('NimySteamL', level)
    # Ellipsoids rise and spread in NimySteam.gdshader. UV.x stores the
    # emission phase, normalized to the whole plume regardless of the LOD.
    count = 4+2*level
    for i in range(count):
        rings = []
        for v in range(m.n):
            phi = pi*(.01+.98*v/(m.n-1))
            rings.append([((.5*cos(a)*sin(phi), -.5*cos(phi), .5*sin(a)*sin(phi)), 1)
                          for a in (j*tau/m.n for j in range(m.n))])
        m.loft(rings, linear('c9cccb'), i/count)
    m.finish()


def sheet():
    """Render every exported mesh in Blender. Arrange views after export."""
    scene = bpy.context.scene
    objs = sorted(scene.objects, key=lambda o: o.name)
    mat = bpy.data.materials.new('Miniature')
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    tint = nodes.new('ShaderNodeVertexColor')
    tint.layer_name = 'Tint'
    mat.node_tree.links.new(tint.outputs[0], nodes.get('Principled BSDF').inputs['Base Color'])
    columns = 12
    for i, obj in enumerate(objs):
        obj.data.materials.append(mat)
        w, d, h = obj.dimensions
        scale = min(1.63/max(w, d), 1.41/max(h, .01))
        obj.scale = (scale,)*3
        obj.location = ((i%columns)*1.99, -(i//columns)*2.71, 0)
        if obj.name.startswith('NimySpan0'):
            obj.location.y += 1.247*scale
    rows = (len(objs)+columns-1)//columns
    target = Vector(((columns-1)*.995, -(rows-1)*1.355, .23))
    bpy.ops.object.light_add(type='SUN', rotation=(.48, -.51, -.7))
    bpy.context.object.data.energy = 3.48
    bpy.ops.object.camera_add(location=target+Vector((0, -6.31, 7)))
    cam = scene.camera = bpy.context.object
    cam.rotation_euler = (target-cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = columns*2.04
    scene.world = bpy.data.worlds.new('Belgien')
    scene.world.color = (.31, .35, .39)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 5
    scene.render.resolution_x = columns*191
    scene.render.resolution_y = rows*194
    scene.render.filepath = str(OUT.parent.parent/'build'/'Nimy-Modelle.png')
    bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        for bridge in range(3):
            support(lod, bridge)
            span(lod, bridge, half=bridge == 0)
            damaged(lod, bridge)
        for style in range(3):
            for state in range(5):
                building(lod, style, state)
        for style in range(2):
            summer_tree(lod, style)
        for asset in (locomotive, barge, rails, marker, quay, steam, wall, vegetable_plot, telegraph):
            asset(lod)
    water()
    export('Nimy.glb')
    if '--proof' in sys.argv:
        sheet()

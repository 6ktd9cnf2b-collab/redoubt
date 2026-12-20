# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Uschok, 1915. Original miniatures, see docs/Uschok-Truppen.md.
blender -b --factory-startup --python-exit-code 1 --python art/uschok_troops.py
blender -b --factory-startup --python-exit-code 1 --python art/render.py -- UschokTroops
"""
from math import cos, sin, tau, pi
from pathlib import Path
import sys
import bpy
from mathutils import Vector

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from workshop import Model, export, linear, power
from scenery import Scene, TURN, WOOD, CLOTH, PAINT, IRON, EARTH, CORD, wheel
from ordnance import cylinder, oval, burst, rotate_tube, round_of_ammunition
from ordnance import crew, CRADLE, FLAME, LOADER, SHELL, STEEL, BLACK, BRASS

# Independent of the artillery shader. Garments use centimetres in the
# figure rig and a material number at the centre of each UV interval.
WOOL, CANVAS, HIDE, METAL, GRAIN, FUR = 0,1,2,4,6,7
LEATHER, BUCKLE = '50382a','ae9468'
BLUE, RUSSET = '637787','8a7057'


class Garment(Scene):
    def face(self, indices, material, smooth=False):
        Model.face(self,indices,material,smooth)

    def stud(self, x, y, z, radius, tone=BUCKLE):
        self.bar((x,y,z),(2*radius,.7,2*radius),tone,METAL,pitch=pi/2,roundness=self.n)


def cap(level, austrian):
    m = Garment("Feldkappe" if austrian else "Papakha",level)
    n = (12,24,44)[level]
    def ring(y,w,d,fold=0):
        rim = []
        for i in range(n):
            a = tau*i/n
            k = 1+fold*(.021*sin(13*a+.7*y)+.034*sin(7*a+.2*y))
            crown = .9*sin(a)-1.5*cos(a) if austrian else -.6*sin(a)
            rim.append(((w*k*sin(a),y+crown,-2-d*k*cos(a)),.94+.08*cos(a)+fold*.09*sin(11*a+.6*y)))
        return rim
    if austrian:
        # Soft, forward-dipping crown, folded sides, short leather peak.
        m.loft([ring(169,8.7,10.6),ring(176,9.1,11.3),ring(180,8.3,10.8,.4),
                ring(181,7.3,9.9),ring(180.5,4,5)],linear('7890a0'),WOOL)
        m.loft([ring(169,9,10.9),ring(173.7,9.5,11.7),ring(174.2,9.2,11.4)],
               linear(BLUE),WOOL)
        m.bar((0,167.1,-12),(16.4,.94,11),'382e29',HIDE,pitch=-.12,roundness=n)
        m.stud(0,175.8,-13.4,1.8)
        if level:
            m.stud(0,175.8,-13.9,1.17,'403d33')
            m.stud(0,175.8,-14.3,.58)
            for h in (169.5,171.6):
                m.stud(0,h,-13.8,.76)
    else:
        # Raised fleece band surrounds a sunken cloth crown.
        m.loft([ring(y,w,d,1) for y,w,d in [(168.4,9.2,10.9),(170.5,10.7,12.4),
                (175.3,11.5,13.4),(180.7,11.7,13.2),(182.7,11.2,12.8),(183.7,9.4,11.3)]],
               linear('43372f'),FUR)
        m.loft([ring(182.9,9,11),ring(184,9.7,11.7),ring(185.1,6.2,8),ring(184.5,4,5)],
               linear('79634a'),WOOL)
        m.bar((0,176,-15.5),(3.8,5.3,1.3),'c5b59e',METAL,roundness=m.n)
        if level:
            m.stud(0,176,-16.2,1.45,'d5893e')
            m.stud(0,176,-16.6,.9,'2a211e')
    return m


def coat(level,austrian):
    m = Garment("GreatcoatBlue" if austrian else "GreatcoatGold",level)
    wool,edge = (BLUE,'475a67') if austrian else (RUSSET,'655041')
    n = (14,28,52)[level]
    def ring(y,w,d):
        rim = []
        drape = max(0,(109-y)/61)
        for i in range(n):
            a = tau*i/n
            pleat = .072*cos(9*a+.024*y)+.044*cos(15*a-.031*y)
            fold = 1 + drape*pleat + .022*sin(y*.76+2*sin(3*a))
            u = w*fold*sin(a)
            v = y+drape*(1.9*sin(a)+1.2*sin(5*a))
            rim.append(((u,v,-d*fold*cos(a)),.98+.07*sin(8*a)+.28*pleat))
        return rim
    profile = [(48 if austrian else 43,27,18),(55,26.8,17.4),(71,25,16.3),(87,23,15.2),
               (101,20.2,14.4),(108,19.1,13.4),(112,17.1,12.1),(117,18.3,13.4),
               (120,19.4,13.9),(126,19,14.2),(132,20.7,14.7),(138,21.6,13.7),
               (143,21.1,11.8),(146,15.2,9.4),(149,7.4,7.6)]
    m.loft([ring(*section) for section in profile],linear(wool),WOOL)
    m.loft([ring(109,18.9,13.72),ring(115,18.8,13.87)],linear(LEATHER),HIDE)
    m.loft([ring(144.7,12.2,11.2),ring(151.3,10,9.3),ring(152.1,8.8,8.9)],linear(edge),WOOL)
    m.bar((0,112,-14.2),(6.1,5,1.4),BUCKLE,METAL,edge=.38)
    for s in (-1,1):
        # Paired leather cartridge pouches and shoulder straps.
        for j in range(2):
            x = s*(7.3+j*5.7)
            z = -14+j*3
            m.bar((x,108,z),(6,11.2,6.6),LEATHER,HIDE,yaw=-s*.48,edge=.85)
            if level:
                m.bar((x,111,z-1.6),(6.2,4,6),'72513a',HIDE,yaw=-s*.48,edge=.7)
                m.stud(x+s,109,z-4.1,.48)
        m.bar((s*14.1,145.5,0),(12.3,2.4,6.7),edge,WOOL,roll=-s*.27,edge=.44)
        if level:
            m.bar((s*5.6,147.2,-9.6),(7.7,8.2,1.8),wool,WOOL,roll=s*.35,edge=.6)
            m.bar((s*15.3,95,-10.7),(10.1,4,2.7),edge,WOOL,yaw=-s*.69,roll=s*.19,edge=.7)
            # The Austrian greatcoat has two rows of buttons. Keep the
            # Russian fly plain and put its visible fasteners at the neck.
            if austrian:
                for y,z in [(141,-12.1),(134,-14),(127,-13.6),(120,-13.5),(102,-13.8),(94,-14.6)]:
                    m.stud(s*6,y,z,1.05)
            else:
                m.stud(s*4.2,148,-10.7,.78,'755f43')
    if level:
        for (y,w,d),(y2,w2,d2) in zip(profile,profile[1:]):
            m.link((2,y,-d-.1),(2,y2,-d2-.1),.59,edge,WOOL)
        m.bar((0,101,14.1),(29,5.7,2.4),edge,WOOL,edge=.31)
    m.finish()


def baggage(level,austrian,carrier=False):
    m = Garment("Supplies" if carrier else "KitBlue" if austrian else "KitGold",level)
    n = (8,14,24)[level]
    for s in (-1,1):
        strap = [(13,113,-10),(12.6,131,-12),(12.4,141,-10),(12.1,147,-5),
                 (12.2,147,4),(12.5,141,13),(12,115,16)]
        for (a,y,z),(b,h,d) in zip(strap,strap[1:]):
            m.link((s*a,y,z),(s*b,h,d),3.7,LEATHER,HIDE,depth=1.62)
        if level:
            m.bar((s*12.6,131,-13.3),(4.1,4.7,1.4),BUCKLE,METAL)
            m.bar((s*12.6,131,-14.1),(2.8,3.3,.5),LEATHER,HIDE)
    if carrier:
        # A framed wooden load with rope lashing reads from above even when
        # the individual fingers, buckles and fasteners have disappeared.
        m.bar((0,130,27),(43,46,25),'a67948',GRAIN,edge=1.2)
        for s in (-1,1):
            m.bar((s*16,129,15),(4,55,4),'63442b',GRAIN)
            m.bar((s*15,130,40.5),(4,46,2),'7f532d',GRAIN)
            m.bar((0,130+s*17,27),(44,3,26),'654330',HIDE)
            m.bar((s*11,130,27),(2.3,47,26),'d0b481',CANVAS)
            m.link((-18,130+s*19,42),(18,130-s*19,42),2.3,'d9bf85',CANVAS,sides=7)
            if level:
                for j in (-1,1):
                    m.stud(s*15,130+j*17,41.5,.87,'48372b')
    else:
        fabric = '655043' if austrian else 'ac8c56'
        m.bar((0,126,21),(33,33,17),fabric,CANVAS,edge=4)
        m.bar((0,134,29),(34,15,4),'796045' if austrian else 'bf9e68',CANVAS,edge=1.8)
        for s in (-1,1):
            m.bar((s*10,127,30.4),(3.2,36,2.4),LEATHER,HIDE,edge=.6)
            if level:
                m.bar((s*10,125,32),(4,5,1.2),BUCKLE,METAL)
                m.bar((s*10,125,32.7),(2.8,3.8,.7),LEATHER,HIDE)
    # Blanket and its two retaining straps. The imperial Russian infantry
    # carries an additional diagonal fold of canvas on the left shoulder.
    h,d = (160,27) if carrier else (149,20)
    width = 24 if carrier else 20
    roll = 'd2b282' if carrier else '7a8786' if austrian else '68543d'
    m.link((-width,h,d),(width,h,d),15.8,roll,CANVAS,sides=n)
    for s in (-1,1):
        m.link((s*10,h,d),(s*13,h,d),16.7,LEATHER,HIDE,sides=n)
        if level:
            for j in range(3):
                m.link((s*width,h,d),(s*(width+.5+j*.35),h,d),
                       12.8-j*4.2,(LEATHER,roll,LEATHER)[j],CANVAS,sides=n)
    if not austrian:
        path = [(-14,144,14),(-15,148,4),(-15,146,-7),(-8,137,-14),(6,121,-15),(15,112,-10)]
        for a,b in zip(path,path[1:]):
            m.link(a,b,7,'ab8b61',CANVAS,sides=n)
    m.finish()


def carried(mesh):
    """Grip centres match Limbs.cs and Uniform.gdshader."""
    left,right = Vector((-16.5,97.31,-20.31)),Vector((16.7,88.4,-25.6))
    origin = (left+right)*.5
    axis = (right-left).normalized()
    outward = axis.cross(Vector((0,1,0))).normalized()
    up = outward.cross(axis)
    for i,(x,z,y) in enumerate(mesh.points):
        u,v,w = origin+axis*x+up*y-outward*z
        mesh.points[i] = (u,-w,v)
    mesh.finish()


def supply_case(level):
    """The unarmed column carries a second load by its wooden handles."""
    m = Garment("SupplyCase",level)
    m.link((-23,0,0),(23,0,0),3.7,'714223',GRAIN,sides=m.n)
    m.bar((0,-1,-3),(22,18,14),'be8a51',GRAIN,edge=1)
    for s in (-1,1):
        m.bar((s*7,-1,-3),(2.3,18.9,14.7),LEATHER,HIDE)
        if level:
            m.bar((0,-1+s*7,-10.6),(22.4,2.4,1.5),'7d532d',GRAIN)
            for h in (-8,6):
                m.stud(s*7,h,-11.6,.68,'594a36')
    carried(m)


def rifle(level,austrian):
    """Non-functional silhouettes of the two reconstructed service rifles."""
    m = Garment("Mannlicher" if austrian else "Mosin",level)
    bolt = Garment("BoltBlue" if austrian else "BoltGold",level)
    n = (6,10,16)[level]
    muzzle = 75 if austrian else 79
    wood = '925136' if austrian else '6e3b24'
    contours = [(-52,-4,5.8,1.9),(-48,-3.8,5.7,1.9),(-30,-1.7,4.5,1.87),
                (-22,-.5,2.7,1.64),(-17,0,2.1,1.78),(-10,0,2.7,2),(4,0,2.4,1.9),
                (19,0,2.1,1.71),(muzzle-12,.52,1.7,1.47)]
    m.loft([[((x,y+h*power(sin(t),.79),d*power(cos(t),.8)),1+.08*cos(4*t))
              for t in (tau*i/n for i in range(n))] for x,y,h,d in contours],linear(wood),GRAIN)
    m.bar((-52,-4,0),(1.2,11.5,4.1),STEEL,METAL,edge=.5)
    m.link((-11,2,0),(muzzle,2,0),2.72,STEEL,METAL,sides=n)
    m.link((4,2,0),(muzzle-14,2,0),3.4,wood,GRAIN,sides=n)
    m.bar((-4.7,-2.8,0),(9.8,5.1,3.4),STEEL,METAL,edge=.66)
    m.bar((muzzle-2,3.9,0),(2.4,1.4,.79),BLACK,METAL)
    m.link((muzzle,2,0),(muzzle+.3,2,0),1.44,BLACK,METAL,sides=n)
    for x in (31,muzzle-13):
        m.bar((x,1.1,0),(2,6.1,4.2),STEEL,METAL,edge=.85)
    if level:
        m.bar((8,4,0),(12,1.8,2.1),STEEL,METAL,edge=.4)
        guard = [(-16,-1.7,0),(-15,-4.5,0),(-10,-4.5,0),(-9,-2,0)]
        for a,b in zip(guard,guard[1:]):
            m.link(a,b,.69,STEEL,METAL,depth=1.71)
    sling = [(-40,-7,0),(-21,-10,0),(1,-10.7,0),(25,-9,0),(muzzle-13,-1,0)]
    for a,b in zip(sling,sling[1:]):
        m.link(a,b,.81,LEATHER,HIDE,depth=2.7)
    bolt.link((-14,2.71,0),(0,2.71,0),2.28,'989186',METAL,sides=n)
    bolt.link((-11,2.7,0),(-11,2.7,-5.2),1.19,STEEL,METAL,sides=n)
    bolt.bar((-11,2.7,-5),(2.5,2.3,2.5),'706c64',METAL,roundness=n)
    carried(m)
    carried(bolt)


# Cell units for the table-top gun and its crew, aligned with Ordnance.For.
HEIGHT, LENGTH, ANGLE, RADIUS = .193,.227,.234,.111
PAINTED, BRONZE = '647063','847452'


def tube(m,packed):
    start = len(m.points)
    m.group = TURN if packed else CRADLE
    h = .183 if packed else HEIGHT
    mouth = -.033-LENGTH
    # Short, banded bronze silhouette on a rigid carriage without a shield.
    for z,end,d,tone in [(mouth,.09,.052,BRONZE),(-.141,.088,.062,'917f58'),
                         (-.075,.096,.073,BRONZE),(mouth,mouth+.014,.059,'706049'),
                         (mouth-.002,mouth,.033,BLACK)]:
        cylinder(m,(0,h,z),(0,h,end),d,tone)
    m.bar((0,h,.088),(.085,.074,.042),'5f5341',IRON,edge=.008)
    cylinder(m,(-.082,h,-.033),(.082,h,-.033),.034)
    if m.level:
        for z in (-.067,.062):
            cylinder(m,(0,h,z),(0,h,z+.008),.076,'a7956b')
        m.link((.028,h,.105),(.065,h+.012,.109),.009,BRASS,IRON)
        m.bar((-.03,h+.048,.052),(.011,.041,.013),BLACK,IRON)
    if not packed:
        burst(m,mouth-.002,h,.053,FLAME)
        rotate_tube(m,start,HEIGHT,ANGLE)
    m.group = TURN


def mountain_wheel(m,x,y,z,side):
    # Keep the rim thickness and hub in proportion to these small wheels.
    start = len(m.points)
    wheel(m,0,0,0,.194,side)
    for i in range(start,len(m.points)):
        u,v,w = m.points[i]
        m.points[i] = (x+.57*u,-z+RADIUS*v/.194,y+RADIUS*w/.194)


def carriage(m):
    r,h = RADIUS,HEIGHT
    cylinder(m,(-.176,r,-.033),(.176,r,-.033),.031)
    for s in (-1,1):
        x = .059*s
        mountain_wheel(m,.156*s,r,-.033,s)
        m.link((x,r+.028,-.08),(s*.036,.027,.342),.029,PAINTED,PAINT,depth=.049)
        m.bar((x,(r+h)*.5,-.029),(.023,h-r+.041,.103),PAINTED,PAINT,edge=.008)
        cylinder(m,(x,h,-.033),(x+s*.031,h,-.033),.047,STEEL)
        if m.level:
            m.link((x,h,-.046),(s*.045,.091,.119),.017,PAINTED,PAINT)
            cylinder(m,(x+s*.03,h,-.033),(x+s*.034,h,-.033),.027,BRASS)
            for z in (-.062,-.031,.003):
                m.bar((x+s*.013,r+.023,z),(.009,.013,.013),STEEL,IRON)
    for z in (.091,.214,.319):
        m.bar((0,.121-z*.28,z),(.115,.019,.034),PAINTED,PAINT,pitch=.27)
    m.bar((0,.031,.336),(.132,.065,.028),STEEL,IRON,pitch=-.28,edge=.004)
    tube(m,False)


def sledge(m,hat):
    # Three loads are combined into a single readable token. The wheels
    # lie horizontally on the rear carriage and do not spin in transit.
    for s in (-1,1):
        x = s*.124
        runner = [(x,.096,-.251),(x,.044,-.211),(x,.014,-.138),(x,.014,.338)]
        for a,b in zip(runner,runner[1:]):
            m.link(a,b,.025,'814a29',WOOD)
        for z in (-.113,.079,.266):
            m.link((x,.023,z),(x,.079,z),.023,'73472b',WOOD)
        m.link((x,.083,-.18),(x,.083,.32),.036,'b48552',WOOD)
        m.link((x,.092,-.234),(s*.135,.216,-.35),.014,'b49166',CORD,sides=7)
        m.link((s*.135,.216,-.35),(s*.173,.241,-.475),.014,'b49166',CORD,sides=7)
        m.bar((s*.058,.114,.048),(.036,.054,.467),PAINTED,PAINT,edge=.005)
    for z in (-.134,-.031,.077,.186,.281):
        m.bar((0,.083,z),(.316,.029,.052),'a97745',WOOD)
    m.bar((0,.124,-.08),(.377,.032,.031),STEEL,IRON)
    tube(m,True)
    for i in range(2):
        start = len(m.points)
        mountain_wheel(m,0,0,.199,1)
        for j in range(start,len(m.points)):
            x,y,z = m.points[j]
            m.points[j] = (-z,y,x+.171+.045*i)
    for s in (-1,1):
        m.link((s*.121,.092,.271),(-s*.072,.235,.126),.014,'cfaf74',CORD,sides=6)
        m.link((s*.072,.235,.126),(-s*.121,.092,.093),.014,'cfaf74',CORD,sides=6)
        hands = [(s*.135,.216,-.35),(s*.173,.241,-.475)]
        crew(m,False,(s*.194,0,-.309),s*.21,hands if s>0 else hands[::-1],winter_cap=hat)


def mountain_gun(level,packed,hat):
    m = Scene("GunSledge" if packed else "MountainGun",level)
    m.group = TURN
    if packed:
        sledge(m,hat)
    else:
        carriage(m)
        # Two gunners at the sights and breech and a third at the stores.
        crew(m,False,(-.166,0,.171),-.59,[(-.089,.206,-.023),(-.073,.163,.068)],
             kneel=True,winter_cap=hat)
        h = HEIGHT
        crew(m,False,(.169,0,.249),.54,[(.113,h-.049,.231),(.137,h-.034,.156)],
             LOADER,kneel=True,winter_cap=hat)
        crew(m,False,(.357,0,.025),2.75,[(.371,.224,.192),(.284,.212,.187)],winter_cap=hat)
        round_of_ammunition(m,.332,.217,.187,.03,(1,.11,.06))
        m.crate(.342,.056,.285,.145)
        m.group = SHELL
        round_of_ammunition(m,.128,h-.033,.194,.028)
    m.finish()


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        for blue in (True,False):
            hat = cap(lod,blue)
            hat.finish()
            coat(lod,blue)
            baggage(lod,blue)
            rifle(lod,blue)
            if blue:
                baggage(lod,True,True)
                supply_case(lod)
                for packed in (True,False):
                    mountain_gun(lod,packed,hat)
    export("UschokTroops.glb")

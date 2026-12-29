# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Nimy, August 1914. Original clothing, rifle silhouettes and gun crews.
See docs/Mons-1914.md for sources, identification limits and the build.
"""
from math import cos, sin, tau, exp
from pathlib import Path
import sys
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from workshop import export, linear, power
from uschok_troops import Garment, carried, WOOL, CANVAS, METAL, GRAIN, HIDE
from ordnance import machine_gun


def service_cap(level):
    """Stiff khaki crown over a separate visor and a raised chin strap."""
    m = Garment('ServiceCap',level)
    n = (12,24,44)[level]

    def ring(y,w,d):
        return [((w*sin(a),y+.72*cos(a),-2-d*cos(a)),.94+.08*cos(4*a))
                for a in (i*tau/n for i in range(n))]

    m.loft([ring(*p) for p in [(168,8.6,10.6),(173,8.9,10.9),(177.5,11.3,13.4),
                                (178.7,11.3,13.4),(179.2,9.7,11.5),(179,3,4)]],
           linear('867048'),WOOL)
    m.loft([ring(168,8.8,10.8),ring(172.9,9.2,11.2)],linear('6d583b'),WOOL)
    m.bar((0,168.5,-11.3),(16.8,.93,12.4),'59402e',HIDE,pitch=-.18,roundness=n)
    # A glint of brass represents the badge. No legible regimental inscription.
    m.stud(0,173.8,-13.6,1.52,'b79751')
    if level:
        m.loft([ring(178.3,11.5,13.55),ring(178.7,11.5,13.55)],linear('9a8358'),WOOL)
        arc = [(9*sin(t),169.5+.62*cos(t),-2-11.24*cos(t))
               for t in (2.36*(i/12-.5) for i in range(13))]
        for a,b in zip(arc,arc[1:]):
            m.link(a,b,1.26,'543522',HIDE,depth=.61)
        for x,y,z in arc[0],arc[-1]:
            m.stud(x,y,z,.73)
        if m.fine:
            m.stud(0,173.8,-14.1,.94,'7b6333')
            m.stud(0,173.8,-14.44,.45,'dac184')
    m.finish()
    return m


def covered_helmet(level):
    """Cloth cover over a peaked leather helmet, with stitched skirt."""
    m = Garment('Pickelhaube',level)
    n = (12,24,44)[level]

    def ring(y,w,d,drop=0):
        rim = []
        for i in range(n):
            a = tau*i/n
            k = 1+.011*sin(8*a+.07*y)+.015*cos(13*a)
            rim.append(((w*k*sin(a),y-drop*(1-cos(a)),-2-d*k*cos(a)),
                        .96+.058*sin(12*a)+.06*cos(a)))
        return rim

    # Pressed leather remains visible underneath the field cover at the
    # visor and neck guard. Keep the dark rim in all three detail levels.
    m.loft([ring(167.5,9.7,13.9,2.9),ring(168.9,9.8,13.9,2.9),
            ring(170,9,11.3,.96),ring(174,8.7,10.6),ring(179,4.2,5)],
           linear('332720'),HIDE)
    m.loft([ring(*p) for p in [(168.8,9.6,13.6,2.9),(169.6,9.7,13.6,2.9),
                                (170,9.4,11.7,1),(175,9,10.8),(178,7.2,8.4),
                                (180,4.2,5),(180.3,.7,.9)]],linear('6d745e'),CANVAS)
    # Emphasise the covered spike in the foreshortened game view.
    m.loft([ring(*p) for p in [(179.3,4.7,4.7),(181,3.2,3.2),(182.7,2.25,2.25),
                                (189.3,.9,.9),(190,.26,.26)]],linear('83866c'),CANVAS)
    if level:
        m.loft([ring(168.9,9.9,13.8,2.9),ring(169.6,10,13.8,2.9)],
               linear('555a4b'),CANVAS)
        m.loft([ring(180.25,4.1,4.1),ring(181,3.43,3.43)],linear('575b4b'),CANVAS)
        for s in (-1,1):
            seam = [(s*9.53,168,-.1),(s*9.48,171,-.6),(s*9.11,175,-1.2),
                    (s*7.35,178,-1.6),(s*4.29,180,-2)]
            for a,b in zip(seam,seam[1:]):
                m.link(a,b,.42,'555848',CANVAS)
            if m.fine:
                m.stud(s*8.86,168,-6,.92,'786e50')
    m.finish()
    return m


def feldrock(level):
    """Short field tunic. The harness and pack share the infantry rig."""
    m = Garment('Feldrock',level)
    n = (12,24,44)[level]
    cloth, leather, piping = '646e63','513b2b','75382f'

    def ring(y,w,d):
        band = []
        for i in range(n):
            a = tau*i/n
            pleat = max(0,(109-y)/35)
            gather = exp(-((y-120)/8)**2)
            r = 1+.049*pleat*sin(9*a+.06*y)+.027*gather*cos(.83*y+1.6*sin(4*a))
            band.append(((w*power(sin(a),.85)*r,y+.72*pleat*sin(3*a),
                          -d*power(cos(a),.85)*r),.92+.08*cos(7*a)+.6*(r-1)))
        return band

    m.loft([ring(*p) for p in [(76,23,16),(83,22.4,15.4),(94,21.6,14.7),(103,20,14),
                                (111,17,12),(116,18,13),(120,18.6,13.4),(132,20.7,14.2),
                                (141,21.2,11.6),(144,19.5,10),(147,13,8),(149,7,6)]],
           linear(cloth),WOOL)
    m.loft([ring(110,18.7,13.4),ring(115,18.4,13.4)],linear(leather),HIDE)
    m.loft([ring(145,12.5,10.5),ring(151,8.4,8.4)],linear('515d50'),WOOL)
    m.bar((0,112.5,-14),(5.4,4.7,1.4),'9b885a',METAL,edge=.38)
    for s in (-1,1):
        for i in range(3):
            x,z = ((6,-14.6),(11.3,-12.1),(15.7,-8.7))[i]
            angle = -(i+.5)*.37*s
            m.bar((x*s,112,z),(5.42,11,5.6),leather,HIDE,yaw=angle,edge=.8)
            if level:
                m.bar((x*s,115,z-.46),(5.6,4.3,6.1),'664a32',HIDE,yaw=angle,edge=.62)
        if level:
            m.link((s*9.4,148,0),(s*20,144.5,-.4),1.2,'788176',WOOL,depth=4.4)
            m.link((s*7,95,-13.7),(s*18,99,-8.7),3.7,'555f53',WOOL)
            m.stud(s*10,147.9,-1,.78)
    m.bar((16,99,11),(11,15,7),'726144',WOOL,edge=2.2)
    if level:
        m.bar((16,107,11),(4,4,4),'59432f',HIDE,roundness=m.n)
        m.bar((16,101,15),(2.6,20,1),leather,HIDE)
        front = [(0,y,z) for y,z in [(88,-15.8),(96,-15),(104,-14.5),(118,-14.1),
                                      (125,-14.6),(132,-14.7),(139,-13.2),(146,-11)]]
        for x,y,z in front:
            m.stud(x,y,z,.96,'a58a56')
        if m.fine:
            m.loft([ring(150.2,9.12,8.9),ring(150.7,8.85,8.7)],linear(piping),WOOL)
            for (_,y,z),(_,h,d) in zip(front,front[1:]):
                m.link((-1.4,y,z),(-1.4,h,d),.42,piping,WOOL)
    m.finish()


def service_rifle(level, british):
    """Non-functional game props. Match the grip and bayonet in Limbs.cs."""
    m = Garment('LeeEnfield' if british else 'Gewehr98',level)
    bolt = Garment('NimyBoltBlue' if british else 'NimyBoltGold',level)
    tip, fore = (61,58) if british else (73,59)
    wood, steel = ('865033','393b39') if british else ('75462f','464746')
    n = (6,10,16)[level]
    outline = [(-52,-4,5.9,1.9),(-42,-3.6,5.2,1.94),(-31,-1.9,4.3,1.84),
               (-23,-1,2.2,1.6),(-16,0,2.3,1.8),(-9,-.4,2.2,2),(4,0,2.5,2),
               (21,0,2.24,1.93),(fore,.18,1.88,1.7)]
    m.loft([[((x,y+h*power(sin(t),.76),d*power(cos(t),.79)),1+.1*cos(t*4))
             for t in (tau*i/n for i in range(n))] for x,y,h,d in outline],linear(wood),GRAIN)
    m.bar((-52,-4,0),(1.2,11.8,4.1),'ad9263' if british else steel,METAL,edge=.4)
    m.link((-8,1.62,0),(tip,1.62,0),2.6,steel,METAL,sides=n)
    m.link((4,1.65,0),(fore-1,1.65,0),3.3,wood,GRAIN,sides=n)
    m.bar((-4,-3.4 if british else -1.9,0),(10,7 if british else 2.4,3.54),steel,METAL,edge=.67)
    for x in (29,fore-1):
        m.bar((x,.87,0),(2,5.7,4.2),steel,METAL,edge=.65)
    if british:
        m.bar((59,.7,0),(4,6.1,4.6),steel,METAL,edge=.82)
        for s in (-1,1):
            m.bar((59,4.1,s*1.6),(3,2.7,.8),steel,METAL,edge=.33)
    else:
        m.bar((tip-2,3.2,0),(2.3,2.1,1.2),steel,METAL)
    bolt.link((-15,2.4,0),(.7,2.4,0),2.3,'83827b',METAL,sides=n)
    end = (-11,-1,-4.4) if british else (-11,2.4,-5.7)
    bolt.link((-11,2.4,0),end,1.24,steel,METAL,sides=n)
    bolt.bar(end,(2.57,2.57,2.57),steel,METAL,roundness=n)
    if level:
        m.bar((8,3.57,0),(12,1.48 if british else 2.25,2.8),steel,METAL,edge=.47)
        strap = [(-40,-7,0),(-24,-11,0),(-4,-13,0),(17,-9,0),(29,-1,0)]
        for a,b in zip(strap,strap[1:]):
            m.link(a,b,.71,'a38961' if british else '643f2d',CANVAS if british else HIDE,depth=2.45)
        guard = [(-16,-1.5,0),(-15,-4.8,0),(-10,-4.8,0),(-9,-1.5,0)]
        for a,b in zip(guard,guard[1:]):
            m.link(a,b,.65,steel,METAL,depth=1.6)
    carried(m)
    carried(bolt)


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        feldrock(lod)
        for allied in (True,False):
            hat = service_cap(lod) if allied else covered_helmet(lod)
            service_rifle(lod,allied)
            machine_gun(lod,allied,False,field_cap=hat)
    export('NimyTroops.glb')

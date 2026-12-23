# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""French infantry and field artillery. Original stylised models for Verdun."""
import sys
from pathlib import Path
from math import sin, cos, tau
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from workshop import export, linear
from uschok_troops import Garment, carried, WOOL, METAL, GRAIN, LEATHER, HIDE
from scenery import Scene, TURN
from ordnance import GUNS, carriage, crew, LAYER, LOADER


def adrian(level):
    m = Garment("Adrian", level)
    n = (12, 24, 44)[level]
    def ring(y, w, d):
        return [((w*sin(a), y-.8*cos(2*a), -2-d*cos(a)), .94+.07*sin(a))
                for a in (i*tau/n for i in range(n))]
    m.loft([ring(*p) for p in [(168,10.6,14.4),(169,10.7,14.6),(170,9,11.1),
                                (173,8.9,10.8),(177,7.5,9),(180,4.7,6),(181,.4,.5)]],
           linear('586e7b'), METAL)
    m.loft([ring(170,9.3,11.4),ring(171.3,9.3,11.4)],linear('344657'),METAL)
    # Raised longitudinal crest and infantry grenade badge.
    for i in range(8):
        def crest(j):
            a = (j-4)*.31
            return (0,173+9.6*cos(a),-2+10.9*sin(a))
        m.link(crest(i),crest(i+1),2.6,'475c6a',METAL,depth=1.6)
    m.stud(0,173,-12.9,1.95,'405462')
    if level:
        for i in (-1,0,1):
            m.link((0,174,-13.1),(1.2*i,177,-11.6),.75,'475962',METAL)
    m.finish()
    return m


def horizon(level):
    m = Garment("Horizon",level)
    n = (12,24,44)[level]
    def ring(y,w,d):
        return [((w*sin(a),y+max(0,91-y)*.35*max(0,cos(a))**4,
                  -d*cos(a)*(1+.045*cos(9*a))),.94+.08*cos(9*a))
                for a in (i*tau/n for i in range(n))]
    m.loft([ring(*p) for p in [(52,27,18),(75,25,17),(91,23,16),(111,18,13),
                                (130,21,15),(141,22,13),(146,15,10),(151,8,8)]],
           linear('72899b'),WOOL)
    m.loft([ring(108,19.5,14),ring(114,19,14)],linear(LEATHER),HIDE)
    m.loft([ring(145,12,10),ring(151,10,9)],linear('566e84'),WOOL)
    for s in (-1,1):
        m.bar((s*11,109,-13),(13,12,6),'543827',HIDE,yaw=-s*.55,edge=.9)
        m.link((s*12,114,-12),(s*11,144,-11),3.7,LEATHER,HIDE)
        m.link((s*11,144,-11),(s*12,146,11),3.7,LEATHER,HIDE)
        m.bar((s*11,127,30),(3,37,2),LEATHER,HIDE)
        if level:
            for y in range(87,144,9):
                m.stud(s*5,y,-15.1,.95,'435769')
            m.bar((s*11,128,31),(4,5,1.5),'976f42',METAL)
    m.bar((0,128,21),(32,34,17),'634631',HIDE,edge=3)
    m.link((-19,145,22),(19,145,22),13,'63788c',WOOL,sides=n)
    m.finish()


def lebel(level):
    m = Garment("Lebel",level)
    m.link((-52,-4,0),(-26,-1,0),9,'80482f',GRAIN,depth=4)
    m.link((-26,-1,0),(60,0,0),4.3,'76432e',GRAIN,depth=3.6)
    m.link((-15,2,0),(78,2,0),2.5,'393b3a',METAL,sides=m.n)
    m.bar((-6,1,0),(17,4.4,4.1),'55534c',METAL,edge=.6)
    if level:
        for x in (11,45,59):
            m.bar((x,0,0),(1.5,6.6,4),'414644',METAL)
        m.link((-9,2,0),(-9,2,6),1.4,'56544d',METAL)
        m.link((-39,-8,0),(47,-2,0),1.5,LEATHER,HIDE)
    carried(m)


def field(level,hat,wreck):
    GUNS['French75']=(.151,.276,.047,.482,.13,.211,'737e78')
    m=Scene("French75Ruin" if wreck else "French75",level)
    carriage(m,'French75',wreck)
    if wreck:
        m.points=[(x-.04,y,.013+.64*z+.31*x-.43*y) for x,y,z in m.points]
        m.debris(2,.92,seed=75)
    else:
        crew(m,False,(-.212,0,.213),-.48,[(-.151,.32,.036),(-.16,.22,.103)],LAYER,winter_cap=hat)
        crew(m,False,(.185,0,.279),.82,[(.113,.23,.231),(.137,.24,.156)],LOADER,winter_cap=hat)
        m.group=TURN
        m.crate(.308,.057,.333,.161)
    m.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        hat=adrian(lod)
        horizon(lod)
        lebel(lod)
        field(lod,hat,False)
        field(lod,hat,True)
    export("Verdun.glb")

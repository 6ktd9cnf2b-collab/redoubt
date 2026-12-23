# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Portable trench fittings. All measurements in board units."""
from pathlib import Path
from math import cos, sin, tau
import sys
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from scenery import Scene, IRON, GLASS, CORD
from workshop import export
from parcels import proof


def telephone(level):
    m = Scene("FieldPhone", level)
    m.bar((0,.121,0),(.23,.021,.128),'865c38')
    m.bar((0,.166,0),(.125,.076,.085),'75462a',edge=.005 if level else 0)
    m.bar((0,.231,.043),(.13,.068,.011),'905c32',pitch=-.19)
    for x in (-.046,.046):
        m.bar((x,.212,-.018),(.034,.031,.034),'272a22',IRON,edge=.005 if level else 0)
        m.link((x,.115,.029),(x,.052,.054),.013,'644127')
    m.link((-.052,.226,-.021),(.052,.226,-.021),.016,'332d21',IRON,sides=5+level)
    for i in range(1+level):
        pos = [(.064+.006*i+.032*cos(a),.16+.044*sin(a),-.039+.004*i)
               for a in (j*tau/(8+level*3) for j in range(9+level*3))]
        for a,b in zip(pos,pos[1:]):
            m.link(a,b,.005,'363526',CORD)
    if level:
        for x in (-.041,0,.041):
            m.bar((x,.165,-.044),(.014,.019,.008),'b7a56f',IRON)
    m.finish()


def observation(level):
    m = Scene("Scope",level)
    for h in (.18,.29):
        m.bar((0,h,.019),(.09,.022,.085),'664529')
    m.bar((0,.327,0),(.046,.314,.043),'555744',IRON)
    for h,sign in ((.179,-1),(.475,1)):
        m.bar((0,h,.019*sign),(.051,.042,.076),'383c33',IRON)
        if level:
            m.bar((0,h,.059*sign),(.038,.023,.005),'91a8a6',GLASS)
            m.bar((0,h+.029,.023*sign),(.056,.013,.081),'686855',IRON)
    if m.fine:
        for h in (.22,.32,.41):
            m.bar((0,h,0),(.054,.011,.05),'b29964',IRON)
    m.finish()


def niche(level):
    m=Scene("AmmoNiche",level)
    for h in (.055,.215):
        m.bar((0,h,0),(.26,.022,.113),'956b45')
    for x in (-.112,.112):
        m.bar((x,.13,0),(.019,.17,.109),'785437')
    for i in range(4):
        x=(i-1.5)*.045
        m.link((x,.065,0),(x,.162,0),.035,'b89154',IRON,sides=5+3*level)
        if level:
            m.link((x,.151,0),(x,.183,0),.023,'535447',IRON,sides=7)
    m.bar((0,.092,-.041),(.24,.044,.013),'775838')
    m.finish()


if __name__=="__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        telephone(lod)
        observation(lod)
        niche(lod)
    export("Fittings.glb")
    if "--proof" in sys.argv:
        proof("Fittings")

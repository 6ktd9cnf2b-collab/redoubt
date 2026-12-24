# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Scattered stores, a spent carriage, repairs and airborne fragments in cells."""
from math import cos, sin, pi
from pathlib import Path
import sys
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from workshop import Model, export, linear


def carriage(level):
    m = Model("SpentCarriage"+str(level))
    # An interrupted iron tyre and radial spokes lying flat, never an upright gun.
    for i in range(12):
        a = i*pi/6
        if i in (3, 4, 5):
            if i == 4:
                m.bar((-.03,.051,-.12),(.18,.024,.021),'c08d4b',yaw=1.95)
            continue
        x, z = -.16+.183*cos(a), -.183*sin(a)
        m.bar((x,.039,z),(.032,.038,.103),'876035',yaw=a)
        if level:
            m.bar((x+.017*cos(a),.04,z-.017*sin(a)),(.008,.04,.109),'343334',yaw=a)
        m.bar((-.16+.086*cos(a),.045,-.086*sin(a)),(.17,.019,.016),'ac7845',yaw=a)
    m.bar((-.16,.053,0),(.085,.091,.085),'524c3b',roundness=10)
    m.bar((.18,.047,.03),(.51,.08,.102),'45483c',yaw=.66,edge=.012)
    m.bar((.14,.093,-.055),(.082,.46,.083),'323236',pitch=.04,roll=1.36,roundness=10)
    m.bar((.22,.078,.115),(.25,.023,.24),'6c6d54',roll=.28,pitch=-.35)
    if level:
        for i in range(3):
            m.bar((.11+i*.057,.127+i*.015,.183),(.014,.019,.014),'928365',roundness=6)
        for i in range(6):
            m.bar((.29*cos(i),.024,.23*sin(i)),(.13,.009,.021),'60513f',yaw=i)
    m.finish()


def pack(level):
    m = Model("LostKit"+str(level))
    m.bar((-.053,.039,.018),(.167,.077,.124),'786244',edge=.021)
    m.bar((-.041,.073,.018),(.119,.017,.127),'b19a70',edge=.008)
    for x in (-.10,-.01):
        m.bar((x,.056,.018),(.017,.062,.131),'493629',edge=.005)
    m.bar((.091,.021,-.08),(.248,.025,.02),'926338',yaw=-.33)
    m.bar((.114,.029,.053),(.084,.055,.084),'484639',roundness=8)
    if level:
        m.bar((.114,.053,.053),(.092,.014,.092),'97845e',roundness=10)
        m.bar((-.01,.089,.033),(.022,.007,.015),'be9659')
    m.finish()


def rails(level):
    m = Model("SnappedRails"+str(level))
    for sign in (-1,1):
        m.bar((sign*.092,.025,-.03),(.035,.044,.27 if sign<0 else .19),
              '8b693f',1,pitch=.22,edge=.005)
        m.bar((sign*.094,.016,.147),(.031,.029,.085),'b98c54',1,yaw=sign*.83)
        if level:
            for i in range(3):
                m.bar((sign*.094+.009*(i-1),.012,.086),(.008,.013,.046+.019*i),
                      'ddb077',1,yaw=sign*.08*i)
    for i in range(2):
        m.bar((0,.055+.013*i,-.028-.092*i),(.211,.023,.033),'a57c4d',1,yaw=.08*i)
    m.finish()


def repair():
    m = Model("Shoring")
    # New pale boards braced against one bank. No complete ladder or parapet.
    for i in range(3):
        m.bar((0,.04+.076*i,.31),(.49,.072,.034),'b8905c',1,edge=.006)
    for sign in (-1,1):
        m.bar((sign*.167,.093,.231),(.047,.368,.05),'816349',1,pitch=.39)
        m.bar((sign*.167,.16,.241),(.016,.017,.024),'383839',2)
    m.finish()


def chip(name,colour,scale,count):
    m = Model(name)
    ring = [(cos(i*2*pi/count),sin(i*2*pi/count)) for i in range(count)]
    m.loft([[((x*s*scale[0],h*scale[1],z*s*scale[2]),.87+.13*cos(i*4))
             for i,(x,z) in enumerate(ring)] for s,h in ((.42,-.49),(.51,.19),(.27,.49))],
           linear(colour),0,False)
    m.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        carriage(lod)
        pack(lod)
        rails(lod)
    repair()
    chip('ChalkFlake','d9c9ad',(1.13,.53,.78),5)
    chip('Crust','ecf2f4',(1.38,.29,1.08),6)
    export("Aftermath.glb")

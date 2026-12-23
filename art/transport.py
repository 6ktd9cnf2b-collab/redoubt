# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Stylised animated delivery symbols. Positive X is the direction of travel."""
from pathlib import Path
from math import cos, sin, tau
import sys
import bpy

sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from scenery import Scene, IRON, CLOTH, CORD
from workshop import export, linear
from parcels import proof


def oval(m, at, size, colour, mat=CLOTH):
    x,y,z=at
    w,h,d=size
    n=6+3*m.level
    rings=[]
    for v in (-.98,-.65,0,.63,.98):
        r=(1-v*v)**.5
        rings.append([((x+w*r*cos(a),y+h*v,z+d*r*sin(a)),.86+.21*v)
                      for a in (tau*i/n for i in range(n))])
    m.loft(rings,linear(colour),mat)


def cargo(m,x,y,size):
    m.bar((x,y,0),(size,.12,.17),'977444',edge=.008 if m.fine else 0)
    for s in (-1,1):
        m.bar((x+s*size*.34,y,0),(.016,.128,.176),'453a2c',IRON)
        if m.level:
            m.bar((x,y+.018,s*.086),(size*.92,.012,.008),'cbad7b')


def porters(level):
    m=Scene("PortersL",level)
    for i,x in enumerate((-.224,.224)):
        m.group=1
        oval(m,(x,.236,0),(.069,.096,.073),'746e50')
        oval(m,(x+.025,.343,0),(.043,.056,.045),'b8825b')
        oval(m,(x+.018,.38,0),(.057,.039,.056),'555743')
        m.bar((x+.017,.366,0),(.126,.012,.117),'454636',IRON,edge=.005 if level else 0)
        m.bar((x-.056,.244,0),(.073,.104,.116),'655038',edge=.008 if level else 0)
        for side in (-1,1):
            m.group=1
            m.link((x,.282,.063*side),(x+.012,.183,.097*side),.045,'7b775d',CLOTH,sides=5+level)
            m.group=2+(side==1)
            m.link((x,.177,.034*side),(x,.055,.041*side),.051,'535444',CLOTH,sides=5+level)
            m.bar((x+.012,.031,side*.041),(.093,.059,.044),'413427',edge=.006 if level else 0)
    m.group=1
    for side in (-1,1):
        m.bar((0,.176,side*.094),(.64,.017,.021),'8c6b45')
    cargo(m,0,.203,.24)
    m.finish()


def team(level):
    m=Scene("LimberL",level)
    # A light, single-axle box limber with a paired team and traces.
    m.bar((-.32,.145,0),(.042,.041,.45),'443727',IRON)
    m.bar((-.32,.186,0),(.41,.049,.336),'685139')
    for j in range(2):
        cargo(m,-.32,.269+.126*j,.36)
    for s in (-1,1):
        m.group=4
        for n in range(12+level*6):
            a=n*tau/(12+level*6)
            b=(n+1)*tau/(12+level*6)
            def wheel(t,r=.139):
                return (-.32+r*cos(t),.145+r*sin(t),s*.207)
            m.link(wheel(a),wheel(b),.021,'393936',IRON,depth=.03)
            if n%(level+2)==0:
                m.link(wheel(a,.01),wheel(a),.014,'947046')
        m.group=0
        z=.145*s
        coat='704c37' if s>0 else '856147'
        m.link((-.33,.174,.15*s),(.33,.209,z),.014,'54402c',CORD)
        oval(m,(.27,.286,z),(.211,.102,.076),coat)
        m.link((.387,.311,z),(.482,.458,z),.114,coat,CLOTH,sides=6+level*3)
        oval(m,(.505,.462,z),(.075,.067,.053),coat)
        m.link((.527,.48,z),(.596,.39,z),.068,coat,CLOTH,sides=6+level)
        oval(m,(.59,.398,z),(.035,.035,.038),'422f25')
        m.link((.088,.315,z),(.016,.094,z),.041,'392925',CLOTH,sides=5)
        for t in (-1,1):
            m.group=0
            m.link((.487,.5,z+t*.023),(.468,.555,z+t*.036),.021,coat,CLOTH)
            m.link((.491,.461,z+t*.039),(.587,.403,z+t*.033),.011,'33271e',CORD)
            m.link((.388,.349,z+t*.046),(-.109,.25,z+t*.056),.012,'3e2e21',CORD)
            if level:
                oval(m,(.533,.475,z+t*.047),(.009,.01,.007),'241e1b')
            for k,x in enumerate((.145,.393)):
                m.group=5+2*k+(t==1)
                m.link((x,.255,z+t*.044),(x-.014,.127,z+t*.061),.047,coat,CLOTH,sides=6)
                m.link((x-.014,.127,z+t*.061),(x,.032,z+t*.062),.025,'4c372c',CLOTH)
                m.bar((x+.009,.019,z+t*.062),(.058,.034,.039),'312520')
        m.group=0
        oval(m,(.371,.296,z),(.038,.107,.094),'473527')
    m.finish()


if __name__=="__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        porters(lod)
        team(lod)
    export("Transport.glb")
    if "--proof" in sys.argv:
        proof("Transport")

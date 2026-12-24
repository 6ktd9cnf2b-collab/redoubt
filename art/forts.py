# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Verdun. Model in cells, with the approach trench along the southern edge."""
from math import atan2, cos, hypot, pi, sin, tau
from pathlib import Path
from random import Random
import sys
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from workshop import Model, export, linear

# Outline, top, turret centres and radii, number of casemate bays.
WORKS = {
    "Froideterre": ([(-2.39,.94),(-2.26,-.46),(-.83,-1.34),(1.87,-1.13),
                     (2.38,.22),(1.9,1.29),(-1.26,1.38)], .53,
                    [(-1.42,.09,.22),(.64,-.42,.32),(1.49,.18,.17)], 3),
    "Thiaumont": ([(-1.41,.7),(-1.19,-.85),(.36,-1.42),(1.39,-.45),
                   (1.15,1.31),(-.84,1.38)], .41, [(-.56,-.27,.23)], 2),
    "Douaumont": ([(-3.43,1.69),(-3.11,-.39),(0,-2.36),(3.1,-.38),(3.43,1.69),
                   (1.64,2.24),(0,1.91),(-1.64,2.24)], .88,
                  [(-2.08,.46,.21),(-1.06,-.34,.33),(0,-1.28,.19),
                   (1.35,-.1,.42),(2.14,.55,.18)], 7),
    "Vaux": ([(-2.41,1.71),(-2.03,-1.03),(.93,-1.82),(2.38,-.88),
              (2.1,1.13),(.97,1.84),(-1.1,1.46)], .68,
             [(-1.25,-.11,.16),(.12,-.54,.31),(1.23,.12,.19)], 4),
    "Souville": ([(-3.39,.48),(-2.11,-1.64),(-.68,-1.21),(.68,-1.93),
                  (2.94,-.95),(3.42,.96),(1.01,1.86),(-1.36,1.83)], .62,
                 [(-1.82,-.24,.47)], 6)
}


def work(name, level, ruin):
    outline, h, towers, bays = WORKS[name]
    m = Model(f"Fort{name}{'Ruin' if ruin else ''}L{level}")
    rng = Random(1916 + bays)
    stone = '999487' if name != 'Souville' else 'af9776'
    broken = name in ('Thiaumont', 'Souville', 'Vaux')
    n = (10, 20, 36)[level]
    if ruin:
        h *= .36

    def bank(rings, color):
        m.loft([[((x*s,y,z*s),rng.uniform(.76,1.11)) for x,z in outline]
                for s,y in rings], linear(color), 0, False)

    # Counterscarp, sunken ditch, concrete scarp and earthen glacis.
    bank([(1,-.53),(1,.035),(.964,.09)], '64533f')
    bank([(.95,.055),(.95,.101)], '40362c')
    bank([(.829,.05),(.829,h*.63),(.804,h*.70)], stone)
    bank([(.82,h*.62),(.752,h*.92),(.669,h)], '574432' if ruin else '736344' if broken else '77734d')
    for i,(x,z) in enumerate(outline):
        u,v = outline[i-1]
        angle = -atan2(z-v,x-u)
        length = hypot(z-v,x-u)
        for k,size,y,col in [(.968,.072,.126,'887965'),(.828,.061,h*.64,'b1a58d')]:
            if ruin and i%2: continue
            m.bar(((x+u)*k/2,y,(z+v)*k/2),(length*k,.105,size),col,15,yaw=angle)
        if i%2==0 and not ruin:
            m.bar((x*.815,h*.32,z*.815),(.42,h*.58,.35),stone,15,yaw=angle,edge=.048)
            m.bar((x*.815,h*.64,z*.815),(.46,.065,.37),'716757',yaw=angle)
        if level and not ruin:
            count = int(length*5)
            for j in range(count):
                if broken and rng.random()<.36: continue
                t = (j+.5)/count
                m.bar(((u+(x-u)*t)*.94,.19,(v+(z-v)*t)*.94),
                      (.021,.18,.021),'594431',1,roll=rng.uniform(-.31,.31))

    # Deep black portal cutouts and masonry arches under the thick roof.
    front = max(z for x,z in outline)*.77
    step = .47 if bays>3 else .51
    for i in range(bays):
        x = (i-(bays-1)/2)*step
        if ruin and i%3!=0: continue
        top = h*(.75 if broken and i%3==1 else .955)
        # Mark entire courses, including their arches. The ground-facing
        # edge of the roof fails first, followed by alternating wall bays.
        first = len(m.styles)
        m.bar((x,top*.46,front-.22),(step,top,.64),stone,15,edge=.025)
        roof = len(m.styles)
        m.bar((x,top,front-.22),(step+.01,.083,.69),'847d6c',edge=.014)
        arch = len(m.styles)
        r = step*(.31 if i==bays//2 else .21)
        y = top*.53
        m.bar((x,y*.5,front+.106),(r*2,y,.02),'211f1a')
        m.bar((x,y,front+.106),(2*r,.026,2*r),'211f1a',pitch=pi/2,roundness=n)
        if level:
            for j in range(9):
                angle=(j+.5)*pi/9
                m.bar((x+(r+.021)*cos(angle),y+(r+.021)*sin(angle),front+.122),
                      (.045,(r+.023)*.34,.048),'c3b699',roll=angle)
            for sign in (-1,1):
                m.bar((x+sign*(r+.021),y*.5,front+.12),(.04,y,.052),'aba08b')
            if i!=bays//2:
                for j in (-1,0,1):
                    m.bar((x+j*.054,y*.52,front+.12),(.009,y,.01),'48433e',2)
        if not ruin:
            group = 31+i%2
            for index in range(first,len(m.styles)):
                finish,smooth = m.styles[index]
                part = group-1 if roof<=index<arch else group
                m.styles[index] = ((finish,part),smooth)
            for j in range(3+level*3):
                a = i*1.9+j*2.39
                m.bar((x+.21*cos(a),.13+.037*sin(2*a),front+.21+.11*sin(a)),
                      (.14,.08,.09),stone if j%2 else '625645',(15,33+i%2),yaw=a,roll=.47*cos(a))
    if not ruin:
        for j in range(7):
            m.bar((0,.121,front+.16+j*.05),(.39,.036,.047),'90714d',1)
        for index,(x,z,r) in enumerate(towers):
            first = len(m.styles)
            m.bar((x,h-.076,z),(r*2.7,.24,r*2.7),'a09983',roundness=n)
            m.bar((x,h+.044,z),(r*2.24,.05,r*2.24),'342f27',2,roundness=n)
            # Armoured cap with a broad lip and radiating rivet heads.
            m.loft([[((x+cos(t*tau/n)*r*s,h+.064+r*y,z+sin(t*tau/n)*r*s),1)
                     for t in range(n)] for s,y in [(1,0),(1,.35),(.92,.48),(.52,.63),(.1,.68)]],
                   linear('50504a'),2)
            if r>.26 and name not in ('Vaux','Souville'):
                m.bar((x,h+.128,z-r-.12),(.075,.075,.39),'393833',2,pitch=pi/2,roundness=n)
            if level:
                for j in range(12):
                    t = j*tau/12
                    m.bar((x+.918*r*cos(t),h+.066+.48*r,z+.918*r*sin(t)),
                          (.018,.018,.018),'858477',2)
            # A struck cupola sinks into its well. Fallen concrete stays
            # around the rim, visible also from the reverse approach.
            if name in ('Vaux','Souville') and r>.26:
                continue  # Keep the landmark turret until the final ruin.
            for face in range(first,len(m.styles)):
                finish,smooth = m.styles[face]
                m.styles[face] = ((finish,35+index%3),smooth)
        m.bar((0,h+.5,.245),(.032,1.21,.032),'79593c',1,roundness=8)
        m.banner(level,0,h+1.068,.245)
    for index,(x,z,r) in enumerate(towers):
        if not ruin and name in ('Vaux','Souville') and r>.26:
            continue
        group = 0 if ruin else 38+index%3
        sides = 10+level*4
        m.bar((x,h+.004,z),(r*2.7,.023,r*2.7),'342b22',(0,group),roundness=sides)
        for j in range(sides):
            a = tau*j/sides
            radius = r*(1.3+.14*sin(j*4))
            m.bar((x+radius*cos(a),h+.037,z-radius*sin(a)),(.59*r,.47*r,9*r/sides),
                  ('8d7863','685548','ab9e8c')[j%3],(15,group),yaw=a,roll=.41*sin(j*7))
        if ruin:
            m.bar((x,h+.063,z),(.91*r,.06,r*1.63),'46453f',2,yaw=index,roll=.36)
    # Pitted roof and fallen stone, identical large scars at every detail.
    for j in range((9 if broken else 4) + (9 if ruin else 0)):
        x = rng.uniform(-.40,.40)*max(u for u,v in outline)
        z = rng.uniform(-.47,.56)
        if not ruin and any(hypot(x-u,z-v)<r*1.6 for u,v,r in towers): continue
        r = rng.uniform(.12,.37)
        ring = [(cos(j*tau/10)*rng.uniform(.83,1.21),sin(j*tau/10)*rng.uniform(.83,1.21)) for j in range(10)]
        m.loft([[((x+a*r*s,h+y*r,z+b*r*s),light) for a,b in ring]
                for s,y,light in [(1,-.13,.77),(.78,.19,1.13),(.47,.02,.38)]],
               linear('846b50'),0,False)
    for j in range((12,40,90)[level]*(2 if broken or ruin else 1)):
        index = rng.randrange(len(outline))
        x,z = outline[index]
        u,v = outline[index-1]
        fraction = rng.random()
        x,z = x+(u-x)*fraction,z+(v-z)*fraction
        s = rng.uniform(.81,.954)
        w = rng.uniform(.035,.124)
        m.bar((x*s,.129,z*s),(w,w*.66,w*.78),rng.choice([stone,'72634f','615344']),
              yaw=rng.random()*pi,roll=rng.random())
    m.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for site in WORKS:
        for lod in range(3):
            for destroyed in (False,True):
                work(site,lod,destroyed)
    export("Forts.glb")

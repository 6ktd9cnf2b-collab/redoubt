# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""Original masonry shells and splintered tree trunks for Verdun."""
import sys
from pathlib import Path
from random import Random
from math import pi
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from workshop import Model, export
from landscape import Tree, UP, ray
from bake import bake


def ruin(style,lod):
    m = Model(f'Fleury{style}L{lod}')
    rng = Random(23+style)
    # Leave the centre and the near side open to the occupying squad.
    wall = ('b59f7b','9e8d75','bcaf8c')[style]
    for i in range(13):
        x = (i-6)*.058
        high = (.67,.48,.28)[style] - .61*abs(x) + rng.uniform(-.09,.07)
        if 2 <= i <= 4 or 8 <= i <= 10:
            m.bar((x,.035,-.32),(.059,.19,.071),wall,15)
            if high<.38: continue
            m.bar((x,(.34+high)/2,-.32),(.059,high-.34,.071),wall,15)
        else:
            m.bar((x,(high-.11)/2,-.32),(.059,high+.11,.071),wall,15)
    for s in (-1,1):
        for j in range(7):
            h = max(.035,.38-.063*j+.10*s+rng.uniform(-.068,.068))
            m.bar((s*.36,h*.5-.05,-.27+j*.09),(.064,h+.1,.091),wall,15)
    if style!=2:
        m.bar((.25,.25,-.24),(.104,.79-.15*style,.098),'925641',15)
        m.bar((.25,.65-.075*style,-.24),(.13,.04,.12),'715344',15)
    for j in range(3+lod*3):
        m.bar((rng.choice((-.3,.29)),.081,rng.uniform(-.23,.26)),
              (.036,.041,rng.uniform(.15,.43)),'493423',0,pitch=rng.uniform(-.58,.85),yaw=rng.uniform(-.52,.52))
    for j in range((16,56,123)[lod]):
        x,z = rng.uniform(-.406,.406),rng.uniform(-.38,.38)
        if max(abs(x),abs(z))<.17: continue
        m.bar((x,rng.uniform(0,.089),z),(.075,.054,.04),
              rng.choice(('9b5838','c5b495','786044','615446')),15,yaw=rng.random()*pi,roll=rng.random())
    m.finish()


def stump(style,lod):
    tree = Tree(7+style,lod)
    h = (.69,.92)[style]
    end = UP*h+ray(1)*.067
    tree.limb([(-.18*UP,.128),(UP*.07,.094),(UP*.41,.063), (end,.048)],'574535',23,True,True)
    for i in range(5):
        d = ray(i*2.39)
        tree.limb([(UP*.18,.041), (d*.14+UP*.04,.025), (d*.28-UP*.04,.015)],'493927',i)
        tree.limb([(end+d*.024,.018),(end+d*.05+UP*(.036+.029*(i%3)),.002)],'af7b46',i+41,True)
    for i in range(3+style):
        d = ray(i*2.1)
        start = UP*(.26+.14*i)
        tree.limb([(start,.038),(start+d*.16+UP*.09,.021),
                   (start+d*.27+UP*.16,.011)],'65503b',i+64,True)
    tree.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for level in range(3):
        for i in range(3):
            ruin(i,level)
        for i in range(2):
            stump(i,level)
    export('Fleury.glb')
    bake('FortStone',1024)

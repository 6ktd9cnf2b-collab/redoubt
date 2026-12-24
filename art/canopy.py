# SPDX-FileCopyrightText: 2026 dr-dimitri
# SPDX-License-Identifier: MIT OR GPL-3.0-or-later

"""Broken field trees, a verge and the low-density terrain beyond the board."""
from math import cos, sin, tau
from pathlib import Path
from random import Random
import sys
import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from landscape import Tree, Model, UP, ray, linear
from workshop import export


def spray(tree, center, axis, seed, tint):
    # Each group has the same branch and outer fans at every scale. Bake
    # occlusion at the petiole, brighter rims and the fold along the midrib.
    rng = Random(seed)
    for i in range((9, 20, 42)[tree.lod]):
        radial = ray(i*2.4+rng.random()*.49)
        reach = rng.uniform(.03, .112)
        at = center+radial*reach+UP*rng.uniform(-.064, .084)
        forward = (radial+axis*.58+UP*rng.uniform(-.8, .65)).normalized()
        side = forward.cross(UP).normalized()
        size = rng.uniform(.062, .119)*(1.57, 1.14, .88)[tree.lod]
        dye = linear(rng.choice(tint))
        light = rng.uniform(.68, 1.16)*(.79+reach*2.5)
        root = tree.vertex(at-forward*.022, dye, light*.36)
        end = tree.vertex(at+forward*size, dye, light*1.28)
        a = at+forward*size*.43
        w = (side+UP*rng.uniform(-.56, .56))*size*.38
        left = tree.vertex(a-w, dye, light*.9)
        right = tree.vertex(a+w, dye, light)
        if tree.lod:
            mid = tree.vertex(a+UP*size*.16, dye, light*1.13)
            for x, y in ((root, left), (left, end), (end, right), (right, root)):
                tree.face((x, mid, y), (3, 0))
        else:
            tree.face((root, left, end, right), (3, 0))


def crown(style, level):
    tree = Tree(9+style, level)
    # High, wind-swept, split, low regrowth, and splintered above the fork.
    height, spread, lean, limbs, broken = [
        (1.42, .27, .036, 9, {1, 6}),
        (1.08, .39, .13, 8, {0, 3}),
        (1.23, .34, -.075, 7, {1, 2, 5, 6}),
        (.71, .35, .036, 9, {0, 4, 8}),
        (1.19, .32, .07, 6, set(range(6))),
    ][style]
    colours = [('70803c','4c622e','8b9140','58632c'),
               ('989047','83873b','606c35','596330'),
               ('817e39','716637','605931','686c35'),
               ('748447','657239','888843','556930')][style%4]
    rng = Random(1071916+style)
    axis = ray(1.37*style)
    fork = UP*height*.42+axis*lean*.44
    top = UP*height+axis*lean
    tree.limb([(-UP*.105, .093), (UP*.044, .079), (fork, .052),
               (top*.76+axis*.028, .038), (top, .027)], '594534', 32+style,
              tip=style in (2, 4), trunk=True)
    for i in range(5):
        d = ray(i*2.4)
        tree.limb([(UP*.131, .04), (d*.102+UP*.025, .029),
                   (d*.185-UP*.033, .009)], '4c392b', i+76)
    for i in range(limbs):
        a = i*2.4+rng.uniform(-.24, .24)
        out = ray(a)
        reach = spread*rng.uniform(.66, 1.03)
        base = fork.lerp(top, i/limbs*.85)
        elbow = base+out*(reach*.56)+UP*rng.uniform(.07, .16)
        tip = elbow+out*(reach*.44)+axis*lean*.3+UP*rng.uniform(.024, .17)
        if i in broken:
            tree.limb([(base, .026), (elbow, .019), (elbow.lerp(tip, .54), .011)],
                      '594637', i+511, True)
            continue
        tree.limb([(base, .025), (elbow, .017), (tip, .007)], '634f37', 258+i)
        for j in range(3):
            start = elbow.lerp(tip, .38*j)
            branch = ray(a+1.54*(j-1))
            end = start+branch*rng.uniform(.06, .115)+UP*rng.uniform(.03, .136)
            tree.limb([(start, .009), (end, .003)], '574328', 128+i*3+j)
            spray(tree, end, branch, 316*i+j+style*517, colours)
    tree.finish()


def grasses(level):
    m = Model('RushL'+str(level))
    rng = Random(71016)
    for i in range((16, 34, 69)[level]):
        d = ray(2.4*i)
        p = d*rng.uniform(.5, 10)
        blade = d.cross(UP)*rng.uniform(.43, 1.18)
        h = rng.uniform(8, 24)
        bend = d*rng.uniform(3.2, 10.1)+ray(.73)*4
        colour = linear(rng.choice(('cec99b','e4cb98','eee5ab','bcca95')))
        for j in range(2+level):
            t = j/(1+level)
            at = p+UP*(h*t-1.6)+bend*t*t
            w = blade*(1-.91*t)
            k = m.vertex(at-w, colour, .42+.76*t)
            m.vertex(at+w, colour, .36+.65*t)
            if j:
                m.face((k-2,k-1,k+1,k),(0,0))
    m.finish()


def apron():
    # Normalized strip. Godot stretches the outer edge into a trapezoid
    # and samples the actual map elevation at the shared inner edge.
    m = Model('Hinterland')
    for j in range(25):
        for i in range(129):
            k = m.vertex((i/128-.5, 0, (j/24)**2), linear('746d49'))
            if i and j:
                m.face((k-130,k-129,k,k-1), (0,0), True)
    m.finish()


if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for lod in range(3):
        for species in range(5):
            crown(species, lod)
        grasses(lod)
    apron()
    export('Canopy.glb')

# SPDX-License-Identifier: MIT OR GPL-3.0-or-later
"""blender -b --factory-startup --python art/pozieres.py"""
import sys
from pathlib import Path
from random import Random

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from scenery import Scene, yard_flag, BRICK, EARTH, LIME, WOOD
from workshop import export


def garden(level, opened):
    """Staggered courses of broken brickwork on a lime foundation."""
    rng = Random(210)
    m = Scene("GardenGap" if opened else "GardenWall", level)
    colours = ("995d43", "ab6849", "8f5946", "ac7356", "904e38")
    for row in range(6):
        half = row % 2
        for i in range(6 + half):
            x = (i - 2.5 - half / 2) * .16
            height = 6 if x < -.25 else 5 if x > .20 else 3
            if row >= height or opened and (abs(x) < .38 or row > 1):
                continue
            width = .075 if abs(x) > .42 else .156
            m.bar((x, row * .068 + .022, rng.uniform(-.004, .004)),
                  (width, .065, .145), rng.choice(colours), BRICK,
                  yaw=rng.uniform(-.035, .035), edge=.004 if level else 0)
            if level and row < height - 1:
                m.bar((x, row * .068 + .056, 0), (width, .005, .134), "b3a38c", LIME)
    for _ in range((8, 24, 45)[level]):
        x = rng.uniform(-.45, .45)
        if opened and abs(x) < .29:
            x = .38 if x > 0 else -.38
        m.bar((x, .013, rng.uniform(-.19, .19)), (.072, .043, .048),
              rng.choice(colours), BRICK, yaw=rng.random()*3, roll=rng.random()*.7)
    m.finish()


def lane(level, opened):
    m = Scene("OpenLink" if opened else "BuriedLink", level)
    rng = Random(1916)
    for sign in (-1, 1):
        m.bar((sign*.36, .053, 0), (.19, .179, .99), "78654d", EARTH, roll=-sign*.25)
        for i in range(4):
            m.bar((sign*.26, .084, i*.25-.38), (.04, .20, .04), "755736", WOOD)
        for i in range(3):
            m.bar((sign*.29, .046+i*.05, 0), (.024, .045, .99), "9a7c59", WOOD)
    for i in range(10):
        m.bar((0, .016, i*.1-.45), (.44, .025, .09), "a38866", WOOD, yaw=rng.uniform(-.02,.02))
    if not opened:
        for i in range((12, 24, 44)[level]):
            m.bar((rng.uniform(-.25,.25), rng.uniform(.06,.17), rng.uniform(-.27,.27)),
                  (.21,.17,.22), rng.choice(("856546","675740","5c4836")), EARTH,
                  yaw=rng.random()*3, roll=rng.random(), edge=.038 if level else 0)
        for sign in (-1, 1):
            m.bar((0,.24,sign*.15), (.70,.049,.063), "b8946c", WOOD, yaw=sign*.51, roll=sign*.2)
    m.finish()


bpy.ops.wm.read_factory_settings(use_empty=True)
for lod in range(3):
    for cleared in (False, True):
        garden(lod, cleared)
        lane(lod, cleared)
    flag = Scene("PostFlag", lod)
    yard_flag(flag, -.395, .39)
    flag.finish()
export("Pozieres.glb")

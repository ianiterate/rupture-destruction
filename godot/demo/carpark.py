#!/usr/bin/env python3
"""Writes demo/carpark.tscn: an open frame of columns, beams and floors that shows what each of its parts carries. Its looks are the house's: run house.py first.
Bake it after this: open the scene, choose Frame, press Bake."""
import os

from scene import HEAD, HERE, Scene, look_path, write

ACROSS, DEEP, STOREYS = 5, 2, 3
BAY, DEPTH, HIGH, COLUMN, BEAM, SLAB = 5.0, 5.0, 2.7, 0.35, 0.4, 0.2


def frame(s):
    w, d = ACROSS * BAY / 2, DEEP * DEPTH / 2
    s.box('Footing', (0, 0.1, 0), (2 * w + 1, 0.2, 2 * d + 1), 'concrete', inside='broken', parent='Frame')
    for f in range(STOREYS):
        storey, base = f'Frame/Storey{f + 1}', 0.2 + f * (HIGH + BEAM + SLAB)
        s.group(f'Storey{f + 1}', 'Frame')
        for k in range(DEEP + 1):
            z = k * DEPTH - d
            for i in range(ACROSS + 1):
                s.box(f'Column{i}{k}', (i * BAY - w, base + HIGH / 2, z), (COLUMN, HIGH, COLUMN), 'concrete', parent=storey)
            # (A beam goes from the middle of one column to that of the next, and to the outside of the last.)
            for i in range(ACROSS):
                left, right = i * BAY - w - (COLUMN / 2 if i == 0 else 0), (i + 1) * BAY - w + (COLUMN / 2 if i == ACROSS - 1 else 0)
                s.box(f'Beam{i}{k}', ((left + right) / 2, base + HIGH + BEAM / 2, z), (right - left, BEAM, COLUMN), 'concrete', parent=storey)
        for i in range(ACROSS):
            left, right = i * BAY - w - (0.4 if i == 0 else 0), (i + 1) * BAY - w + (0.4 if i == ACROSS - 1 else 0)
            for k in range(DEEP):
                back, front = k * DEPTH - d - (0.4 if k == 0 else 0), (k + 1) * DEPTH - d + (0.4 if k == DEEP - 1 else 0)
                s.box(f'Floor{i}{k}', ((left + right) / 2, base + HIGH + BEAM + SLAB / 2, (back + front) / 2), (right - left, SLAB, front - back), 'concrete', parent=storey)


def carpark():
    s = Scene('CarPark')
    s.ground('gravel')
    script = lambda p: f'ExtResource("{s.res("Script", p)}")'
    baked = 'carpark_Frame_baked.res'
    has = os.path.exists(os.path.join(HERE, baked))
    s.nodes.append(f'[node name="Frame" type="Node3D" parent="."]\nscript = {script("res://addons/rupture/nodes/RuptureBuilding.cs")}\n'
                   + (f'Structure = ExtResource("{s.res("Resource", "res://demo/" + baked)}")\n' if has else '')
                   + f'Inside = ExtResource("{s.res("Material", look_path("broken"))}")\nShowLoads = true\nstrain = true\nbending = true\nsafety = 2.0\nragged_break = 0.8\nlanding_crack_reach = 4.0\n')
    s.nodes.append(f'[node name="Dust" type="Node3D" parent="."]\nscript = {script("res://addons/rupture/nodes/RuptureDustCloud.cs")}\n')
    frame(s)
    write('carpark.tscn', s.text(HEAD, f'script = {script("res://demo/CarParkDemo.cs")}\n'))


carpark()
print('written')

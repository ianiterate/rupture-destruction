#!/usr/bin/env python3
"""Writes demo/heat.tscn: a fire under a steel frame, and a beam, a bracket, a column and a ball that sag and melt."""
from stage import COLUMN, Stage

STOREY, BAY = 3.4, 4.0
SMOOTH = 0


def frame(s, storeys=5, along=3, across=2):
    """Steel columns and beams, concrete floors, and a panel under a window in every bay of the outside."""
    s.building('heat', 'SteelFrame', (-9, 0, -4), strain=True, bending=True, bending_safety=2, safety=1.8, piece_mass=220)
    home = 'SteelFrame'
    wide, deep = along * BAY, across * BAY
    for k in range(storeys):
        foot = k * STOREY
        for i in range(along + 1):
            for j in range(across + 1):
                s.box(f'Column {k} {i} {j}', (i * BAY - wide / 2, foot + 1.5, j * BAY - deep / 2), (0.26, 3, 0.26), 'steel', 'steel', parent=home)
        for i in range(along):
            x = (i + 0.5) * BAY - wide / 2
            for j in range(across + 1):
                s.box(f'Beam {k} {i} {j}', (x, foot + 3.1, j * BAY - deep / 2), (BAY, 0.2, 0.22), 'steel', 'steel', parent=home)
            for j in range(across):
                # (The outer ones reach over the edge.)
                over = 0.15 if i == 0 else -0.15 if i == along - 1 else 0
                s.box(f'Floor {k} {i} {j}', (x - over, foot + 3.3, (j - 0.5) * 4.3), (BAY + 2 * abs(over), 0.2, 4.3), 'concrete', 'concrete', 'broken', parent=home)
            for side in (-1, 1):
                s.box(f'Panel {k} {i} {side}', (x, foot + 0.5, side * deep / 2), (BAY - 0.26, 1, 0.14), 'concrete', 'concrete', 'broken', parent=home)
                s.box(f'Window {k} {i} {side}', (x, foot + 2, side * deep / 2), (BAY - 0.26, 2, 0.03), 'glass', 'glass', parent=home)
        for j in range(across):
            z = (j + 0.5) * BAY - deep / 2
            for side in (-1, 1):
                s.box(f'EndPanel {k} {j} {side}', (side * wide / 2, foot + 0.5, z), (0.14, 1, BAY - 0.26), 'concrete', 'concrete', 'broken', parent=home)
                s.box(f'EndWindow {k} {j} {side}', (side * wide / 2, foot + 2.1, z), (0.03, 2.2, BAY - 0.26), 'glass', 'glass', parent=home)


def melts(s, name, at, detail):
    s.node(name, 'RuptureMeltable', at, detail=detail)


def torch(s, name, at, heat, radius, speed=1.0):
    s.node(name, 'RuptureFlame', at, Enabled=False, temperature=heat, radius=radius, speed=speed)
    s.nodes.append(f'[node name="Look" type="GPUParticles3D" parent="{name}"]\nscript = ExtResource("{s.res("Script", "res://demo/stage/DemoFlame.cs")}")\n')


def heat():
    s = Stage('HeatDemo')
    s.ground('gravel')
    frame(s)
    torch(s, 'Fire', (-10, 1.4, -1), 1150, 7.5, 0.8)
    # A beam on two posts, with a weight on it.
    for name, x in (('PostLeft', 3.4), ('PostRight', 8.6)):
        s.solid(name, (x, 1.1, 0), (0.5, 2.2, 0.6), 'concrete')
    melts(s, 'Beam', (6, 2.32, 0), 24)
    s.box('Steel', (0, 0, 0), (6, 0.24, 0.4), 'steel', parent='Beam')
    s.solid('Weight', (6, 2.89, 0), (0.9, 0.9, 0.9), 'paint', 'RigidBody3D', mass=1800)
    torch(s, 'TorchBeam', (6, 2.1, 0), 1300, 2)
    # A bracket built into a wall.
    s.solid('Wall', (11, 1.75, 0), (0.5, 3.5, 2.4), 'concrete')
    melts(s, 'Bracket', (12.65, 2.8, 0), 20)
    s.box('Steel', (0, 0, 0), (3, 0.2, 0.3), 'steel', parent='Bracket')
    torch(s, 'TorchBracket', (12.2, 2.8, 0), 1250, 1.6)
    # A column whose foot is melted away.
    melts(s, 'Column', (17, 0, 0), 20)
    s.turned('Steel', 'Column', COLUMN, s.look('steel'))
    torch(s, 'TorchColumn', (16.15, 0.9, 0.4), 2300, 2.4, 1.4)
    # A ball that melts from one side.
    melts(s, 'Ball', (20.5, 0.8, 0), 14)
    s.nodes.append('[node name="Steel" type="MeshInstance3D" parent="Ball"]\nmesh = SubResource("ball")\n')
    torch(s, 'TorchBall', (21.2, 1.5, 0.6), 2300, 1.9, 1.4)
    s.node('Dust', 'RuptureDustCloud')
    head = f'[sub_resource type="SphereMesh" id="ball"]\nradius = 0.8\nheight = 1.6\nradial_segments = 48\nrings = 24\nmaterial = {s.look("steel")}\n\n'
    s.finish('heat.tscn', 'HeatDemo', 'Heat', (2, 5, 0), 34, 14, 12, head)


heat()
print('written')

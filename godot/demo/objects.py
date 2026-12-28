#!/usr/bin/env python3
"""Writes demo/objects.tscn: two columns, a vase, a pane of glass and a crate, each a RuptureObject, and a saw to run through them.
Its looks are the house's: run house.py first."""
from scene import HEAD, write
from stage import BLADE, COLUMN, VASE, Stage

def crate(s, wide=1.0, board=0.025):
    """Six walls of boards: hollow, as a crate is, so it weighs little and a blow goes through it."""
    s.breaks('Crate', (5.4, 0.2 + wide / 2, 0), 'timber', 'timber', moves=True, pieces=90, own_style=True, pattern=1)
    side, inner = (wide - board) / 2, wide - 2 * board
    for name, at, size in (('Front', (0, 0, side), (wide, wide, board)), ('Back', (0, 0, -side), (wide, wide, board)), ('Left', (-side, 0, 0), (board, wide, inner)),
                           ('Right', (side, 0, 0), (board, wide, inner)), ('Lid', (0, side, 0), (inner, board, inner)), ('Bottom', (0, -side, 0), (inner, board, inner))):
        s.box(name, at, size, 'timber', parent='Crate')


def objects():
    s = Stage('ObjectsDemo')
    s.ground('gravel')
    s.box('Floor', (0, 0.1, 0), (14, 0.2, 7), 'concrete', parent='Ground')
    s.nodes.append('[node name="FloorShape" type="CollisionShape3D" parent="Ground"]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0.1, 0)\nshape = SubResource("floor_shape")\n')
    for x, name in ((-4.6, 'ColumnLeft'), (-2.2, 'ColumnRight')):
        s.breaks(name, (x, 0.2, 0), 'concrete', 'stone_inside', pieces=150, own_style=True, pattern=7, damage_adds_up=True, seed=3 if x < -3 else 4)
        s.turned('Shaft', name, COLUMN, s.look('stone'))
    s.box('Plinth', (0.6, 0.65, 0), (0.6, 0.9, 0.6), 'concrete', parent='Ground')
    s.nodes.append('[node name="PlinthShape" type="CollisionShape3D" parent="Ground"]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0.6, 0.65, 0)\nshape = SubResource("plinth_shape")\n')
    s.breaks('Vase', (0.6, 1.1, 0), 'glass', moves=True, pieces=60, hold_together=False, own_style=True, pattern=0)
    s.nodes[-1] = s.nodes[-1].rstrip('\n') + '\nInside = SubResource("clay")\n'
    s.turned('Pot', 'Vase', VASE, 'SubResource("glaze")', 48)
    s.breaks('Pane', (3.0, 0.2, 0), 'glass')
    s.box('Glass', (0, 1.25, 0), (1.9, 2.3, 0.02), 'glass', parent='Pane')
    for x, name in ((-1.0, 'PostLeft'), (1.0, 'PostRight')):
        s.box(name, (3.0 + x, 1.35, 0), (0.1, 2.5, 0.12), 'timber', parent='Ground')
    s.box('Head', (3.0, 2.65, 0), (2.1, 0.1, 0.12), 'timber', parent='Ground')
    crate(s)
    s.nodes.append(f'[node name="Saw" type="Node3D" parent="."]\ntransform = Transform3D(1, 0, 0, 0, 0.7986, -0.6018, 0, 0.6018, 0.7986, -7.5, 1.9, 0)\nscript = ExtResource("{s.res("Script", "res://addons/rupture/nodes/RuptureSaw.cs")}")\nSize = Vector3(1.7, 0.03, 1.7)\nplane_axis = 1\npush_apart = 0.8\n')
    s.turned('Blade', 'Saw', BLADE, 'SubResource("steel")', 288, 36, .05)
    s.nodes.append(f'[node name="Dust" type="Node3D" parent="."]\nscript = ExtResource("{s.res("Script", "res://addons/rupture/nodes/RuptureDustCloud.cs")}")\nchips_per_cubic_metre = 0.0\n')
    head = HEAD + '''[sub_resource type="BoxShape3D" id="floor_shape"]
size = Vector3(14, 0.2, 7)

[sub_resource type="BoxShape3D" id="plinth_shape"]
size = Vector3(0.6, 0.9, 0.6)

[sub_resource type="StandardMaterial3D" id="glaze"]
albedo_color = Color(0.09, 0.22, 0.36, 1)
roughness = 0.12
metallic_specular = 0.7
clearcoat_enabled = true

[sub_resource type="StandardMaterial3D" id="clay"]
albedo_color = Color(0.62, 0.40, 0.29, 1)
roughness = 0.95

[sub_resource type="StandardMaterial3D" id="steel"]
albedo_color = Color(0.62, 0.63, 0.65, 1)
metallic = 0.9
roughness = 0.32

'''
    demo = s.res('Script', 'res://demo/ObjectsDemo.cs')
    write('objects.tscn', s.text(head, f'script = ExtResource("{demo}")\n'))


objects()
print('written')

#!/usr/bin/env python3
"""Writes the demo's house: its looks, its kit of bays (demo/kit) and the scene that is built from them (demo/house.tscn).
Bake it after this: open the scene, choose House, press Bake."""
import os

from scene import HEAD, HERE, SAMPLES, Scene, look_path, write

KIT = os.path.join(HERE, 'kit')
os.makedirs(KIT, exist_ok=True)

# name: (picture, metres it shows, how much bump, tint, roughness)
LOOKS = {
    'brick': ('res://demo/textures/brick', 1.15, 1.0, (0.86, 0.80, 0.78), 0.9),
    'timber': ('res://demo/textures/planks', 1.6, 0.5, (0.95, 0.92, 0.88), 0.7),
    'brick_inside': (f'{SAMPLES}/textures/broken', 1.2, 1.0, (0.85, 0.50, 0.40), 1.0),
    'gravel': ('res://demo/textures/gravel', 2.5, 1.0, (0.80, 0.77, 0.71), 1.0),
}


def looks():
    """The demo's own; concrete, stone, glass and the like come with the addon."""
    for name, (picture, metres, bump, tint, rough) in LOOKS.items():
        k = 1 / metres
        write(f'kit/{name}.tres', f'''[gd_resource type="StandardMaterial3D" format=3]

[ext_resource type="Texture2D" path="{picture}.jpg" id="1"]
[ext_resource type="Texture2D" path="{picture}_normal.jpg" id="2"]

[resource]
albedo_color = Color({tint[0]}, {tint[1]}, {tint[2]}, 1)
albedo_texture = ExtResource("1")
roughness = {rough}
metallic_specular = 0.3
normal_enabled = true
normal_scale = {bump}
normal_texture = ExtResource("2")
uv1_scale = Vector3({k:.4f}, {k:.4f}, {k:.4f})
''')


# The house: bays of 4 m, storeys of 3.2 m, a frame of concrete with brick between its columns.
BAY, STOREY, HIGH, COLUMN, SLAB, WALL = 4.0, 3.2, 3.0, 0.35, 0.2, 0.25
CLEAR = BAY - COLUMN


def window_bay():
    s = Scene('WindowBay')
    wide, sill, top = 1.9, 0.9, 2.45                     # the opening
    pier = (CLEAR - wide) / 2
    s.brick('Below', (0, sill / 2, 0), (CLEAR, sill, WALL))
    for side, name in ((-1, 'Left'), (1, 'Right')):
        s.brick(name, (side * (wide + pier) / 2, (sill + top) / 2, 0), (pier, top - sill, WALL))
    s.brick('Above', (0, (top + HIGH) / 2, 0), (CLEAR, HIGH - top, WALL))
    s.box('Sill', (0, sill + 0.04, 0.06), (wide, 0.08, 0.36), 'concrete', inside='broken', whole=True)
    low, bar = sill + 0.08, 0.07
    s.box('FrameTop', (0, top - bar / 2, 0), (wide, bar, 0.1), 'timber', 'timber', whole=True)
    for x, name in ((-(wide - bar) / 2, 'FrameLeft'), (0, 'FrameMiddle'), ((wide - bar) / 2, 'FrameRight')):
        s.box(name, (x, (low + top - bar) / 2, 0), (bar, top - bar - low, 0.1), 'timber', 'timber', whole=True)
    pane = (wide - 3 * bar) / 2
    for side, name in ((-1, 'PaneLeft'), (1, 'PaneRight')):
        s.box(name, (side * (pane + bar) / 2, (low + top - bar) / 2, 0), (pane, top - bar - low, 0.02), 'glass', 'glass')
    write('kit/window_bay.tscn', s.text())


def door_bay():
    s = Scene('DoorBay')
    wide, top = 1.3, 2.3
    pier = (CLEAR - wide) / 2
    for side, name in ((-1, 'Left'), (1, 'Right')):
        s.brick(name, (side * (wide + pier) / 2, top / 2, 0), (pier, top, WALL))
    s.brick('Above', (0, (top + HIGH) / 2, 0), (CLEAR, HIGH - top, WALL))
    s.box('Door', (0, top / 2, -0.03), (wide, top, 0.06), 'timber', 'timber', 'timber')
    s.box('Canopy', (0, top + 0.1, 0.55), (wide + 0.6, 0.12, 0.85), 'concrete', inside='broken')
    write('kit/door_bay.tscn', s.text())


def partition():
    s = Scene('Partition')
    s.brick('Wall', (0, HIGH / 2, 0), (CLEAR, HIGH, 0.12), 'stone')
    write('kit/partition.tscn', s.text())


def roof_edge():
    s = Scene('RoofEdge')
    s.brick('Parapet', (0, 0.3, 0), (BAY, 0.6, WALL))
    s.box('Coping', (0, 0.64, 0), (BAY, 0.08, 0.36), 'concrete', inside='broken')
    write('kit/roof_edge.tscn', s.text())


def roof_hut():
    s = Scene('RoofHut')
    for z, name in ((-1, 'Back'), (1, 'Front')):
        s.brick(name, (0, 1.1, z), (2.6, 2.2, WALL))
    for x, name in ((-1.175, 'Left'), (1.175, 'Right')):
        s.brick(name, (x, 1.1, 0), (WALL, 2.2, 2 - WALL))
    s.box('Lid', (0, 2.29, 0), (3.0, 0.18, 2.7), 'concrete', inside='broken')
    write('kit/roof_hut.tscn', s.text())


def house(storeys=4, across=3, deep=2):
    s = Scene('HouseDemo')
    w, d = across * BAY / 2, deep * BAY / 2
    script = lambda p: f'ExtResource("{s.res("Script", p)}")'
    s.ground('gravel')
    baked = 'res://demo/house_House_baked.res'
    has = os.path.exists(os.path.join(HERE, 'house_House_baked.res'))
    s.nodes.append(f'[node name="House" type="Node3D" parent="."]\nscript = {script("res://addons/rupture/nodes/RuptureBuilding.cs")}\n'
                   + (f'Structure = ExtResource("{s.res("Resource", baked)}")\n' if has else '')
                   + f'Inside = ExtResource("{s.res("Material", look_path("broken"))}")\nragged_break = 0.8\nlanding_crack_reach = 4.0\ncrush_depth = 1.5\n')
    s.nodes.append(f'[node name="Dust" type="Node3D" parent="."]\nscript = {script("res://addons/rupture/nodes/RuptureDustCloud.cs")}\n')
    s.box('Footing', (0, 0.1, 0), (2 * w + 0.6, 0.2, 2 * d + 0.6), 'concrete', inside='broken', parent='House')
    for f in range(storeys):
        floor, base = f'House/Storey{f + 1}', 0.2 + f * STOREY
        s.group(f'Storey{f + 1}', 'House')
        for i in range(across + 1):
            for k in range(deep + 1):
                s.box(f'Column{i}{k}', (i * BAY - w, base + HIGH / 2, k * BAY - d), (COLUMN, HIGH, COLUMN), 'concrete', parent=floor)
        for i in range(across):
            x = (i + 0.5) * BAY - w
            for k in range(deep):
                # (The outer slabs reach past the columns, to the face of the building.)
                out_x = 0.2 if i in (0, across - 1) else 0
                out_z = 0.2
                s.box(f'Slab{i}{k}', (x + (out_x / 2 if i else -out_x / 2), base + HIGH + SLAB / 2, (k + 0.5) * BAY - d + (out_z / 2 if k else -out_z / 2)),
                      (BAY + out_x, SLAB, BAY + out_z), 'concrete', parent=floor)
            s.place(f'Front{i}', 'door_bay' if f == 0 and i == 1 else 'window_bay', (x, base, d), 0, floor)
            s.place(f'Back{i}', 'window_bay', (x, base, -d), 180, floor)
            if i != f % across:
                s.place(f'Partition{i}', 'partition', (x, base, 0), 0, floor)
        for k in range(deep):
            z = (k + 0.5) * BAY - d
            s.place(f'Left{k}', 'window_bay', (-w, base, z), 270, floor)
            s.place(f'Right{k}', 'window_bay', (w, base, z), 90, floor)
    top = 0.2 + storeys * STOREY
    s.group('Roof', 'House')
    for i in range(across):
        x = (i + 0.5) * BAY - w
        s.place(f'Front{i}', 'roof_edge', (x, top, d + 0.05), 0, 'House/Roof')
        s.place(f'Back{i}', 'roof_edge', (x, top, -d - 0.05), 180, 'House/Roof')
    for z_side in range(deep):
        z = (z_side + 0.5) * BAY - d
        for x, turn, name in ((-w - 0.05, 270, 'Left'), (w + 0.05, 90, 'Right')):
            s.box(f'{name}{z_side}', (x, top + 0.3, z + (0.0375 if z_side == 0 else -0.0375)), (WALL, 0.6, BAY - 0.075), 'brick', 'brick', 'brick_inside', parent='House/Roof')
            s.box(f'{name}Coping{z_side}', (x, top + 0.64, z + (0.065 if z_side == 0 else -0.065)), (0.36, 0.08, BAY - 0.13), 'concrete', parent='House/Roof')
    s.place('Hut', 'roof_hut', (-2, top, -1.6), 0, 'House/Roof')
    demo = script('res://demo/HouseDemo.cs')
    write('house.tscn', s.text(HEAD, f'script = {demo}\n'))


looks()
window_bay()
door_bay()
partition()
roof_edge()
roof_hut()
house()
print('written')

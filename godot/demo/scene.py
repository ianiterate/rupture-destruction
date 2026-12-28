"""What the demo scenes are written with: scene files as text, from boxes and parts with a look, under one sky."""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
SAMPLES = 'res://addons/rupture/samples'
# The looks that come with the addon; the others are the demo's own.
SHARED = {'concrete', 'stone', 'stone_inside', 'broken', 'glass', 'steel', 'paint'}


def look_path(name):
    return f'{SAMPLES}/looks/{name}.tres' if name in SHARED else f'res://demo/kit/{name}.tres'


def write(path, text):
    with open(os.path.join(HERE, path), 'w') as f:
        f.write(text)


class Scene:
    """A scene file: parts are boxes with a look, and what they are made of."""

    def __init__(self, root):
        self.root, self.ext, self.sub, self.nodes = root, {}, [], []

    def res(self, kind, path):
        return self.ext.setdefault((kind, path), f'e{len(self.ext)}')

    def box(self, name, at, size, look, matter=None, inside=None, whole=False, parent='.', start=None):
        number = len(self.sub)
        start = start or at
        self.sub.append(f'''[sub_resource type="PrimitiveMesh" id="b{number}"]
script = ExtResource("{self.res('Script', f'{SAMPLES}/RealBox.cs')}")
Size = Vector3({size[0]:g}, {size[1]:g}, {size[2]:g})
From = Vector3({start[0]:g}, {start[1]:g}, {start[2]:g})
material = ExtResource("{self.res('Material', look_path(look))}")
''')
        self.nodes.append(f'''[node name="{name}" type="MeshInstance3D" parent="{parent}"]
transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {at[0]:g}, {at[1]:g}, {at[2]:g})
mesh = SubResource("b{number}")
''')
        if matter or inside or whole:
            under = name if parent == '.' else f'{parent}/{name}'
            mark = f'[node name="Element" type="Node" parent="{under}"]\nscript = ExtResource("{self.res("Script", "res://addons/rupture/nodes/RuptureElement.cs")}")\n'
            if matter:
                mark += f'Matter = ExtResource("{self.res("Resource", f"res://addons/rupture/matter/{matter}.tres")}")\n'
            if inside:
                mark += f'Inside = ExtResource("{self.res("Material", look_path(inside))}")\n'
            if whole:
                mark += 'Cut = 2\n'
            self.nodes.append(mark)

    def brick(self, name, at, size, look='brick'):
        self.box(name, at, size, look, 'brick', 'brick_inside')

    def place(self, name, scene, at, turn=0, parent='.'):
        c, s = {0: (1, 0), 90: (0, 1), 180: (-1, 0), 270: (0, -1)}[turn]
        self.nodes.append(f'''[node name="{name}" parent="{parent}" instance=ExtResource("{self.res('PackedScene', f'res://demo/kit/{scene}.tscn')}")]
transform = Transform3D({c}, 0, {s}, 0, 1, 0, {-s}, 0, {c}, {at[0]:g}, {at[1]:g}, {at[2]:g})
''')

    def group(self, name, parent='.'):
        self.nodes.append(f'[node name="{name}" type="Node3D" parent="{parent}"]\n')

    def text(self, head='', root=''):
        ext = ''.join(f'[ext_resource type="{k}" path="{p}" id="{i}"]\n' for (k, p), i in self.ext.items())
        return f'[gd_scene format=3]\n\n{ext}\n{head}' + '\n'.join(self.sub) + f'\n[node name="{self.root}" type="Node3D"]\n{root}\n' + '\n'.join(self.nodes)

    def ground(self, look):
        """The sky, the sun and flat ground."""
        self.nodes.append('''[node name="Air" type="WorldEnvironment" parent="."]
environment = SubResource("air")

[node name="Sun" type="DirectionalLight3D" parent="."]
transform = Transform3D(0.7986, 0.3856, -0.4621, 0, 0.7678, 0.6407, 0.6018, -0.5117, 0.6132, 0, 20, 0)
light_color = Color(1, 0.955, 0.88, 1)
light_energy = 1.7
shadow_enabled = true
shadow_blur = 0.8
directional_shadow_max_distance = 90.0

[node name="Ground" type="StaticBody3D" parent="."]

[node name="Shape" type="CollisionShape3D" parent="Ground"]
transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, 0, -0.5, 0)
shape = SubResource("ground_shape")
''')
        self.box('Look', (0, -0.5, 0), (400, 1, 400), look, parent='Ground')


# The sky and the ground's shape: the head of a scene that has a ground.
HEAD = '''[sub_resource type="ProceduralSkyMaterial" id="sky_look"]
sky_top_color = Color(0.30, 0.46, 0.68, 1)
sky_horizon_color = Color(0.74, 0.79, 0.83, 1)
ground_bottom_color = Color(0.42, 0.40, 0.37, 1)
ground_horizon_color = Color(0.74, 0.79, 0.83, 1)

[sub_resource type="Sky" id="sky"]
sky_material = SubResource("sky_look")

[sub_resource type="Environment" id="air"]
background_mode = 2
sky = SubResource("sky")
tonemap_mode = 3
tonemap_white = 4.0
ambient_light_source = 3
ambient_light_energy = 0.8
ssao_enabled = true
ssao_radius = 1.2
fog_enabled = true
fog_light_color = Color(0.72, 0.77, 0.81, 1)
fog_density = 0.0012
fog_sky_affect = 0.0

[sub_resource type="BoxShape3D" id="ground_shape"]
size = Vector3(400, 1, 400)

'''

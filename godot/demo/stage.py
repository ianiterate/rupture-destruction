"""What the demo scenes with single objects are written with: outlines to turn, and nodes of Rupture with their settings."""
import math
import os

from scene import HEAD, HERE, SAMPLES, Scene, look_path, write

ROUND, SQUARE, FLUTED = 0, 1, 2      # outlines
VORONOI, SPLINTERS, SLABS, RADIAL, SLICE, TETS, BRICKS, THICKNESS, CUSTOM, HEXAGON, VOXELS, SLICES = 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12      # patterns

# Height, radius, outline: from the middle of the foot, up the outside and back to the axis.
COLUMN = [(0, 0, SQUARE), (0, .55, SQUARE), (.22, .55, SQUARE), (.22, .50, ROUND), (.245, .515, ROUND), (.27, .52, ROUND), (.295, .515, ROUND), (.32, .50, ROUND), (.32, .46, ROUND), (.40, .46, ROUND),
          (.40, .42, FLUTED), (1.5, .415, FLUTED), (2.5, .395, FLUTED), (3.45, .36, FLUTED), (3.45, .38, ROUND), (3.52, .40, ROUND), (3.60, .46, ROUND), (3.68, .52, ROUND),
          (3.68, .58, SQUARE), (3.85, .58, SQUARE), (3.85, 0, SQUARE)]
VASE = [(0, 0, 0), (0, .10, 0), (.02, .11, 0), (.05, .10, 0), (.12, .14, 0), (.22, .19, 0), (.32, .205, 0), (.42, .185, 0), (.50, .135, 0), (.56, .095, 0), (.62, .09, 0), (.67, .115, 0), (.685, .13, 0),
        (.69, .12, 0), (.67, .10, 0), (.62, .073, 0), (.56, .078, 0), (.50, .118, 0), (.42, .167, 0), (.32, .187, 0), (.22, .172, 0), (.12, .12, 0), (.06, .06, 0), (.05, 0, 0)]
BLADE = [(-.012, 0, 0), (-.012, .12, 0), (-.006, .13, 0), (-.006, .9, FLUTED), (.006, .9, FLUTED), (.006, .13, 0), (.012, .12, 0), (.012, 0, 0)]


def value(v):
    """A setting as a scene file has it."""
    if isinstance(v, bool):
        return 'true' if v else 'false'
    if isinstance(v, (tuple, list)):
        return f'{"Vector3" if len(v) == 3 else "AABB"}({", ".join(f"{n:g}" for n in v)})'
    return v if isinstance(v, str) else f'{v:g}'


class Stage(Scene):
    """A scene of single things that break, melt or are cut, and the tools that do it."""

    def turned(self, name, parent, profile, look, around=80, flutes=20, deep=.035, at=(0, 0, 0)):
        number = len(self.sub)
        points = ', '.join(f'{v:g}' for ring in profile for v in ring)
        self.sub.append(f'''[sub_resource type="PrimitiveMesh" id="b{number}"]
script = ExtResource("{self.res('Script', f'{SAMPLES}/Turned.cs')}")
Profile = PackedVector3Array({points})
Around = {around}
Flutes = {flutes}
Deep = {deep:g}
material = {look}
''')
        self.nodes.append(f'[node name="{name}" type="MeshInstance3D" parent="{parent}"]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {at[0]:g}, {at[1]:g}, {at[2]:g})\nmesh = SubResource("b{number}")\n')

    def look(self, name):
        return f'ExtResource("{self.res("Material", look_path(name))}")'

    def breaks(self, name, at, matter, inside=None, moves=False, **settings):
        """A RuptureObject: what is put under it breaks."""
        text = f'[node name="{name}" type="Node3D" parent="."]\ntransform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {at[0]:g}, {at[1]:g}, {at[2]:g})\n'
        text += f'script = ExtResource("{self.res("Script", "res://addons/rupture/nodes/RuptureObject.cs")}")\n'
        text += f'Matter = ExtResource("{self.res("Resource", f"res://addons/rupture/matter/{matter}.tres")}")\n'
        if inside:
            text += f'Inside = {self.look(inside)}\n'
        if moves:
            text += 'Moves = true\n'
        self.nodes.append(text + ''.join(f'{k} = {value(v)}\n' for k, v in settings.items()))

    def column(self, name, at, **settings):
        """The sample column: small pieces in its slender shaft, big ones in its plinth and capital. Loose at once unless it is told to hold together."""
        self.breaks(name, at, 'concrete', 'stone_inside', **{**dict(pieces=150, hold_together=False, own_style=True, pattern=THICKNESS, focus=(0, 2.6, .3), focus_size=.35), **settings})
        self.turned('Shaft', name, COLUMN, self.look('stone'))

    def pane(self, name, at, **settings):
        """A pane of glass of 2 by 2.5 m that breaks in a web round where it is struck."""
        self.breaks(name, at, 'glass', 'glass', **{**dict(own_style=True, pattern=RADIAL, axis_mode=1, rings=7, rays=18), **settings})
        self.box('Glass', (0, 1.25, 0), (2, 2.5, .012), 'glass', parent=name)

    def block(self, name, at, size, look='stone', inside='stone_inside', matter='concrete', **settings):
        """A box that breaks, standing on its foot."""
        self.breaks(name, at, matter, inside, **settings)
        self.box('Block', (0, size[1] / 2, 0), size, look, parent=name)

    def dust(self):
        self.node('Dust', 'RuptureDustCloud')

    def node(self, name, kind, at=(0, 0, 0), parent='.', turn=(0, 0, 0), **settings):
        """One of Rupture's nodes, or one of Godot's own, with its settings. The turn is round x, then y, in degrees."""
        ours = kind.startswith('Rupture')
        cx, sx, cy, sy = (f(math.radians(a)) for a in turn[:2] for f in (math.cos, math.sin))
        place = (cy, sy * sx, sy * cx, 0, cx, -sx, -sy, cy * sx, cy * cx, *at)
        text = f'[node name="{name}" type="{"Node3D" if ours else kind}" parent="{parent}"]\ntransform = Transform3D({", ".join(f"{round(v, 6):g}" for v in place)})\n'
        if ours:
            text += f'script = ExtResource("{self.res("Script", f"res://addons/rupture/nodes/{kind}.cs")}")\n'
        self.nodes.append(text + ''.join(f'{k} = {value(v)}\n' for k, v in settings.items()))

    def building(self, scene, name, at=(0, 0, 0), matter='concrete', **settings):
        """A building to put boxes under. Once it was baked (tools/godot-bake.sh), its baked file goes in as well."""
        file = f'{scene}_{name}_baked.res'
        if os.path.exists(os.path.join(HERE, file)):
            settings['Structure'] = f'ExtResource("{self.res("Resource", "res://demo/" + file)}")'
        self.node(name, 'RuptureBuilding', at, Matter=self.matter(matter), **settings)

    def solid(self, name, at, size, look, body='StaticBody3D', parent='.', **settings):
        """A box that stops things, and never breaks."""
        self.node(name, body, at, parent, **settings)
        under = name if parent == '.' else f'{parent}/{name}'
        shape = f'solid{len(self.sub)}'
        self.sub.append(f'[sub_resource type="BoxShape3D" id="{shape}"]\nsize = {value(size)}\n')
        self.nodes.append(f'[node name="Shape" type="CollisionShape3D" parent="{under}"]\nshape = SubResource("{shape}")\n')
        self.box('Look', (0, 0, 0), size, look, parent=under)

    def sample(self, name, scene, parent='.', settings=''):
        """One of the scenes in kit/ that SampleScenes.cs writes."""
        self.nodes.append(f'[node name="{name}" parent="{parent}" instance=ExtResource("{self.res("PackedScene", f"res://demo/kit/{scene}.tscn")}")]\n{settings}')

    def plain(self, name, kind, look, parent, **settings):
        """One of Godot's own meshes with a look."""
        number = f'plain{len(self.sub)}'
        self.sub.append(f'[sub_resource type="{kind}" id="{number}"]\nmaterial = {self.look(look)}\n' + ''.join(f'{k} = {value(v)}\n' for k, v in settings.items()))
        self.nodes.append(f'[node name="{name}" type="MeshInstance3D" parent="{parent}"]\nmesh = SubResource("{number}")\n')

    def disc(self, name, radius, height, look, parent):
        self.plain(name, 'CylinderMesh', look, parent, top_radius=radius, bottom_radius=radius, height=height, radial_segments=48, rings=1)

    def ball(self, name, radius, look, parent):
        self.plain(name, 'SphereMesh', look, parent, radius=radius, height=2 * radius)

    def mark(self, name, parent, at, tilt=0):
        """A Marker3D: a point of the Custom pattern, or a plane of Slices, tilted so many degrees."""
        c, s = math.cos(math.radians(tilt)), math.sin(math.radians(tilt))
        self.nodes.append(f'[node name="{name}" type="Marker3D" parent="{parent}"]\ntransform = Transform3D({c:.4f}, {-s:.4f}, 0, {s:.4f}, {c:.4f}, 0, 0, 0, 1, {at[0]:g}, {at[1]:g}, {at[2]:g})\n')

    def wrecking_ball(self, parent, hook, at, radius, mass):
        """A ball that hangs from a hook and is held back until it is let go."""
        self.node('Hook', 'StaticBody3D', hook, parent)
        self.node('WreckingBall', 'RigidBody3D', at, parent, mass=mass, freeze=True)
        self.sub.append(f'[sub_resource type="SphereShape3D" id="ball"]\nradius = {radius:g}\n')
        self.nodes.append(f'[node name="Shape" type="CollisionShape3D" parent="{parent}/WreckingBall"]\nshape = SubResource("ball")\n')
        self.ball('Look', radius, 'steel', f'{parent}/WreckingBall')
        self.nodes.append(f'[node name="Striker" type="Node" parent="{parent}/WreckingBall"]\nscript = ExtResource("{self.res("Script", "res://addons/rupture/nodes/RuptureStriker.cs")}")\n')
        self.node('Pin', 'PinJoint3D', hook, parent, node_a='NodePath("../Hook")', node_b='NodePath("../WreckingBall")')
        self.disc('Chain', .05, 1, 'steel', parent)

    def matter(self, name):
        return f'ExtResource("{self.res("Resource", f"res://addons/rupture/matter/{name}.tres")}")'

    def label(self, text, at, size=48):
        """A name that stands in the scene."""
        self.node('Label', 'Label3D', at, text=f'"{text}"', font_size=size, outline_size=14, billboard=1, pixel_size=0.005)
        self.nodes[-1] = self.nodes[-1].replace('name="Label"', f'name="Label{len(self.nodes)}"')

    @staticmethod
    def quoted(v):
        return f'"{v}"' if isinstance(v, str) else value(v)

    def finish(self, path, demo, title, look_at=(0, 2, 0), distance=12, yaw=-35, pitch=14, head='', **settings):
        """Writes it, with the demo's own script on its root."""
        script = self.res('Script', f'res://demo/scripts/{demo}.cs')
        root = f'script = ExtResource("{script}")\nTitle = "{title}"\nLookAtPoint = {value(look_at)}\nDistance = {distance:g}\nYaw = {yaw:g}\nPitch = {pitch:g}\n'
        root += ''.join(f'{k} = {self.quoted(v)}\n' for k, v in settings.items())
        write(path, self.text(HEAD + head, root))

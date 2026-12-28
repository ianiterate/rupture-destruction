#!/usr/bin/env python3
"""Writes the three guns of the shooting range as OBJ files, for the showcase in Unity (unity/Samples~/Showcase/Art/Models) and in Godot
(godot/showcase/tools/models).

    python3 tools/guns.py

Everything is said in metres with x to the right, y up and z ahead, from the hand on the trigger. A part is either an outline seen
from the side, given a width and bevelled edges (slab), or an outline turned round an axis (turned)."""
import math
import os

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STEEL, GRIP, PAINT, GLASS = 'Steel', 'Grip', 'Paint', 'Glass'


def sub(a, b): return tuple(x - y for x, y in zip(a, b))
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def dot(a, b): return sum(x * y for x, y in zip(a, b))


def unit(a):
    n = math.sqrt(dot(a, a)) or 1
    return tuple(x / n for x in a)


class Gun:
    def __init__(self, name):
        self.name, self.faces = name, []       # (look, [(point, normal)])

    def face(self, look, points, out, normals=None):
        """A flat face, turned so that it looks along out."""
        n = unit(cross(sub(points[1], points[0]), sub(points[2], points[0])))
        if dot(n, out) < 0:
            points, n = points[::-1], tuple(-x for x in n)
            normals = normals[::-1] if normals else None
        self.faces.append((look, list(zip(points, normals or [n] * len(points)))))

    def slab(self, look, outline, half, bevel=.002, at=0):
        """An outline of (z, y) points seen from the side, half so wide to each side of x = at, its long edges bevelled."""
        area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(outline, outline[1:] + outline[:1]))
        if area < 0:
            outline = outline[::-1]
        inner = inset(outline, bevel)
        count = len(outline)
        for side in (-1, 1):
            for tri in ears(inner):
                self.face(look, [(at + side * half, y, z) for z, y in tri], (side, 0, 0))
            for i in range(count):
                a, b, c, d = outline[i], outline[(i + 1) % count], inner[(i + 1) % count], inner[i]
                away = (b[1] - a[1], a[0] - b[0])     # (z, y), out of the outline
                near = at + side * (half - bevel)
                self.face(look, [(near, a[1], a[0]), (near, b[1], b[0]), (at + side * half, c[1], c[0]), (at + side * half, d[1], d[0])], (side, away[1], away[0]))
        for i in range(count):
            a, b = outline[i], outline[(i + 1) % count]
            away = (b[1] - a[1], a[0] - b[0])
            low, high = at - half + bevel, at + half - bevel
            self.face(look, [(low, a[1], a[0]), (high, a[1], a[0]), (high, b[1], b[0]), (low, b[1], b[0])], (0, away[1], away[0]))

    def box(self, look, z, y, half, bevel=.002, at=0):
        self.slab(look, [(z[0], y[0]), (z[1], y[0]), (z[1], y[1]), (z[0], y[1])], half, bevel, at)

    def turned(self, look, profile, centre=(0, 0), axis='z', around=28, turn=0.0):
        """(along, radius) points turned round an axis through centre: (x, y) for z, (y, z) for x. Closed at both ends."""
        def place(along, radius, angle):
            c, s = radius * math.cos(angle), radius * math.sin(angle)
            return (centre[0] + c, centre[1] + s, along) if axis == 'z' else (along, centre[0] + c, centre[1] + s)

        def way(along, out, angle):
            return unit(tuple(p - q for p, q in zip(place(along, out, angle), place(0, 0, 0))))
        angles = [turn + 2 * math.pi * i / around for i in range(around + 1)]
        for (p, r), (q, s) in zip(profile, profile[1:]):
            steep = unit((s - r, q - p)) if (p, r) != (q, s) else (0, 1)
            for a, b in zip(angles, angles[1:]):
                na, nb = way(-steep[0], steep[1], a), way(-steep[0], steep[1], b)
                corners = [(place(p, r, a), na), (place(p, r, b), nb), (place(q, s, b), nb), (place(q, s, a), na)]
                if r < 1e-6:
                    corners.pop(1)
                elif s < 1e-6:
                    corners.pop(2)
                mid = tuple(x + y for x, y in zip(na, nb))
                self.face(look, [c[0] for c in corners], mid, [c[1] for c in corners])
        for (p, r), side in ((profile[0], -1), (profile[-1], 1)):
            if r > 1e-6:
                self.face(look, [place(p, r, a) for a in angles[:-1]], tuple(side if i == (2 if axis == 'z' else 0) else 0 for i in range(3)))

    def write(self, path, flip):
        """flip: the axis that is turned round for the engine the file is for."""
        os.makedirs(os.path.dirname(path), exist_ok=True)
        file = os.path.splitext(os.path.basename(path))[0]
        text, count = [f'# {self.name}: written by tools/guns.py\nmtllib {file}.mtl\ng {self.name}'], 0
        for look in dict.fromkeys(f[0] for f in self.faces):
            text.append(f'usemtl {look}')
            for _, corners in (f for f in self.faces if f[0] == look):
                for p, n in corners:
                    p, n = ([-v if i == flip else v for i, v in enumerate(a)] for a in (p, n))
                    big = max(range(3), key=lambda i: abs(n[i]))
                    u, v = [p[i] for i in range(3) if i != big]
                    text.append(f'v {p[0]:.5f} {p[1]:.5f} {p[2]:.5f}\nvt {u:.4f} {v:.4f}\nvn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}')
                here = [f'{count + i + 1}/{count + i + 1}/{count + i + 1}' for i in range(len(corners))]
                count += len(corners)
                # (Turned round in one axis, a face looks inward unless its corners are read the other way.)
                text.append('f ' + ' '.join(here[::-1]))
        with open(path, 'w', encoding='utf-8') as f:
            f.write('\n'.join(text) + '\n')
        # (Both engines keep the parts apart only when their looks are said, whatever they are.)
        looks = [f'newmtl {look}\nKd 0.5 0.5 0.5' for look in dict.fromkeys(f[0] for f in self.faces)]
        with open(os.path.splitext(path)[0] + '.mtl', 'w', encoding='utf-8') as f:
            f.write('\n'.join([f'# The parts of the {self.name.lower()}; the showcase gives them its own looks.'] + looks) + '\n')
        print(f'{path}: {sum(len(c) - 2 for _, c in self.faces)} triangles')


def inset(outline, by):
    """The outline drawn in by so much on every side. It goes round counterclockwise in (z, y)."""
    out, count = [], len(outline)
    for i in range(count):
        a, b, c = outline[i - 1], outline[i], outline[(i + 1) % count]
        e, f = unit(sub(b, a)), unit(sub(c, b))
        n, m = (-e[1], e[0]), (-f[1], f[0])
        k = by / max(.35, 1 + dot(n, m))
        out.append((b[0] + (n[0] + m[0]) * k, b[1] + (n[1] + m[1]) * k))
    return out


def ears(outline):
    """Triangles that fill an outline, counterclockwise."""
    left, found = list(outline), []

    def turn(a, b, c): return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    while len(left) > 3:
        for i in range(len(left)):
            a, b, c = left[i - 1], left[i], left[(i + 1) % len(left)]
            if turn(a, b, c) <= 1e-12 or any(turn(a, b, p) >= 0 and turn(b, c, p) >= 0 and turn(c, a, p) >= 0 for p in left if p not in (a, b, c)):
                continue
            found.append((a, b, c))
            left.pop(i)
            break
        else:
            break
    return found + [tuple(left)]


def rail(gun, start, end, y, half=.0105):
    gun.box(STEEL, (start, end), (y, y + .004), half, .001)
    z = start + .003
    while z + .006 < end:
        gun.box(STEEL, (z, z + .0055), (y + .003, y + .0095), half + .001, .0012)
        z += .0105


def trigger(gun, z=0.0, y=-.018):
    gun.slab(STEEL, [(z + .012, y), (z + .017, y), (z + .011, y - .013), (z + .016, y - .024), (z + .012, y - .024), (z + .006, y - .012)], .003, .001)
    gun.slab(STEEL, [(z - .012, y - .030), (z + .040, y - .030), (z + .050, y + .001), (z + .046, y + .001), (z + .037, y - .0265), (z - .012, y - .0265)], .006, .001)


def grip(gun, y=-.016, z=0.0):
    gun.slab(GRIP, [(z - .052, y), (z - .008, y), (z - .014, y - .030), (z - .022, y - .062), (z - .038, y - .108), (z - .080, y - .098), (z - .066, y - .050), (z - .060, y - .022)], .0145, .005)
    for i in range(5):
        gun.box(GRIP, (z - .062 - .003 * i, z - .026 - .003 * i), (y - .044 - .011 * i, y - .0385 - .011 * i), .0158, .001)


def rifle():
    g = Gun('Rifle')
    # Receiver, with its port and catches.
    g.slab(STEEL, [(-.105, .024), (.165, .024), (.165, .062), (.150, .068), (-.090, .068), (-.105, .056)], .0205, .004)
    g.slab(STEEL, [(-.100, -.016), (.040, -.016), (.046, -.046), (.106, -.046), (.112, .000), (.112, .026), (-.100, .026)], .0175, .003)
    g.box(GRIP, (.030, .092), (.036, .055), .0215, .001)
    g.box(STEEL, (.034, .070), (.040, .051), .0222, .001)
    g.box(STEEL, (-.012, .004), (.004, .012), .0205, .002)
    g.turned(STEEL, [(-.0205, .006), (.0205, .006)], (.006, -.040), 'x', 14)
    g.turned(STEEL, [(-.0205, .004), (.0205, .004)], (.010, .085), 'x', 12)
    rail(g, -.090, .400, .067)
    # Magazine, bent forward, with a painted foot.
    g.slab(GRIP, [(.052, -.036), (.100, -.036), (.106, -.080), (.116, -.125), (.130, -.168), (.086, -.184), (.070, -.136), (.058, -.086)], .0115, .003)
    g.slab(PAINT, [(.130, -.168), (.086, -.184), (.082, -.194), (.132, -.177)], .0135, .002)
    for i in range(4):
        g.slab(GRIP, [(.064 + .006 * i, -.070 - .024 * i), (.098 + .007 * i, -.062 - .024 * i), (.099 + .007 * i, -.068 - .024 * i), (.065 + .006 * i, -.076 - .024 * i)], .0125, .001)
    trigger(g)
    grip(g)
    # Stock.
    g.turned(STEEL, [(-.230, .0145), (-.100, .0145)], (0, .040), around=20)
    g.turned(STEEL, [(-.112, .019), (-.103, .019)], (0, .040), around=20)
    g.slab(GRIP, [(-.300, -.070), (-.286, -.076), (-.262, -.050), (-.180, .010), (-.165, .024), (-.165, .056), (-.180, .064), (-.300, .064)], .0185, .005)
    g.slab(GRIP, [(-.312, -.074), (-.299, -.074), (-.299, .066), (-.312, .062)], .0205, .003)
    # Handguard: eight-sided, with vents.
    g.turned(GRIP, [(.166, .0275), (.400, .0275)], (0, .043), around=8, turn=math.pi / 8)
    g.turned(STEEL, [(.396, .0245), (.406, .0245)], (0, .043), around=8, turn=math.pi / 8)
    for i in range(5):
        z = .186 + .042 * i
        for y in (.030, .049):
            g.box(STEEL, (z, z + .030), (y, y + .007), .0262, .0012)
    # Barrel and brake.
    g.turned(STEEL, [(.400, .0085), (.505, .0085)], (0, .043), around=18)
    g.turned(STEEL, [(.500, .0095), (.503, .0125), (.518, .0125), (.518, .0095), (.525, .0095), (.525, .0125), (.532, .0125), (.532, .0095), (.539, .0095), (.539, .0125),
                     (.560, .0125), (.565, .0105), (.565, .0060), (.548, .0060), (.548, 0)], (0, .043), around=20)
    # A sight with a lens at either end, on its mount.
    g.box(STEEL, (.012, .062), (.076, .090), .013, .002)
    g.turned(STEEL, [(-.004, .0165), (-.002, .0185), (.022, .0185), (.026, .0165), (.052, .0165), (.056, .0185), (.080, .0185), (.082, .0165)], (0, .106), around=24)
    g.turned(GLASS, [(-.0045, .0140), (.0825, .0140)], (0, .106), around=24)
    g.turned(STEEL, [(.0165, .008), (.024, .008)], (.106, .038), 'x', 14)
    g.turned(PAINT, [(.024, .0065), (.0255, .0065)], (.106, .038), 'x', 14)
    # Front sight, folded.
    g.box(STEEL, (.360, .390), (.076, .083), .008, .002)
    return g


def cannon():
    g = Gun('Cannon')
    g.slab(STEEL, [(-.170, -.020), (.230, -.020), (.240, -.008), (.240, .078), (.220, .094), (-.150, .094), (-.170, .078)], .040, .006)
    g.slab(STEEL, [(-.130, .092), (.200, .092), (.188, .106), (-.112, .106)], .030, .004)
    for i in range(6):
        g.box(GRIP, (-.090 + .044 * i, -.066 + .044 * i), (.103, .1075), .024, .001)
    g.box(PAINT, (-.150, .060), (.030, .036), .0407, .0006)
    g.box(GRIP, (.080, .190), (.020, .070), .0415, .002)
    # Drum of rounds on the left, and its feed.
    g.turned(STEEL, [(-.128, .058), (-.124, .064), (-.056, .064), (-.052, .058)], (.012, .110), 'x', 32)
    g.turned(PAINT, [(-.1295, .040), (-.1275, .040)], (.012, .110), 'x', 28)
    g.turned(STEEL, [(-.133, .014), (-.128, .014)], (.012, .110), 'x', 18)
    g.box(STEEL, (.070, .150), (.030, .072), .010, .002, -.046)
    # Cooling jacket, barrel, brake.
    jacket = [(.236, .036), (.250, .036)]
    for i in range(12):
        z = .256 + .021 * i
        jacket += [(z, .026), (z + .004, .034), (z + .012, .034), (z + .016, .026)]
    g.turned(STEEL, jacket + [(.512, .026)], (0, .036), around=26)
    g.turned(STEEL, [(.505, .021), (.512, .024), (.530, .024), (.536, .018), (.700, .0165)], (0, .036), around=24)
    g.turned(STEEL, [(.690, .020), (.698, .032), (.724, .032), (.724, .020), (.738, .020), (.738, .032), (.752, .032), (.752, .020), (.766, .020), (.766, .032), (.792, .032),
                     (.800, .027), (.800, .013), (.770, .013), (.770, 0)], (0, .036), around=26)
    # Carrying handle, grips, stock.
    g.slab(STEEL, [(.040, .104), (.056, .104), (.066, .150), (.168, .150), (.178, .104), (.194, .104), (.182, .162), (.052, .162)], .007, .002)
    g.box(GRIP, (.072, .162), (.146, .166), .0115, .004)
    trigger(g, -.040, -.020)
    grip(g, -.018, -.040)
    g.slab(GRIP, [(.190, -.018), (.226, -.018), (.222, -.096), (.196, -.096)], .0150, .005)
    g.slab(GRIP, [(-.330, -.060), (-.300, -.066), (-.250, -.010), (-.168, .000), (-.168, .080), (-.310, .080), (-.330, .072)], .024, .006)
    g.slab(GRIP, [(-.346, -.064), (-.329, -.064), (-.329, .076), (-.346, .070)], .027, .004)
    return g


def launcher():
    g = Gun('Launcher')
    # Cylinder of six, fluted.
    g.turned(STEEL, [(.006, .060), (.012, .068), (.124, .068), (.130, .060)], (0, .052), around=36)
    for i in range(6):
        a = math.pi / 6 + i * math.pi / 3
        x, y = .043 * math.cos(a), .052 + .043 * math.sin(a)
        g.turned(PAINT, [(.0045, .0175), (.0075, .0175)], (x, y), around=20)
        g.turned(STEEL, [(.0035, .0050), (.0050, .0050)], (x, y), around=12)
        b = i * math.pi / 3
        g.turned(GRIP, [(.030, .0110), (.106, .0110)], (.0600 * math.cos(b), .052 + .0600 * math.sin(b)), around=12)
    # Frame round it.
    g.slab(STEEL, [(-.110, -.018), (.150, -.018), (.150, -.030), (.166, -.030), (.166, .000), (-.004, .000), (-.004, .070), (-.110, .070)], .020, .004)
    g.box(STEEL, (-.020, .000), (-.010, .112), .026, .003)
    g.box(STEEL, (.134, .160), (-.020, .124), .026, .003)
    g.box(STEEL, (-.110, .160), (.116, .130), .013, .003)
    rail(g, -.100, .150, .130)
    # Barrel.
    g.turned(STEEL, [(.158, .036), (.164, .040), (.182, .040), (.188, .0335), (.400, .0335), (.406, .038), (.436, .038), (.442, .035), (.442, .0245), (.330, .0245), (.330, 0)], (0, .092), around=32)
    g.turned(PAINT, [(.388, .0342), (.398, .0342)], (0, .092), around=32)
    for i in range(7):
        g.turned(GRIP, [(.200 + .022 * i, .0335), (.203 + .022 * i, .0385), (.213 + .022 * i, .0385), (.216 + .022 * i, .0335)], (0, .092), around=28)
    # Sight, grips, stock.
    g.slab(STEEL, [(.100, .138), (.128, .138), (.122, .172), (.112, .172)], .0025, .0008)
    g.slab(STEEL, [(-.080, .138), (-.056, .138), (-.062, .168), (-.074, .168)], .0100, .0015)
    trigger(g, -.036, -.016)
    grip(g, -.016, -.036)
    g.slab(GRIP, [(.150, -.026), (.182, -.026), (.176, -.104), (.146, -.104)], .0140, .005)
    g.turned(STEEL, [(-.250, .0130), (-.108, .0130)], (0, .034), around=20)
    g.slab(GRIP, [(-.320, -.060), (-.306, -.066), (-.270, -.030), (-.200, .012), (-.200, .054), (-.320, .058)], .019, .005)
    g.slab(GRIP, [(-.333, -.064), (-.319, -.064), (-.319, .060), (-.333, .056)], .021, .003)
    return g


for made in (rifle(), cannon(), launcher()):
    made.write(os.path.join(HERE, 'unity', 'Samples~', 'Showcase', 'Art', 'Models', made.name + '.obj'), 0)
    made.write(os.path.join(HERE, 'godot', 'showcase', 'tools', 'models', made.name.lower() + '.obj'), 2)

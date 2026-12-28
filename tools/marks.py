#!/usr/bin/env python3
"""Makes the sheet of bullet marks that Rupture ships: 4 by 4 cells, a row for each look, three of each.

    python3 tools/marks.py [folder]      (some seconds; needs nothing but Python)

Row 0, at the bottom: chipped (concrete). 1: crumbled (brick). 2: splintered (timber, the grain runs across the cell).
3: pierced (steel). The last cell of each row together: the star in glass, the first of them in row 0.
_Color: what the surface is multiplied by, halved (128 leaves it as it is), and in alpha how much there is of the mark.
In the glass cells the colour is that of the crack itself and alpha is how much it covers. _Normal: an ordinary normal map.
"""
import math, os, struct, sys, zlib
from multiprocessing import Pool

CELL, COLS = 256, 4
SIZE = CELL * COLS
CHIPPED, CRUMBLED, SPLINTERED, PIERCED, STARRED = range(5)


def rnd(x, y, s):
    n = (x * 374761393 + y * 668265263 + s * 1274126177) & 0xFFFFFFFF
    n = ((n ^ (n >> 13)) * 1103515245) & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215.0


def smooth(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    return a + (b - a) * t


def noise(x, y, s):
    i, j = math.floor(x), math.floor(y)
    f, g = x - i, y - j
    f, g = f * f * (3 - 2 * f), g * g * (3 - 2 * g)
    return mix(mix(rnd(i, j, s), rnd(i + 1, j, s), f), mix(rnd(i, j + 1, s), rnd(i + 1, j + 1, s), f), g)


def rough(x, y, s, octaves=4):
    v, a, all_ = 0.0, 1.0, 0.0
    for o in range(octaves):
        v += a * noise(x, y, s + o * 17)
        all_ += a
        a *= 0.5
        x, y = x * 2.03 + 3.7, y * 2.03 + 1.9
    return v / all_


def facets(x, y, s):
    """Flat splinters of stone: the plane of the nearest of scattered points."""
    i, j = math.floor(x), math.floor(y)
    best, second, plane, own = 9.0, 9.0, 0.0, 0.0
    for a in range(i - 1, i + 2):
        for b in range(j - 1, j + 2):
            px, py = a + rnd(a, b, s), b + rnd(a, b, s + 5)
            d = (px - x) ** 2 + (py - y) ** 2
            if d < best:
                second, best = best, d
                tilt = rnd(a, b, s + 9) * 6.2832
                own = rnd(a, b, s + 3)
                plane = own + 0.55 * ((x - px) * math.cos(tilt) + (y - py) * math.sin(tilt))
            elif d < second:
                second = d
    return plane, math.sqrt(second) - math.sqrt(best), own


def outline(angle, s, amount, waves):
    """How far out an uneven rim lies in a direction, as a share: 1 on average."""
    x, y = math.cos(angle) * waves, math.sin(angle) * waves
    return 1 + amount * (2 * rough(x + 10, y + 10, s, 3) - 1)


def chipped(u, v, s):
    r, a = math.hypot(u, v), math.atan2(v, u)
    rim = 0.60 * outline(a, s, 0.55, 1.6) * outline(a, s + 40, 0.16, 6)
    bore = 0.115 * outline(a, s + 7, 0.3, 2)
    plane, seam, own = facets(u * 5.2, v * 5.2, s)
    grain = rough(u * 30, v * 30, s + 3, 3)
    inside = 1 - smooth(rim - 0.035, rim + 0.012, r)
    t = min(1.0, r / max(rim, 1e-3))
    bowl = 0.052 + 0.085 * (1 - t) ** 1.4
    height = -inside * (bowl + 0.05 * (plane - 0.5) * (0.35 + 0.65 * t) + 0.012 * (grain - 0.5))
    hole = 1 - smooth(bore * 0.75, bore * 1.35, r)
    height -= hole * 0.16
    # Fresh stone is paler, with its aggregate in it; what lies deep gets little light.
    fresh = 1.16 + 0.22 * (own - 0.5) + 0.34 * (grain - 0.5)
    fresh *= 1 - 0.30 * smooth(0.45, 0.0, t)
    edge = smooth(rim - 0.13, rim - 0.01, r) * inside
    fresh *= 1 - 0.36 * edge * (0.5 + 0.5 * math.sin(a - 0.9))
    k = mix(1.0, fresh, inside)
    # Dust round it, and hairlines that run on from the rim.
    halo = (1 - inside) * smooth(0.98, rim, r)
    k *= 1 + halo * (0.10 * rough(u * 7, v * 7, s + 21) - 0.02)
    line = 0.0
    for n in range(5):
        way = (n + rnd(n, 1, s) * 0.8) * 6.2832 / 5
        off = r * math.sin(a - way) + 0.05 * (noise(r * 9, n * 7.3, s + 60) - 0.5)
        if math.cos(a - way) <= 0:
            continue
        reach = rim + 0.10 + 0.24 * rnd(n, 2, s)
        line = max(line, (1 - smooth(0.004, 0.013, abs(off))) * smooth(rim - 0.05, rim, r) * (1 - smooth(reach - 0.12, reach, r)))
    k *= 1 - 0.55 * line
    height -= 0.012 * line
    k = mix(k, 0.13 + 0.10 * grain, hole)
    warm = 1 + 0.02 * inside
    return (k * warm, k, k * (2 - warm)), max(inside, line, halo * 0.4), height


def crumbled(u, v, s):
    r, a = math.hypot(u, v), math.atan2(v, u)
    rim = 0.55 * outline(a, s, 0.34, 1.4) * outline(a, s + 40, 0.20, 9)
    bore = 0.17 * outline(a, s + 7, 0.35, 2)
    lumps = rough(u * 11, v * 11, s, 4)
    grain = rough(u * 42, v * 42, s + 3, 2)
    inside = 1 - smooth(rim - 0.07, rim + 0.02, r)
    t = min(1.0, r / max(rim, 1e-3))
    height = -inside * (0.05 + 0.13 * (1 - t * t) + 0.09 * (lumps - 0.5) + 0.03 * (grain - 0.5))
    hole = 1 - smooth(bore * 0.6, bore * 1.4, r)
    height -= hole * 0.14
    fresh = 1.20 + 0.75 * (lumps - 0.5) + 0.45 * (grain - 0.5)
    fresh *= 1 - 0.38 * smooth(0.6, 0.0, t)
    k = mix(1.0, fresh, inside)
    halo = (1 - inside) * smooth(0.96, rim, r)
    dust = halo * smooth(0.35, 0.75, rough(u * 6, v * 6, s + 21) + 0.25 * halo)
    k *= 1 + 0.30 * dust
    k = mix(k, 0.14 + 0.10 * grain, hole)
    red = 0.05 * inside * (1 - hole)
    return (k * (1 + red), k * (1 - 0.3 * red), k * (1 - red)), max(inside, halo * 0.6), height


def splintered(u, v, s):
    # (The grain runs along u.)
    fibre = rough(u * 2.2, v * 34, s, 3)
    fine = rough(u * 5, v * 95, s + 4, 2)
    row = math.floor(v * 26 + 0.8 * noise(u * 1.5, v * 3, s + 6))
    reach = (0.38 + 0.62 * rnd(row, 3, s)) * (1 - smooth(0.06, 0.40, abs(v)))
    side = 0.5 + 0.5 * rnd(row, 9 if u > 0 else 10, s)
    torn = (1 - smooth(reach * side - 0.12, reach * side + 0.02, abs(u))) * (1 - smooth(0.24, 0.42, abs(v)))
    r = math.hypot(u * 0.75, v)
    a = math.atan2(v, u)
    bore = 0.115 * outline(a, s + 7, 0.35, 3)
    hole = 1 - smooth(bore * 0.75, bore * 1.3, r)
    lift = torn * smooth(0.12, 0.5, abs(u)) * (0.5 + 0.5 * rnd(row, 12, s))
    height = torn * (0.07 * (fibre - 0.62) - 0.035) + 0.05 * lift * fine - hole * 0.17
    height -= 0.06 * (1 - smooth(0.1, 0.34, r)) * torn
    fresh = 1.42 + 0.75 * (fibre - 0.5) + 0.35 * (fine - 0.5)
    fresh *= 1 - 0.42 * (1 - smooth(0.0, 0.05, abs(v * 26 - row - 0.5) - 0.40) if abs(v * 26 - row - 0.5) > 0.40 else 0.0)
    fresh *= 1 - 0.40 * (1 - smooth(0.08, 0.32, r))
    k = mix(1.0, fresh, torn)
    k *= 1 - 0.30 * (1 - torn) * (1 - smooth(0.10, 0.34, r))
    k = mix(k, 0.09 + 0.08 * fine, hole)
    pale = 0.10 * torn * (1 - hole)
    return (k * (1 + pale * 0.5), k, k * (1 - pale)), max(torn, hole), height


def pierced(u, v, s):
    r, a = math.hypot(u, v), math.atan2(v, u)
    hole_r = 0.375 * outline(a, s, 0.055, 2)
    lip = 0.50 * outline(a, s + 11, 0.10, 2.5)
    flake = 0.60 * outline(a, s + 23, 0.34, 3.4) * outline(a, s + 31, 0.10, 11)
    grain = rough(u * 26, v * 26, s + 3, 3)
    drawn = rough(a * 7, r * 5, s + 8, 3)
    hole = 1 - smooth(hole_r - 0.022, hole_r + 0.012, r)
    bare = 1 - smooth(flake - 0.02, flake + 0.012, r)
    # The metal is pushed in towards the hole and stands up in a ring round it.
    ring = math.exp(-((r - lip) / 0.055) ** 2)
    height = 0.045 * ring - 0.10 * (1 - smooth(hole_r - 0.02, lip, r)) - 0.012 * bare
    k = mix(1.0, 1.42 + 0.55 * (drawn - 0.5) + 0.20 * (grain - 0.5), bare)
    k *= 1 - 0.38 * bare * (1 - smooth(hole_r, hole_r + 0.055, r))
    # Smoke and heat round it.
    soot = (1 - smooth(flake - 0.05, 0.97, r)) * (1 - bare)
    k *= 1 - soot * (0.26 + 0.30 * (rough(u * 6, v * 6, s + 41) - 0.4))
    k = mix(k, 0.035, hole)
    cool = 0.03 * bare * (1 - hole)
    return (k * (1 - cool), k, k * (1 + cool)), max(bare, soot * 0.8), height


STARS = {}


def star(s):
    """The cracks of one star: lines from the hole outward, some forked, and the rings that join them."""
    if s in STARS:
        return STARS[s]
    rays, lines = 11 + int(rnd(1, 1, s) * 4), []
    ways, points = [], []
    for n in range(rays):
        ways.append((n + 0.75 * (rnd(n, 2, s) - 0.5)) * 6.2832 / rays)
        far, at, way = 0.52 + 0.44 * rnd(n, 4, s), 0.05, ways[-1]
        x, y, path = math.cos(way) * at, math.sin(way) * at, []
        while at < far:
            path.append((x, y))
            way += 0.30 * (rnd(n, 10 + len(path), s) - 0.5)
            x, y, at = x + 0.09 * math.cos(way), y + 0.09 * math.sin(way), at + 0.09
        path.append((x, y))
        points.append(path)
        for k in range(len(path) - 1):
            lines.append((path[k], path[k + 1], mix(0.0105, 0.0035, k / len(path)), mix(1.0, 0.55, k / len(path))))
        if rnd(n, 5, s) > 0.45 and len(path) > 5:
            k = 3 + int(rnd(n, 6, s) * 2)
            way += 0.5 if rnd(n, 7, s) > 0.5 else -0.5
            here = path[k]
            for m in range(3 + int(3 * rnd(n, 8, s))):
                there = (here[0] + 0.08 * math.cos(way), here[1] + 0.08 * math.sin(way))
                lines.append((here, there, 0.0045, 0.6))
                here, way = there, way + 0.3 * (rnd(n, 40 + m, s) - 0.5)
    for ring, chance in ((2, 0.92), (4, 0.62), (6, 0.34)):
        for n in range(rays):
            one, other = points[n], points[(n + 1) % rays]
            k, q = ring + int(1.6 * rnd(n, ring, s + 3)), ring + int(1.6 * rnd(n + 1, ring, s + 3))
            if k < len(one) and q < len(other) and rnd(n, ring + 50, s) < chance:
                lines.append((one[k], other[q], 0.006 if ring == 2 else 0.004, 0.8 if ring == 2 else 0.55))
    STARS[s] = lines
    return lines


def starred(u, v, s):
    r, a = math.hypot(u, v), math.atan2(v, u)
    much, height = 0.0, 0.0
    for (ax, ay), (bx, by), wide, bright in star(s):
        dx, dy = bx - ax, by - ay
        if not (min(ax, bx) - 0.05 < u < max(ax, bx) + 0.05 and min(ay, by) - 0.05 < v < max(ay, by) + 0.05):
            continue
        t = min(1.0, max(0.0, ((u - ax) * dx + (v - ay) * dy) / (dx * dx + dy * dy)))
        side = (u - ax - t * dx) * dy - (v - ay - t * dy) * dx
        d = math.hypot(u - ax - t * dx, v - ay - t * dy)
        much = max(much, bright * (1 - smooth(wide * 0.5, wide * 0.5 + 0.007, d)))
        # (A crack stands at a slant in the glass and catches light on one side of it.)
        if side > 0:
            much = max(much, 0.26 * bright * (1 - smooth(0.0, 0.034, d)) * (0.4 + 0.6 * noise(u * 14, v * 14, s)))
        height -= 0.012 * bright * (1 - smooth(0.0, wide + 0.012, d))
    crushed = 0.155 * outline(a, s + 7, 0.45, 3)
    powder = (1 - smooth(crushed * 0.7, crushed * 1.25, r)) * (0.62 + 0.38 * rough(u * 40, v * 40, s + 3, 3))
    much = max(much, powder)
    hole = 1 - smooth(0.050, 0.066, r * outline(a, s + 9, 0.2, 2))
    shade = mix(0.86 + 0.14 * noise(u * 30, v * 30, s + 12), 0.05, hole)
    much = max(much, 0.92 * hole)
    return (shade * 0.97, shade, shade), much, height


LOOKS = {CHIPPED: chipped, CRUMBLED: crumbled, SPLINTERED: splintered, PIERCED: pierced, STARRED: starred}


def cell(job):
    column, row = job
    look = STARRED if column == COLS - 1 else row
    s = 101 + row * 37 + column * 911
    at = LOOKS[look]
    n = CELL
    colours, heights = [], [[0.0] * (n + 2) for _ in range(n + 2)]
    for j in range(-1, n + 1):
        line = []
        for i in range(-1, n + 1):
            u, v = (i + 0.5) / n * 2 - 1, (j + 0.5) / n * 2 - 1
            (r, g, b), much, h = at(u, v, s)
            # (Nothing of a mark reaches the edge of its cell, where the next one shines through in the distance.)
            fade = 1 - smooth(0.87, 0.95, max(abs(u), abs(v), math.hypot(u, v) * 0.97))
            heights[j + 1][i + 1] = h * fade
            if 0 <= i < n and 0 <= j < n:
                if look == STARRED:
                    line.append(tuple(mix(0.5, c, fade) for c in (r, g, b)) + (much * fade,))
                else:
                    line.append(tuple(mix(1.0, c, fade) * 0.5 for c in (r, g, b)) + (much * fade,))
        if 0 <= j < n:
            colours.append(line)
    normals = []
    for j in range(n):
        line = []
        for i in range(n):
            dx = (heights[j + 1][i + 2] - heights[j + 1][i]) * n / 4
            dy = (heights[j + 2][i + 1] - heights[j][i + 1]) * n / 4
            length = math.sqrt(dx * dx + dy * dy + 1)
            line.append((0.5 - 0.5 * dx / length, 0.5 - 0.5 * dy / length, 0.5 + 0.5 / length))
        normals.append(line)
    return column, row, colours, normals


def png(path, pixels, channels):
    def byte(x):
        return min(255, max(0, int(x * 255 + 0.5)))
    rows = b"".join(b"\0" + bytes(byte(c) for p in line for c in p) for line in reversed(pixels))
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    head = struct.pack(">IIBBBBB", len(pixels[0]), len(pixels), 8, 6 if channels == 4 else 2, 0, 0, 0)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", head) + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    folder = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, "..", "unity", "Runtime", "Resources")
    colour = [[None] * SIZE for _ in range(SIZE)]
    normal = [[None] * SIZE for _ in range(SIZE)]
    with Pool() as pool:
        for column, row, colours, normals in pool.imap_unordered(cell, [(c, r) for r in range(COLS) for c in range(COLS)]):
            for j in range(CELL):
                colour[row * CELL + j][column * CELL:(column + 1) * CELL] = colours[j]
                normal[row * CELL + j][column * CELL:(column + 1) * CELL] = normals[j]
    png(os.path.join(folder, "RuptureMarks_Color.png"), colour, 4)
    png(os.path.join(folder, "RuptureMarks_Normal.png"), normal, 3)


if __name__ == "__main__":
    main()

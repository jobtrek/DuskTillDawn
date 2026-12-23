# The Scenery around the building: dry valley, road, distant trees and houses, golden hills.
# Run inside Blender to look at it, or export it for Godot from the repo root:
#   blender -b --factory-startup --python game-assets/scenery/build_valley.py -- --export dusk-till-dawn/levels/scenery/Valley.glb
# Origin = centre of the building at ground level, +x = sunrise (the open side).
# Not an Element: big blocks instead of the voxel Grids (see context/game/overview.md).
import math
import os
import sys
import bpy
import numpy as np

SCENE = 'Valley'
CELL = 4           # land and hill block width in metres
STEP = 2           # hill block height in metres
FLAT_RADIUS = 125  # the Unfinished sites and the road need level ground up to here
HILL_END = 336     # nothing behind the ridge can be seen from the yard
FAR_END = 520      # the open side runs further, so the road can disappear
GATE_X = 26
HIGHWAY_X = 310    # crosses the open side, so passing headlights come and go behind the hills
HIGHWAY_HALF = 250
YARD_SOUTH, YARD_NORTH = -18, 31   # the truck and fuel depot stands in the north half
rng = np.random.default_rng(7)

# sRGB hex
COLORS = {
    'land': '#b08a5c', 'land_light': '#c19c6c', 'land_dark': '#987349', 'land_grey': '#a38a6b',
    'gold': '#b98a4a', 'gold_light': '#cb9f5c', 'gold_dark': '#9a6f3b', 'rock': '#7d6249',
    'brush': '#5f6138', 'brush_dark': '#494f30', 'haze': '#a08a86', 'haze_dark': '#8b7a7e',
    'asphalt': '#45434a', 'asphalt_edge': '#6d645c', 'road_line': '#d6c48e', 'gravel': '#8b8076',
    'dirt_lot': '#8a6240', 'dirt_track': '#75512f', 'trunk': '#4b3626',
    'leaf': '#3d4a2c', 'leaf_light': '#536036', 'leaf_dark': '#2c3822',
    'wall': '#cdbfa6', 'wall_warm': '#b99a7c', 'roof': '#7a4838', 'roof_dark': '#54423c',
    'steel': '#6f747b', 'steel_dark': '#3c4046', 'mast_red': '#a5402f', 'mast_white': '#d8d2c6',
    'preview': '#8d93a3',
}
GLOW = {'window_glow': ('#ffc074', 2.0), 'red_glow': ('#ff2a18', 6.0), 'lamp_glow': ('#ffb060', 4.0)}
KEYS = list(COLORS)


def linear(hexa):
    c = [int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return [v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c]


def noise(x, y, size, seed):
    """Smooth value noise in 0..1; `size` is the blob size in metres."""
    table = np.random.default_rng(seed).random((64, 64))
    u, v = np.asarray(x) / size + 32, np.asarray(y) / size + 32
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
    t = lambda a, b: table[a % 64, b % 64]
    return (t(i, j) * (1 - fu) + t(i + 1, j) * fu) * (1 - fv) + (t(i, j + 1) * (1 - fu) + t(i + 1, j + 1) * fu) * fv


def smooth(a, b, v):
    t = np.clip((np.asarray(v, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Mesh:
    """Collects axis-aligned quads, then makes one object with one palette material."""

    def __init__(self):
        self.verts, self.cols = [], []

    def quad(self, pts, key):
        self.verts.append(pts)
        self.cols.append(key)

    def box(self, x, y, z, w, d, h, key, bottom=False):
        """Centred on x/y, standing on z."""
        a, b, c, e, f, g = x - w / 2, x + w / 2, y - d / 2, y + d / 2, z, z + h
        self.quad([(a, c, g), (b, c, g), (b, e, g), (a, e, g)], key)
        self.quad([(a, c, f), (b, c, f), (b, c, g), (a, c, g)], key)
        self.quad([(b, e, f), (a, e, f), (a, e, g), (b, e, g)], key)
        self.quad([(a, e, f), (a, c, f), (a, c, g), (a, e, g)], key)
        self.quad([(b, c, f), (b, e, f), (b, e, g), (b, c, g)], key)
        if bottom:
            self.quad([(a, e, f), (b, e, f), (b, c, f), (a, c, f)], key)

    def wire(self, p, q, r, key):
        """Sloped cable: two crossed ribbons, each seen from both sides."""
        for dy, dz in ((r, 0), (0, r)):
            ribbon = [(p[0], p[1] - dy, p[2] - dz), (q[0], q[1] - dy, q[2] - dz), (q[0], q[1] + dy, q[2] + dz), (p[0], p[1] + dy, p[2] + dz)]
            self.quad(ribbon, key)
            self.quad(ribbon[::-1], key)

    def build(self, name, coll):
        old = bpy.data.objects.get(name)
        if old:
            data = old.data
            bpy.data.objects.remove(old)
            if data.users == 0:
                bpy.data.meshes.remove(data)
        glow = [k for k in GLOW if k in self.cols]
        n = len(self.verts)
        me = bpy.data.meshes.new(name)
        me.vertices.add(n * 4)
        me.vertices.foreach_set('co', np.array(self.verts, np.float32).ravel())
        me.loops.add(n * 4)
        me.loops.foreach_set('vertex_index', np.arange(n * 4, dtype=np.int32))
        me.polygons.add(n)
        me.polygons.foreach_set('loop_start', np.arange(0, n * 4, 4, dtype=np.int32))
        uv = me.uv_layers.new(name='palette')
        u = np.array([(KEYS.index(k) + 0.5) / len(KEYS) if k in COLORS else 0.5 for k in self.cols], np.float32)
        uv.data.foreach_set('uv', np.stack([np.repeat(u, 4), np.full(n * 4, 0.5, np.float32)], 1).ravel())
        me.materials.append(palette_material())
        for k in glow:
            me.materials.append(glow_material(k))
        me.polygons.foreach_set('material_index', np.array([glow.index(k) + 1 if k in glow else 0 for k in self.cols], np.int32))
        me.update(calc_edges=True)
        me.validate()
        ob = bpy.data.objects.new(name, me)
        coll.objects.link(ob)
        return ob


def palette_material():
    mat = bpy.data.materials.get('Valley_palette')
    if mat:
        return mat
    img = bpy.data.images.new('Valley_palette', len(KEYS), 1)
    img.pixels = [c for k in KEYS for c in ([int(COLORS[k][i:i + 2], 16) / 255 for i in (1, 3, 5)] + [1.0])]
    img.pack()
    mat = bpy.data.materials.new('Valley_palette')
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = 1.0
    tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image, tex.interpolation = img, 'Closest'
    mat.node_tree.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    return mat


def glow_material(key):
    name = 'Valley_' + key
    mat = bpy.data.materials.get(name)
    if mat:
        return mat
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes['Principled BSDF']
    color = (*linear(GLOW[key][0]), 1)
    bsdf.inputs['Base Color'].default_value = color
    bsdf.inputs['Emission Color'].default_value = color
    bsdf.inputs['Emission Strength'].default_value = GLOW[key][1]
    return mat


# ---------------------------------------------------------------- shape of the valley

def road_y(x):
    """The road leaves the gate eastwards in two lazy bends."""
    return -8 + 14 * math.sin(max(0, x - GATE_X) / 85)


def hill(x, y):
    """Raw hill height in metres; 0 on the valley floor."""
    r = np.hypot(x, y)
    angle = np.abs(np.degrees(np.arctan2(y, x)))
    closed = smooth(17, 52, angle + (noise(x, y, 70, 1) - 0.5) * 12)
    foot = FLAT_RADIUS + 12 + 26 * noise(x, y, 60, 2)
    rise = smooth(0, 120, r - foot)
    ridge = 34 + 44 * noise(x, y, 105, 3)
    gullies = np.abs(noise(x, y, 34, 4) - 0.5) * 26 + noise(x, y, 14, 5) * 5
    near = rise * closed * (ridge - 10 + gullies)
    far = smooth(425, 500, r) * (1 - closed) * (8 + 26 * noise(x, y, 55, 6))
    return np.where(r < FLAT_RADIUS, 0, near + far)


def land(coll):
    n = FAR_END // CELL
    axis = np.arange(-n, n) * CELL + CELL / 2
    X, Y = np.meshgrid(axis, axis, indexing='ij')
    R = np.hypot(X, Y)
    angle = np.abs(np.degrees(np.arctan2(Y, X)))
    keep = (R < HILL_END) | ((angle < 60) & (R < FAR_END))
    H = np.round(hill(X, Y) / STEP).astype(int) * STEP
    near_road = np.abs(Y - np.vectorize(road_y)(X)) < 14
    H[(X > 0) & near_road & (R < 436)] = 0
    H[(np.abs(X - HIGHWAY_X) < 10) & (np.abs(Y) < HIGHWAY_HALF + 20)] = 0

    a, b, c = noise(X, Y, 26, 11), noise(X, Y, 48, 12), noise(X, Y, 11, 13)
    key = np.full(X.shape, 'land', object)
    key[a > 0.62] = 'land_light'
    key[a < 0.34] = 'land_dark'
    key[(b > 0.7) & (c > 0.5)] = 'land_grey'
    up = H > 0
    key[up] = 'gold'
    key[up & (a > 0.58)] = 'gold_light'
    key[up & (a < 0.36)] = 'gold_dark'
    gully = np.abs(noise(X, Y, 34, 4) - 0.5) < 0.11
    key[up & gully & (c > 0.35) & (H < 44)] = 'brush'
    key[up & gully & (c > 0.62) & (H < 44)] = 'brush_dark'
    key[up & (c > 0.86)] = 'rock'
    key[up & (R > 390)] = 'haze'
    key[up & (R > 390) & (a < 0.45)] = 'haze_dark'

    m = Mesh()
    h = CELL / 2
    size = len(axis)
    for j in range(size):                       # tops: merge runs along x
        i = 0
        while i < size:
            if not keep[i, j]:
                i += 1
                continue
            k = i
            while k + 1 < size and keep[k + 1, j] and H[k + 1, j] == H[i, j] and key[k + 1, j] == key[i, j]:
                k += 1
            x0, x1, y, z = axis[i] - h, axis[k] + h, axis[j], H[i, j]
            m.quad([(x0, y - h, z), (x1, y - h, z), (x1, y + h, z), (x0, y + h, z)], key[i, j])
            i = k + 1
    for i in range(size):
        for j in range(size):
            z1 = H[i, j]
            if not keep[i, j] or z1 == 0:
                continue
            x, y = axis[i], axis[j]
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                inside = 0 <= i + dx < size and 0 <= j + dy < size and keep[i + dx, j + dy]
                z0 = H[i + dx, j + dy] if inside else 0
                if z0 >= z1:
                    continue
                if dx:
                    e = x + dx * h
                    p = [(e, y + dx * -h, z0), (e, y + dx * h, z0), (e, y + dx * h, z1), (e, y + dx * -h, z1)]
                else:
                    e = y + dy * h
                    p = [(x + dy * h, e, z0), (x - dy * h, e, z0), (x - dy * h, e, z1), (x + dy * h, e, z1)]
                m.quad(p, key[i, j])
    m.build('Valley_Land', coll)
    return lambda px, py: int(H[int((px + FAR_END) // CELL), int((py + FAR_END) // CELL)])


# ---------------------------------------------------------------- what stands in it

SITES = {'A': (52, 32, 40, 30), 'B': (-46, 24, 34, 26), 'C': (4, -50, 36, 26)}   # centre x/y, width, depth


def in_the_way(x, y, margin=0):
    if abs(x) < 30 + margin and YARD_SOUTH - 6 - margin < y < YARD_NORTH + 4 + margin:
        return True
    if x > 0 and abs(y - road_y(x)) < 8 + margin:
        return True
    return any(abs(x - cx) < w / 2 + 3 + margin and abs(y - cy) < d / 2 + 3 + margin for cx, cy, w, d in SITES.values())


def ground(coll):
    m = Mesh()
    m.box(0, (YARD_SOUTH + YARD_NORTH) / 2, 0, 2 * GATE_X, YARD_NORTH - YARD_SOUTH, 0.10, 'gravel')
    for cx, cy, w, d in SITES.values():
        m.box(cx, cy, 0, w, d, 0.10, 'dirt_lot')
        for k in range(5):
            m.box(cx - w / 2 + 5 + k * w / 5.5, cy + rng.uniform(-d / 3, d / 3), 0, 5, 3, 0.14, 'dirt_track')
    m.box(30, 8, 0, 4, 22, 0.12, 'dirt_track')            # tracks from the road to each site
    m.box(-34, 4, 0, 18, 4, 0.12, 'dirt_track')
    m.box(-42, 8, 0, 4, 8, 0.12, 'dirt_track')
    m.box(14, -28, 0, 4, 22, 0.12, 'dirt_track')
    x = GATE_X - 6
    while x < 434:
        y = round(road_y(x) * 2) / 2
        m.box(x + 1, y, 0, 2, 9, 0.16, 'asphalt_edge')
        m.box(x + 1, y, 0, 2, 7.5, 0.20, 'asphalt')
        if int((x - GATE_X) // 2) % 4 < 2:
            m.box(x + 1, y, 0, 2, 0.25, 0.23, 'road_line')
        x += 2
    m.box(HIGHWAY_X, 0, 0, 10, 2 * HIGHWAY_HALF, 0.22, 'asphalt_edge')
    m.box(HIGHWAY_X, 0, 0, 8, 2 * HIGHWAY_HALF, 0.26, 'asphalt')
    m.build('Valley_Ground', coll)


def scrub(coll):
    m = Mesh()
    placed = 0
    while placed < 420:
        a, r = rng.uniform(0, 2 * math.pi), rng.uniform(30, 135)
        x, y = r * math.cos(a), r * math.sin(a)
        if in_the_way(x, y, 1) or noise(x, y, 24, 21) < 0.42:
            continue
        s = rng.uniform(0.5, 1.2)
        key = rng.choice(['brush', 'gold_dark', 'gold', 'rock', 'brush_dark'], p=[.22, .28, .25, .17, .08])
        m.box(x, y, 0, s, s * rng.uniform(.7, 1.2), s * .6, key)
        m.box(x + s * .35, y - s * .2, 0, s * .6, s * .6, s * .35, key)
        placed += 1
    m.build('Valley_Scrub', coll)


def trees(coll, height):
    """Dark treetops only at the foot of the hills, thinner towards the open side."""
    m = Mesh()
    placed = 0
    while placed < 620:
        a, r = rng.uniform(-math.pi, math.pi), FLAT_RADIUS + 4 + abs(rng.normal(0, 22))
        x, y = r * math.cos(a), r * math.sin(a)
        if abs(math.degrees(a)) < 24 or noise(x, y, 30, 31) < 0.4 or in_the_way(x, y):
            continue
        z, s = height(x, y), rng.uniform(.8, 1.35)
        key = rng.choice(['leaf', 'leaf_light', 'leaf_dark'], p=[.45, .2, .35])
        m.box(x, y, z, .7 * s, .7 * s, 2 * s, 'trunk')
        m.box(x, y, z + 1.6 * s, 5 * s, 5 * s, 2.6 * s, key, True)
        m.box(x + .5 * s, y - .4 * s, z + 4.2 * s, 3.4 * s, 3.2 * s, 1.8 * s, key)
        placed += 1
    m.build('Valley_Trees', coll)


def houses(coll, height):
    """The lit windows are their own object so Godot can switch them off by day."""
    m, windows = Mesh(), Mesh()
    for degrees in (38, 43, 47, 96, 101, 107, 152, 158, 204, 209, 262, 267, 273, 318, 323):
        a, r = math.radians(degrees), FLAT_RADIUS + rng.uniform(-6, 8)
        x, y = r * math.cos(a), r * math.sin(a)
        z, w, d = height(x, y), rng.uniform(8, 11), rng.uniform(7, 9)
        m.box(x, y, z, w, d, 3.2, rng.choice(['wall', 'wall_warm']))
        roof = rng.choice(['roof', 'roof_dark'])
        for k in range(3):
            m.box(x, y, z + 3.2 + k * .8, w + .8, d + .8 - k * 2.6, .8, roof, k == 0)
        if rng.random() < .45:                   # most people are asleep
            if abs(x) > abs(y):
                windows.box(x - math.copysign(w / 2, x), y + 1, z + 1, .2, 1.6, 1.2, 'window_glow')
            else:
                windows.box(x + 1, y - math.copysign(d / 2, y), z + 1, 1.6, .2, 1.2, 'window_glow')
    m.build('Valley_Houses', coll)
    windows.build('Valley_HouseLights', coll)


def masts(coll, height):
    """Radio masts on the ridge. The lights are their own object so Godot can blink them."""
    m, lights = Mesh(), Mesh()
    for degrees, tall in ((72, 26), (81, 18), (138, 22), (228, 28), (290, 20)):
        a = math.radians(degrees)
        r = max(range(210, 300, 4), key=lambda q: height(q * math.cos(a), q * math.sin(a)) - q * .04)
        x, y = r * math.cos(a), r * math.sin(a)
        z = height(x, y)
        for k in range(tall // 2):
            m.box(x, y, z + k * 2, 1.1, 1.1, 2, 'mast_white' if (k // 2) % 2 else 'mast_red')
        m.box(x, y, z + tall * .6, 4, .6, .6, 'steel_dark', True)
        m.box(x, y, z + tall * .8, .6, 3.4, .6, 'steel_dark', True)
        lights.box(x, y, z + tall, 1.6, 1.6, 1.6, 'red_glow', True)
    m.build('Valley_Masts', coll)
    lights.build('Valley_MastLights', coll)


def pylons(coll):
    m = Mesh()
    line = [(x, road_y(x) - 24) for x in range(58, 450, 56)]
    line.insert(0, (24, -17))
    for n, (x, y) in enumerate(line):
        if n == 0:
            m.box(x, y, 0, .5, .5, 9, 'trunk')
            continue
        for sx in (-1, 1):
            for sy in (-1, 1):
                for k in range(4):
                    s = 1.9 - k * .45
                    m.box(x + sx * s, y + sy * s, k * 4, .35, .35, 4, 'steel')
        for k in range(1, 5):
            s = 2 * (1.9 - (k - 1) * .45) + .35
            for side in (-1, 1):
                m.box(x + side * (s - .35) / 2, y, k * 4 - .3, .3, s, .3, 'steel_dark', True)
                m.box(x, y + side * (s - .35) / 2, k * 4 - .3, s, .3, .3, 'steel_dark', True)
        m.box(x, y, 16, 1, 1, 5, 'steel')
        for z in (15.5, 19):
            m.box(x, y, z, .5, 9, .5, 'steel_dark', True)
    for n, ((x0, y0), (x1, y1)) in enumerate(zip(line, line[1:])):
        start = 8.8 if n == 0 else 15.5
        for off in (-4, 4):
            wire = []
            for k in range(13):
                t = k / 12
                side = off * (t if n == 0 else 1)
                wire.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + side, start + (15.5 - start) * t - 8 * t * (1 - t)))
            for p, q in zip(wire, wire[1:]):
                m.wire(p, q, .07, 'steel_dark')
    m.build('Valley_Pylons', coll)


def fence(coll):
    """One fence around the building and the depot, with a closed gate at the road.

    Each gate leaf is its own object so Godot can slide it open for the Truck."""
    m = Mesh()
    gate = road_y(GATE_X)
    middle, depth = (YARD_SOUTH + YARD_NORTH) / 2, YARD_NORTH - YARD_SOUTH
    for x in np.linspace(-GATE_X, GATE_X, 22):
        for y in (YARD_SOUTH, YARD_NORTH):
            m.box(x, y, .1, .1, .1, 2.3, 'steel_dark')
    for y in np.linspace(YARD_SOUTH, YARD_NORTH, 21)[1:-1]:
        m.box(-GATE_X, y, .1, .1, .1, 2.3, 'steel_dark')
        if abs(y - gate) > 4.5:
            m.box(GATE_X, y, .1, .1, .1, 2.3, 'steel_dark')
    for k, z in enumerate((.2, .5, .8, 1.1, 1.4, 1.7, 2.0, 2.3)):
        t = .07 if k in (0, 7) else .025
        for y in (YARD_SOUTH, YARD_NORTH):
            m.box(0, y, z, 2 * GATE_X, t, t, 'steel', True)
        m.box(-GATE_X, middle, z, t, depth, t, 'steel', True)
        for y0, y1 in ((YARD_SOUTH, gate - 4.5), (gate + 4.5, YARD_NORTH)):
            m.box(GATE_X, (y0 + y1) / 2, z, t, y1 - y0, t, 'steel', True)
    for side in (-1, 1):
        m.box(GATE_X, gate + side * 4.5, .1, .25, .25, 2.6, 'mast_red')
        leaf, leaf_x = Mesh(), GATE_X - .2       # an open leaf slides beside the fence, not into it
        for z in (.25, 1.2, 2.15):
            leaf.box(leaf_x, gate + side * 2.2, z, .08, 4.3, .08, 'steel', True)
        for k in range(15):
            leaf.box(leaf_x, gate + side * (.1 + k * .3), .25, .04, .04, 1.95, 'steel')
        leaf.build('Valley_GateSouth' if side < 0 else 'Valley_GateNorth', coll)
    m.build('Valley_Fence', coll)


def preview(coll):
    """Stand-in for the building, to judge the scale. Never exported."""
    m = Mesh()
    m.box(0, 0, .1, 8.6, 6.6, 5.4, 'preview')
    m.build('PREVIEW_Building', coll)


def place_sites(coll):
    """The Unfinished site Elements, if they are in this file. Godot places the real ones the same way."""
    z, frame = .10, .10 + 36 / 64
    A, B, C = (SITES[k][:2] for k in 'ABC')
    spots = [(n, A[0] + x, A[1] + y, q, r) for n, x, y, q, r in [
        ('FoundationSlab', -9, 5, z, 0), ('FoundationSlab', -3, 5, z, 0), ('FoundationSlab', -9, -1, z, 0), ('FoundationSlab', -3, -1, z, 0),
        ('SteelFrameBay', -9, 5, frame, 0), ('SteelFrameBay', -3, 5, frame, 0), ('SteelFrameBay', -9, -1, frame, 0),
        ('Excavator', 8, 3, z, 35), ('DirtPile', 13, -4, z, 20), ('DirtPile', 15, 0, z, 130), ('SiteContainer', 4, -11, z, 0), ('RebarColumn', 3, 10, z, 0)]]
    spots += [(n, B[0] + x, B[1] + y, q, r) for n, x, y, q, r in [
        ('FoundationSlab', -6, 3, z, 0), ('FoundationSlab', 0, 3, z, 0), ('FoundationSlab', 6, 3, z, 0), ('SteelFrameBay', 6, 3, frame, 0),
        ('RebarColumn', -9, -5, z, 0), ('RebarColumn', -4, -5, z, 0), ('RebarColumn', 1, -5, z, 0), ('RebarColumn', 6, -5, z, 0),
        ('DirtPile', 13, -6, z, 75), ('SiteContainer', -12, -10, z, 8)]]
    spots += [(n, C[0] + x, C[1] + y, q, r) for n, x, y, q, r in [
        ('FoundationSlab', -8, -2, z, 0), ('FoundationSlab', -2, -2, z, 0), ('SiteContainer', 9, 6, z, 180), ('SiteContainer', 9, 6, z + 166 / 64, 180),
        ('Excavator', 8, -4, z, 160), ('DirtPile', -13, 6, z, 0), ('DirtPile', -8, 8, z, 100), ('DirtPile', 1, 7, z, 200)]]
    for k, x in enumerate(range(GATE_X + 8, 150, 26)):
        y = road_y(x)
        spots.append(('RoadLamp_On', x, y + 5.2, 0, 0) if k % 2 == 0 else ('RoadLamp_On', x, y - 5.2, 0, 180))
    for n, (name, x, y, q, r) in enumerate(spots):     # x, y, height, turn in degrees
        src = bpy.data.objects.get(name)
        if src is None:
            continue
        ob = bpy.data.objects.new(f'SITE_{n:02d}_{name}', src.data)
        ob.location, ob.rotation_euler = (x, y, q), (0, 0, math.radians(r))
        coll.objects.link(ob)


def build_valley():
    scene = bpy.data.scenes.get(SCENE) or bpy.data.scenes.new(SCENE)
    colls = {}
    for name in ('Valley', 'Valley_Sites', 'Valley_Preview'):
        coll = bpy.data.collections.get(name)
        if coll is None:
            coll = bpy.data.collections.new(name)
            scene.collection.children.link(coll)
        for ob in list(coll.objects):
            bpy.data.objects.remove(ob)
        colls[name] = coll
    height = land(colls['Valley'])
    ground(colls['Valley'])
    scrub(colls['Valley'])
    trees(colls['Valley'], height)
    houses(colls['Valley'], height)
    masts(colls['Valley'], height)
    pylons(colls['Valley'])
    fence(colls['Valley'])
    place_sites(colls['Valley_Sites'])
    preview(colls['Valley_Preview'])
    return scene


scene = build_valley()
result = {o.name: len(o.data.polygons) for o in bpy.data.collections['Valley'].objects}
if '--export' in sys.argv:
    bpy.context.window.scene = scene
    bpy.context.view_layer.update()
    for ob in scene.objects:
        ob.select_set(ob.name in result)
    target = os.path.abspath(sys.argv[sys.argv.index('--export') + 1])
    bpy.ops.export_scene.gltf(filepath=target, export_format='GLB', use_selection=True, export_apply=True, export_yup=True)

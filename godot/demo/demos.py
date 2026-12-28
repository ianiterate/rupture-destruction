#!/usr/bin/env python3
"""Writes the demo scenes, but for the heat (heat.py) and those with a building of their own (house.py, carpark.py, objects.py).
Before it: ../../tools/godot-bake.sh samples, for the buildings that five of them stand up."""
from stage import BRICKS, CUSTOM, HEXAGON, RADIAL, SLABS, SLICE, SLICES, SPLINTERS, TETS, THICKNESS, VORONOI, VOXELS, Stage

SINK, SHRINK, FREEZE = 1, 2, 3      # piece_end
EVEN, NONE = 1, 2                   # falloff


def stage(demo):
    s = Stage(demo)
    s.ground('gravel')
    s.dust()
    return s


def column():
    s = stage('Column')
    s.column('FewLargePieces', (-3, 0, 0), pieces=25, pattern=VORONOI)
    s.column('HoldsTogether', (0, 0, 0), hold_together=True)
    s.column('ManySmallPieces', (3, 0, 0), pieces=400)
    s.finish('column.tscn', 'BreakDemo', 'Column: a mesh that breaks with no bake', (0, 1.9, 0), 11, 28, 10,
             About='Left: 25 large pieces, all loose at once.\\nMiddle: 150 pieces that hold together, so only what is struck comes away.\\nRight: 400 pieces, crowded where the column is thin.')


def glass():
    s = stage('Glass')
    s.pane('WebThatHolds', (-3, 0, 0))
    s.pane('WebThatFalls', (0, 0, 0), hold_together=False)
    s.pane('Shards', (3, 0, 0), hold_together=False, pattern=VORONOI, pieces=60)
    s.finish('glass.tscn', 'BreakDemo', 'Glass: a pane that shatters in a web', (0, 1.3, 0), 9, 20, 8, SlugMass=4, SlugSpeed=60,
             About='Left: a radial web that holds, so a slug leaves a hole.\\nMiddle: the same web, all of it falling.\\nRight: plain shards.')


def collapse():
    s = stage('Collapse')
    s.sample('SampleBuilding', 'sample_building')
    s.finish('collapse.tscn', 'CollapseDemo', 'Collapse: a baked building brought down on command', (0, 4, 0), 26, 38, 12)


def blade():
    s = stage('Blade')
    for i in range(3):
        s.column(f'Column{i + 1}', (3 * i - 3, 0, 0), cut_ahead=False)
    s.node('Blade', 'RuptureSaw', (-8, 1.7, 0), turn=(-40, 0), Size=(2.6, .02, 2.6), plane_axis=1, push_apart=.6)
    s.disc('Disc', 1.3, .02, 'steel', 'Blade')
    s.finish('blade.tscn', 'BladeDemo', 'Blade: cutting along a plane', (0, 1.9, 0), 12, 30, 16)


def bomb():
    s = stage('Bomb')
    for name, at in (('East', (3.2, 0, 0)), ('West', (-3.2, 0, 0)), ('South', (0, 0, 3.2)), ('BehindTheWall', (0, 0, -4.2))):
        s.column(name, at)
    s.solid('Wall', (0, 2, -2.4), (4, 4, .5), 'concrete', collision_layer=3)
    s.node('Bomb', 'RuptureCharge', (0, .6, 0), energy=1.2e6, radius=6, shielded_by=2)
    s.finish('bomb.tscn', 'BombDemo', 'Bomb: a blast with a reach and a shield', (0, 2.2, -.5), 19, 140, 20)


def replay():
    s = stage('Replay')
    s.column('Left', (-2.2, 0, 0))
    s.column('Right', (2.2, 0, 0))
    s.pane('Pane', (0, 0, -2.5), hold_together=False)
    s.node('Bomb', 'RuptureCharge', (0, .8, 0), energy=1e6, radius=5)
    s.node('Replay', 'RuptureReplay')
    s.finish('replay.tscn', 'ReplayDemo', 'Replay: a break recorded, rewound and played again', (0, 2.4, 0), 17, 30, 12)


def carve():
    s = stage('Carve')
    s.block('Wall', (-1.6, 0, 0), (5, 3.5, .5), pieces=140)
    s.column('Column', (3.2, 0, 0))
    s.node('Cylinder', 'RuptureCarver', (-1.6, 1.9, 3))
    s.disc('Shape', .65, 2.4, 'steel', 'Cylinder')
    s.node('Box', 'RuptureCarver', (-1.6, 1.9, 3))
    s.box('Shape', (0, 0, 0), (1.3, 1.2, 1.3), 'steel', parent='Box')
    s.finish('carve.tscn', 'CarveDemo', 'Carve: cutting with a shape', (0, 1.9, 0), 11, 24, 10)


def animated():
    s = stage('Animated')
    for name, x, offset, stays in (('BreaksWhole', -2.5, 0, False), ('StaysOnItsBones', 2.5, .35, True)):
        s.breaks(name, (x, 0, 0), 'concrete', 'stone_inside', pieces=90, hold_together=stays, follow_bones=stays)
        s.sample('Mast', 'mast', name, f'Offset = {offset:g}\n')
    s.finish('animated.tscn', 'BreakDemo', 'Animated: a mesh that breaks while it moves', (0, 2.6, 0), 13, 20, 8,
             About='Both masts are skinned meshes swayed by their bones, cut ahead in their rest pose.\\nLeft: breaks whole, each piece thrown with its bone\\\'s motion.\\nRight: its pieces stay on the bones and go on swaying until struck off.')


def tower():
    s = stage('Tower')
    s.sample('SampleTower', 'sample_tower')
    s.finish('tower.tscn', 'TowerDemo', 'Tower: twelve storeys', (0, 15, 0), 50, 34, 5)


def patterns():
    s = stage('Patterns')
    kinds = (('Voronoi', VORONOI, 'irregular cells'), ('Splinters', SPLINTERS, 'stretched along an axis'), ('Slabs', SLABS, 'flattened across an axis'), ('Radial', RADIAL, 'rings and rays'),
             ('Bricks', BRICKS, 'along mortar joints'), ('Hexagon', HEXAGON, 'a honeycomb'), ('Voxels', VOXELS, 'even cubes'), ('Tets', TETS, 'small chips'),
             ('Thickness', THICKNESS, 'small where it is thin'), ('Slice', SLICE, 'parallel cuts'), ('Slices', SLICES, 'planes you place'), ('Custom', CUSTOM, 'a piece round each point you place'))
    for i, (name, pattern, about) in enumerate(kinds):
        x, z = i % 6 * 3 - 7.5, i // 6 * -5
        s.block(name, (x, 0, z), (2, 2.2, .5), pieces=40, seed=i + 3, hold_together=False, own_style=True, pattern=pattern,
                **(dict(axis_mode=1) if pattern in (RADIAL, HEXAGON) else dict(axis=0) if pattern == SPLINTERS else {}))
        s.label(f'{name}\\n{about}', (x, .25, z + .7))
    # (Each marker is a plane that cuts right through, square to its own up; or a point that a piece grows round.)
    for i, (x, y, tilt) in enumerate(((0, 1.54, 20), (0, .77, -30), (.2, 1.1, 80))):
        s.mark(f'Plane{i + 1}', 'Slices', (x, y, 0), tilt)
    for i, (x, y) in enumerate(((-.6, 1.76), (.6, 1.87), (0, 1.1), (-.7, .44), (.6, .55), (0, .18), (0, 2.02))):
        s.mark(f'Point{i + 1}', 'Custom', (x, y, 0))
    s.finish('patterns.tscn', 'BreakDemo', 'Patterns: the ways a mesh can be cut', (0, 1.2, -2.2), 15, 14, 26, About='Twelve slabs of the same size, each cut in another pattern.')


def forces():
    s = stage('Forces')
    for i in range(4):
        s.column(f'Column{i + 1}', (3 * i - 4.5, 0, 0))
    # (It blows along its -Z.)
    s.node('Wind', 'RuptureWindBox', (0, 3, 0), turn=(0, -90), Enabled=False, size=(30, 6, 14), strength=11)
    s.node('Vortex', 'RuptureTwister', Enabled=False, radius=9, height=7, lift=10)
    s.finish('forces.tscn', 'ForcesDemo', 'Wind and vortex: forces on what is loose', (0, 3, 0), 22, 25, 14)


def damage():
    s = stage('Damage')
    for i, (name, says, settings) in enumerate((('TakesThreeBlows', 'Takes three blows', {}), ('BreaksAgain', 'Its pieces break again', dict(pieces=10, break_again=2, again_pieces=.8)),
                                                ('Sinks', 'Pieces sink away', dict(piece_life=2, life_from_rest=True, piece_end=SINK)), ('Shrinks', 'Pieces shrink away', dict(piece_life=2, life_from_rest=True, piece_end=SHRINK)),
                                                ('Freezes', 'Pieces freeze where they rest', dict(piece_life=2, life_from_rest=True, piece_end=FREEZE)))):
        s.column(name, (3 * i - 6, 0, 0), **{**dict(pieces=60, damage_adds_up=True), **settings})
        s.label(says, (3 * i - 6, .25, 1.2))
    s.finish('damage.tscn', 'DamageDemo', 'Damage: blows that add up, pieces that break again, how pieces leave', (0, 1.9, 0), 15, 18, 12, SlugMass=12)


def bridge():
    s = stage('Bridge')
    for name, x in (('Left', -7.4), ('Right', 1.4)):
        s.solid(f'Pier{name}', (x, 1.5, 0), (1.4, 3, 1.8), 'stone')
        s.node(f'Foundation{name}', 'RuptureFoundationBox', (x, 3.4, 0), size=(1.4, 1.2, 1.8))
    s.block('Beam', (-3, 3, 0), (10, .8, 1.4), 'concrete', 'broken', pieces=90)
    s.block('Wall', (6.5, 0, 0), (5, 3.5, .5), pieces=60, hold_together=False, use_break_region=True, break_region=(-1, .875, -.5, 2, 1.75, 1))
    s.label('Held up by a foundation box at each end:\\nwhat is cut off from both falls', (-3, .5, 1.6))
    s.label('Breaks only inside a box:\\nthe rest stays one piece', (6.5, .5, 1.6))
    s.finish('bridge.tscn', 'BreakDemo', 'Bridge: what holds a thing up, and where it may break', (1, 2.4, 0), 19, 22, 12,
             About='Left: a beam that holds together, fixed where it lies in a RuptureFoundationBox.\\nRight: a wall with a break region, so only its middle is cut.')


def activator():
    s = stage('Activator')
    for i in range(5):
        s.column(f'Column{i + 1}', (3 * i - 6, 0, 0), hold_together=i % 2 == 0)
    s.node('Activator', 'RuptureTouch', (-9, 1.5, 0), radius=1.4, energy=3e5, push=(5, 0, 0))
    s.ball('Ball', .25, 'steel', 'Activator')
    s.finish('activator.tscn', 'ActivatorDemo', 'Activator: breaking along a path, with nothing striking', (0, 2, 0), 18, 20, 12)


def dominoes():
    s = stage('Dominoes')
    s.sample('Tower', 'sample_domino')
    s.finish('dominoes.tscn', 'DominoDemo', 'Dominoes: one tower knocks over the next', (28, 8, 0), 56, 24, 7, Apart=8.1)


def wrecking_ball():
    s = stage('WreckingBall')
    s.sample('SampleBuilding', 'sample_building')
    for i, at in enumerate(((9.5, .5, 4.5), (8.15, .5, 6.2), (7.6, 1.5, 6.1), (7, .5, 6))):
        s.breaks(f'Crate{i + 1}', at, 'timber', 'timber', moves=True, pieces=16)
        s.box('Box', (0, 0, 0), (1, 1, 1), 'timber', parent=f'Crate{i + 1}')
    s.solid('Sill', (-8, .05, 6), (2.6, .1, .2), 'steel')
    s.breaks('Pane', (-8, .1, 6), 'glass', 'glass', pieces=40)
    s.box('Glass', (0, 1.2, 0), (2.4, 2.4, .03), 'glass', parent='Pane')
    s.group('Crane')
    for name, at, size, look in (('Base', (-2, .4, 15), (3, .8, 3), 'concrete'), ('Mast', (-2, 7.5, 15), (.8, 15, .8), 'paint'), ('Jib', (-2, 13, 8.5), (.6, .6, 14), 'paint'), ('Counterweight', (-2, 12.6, 16.5), (1.6, 1.4, 2.2), 'concrete')):
        s.solid(name, at, size, look, parent='Crane')
    s.wrecking_ball('Crane', (-2, 12.5, 2.4), (-2, 11.759, 10.868), .8, 8000)
    s.finish('wrecking_ball.tscn', 'RuptureDemo', 'Rupture demo', (0, 4.5, 3), 30, 42, 12)


def shockwave():
    s = stage('Shockwave')
    s.sample('House', 'sample_house', settings='transform = Transform3D(0, 0, 1, 0, 1, 0, -1, 0, 0, -8, 0, 0)\n')
    s.node('Shockwave', 'RuptureZone', (0, 1, 18), radius=60, falloff=EVEN, wave_speed=60, wave_length=6, from_start=False, damage=120, outward=120, lift=30)
    s.node('Hold', 'RuptureZone', (0, 0, -12), radius=45, falloff=NONE, from_start=False, outward=0, hold=True)
    s.finish('shockwave.tscn', 'ShockwaveDemo', 'Shockwave: a wave that runs through a street', (0, 2, -8), 42, 16, 26)


def earthquake():
    s = stage('Earthquake')
    for name, x in (('Low', -18), ('Middling', -2), ('Tall', 18)):
        s.sample(name, f'sample_{name.lower()}', settings=f'transform = Transform3D(1, 0, 0, 0, 1, 0, 0, 0, 1, {x}, 0, 0)\n')
    s.node('Earthquake', 'RuptureZone', radius=200, core=.5, lasts=12, from_start=False, outward=0, shake=.35, shake_rate=2)
    s.finish('earthquake.tscn', 'QuakeDemo', 'Earthquake: every building answers at its own rate', (1, 15.5, 0), 62, 28, 7)


for scene in (column, glass, collapse, blade, bomb, replay, carve, animated, tower, patterns, forces, damage, bridge, activator, dominoes, wrecking_ball, shockwave, earthquake):
    scene()
print('written')

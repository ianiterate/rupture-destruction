# Fracture Style

The fracture pattern a material's pieces are pre-cut in.

Not a component: the pattern settings inside a [Rupture Material](RuptureMaterial.md), and a
[Breakable Object](BreakableObject.md)'s own when **Own Style** is ticked.

![Three panes: a web that holds, a web that falls, plain shards](../images/glass.jpg)

The two panes on the left are the Radial pattern, the one on the right is Voronoi.

## A honeycomb that fits your model

Set the pattern to **Hexagon** and give **Cell Size** the length of one side of a cell. The middle of a cell
then lies on the object's pivot; **Offset** moves the whole honeycomb, and so does the grip on the corner of the
blue cell in the Scene view. **Jitter** 0 makes a true honeycomb. What the edge of the object leaves of a cell stays a piece
of its own unless it is smaller than **Join Below**, a tenth of a cell: then it goes with the cell beside it.

![A slab with a honeycomb of cells of 0.36 m a side, and the settings that make it](../images/honeycomb.jpg)

```csharp
wall.ownStyle = true;
wall.style.pattern = Rupture.FracturePattern.Hexagon;
wall.style.axisMode = Rupture.AxisMode.Fixed;
wall.style.axis = Rupture.FractureAxis.Z;   // the cells run through the wall this way
wall.style.cellSize = 0.36f;                // metres, one side
wall.style.jitter = 0f;                     // every cell alike
```

Two corners of a cell point up and down when the axis is X or Z, and along X when it is Y. Side by side the
middles are 1.732 times the side apart, and the rows 1.5 times.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Pattern | `Voronoi` | How its pieces are cut: Voronoi chunks, Splinters (timber), Slabs (brick, stone), Radial (glass), and more. |
| Axis Mode | `Fixed` | Fixed: use Axis. Thinnest or Longest: the piece's own thinnest or longest side, so a pane rings across its face whatever way it stands. |
| Axis | `FractureAxis.Y` | The axis a Fixed pattern follows, in the piece's own space. |
| Strength | `0.25` | Splinters and Slabs: how strongly cells are stretched or flattened. |
| Thin Bias | `1` | Thickness: how much smaller the pieces get where the mesh is thin. 0 the same everywhere, 1 sized to the thickness. |
| Rings | `4` | Radial: rings around the point of impact. |
| Rays | `10` | Radial: rays out from the point of impact. |
| Web Radius | `1` | Radial: how far out the rings reach, as a share of the object's size. Beyond them the shards run to the edge. |
| Random Rings | `0.5` | Radial: how much each ring wanders in and out from one shard to the next. 0 neat circles. |
| Ring Focus | `0.4` | Radial: how tightly the rings crowd round the centre. 0 evenly spaced. |
| Random Rays | `0.5` | Radial: how unevenly the rays are spread round the centre. 0 evenly. |
| Cluster Amount | `0` | Custom: how many more pieces crowd round each point, small ones within `clusterRadius`. 0 one piece for each point. |
| Cluster Radius | `0.15` | Custom: how far round each point its small pieces reach, m. |
| Cell Size | `0` | Hexagon: the length of one side of a cell, m. The middle of a cell then lies on the object's pivot (see `offset`), whatever its size and Pieces are. 0: sized to give about as many cells as Pieces. At most 1000 cells, of 1 cm or more. |
| Offset |  | Hexagon: moves the whole honeycomb, m, along the object's own axes. Along the axis the cells run it does nothing. |
| Jitter | `0.15` | Hexagon: how far each cell is moved out of its place at random. 0 a true honeycomb, 1 by up to half a cell. |
| Join Below | `0.1` | Hexagon: a piece at the edge smaller than this share of a whole cell is joined to the cell beside it, so no slivers are left. 0: they stay. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `ToSettings(Bounds b)` | `FractureSettings` | The settings that cut a piece of these bounds in this style: the pattern and everything that shapes it. The piece count, the seed and where the cracks gather are the caller's to set. Returns: new settings, centred on the bounds. |
| `AxisFor(Bounds b)` | `FractureAxis` | The axis the pattern follows for a piece of these bounds. |

[Back to the manual](../index.md)

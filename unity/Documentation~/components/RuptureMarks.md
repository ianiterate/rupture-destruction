# Rupture Marks

Bullet marks. A `RuptureProjectile` as small as a bullet leaves one by itself on what it strikes and does not break; a gun of a game's own that works with rays leaves one with a single call: `if (Physics.Raycast(ray, out var hit)) RuptureMarks.Leave(hit);`. What a mark looks like follows from the material that was struck. It lies on the surface itself, round corners and never over an edge, and it stays on its piece when that breaks off and falls. One Rupture Marks is made by itself when the first mark is left; add it to a scene yourself to change its settings.

![Bullet marks in concrete, the same from nearer by, and in brick, timber, glass and steel](../images/marks.jpg)

**Add it:** only to change a default. One is made when the first mark is left. A [Rupture Projectile](RuptureProjectile.md)
no wider than a bullet leaves marks by itself on everything Rupture can break. A gun that works with rays asks for one:

```csharp
if (Physics.Raycast(ray, out var hit)) RuptureMarks.Leave(hit);                    // looks as what was hit has it
RuptureMarks.Leave(hit, calibre: 0.02f);                                           // a heavier round, a larger mark
RuptureMarks.Leave(hit, look: MarkLook.Pierced);                                   // or say what it looks like
```

- Concrete chips, brick breaks out in crumbs, timber splinters along its grain, glass gets a small hole in
  a web of cracks, steel a clean round hole with a ring of bare metal. That follows from the [Rupture Material](RuptureMaterial.md).
- A mark is pressed onto the surface itself: it goes round a corner and never hangs over an edge.
- A projectile leaves one each time it is fired, where it is stopped, however it bounces after that.
- It stays on its piece when that breaks off, falls and is merged into the rubble, and goes when the building or object is
  put back whole.
- What Rupture does not break can bear marks too, by `Leave`: any object with a readable mesh, animated ones included. Where
  the mesh cannot be read the mark is a flat picture.
- The marks on one building, falling part or object are drawn together in a call or two. Beyond **Most** the oldest goes.
- A pane that a bullet marks also cracks, and so does an object: see **Show Cracks** on a
  [Breakable Object](BreakableObject.md) and a [Baked Building](BakedBuilding.md).

**Marks of your own:** make a material with the shader `Rupture/Marks` and put it in **Sheet**. Its pictures are sheets of
four by four, laid out as Rupture's own (`RuptureMarks_Color.png` and `RuptureMarks_Normal.png` in the package's
`Runtime/Resources`): from the bottom row up three
marks each for chipped, crumbled, splintered and pierced, and in the last column four stars for glass. In the
first, middle grey leaves the surface as it was, darker and lighter change it, and alpha says how much of the mark there
is; the second is a normal map of its hollows.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Most | `500` | Most marks in the scene. When there is one more, the oldest goes. |
| Size | `1` | How large marks are: 1 as in life, 2 twice as wide. |
| Widest | `0.06` | A projectile wider than this leaves no mark, m (its radius): a ball or a vehicle is no bullet. |
| Slowest | `20` | A projectile that strikes slower than this leaves no mark, m/s. |
| Sheet |  | Marks of your own: a material with the shader Rupture/Marks and a sheet laid out as Rupture's. Empty: Rupture's own. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `static Instance` | `RuptureMarks` | The scene's marks (made on first use). |
| `static Count` | `int` | How many marks there are in the scene. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `static Leave(RaycastHit hit, float calibre = 0.012f, MarkLook look = MarkLook.Usual)` | `bool` | Leaves a bullet mark where a ray hit. Returns: false if nothing was left: there is nothing there to bear a mark, or its material takes none. |
| `static Leave(Collider on, Vector3 point, Vector3 normal, float calibre = 0.012f, MarkLook look = MarkLook.Usual)` | `bool` | Leaves a bullet mark at a point of something solid. Returns: false if nothing was left. |
| `static Clear()` | `void` | Takes all marks away. (Putting a building or an object back whole takes away its own.) |

[Back to the manual](../index.md)

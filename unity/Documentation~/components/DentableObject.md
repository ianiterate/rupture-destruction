# Dentable Object

Something of metal that blows dent and nothing breaks: a car, a container, a lamp post, a tank. Put it on the object with the Rigidbody or the collider; every readable mesh on it and under it dents. What strikes it, what it strikes and the blasts near it push its surface in, and that stays until `Restore`. A long thin part also bends. Only the look changes: it collides as before. A `BreakableObject` of steel and the steel in a building dent by themselves and do not need it.

![A dented box, a dented steel plate, one with a hole struck in it, a column that a ball has bent, and columns that bow under the load of one that is gone](../images/dents.jpg)

**Add it:** select an object with a mesh (its own or its children's), GameObject > Rupture > Make Dentable. It needs a
collider to be struck.

For metal that nothing breaks: a car, a container, a lamp post. Steel that does break needs no component: a
[Breakable Object](BreakableObject.md) and a [Baked Building](BakedBuilding.md) dent and bend theirs by themselves, with
**Show Dents**.

```csharp
car.AddComponent<Rupture.DentableObject>();                     // from here on collisions and blasts dent it
dentable.Dent(hit.point, ray.direction, energy: 400f);          // a hammer, a kick, a ray gun
dentable.Dented += (d, point) => PlayClang(point);
dentable.Restore();                                             // out of the body shop
```

- A dent is as deep as the energy of the blow pushes plate in, and as wide as what struck it is large. A second blow in the
  same place goes deeper. **Softness** exaggerates.
- A long thin mesh, five times as long as it is thick, also bends, and twists when it was struck beside its middle.
- The meshes must be readable. They need no more triangles than they have: the part that is dented is made finer when it is.
- Only the look changes. It weighs and collides as before, so a ball comes to rest where the surface was.
  For a long thing that falls over once it is bent, give a convex Mesh Collider the mesh that is drawn after each **Dented**, as
  `DemoBentCollider.cs` in the Demo sample does, and raise **Least Speed** (12) so that its own fall does not bend it further.
- A skinned mesh does not dent. What is never struck costs nothing.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Material |  | What it is made of: the stronger it is (Tensile), the less it dents. Empty: steel. |
| Softness | `1` | How deep blows dent it: 1 as steel plate would, 2 twice as deep. |
| Least Speed | `2` | A blow slower than this leaves nothing, m/s. |
| Most Dents | `24` | How many dents each of its meshes may have. Past that a blow only deepens those near it. |
| Dented By | `Everything` | What may dent it, by layer. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Dents` | `int` | How many dents are in it. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Dent(Vector3 point, Vector3 way, float energy, float radius = 0.15f)` | `bool` | Dent it, for a blow of a game's own. Collisions and blasts do so by themselves. Returns: whether it left a dent. |
| `Restore()` | `void` | Take every dent out of it. |
| `static RestoreAll()` | `int` | Take the dents out of every enabled Dentable Object in the loaded scenes (see `Restore`). Returns: how many had any. |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Dented` | `System.Action<DentableObject, Vector3>` | Raised when a blow has dented it: the object, and where in the world. |

[Back to the manual](../index.md)

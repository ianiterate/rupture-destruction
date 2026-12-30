# Rupture Material

A material for Rupture: mass, strength and how it breaks. The bake and a baked building's joints, loads and breaks by impact read their numbers from here.

**Make one:** Create > Rupture > Material in the Project window. Ready-made ones are in
`Packages/com.ianiterate.rupture/Materials`: Concrete, Brick, Glass, Timber and Steel. Set it on a
[Breakable Object](BreakableObject.md), a [Breakable Building](BreakableBuilding.md) or a
[Breakable Piece](BreakableElement.md).

This is the physical material (how heavy, how strong, how it breaks), not the Unity material it is drawn
with. Its pattern is a [Fracture Style](FractureStyle.md).

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| **Mass and strength** |  |  |
| Density | `2400` | Density, kg/m3. |
| Compressive | `30e6` | Compressive strength, Pa. |
| Tensile | `3e6` | Tensile strength, Pa. |
| Shear | `4e6` | Shear strength, Pa. |
| **Energy** |  |  |
| Shatter Energy | `1.5e5` | J/m3 to break the material apart into fragments. |
| Crush Energy | `2e8` | J/m3 to crush it to powder (a bore or crater). |
| Cut Energy | `1.2e9` | J/m3 a blade spends removing the kerf. |
| **Heat** |  |  |
| Softens At | `0` | From this temperature on it loses strength, degrees C. 0: what is usual for how it fails (steel 400, concrete 300, brick 500, glass 500, timber 200). |
| Fails At | `0` | At this temperature none of its strength is left and it gives way, degrees C. 0: what is usual for how it fails (steel 900, concrete 1000, brick 1200, glass 700, timber 350). |
| Melts At | `0` | From this temperature on it runs like a thick liquid (see `MeltableObject`), degrees C. 0: what is usual for how it fails (steel 1400, concrete 1500, brick 1600, glass 1000; timber never does). |
| Heat Time | `0` | How long it takes to take on two thirds of the heat it is held in, seconds. A game's time, much shorter than a real fire's. 0: what is usual for how it fails (steel 4, concrete 20, brick 25, glass 5, timber 8). |
| **Breaking** |  |  |
| Behaviour | `Brittle` | How it fails: Brittle (concrete) chunks, Masonry comes apart along its joints, Glass shatters through, Fibrous (timber) splinters, Ductile (steel) bends and stays whole. |
| Style |  | The pattern its pieces are pre-cut in. |
| Debris | `Chunk` | The shape its small visual debris is drawn with (see RuptureDebris). |
| Mark | `Usual` | What a bullet leaves on it (see `RuptureMarks`). Usual: as is usual for how it fails (concrete chipped, brick crumbled, glass a star, timber splintered, steel pierced). |
| Sounds | `System.Array.Empty<AudioClip>()` | What is heard when something of this breaks, one picked at random (see `RuptureSound`). None: that component's own Breaking clips. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Heat` | `HeatLimits` | The temperatures at which it softens, gives way and melts, degrees C, and how long it takes to warm, seconds: its own numbers, or the usual ones for how it fails where those are 0. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `StrengthAt(float temperature)` | `float` | The share of its strength it has left at a temperature: 1 cold, 0 from the temperature at which it gives way. Returns: 0 to 1. |
| `static Of(RaycastHit hit)` | `RuptureMaterial` | What a ray hit is made of, for the sparks, the dust or the sound of a shot: of an object, a loose piece, or that part of a building. Returns: its material. Null for what is not Rupture's, or was given none. |
| `static CreateConcrete()` | `RuptureMaterial` | Plain concrete, made in code: what Rupture falls back on when no material is given. Returns: a new material. |
| `static Create(string name, float density, float compressive, float tensile, float shear, float shatterEnergy, float crushEnergy, float cutEnergy, BreakBehaviour behaviour, FractureStyle style)` | `RuptureMaterial` | A material made in code (for games that keep their own material table). Returns: a new material. |

[Back to the manual](../index.md)

# From code

Everything a component does can be done from code, usually in one call. The namespaces are `Rupture` (most
things), `Rupture.Baked` (the baked building) and `Rupture.Editor` (baking, from editor scripts).

## Make something breakable

```csharp
var breakable = crate.AddComponent<Rupture.BreakableObject>();
breakable.pieces = 40;
breakable.holdTogether = false;
```

A component added while its object is active starts cutting itself with the default settings at once. To
set it up first, add it to an inactive object and activate the object afterwards.

## Break it

```csharp
breakable.Break(hit.point, shotVelocity);                  // now
breakable.ApplyDamage(2000f, hit.point);                   // by degrees, with Damage Adds Up; true when it broke
ball.AddComponent<Rupture.RuptureProjectile>();            // or let a body do it
```

```csharp
var building = hit.collider.GetComponentInParent<Rupture.Baked.BakedBuilding>();
building.Break(hit.point, radius: 0.6f, velocity: shotVelocity);
building.Collapse(1f, 3f, Rupture.Baked.CollapseOrder.BottomUp);
```

## Leave a mark, or a dent

```csharp
if (Physics.Raycast(ray, out var hit)) Rupture.RuptureMarks.Leave(hit);   // a bullet hole, as its material has it
var matter = Rupture.RuptureMaterial.Of(hit);   // what was hit, for your own sparks or sound; null: not Rupture's
dentable.Dent(hit.point, ray.direction, energy: 400f);                    // metal that nothing breaks
```

See [Rupture Marks](components/RuptureMarks.md) and [Dentable Object](components/DentableObject.md).

## Explode

```csharp
Rupture.RuptureBlast.At(point, energy: 6e6f);              // joules: a grenade about 0.5 MJ, a rocket a few MJ
Rupture.RuptureBlast.At(point, 6e6f, new Rupture.BlastOptions { radius = 8f, shieldedBy = wallLayers });
```

One call reaches every building, breakable object and loose body in range. See
[Blast Options](components/BlastOptions.md).

## Heat

```csharp
Rupture.RuptureHeat.At(hit.point, 0.6f, 2500f, Time.fixedDeltaTime);   // each physics step: metres, degrees C, seconds
building.TemperatureAt(point);                                          // how hot it is there; Hottest for the worst of it
```

What gets hot weakens, bends and gives way or melts as its material says. `meltable.Melted` is the share of a mesh that
has run off. See [Rupture Heater](components/RuptureHeater.md)
and [Meltable Object](components/MeltableObject.md).

## Fields

```csharp
shockwave.Fire();                          // a Rupture Field in the scene: its wave goes out from its middle
quake.Stop();                              // one that has no end of its own
RuptureField.ShakingAt(camera.position);   // how the ground goes in an earthquake, m/s2
```

A field pushes or holds what is loose, and damages, weakens, loads, heats or shakes what stands. The building's own loads
decide what comes down. See [Rupture Field](components/RuptureField.md).

## Cut

```csharp
breakable.SliceSoon(new Plane(Vector3.up, hit.point), apart: 0.5f);   // worked out off the main thread
var parts = breakable.Slice(new Plane(Vector3.up, hit.point));        // at once, and gives the parts
```

Each part is a Breakable Object of its own and can be cut or broken again. `Sliced` is raised when the cut is done,
also when it cut nothing: the list of parts is then empty. An object that is switched off or restored before that calls
its cut off, and `Sliced` is not raised.

```csharp
breakable.Sliced += (whole, parts) => { if (parts.Count == 0) Missed(); else Count(parts); };
```

With a shape instead of a plane (any convex mesh):

```csharp
breakable.Cut(shape, shapeTransform.localToWorldMatrix, Rupture.ShapeCut.Carve);   // a hole; Split and Keep leave other sides
cutter.Cut();                                                                     // a Rupture Cutter: everything its shape reaches
```

See [Rupture Cutter](components/RuptureCutter.md).

## Animated meshes

```csharp
var breakable = character.GetComponentInChildren<SkinnedMeshRenderer>().gameObject.AddComponent<Rupture.BreakableObject>();
breakable.skinnedCut = Rupture.SkinnedCut.Ahead;   // the default: cut in the rest pose, no pause at the blow
breakable.Break(hit.point, shotVelocity);          // each piece appears where its bone is, with the bone's motion
```

## Put it back

```csharp
breakable.Restore();
building.Restore();
Rupture.RuptureManager.RestoreAll();                       // everything at once, and the rubble and debris it left
```

Nothing is cut again, so a level restarts without loading.

## Listen

```csharp
breakable.Broken += (b, point) => PlayCrash(point);
building.Broke += OnBuildingBroke;
Rupture.RuptureEvents.Fractured += OnFractured;            // every break in the scene: for dust, sound, score
Rupture.RuptureEvents.Exploded += OnExploded;
```

The handlers' arguments are on each component's page, under Events.

## Record and replay

```csharp
recorder.Record();
// ... the destruction
recorder.Stop();
recorder.Play(0.25f);     // from the whole building on, in slow motion
recorder.Speed = 1f;      // and at full speed from here
recorder.Rewind();        // or backwards
```

See [Rupture Recorder](components/RuptureRecorder.md).

## Your own breakable things

A game's own destructible (a vehicle, a creature) joins in by implementing an interface on one of its
components:

| Interface | Makes it react to |
| --- | --- |
| `IRuptureTarget` | A Rupture Projectile. |
| `IRuptureBlastTarget` | Blasts and bombs. Register it with `RuptureBlast.Register`. |
| `IRuptureBladeTarget` | A Rupture Blade. |
| `IRuptureActivatorTarget` | A Rupture Activator. It is an `IRuptureBlastTarget` too, registered the same way. |

## Bake from an editor script

```csharp
Rupture.Editor.BreakableBuildingBaker.Bake(building);      // the Bake button
Rupture.Editor.BreakableObjectBaker.Bake(breakable);       // the Save Cut button
Rupture.Editor.RuptureChecker.Check();                     // the Scene Check window
```

## Which pipeline

```csharp
if (Rupture.RupturePipeline.Current == Rupture.RenderPipelineKind.HighDefinition) { /* ... */ }
```

[Back to the manual](index.md)

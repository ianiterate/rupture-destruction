# Rupture Sound

Sound for everything that breaks: put one in the scene, give it clips, and every break, strike and blast Rupture reports is heard where it happens, louder the more broke. It listens to `RuptureEvents`, so it needs no wiring to the things that break.

**Add it:** GameObject > Rupture > Sound, once in a scene, and give it your clips. Rupture ships no audio.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Breaking | `System.Array.Empty<AudioClip>()` | Played when something breaks, one picked at random. What a material has for sounds of its own (`RuptureMaterial.sounds`) comes first. |
| Striking | `System.Array.Empty<AudioClip>()` | Played when a striker breaks into something, one picked at random. |
| Blasting | `System.Array.Empty<AudioClip>()` | Played when a blast goes off, one picked at random. |
| Volume | `1` | How loud, 0 to 1. |
| Full At | `0.5` | A break of this volume of material (m3) or more plays at full volume; smaller ones are quieter. |
| Silent Below | `0.0005` | Breaks smaller than this (m3) make no sound. |
| Pitch Spread | `0.12` | How much the pitch varies from one sound to the next, 0 to 0.5. |
| Voices | `8` | The most sounds at once; when all are busy the next is dropped. |
| Gap | `0.05` | The shortest time between two sounds of the same kind, seconds. |
| Range | `80` | How far away the sounds can be heard, m. |
| Output |  | The group of the game's audio mixer the sounds play through, so its effects volume holds for them too; none plays them straight. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `Played` | `int` | How many sounds it has played. |

[Back to the manual](../index.md)

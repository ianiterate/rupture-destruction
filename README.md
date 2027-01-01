# Rupture: building destruction for Unity and Godot

Destruction physics for **Unity** and **Godot**. Destructible buildings collapse under their own weight, and single objects fracture,
shatter, crack and dent.

![A destructible brick house breaking apart in Rupture's testing hall](unity/Documentation~/images/hall_house.jpg)

Try it before you install anything: [the testing hall on itch.io](https://ianthedev.itch.io/rupture-testing-hall), fourteen chapters
with every option to turn while it plays.

See it in motion: [Rupture on YouTube](https://www.youtube.com/@RuptureDestruction).

Free for anything that earns no money, [$15 once](https://ianthedev.itch.io/rupture) if you do earn money with it: [licence](#licence).

## Let your AI do it

Open your project in your coding agent (Claude Code, Codex, Cursor or another that can edit files) and paste this:

```text
Install Rupture, a destruction library, in this project.
Read https://raw.githubusercontent.com/ianiterate/rupture-destruction/main/FOR-AGENTS.md and follow every step, also the one that installs its skills.
Don't make anything breakable yet. When you are done, tell me what I can ask you for.
```

It works in Unity and in Godot. Your agent installs Rupture and eight skills that tell it how to use it. After that, say what should break. The page it reads is [FOR-AGENTS.md](FOR-AGENTS.md), so you can see beforehand what your agent is told.

## Install it yourself

| | Unity | Godot |
| --- | --- | --- |
| Needs | Unity 6.5 or newer, any render pipeline | Godot 4.8, the .NET edition, with the .NET 10 SDK |
| How | Package Manager, **+ > Install package from git URL**: `https://github.com/ianiterate/rupture-destruction.git?path=/unity` | [Download the addon](https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip), put its `addons/rupture` in your project, build it once, then switch it on under Project Settings > Plugins |
| Then | [Getting started](unity/Documentation~/getting-started.md) | [The manual](godot/docs/manual.md) |

**Your Godot game can be GDScript.** Rupture itself is C#, so it needs the .NET edition of Godot, but you write no C#:
[using GDScript](godot/docs/manual.md#using-gdscript).

Both run the same C# code. It is mainly tested on macOS. People who tried it on Windows say it works fine: if something goes wrong there, please open an issue.

## What it does

You mark a building made of ordinary meshes and bake it. From then on real physics decides: take out a column and its load moves to
the ones next to it, and when they can't carry it, that part of the building falls and breaks where it lands. No animation, and
nothing is cut while the game runs.

- **Buildings** of concrete, brick, glass, timber and steel, each breaking in its own way
- **Single things** (a vase, a pane, a column, a character) break without baking
- **What breaks them**: wrecking balls, vehicles, bullets, explosions, saws, lasers, fire, earthquakes
- **What shows before it breaks**: bullet marks, cracks, cracked glass, dents, steel that bends
- **Rewind and replay**, dust, sound, wind, and a forecast of what a building will cost to run
- **Skills for AI agents**, so yours can set up a building and test it: [there is a prompt for that](#let-your-ai-do-it)

## Benchmarks

<!-- short -->
A frame while it falls, on an Apple M5 Pro at 1920 x 1080, average and slowest 1 in 100, in ms:

| | Unity | Godot |
| --- | ---: | ---: |
| A tower of 12 storeys, some 4,700 pieces | 2.5 / 5.7 | 2.7 / 6.0 |
| Four such towers at once | 4.5 / 10.2 | 4.0 / 8.7 |
| One tower, with 24 more that stay up | 3.2 / 6.5 | 3.0 / 6.3 |
| 100 blocks of concrete, 3,000 pieces | 4.3 / 5.4 | 6.5 / 11.1 |
<!-- /short -->

[All the numbers](BENCHMARKS.md), how they are measured, and what keeps a new version from being slower than the last.

## Licence

**Free for anything that earns no money. [$15 once](https://ianthedev.itch.io/rupture) when you earn money with it**, for all your
projects, in both engines, with every update that is released. A company that earned €500,000 or more
last year needs a [company licence](https://ianthedev.itch.io/rupture): $249, once, for everyone in it and all its projects.
The [licence](LICENSE.md) is one page.

You may fork it and change it, as long as the fork is free and keeps this licence. If you fix something, a pull request is welcome.

## Good to know

- This is version 0.4.1. Things can still change between versions: [what is new in each](https://github.com/ianiterate/rupture-destruction/releases).
  The editor tells you once when there is a newer one, and you can turn that off. To get an email, choose **Watch > Custom > Releases** at the top of this page.
- Large breaks cost time: see the [benchmarks](BENCHMARKS.md). The manual has the settings that limit it.
- In a browser the Unity version works, with fewer pieces. The Godot version can't be exported to the web, because Godot can't do that with C# yet.
- Much of this was written with AI, directed and tested by one person.

Found something wrong? Open an [issue](https://github.com/ianiterate/rupture-destruction/issues), with the engine version and what you did.

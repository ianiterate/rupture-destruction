# Rupture, for AI agents

You are here because someone wants things in their game to break. Rupture is a destruction library for Unity and Godot. This page says how
to put it in a project; after that, the skills that come with it say how to use it.

## Before you change anything

1. Find the engine. `ProjectSettings/ProjectVersion.txt` means Unity, `project.godot` means Godot.
2. Check the version: Unity 6000.5 or newer, or Godot 4.8 in its **.NET edition** with the .NET 10 SDK. If it is older or the standard
   edition of Godot, stop and say so. Do not upgrade the engine by yourself.
3. Ask the person what should break and what should break it, unless they already said. Ask before you add the library too, if they
   did not ask for that.
4. Work on something they can undo: a commit or a copy first.

## Unity

Add this line to `dependencies` in `Packages/manifest.json`, then let Unity open or refresh the project. It needs Git on the computer.

```json
"com.ianiterate.rupture": "https://github.com/ianiterate/rupture-destruction.git?path=/unity"
```

The package is then in `Library/PackageCache/com.ianiterate.rupture@...`. Never edit it there. The skills are in its `Skills~` folder:
read `Skills~/rupture/SKILL.md` first, it says which of the others you need. To keep them in the project, copy the folders in `Skills~` to
where you read skills from (`.claude/skills` for Claude Code), or have the person choose **Window > Rupture > Install AI Skills**.

## Godot

1. Download https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip and put its `addons/rupture` in the
   project's `addons` folder.
2. The project needs a C# project file. If there is no `.csproj`, make one next to `project.godot`, named after the project, with the
   version of the person's Godot (`godot --version`):

   ```xml
   <Project Sdk="Godot.NET.Sdk/4.8.0">
     <PropertyGroup>
       <TargetFramework>net10.0</TargetFramework>
       <EnableDynamicLoading>true</EnableDynamicLoading>
     </PropertyGroup>
   </Project>
   ```

   Name it in `project.godot` too: `project/assembly_name="MyGame"` under `[dotnet]`.
3. Build: `dotnet build`. Then `godot --headless --path . --import`.
4. Switch it on: Project Settings > Plugins, or in `project.godot`:

   ```ini
   [editor_plugins]
   enabled=PackedStringArray("res://addons/rupture/plugin.cfg")
   ```

   If that section is there already, add to its list. The editor must be closed while you change the file.

Read `addons/rupture/skills/rupture/SKILL.md` first. This copies all skills into the project:
`godot --headless --path . res://addons/rupture/command/command.tscn -- skills`

## Then

- Start with one thing that breaks. Test it in play, and show the person a picture of it breaking and what you measured.
- Before you make a whole building or many things breakable, have Rupture forecast what it costs (the `rupture-impact` skill) and tell
  the person.
- Say what you could not check.

## The licence, in short

Tell the person this once, when you add Rupture:

- It is free for anything that earns no money.
- To earn money with what they make, each person who works with it needs a licence, bought once: https://ianthedev.itch.io/rupture-licence
- A company that earned EUR 500,000 or more last year needs a company licence.
- It is not open source: Rupture itself may not be sold or passed on as a library or an asset.

Do not buy anything for them. [LICENSE.md](LICENSE.md) is what counts.

## Where to read on

- Unity: [the manual](unity/Documentation~/index.md), [getting started](unity/Documentation~/getting-started.md)
- Godot: [the manual](godot/docs/manual.md)

# Install Rupture: for AI agents

Rupture is a destruction library for Unity and Godot. This page is an install script: follow it from top to bottom. At the end the project has
Rupture and the skills that say how to use it, and nothing in the game itself has changed.

Do not ask what should break, and do not make anything breakable yet. That comes later, when the person asks for it.

## 1. Check

1. Find the engine. `ProjectSettings/ProjectVersion.txt` means Unity, `project.godot` means Godot.
2. Check the version: Unity 6000.5 or newer, or Godot 4.8 in its **.NET edition** with the .NET 10 SDK. If it is older, or the standard
   edition of Godot, stop and say so. Do not upgrade the engine by yourself.
   - Unity: the version is in `ProjectVersion.txt`. The program is on macOS mostly `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity`,
     on Windows `C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe`.
   - Godot: `godot --version` must say `mono`, and `dotnet --version` must say 10. If `godot` is not found, look for the program: on macOS often
     `/Applications/Godot_mono.app/Contents/MacOS/Godot`. If you can't find it, ask where it is.
3. Make sure that this can be undone. With Git: if there is work that is not committed, leave it as it is and commit none of it yourself; say
   which files you changed. Without Git: copy the files you are going to change (in Unity all of `Packages` and `ProjectSettings`) to a folder next to
   the project's, and say where.

## 2. Install Rupture

### Unity

1. Add this line to `dependencies` in `Packages/manifest.json`. It needs Git on the computer.

   ```json
   "com.ianiterate.rupture": "https://github.com/ianiterate/rupture-destruction.git?path=/unity"
   ```

2. Have Unity fetch and compile it. If the project is open in the Editor, ask the person to click on the Unity window, and wait. If it is not
   open, run the project's own version of Unity from the project folder:

   ```bash
   "<path to Unity>" -batchmode -quit -projectPath "$PWD" -logFile rupture-install.log
   ```

   It can take some minutes. Exit code 0 is good. If the package could not be fetched, the log says so near the end: mostly Git is missing or there
   is no network. Unity also updates `Packages/packages-lock.json`, and writes its own default files in a project it never opened before.

The package is then in `Library/PackageCache/com.ianiterate.rupture@...`. Never edit it there.

### Godot

The editor must be closed while you do this. If it is running, ask the person to save and close it.

1. Download https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip and unzip it outside the project,
   and put its `addons/rupture` in the project's `addons` folder.
2. The project needs a C# project file. If there is no `.csproj`, make one next to `project.godot`, named after the project without
   spaces, with the version of the person's Godot:

   ```xml
   <Project Sdk="Godot.NET.Sdk/4.8.0">
     <PropertyGroup>
       <TargetFramework>net10.0</TargetFramework>
       <EnableDynamicLoading>true</EnableDynamicLoading>
       <TieredPGO>false</TieredPGO>
     </PropertyGroup>
   </Project>
   ```

   (`TieredPGO` off makes the first breaks smoother: .NET does not run new code slowly to learn from it. If there is a `.csproj` already, leave it as it
   is, and offer the line at the end: it holds for all C# in the game.)

   Name it in `project.godot` too, the same as the file: `project/assembly_name="MyGame"` under `[dotnet]`.
3. Switch it on in `project.godot`. If that section is there already, add to its list.

   ```ini
   [editor_plugins]
   enabled=PackedStringArray("res://addons/rupture/plugin.cfg")
   ```

4. Build it, then let Godot bring in the files: `dotnet build`, then `godot --headless --path . --import`.
5. Look at the physics engine. Rupture is made for Jolt. If `project.godot` does not say `3d/physics_engine="Jolt Physics"` under `[physics]`, do not
   change it: it affects everything that moves in the game. Tell the person at the end, and offer to switch.

## 3. Install the skills

**Do not skip this.** The skills hold the calls, the settings and the mistakes to avoid. Without them you would be guessing.

There are eight folders for each engine, each with a `SKILL.md`: `rupture-unity` and `rupture-unity-...` for Unity, `rupture-godot` and `rupture-godot-...`
for Godot. Install only those of the project's engine. Copy them into the project, to the folder where you read skills from. That is `.claude/skills` for
Claude Code; use your own agent's folder if it has another. If your agent has no such folder, use `.claude/skills` and add a line to the project's
instructions for agents (`AGENTS.md` or what you use): "For anything that breaks, read `.claude/skills/rupture-unity/SKILL.md` first" (in Godot
`.claude/skills/rupture-godot/SKILL.md`).

Unity, from the project folder:

```bash
mkdir -p .claude/skills
cp -R Library/PackageCache/com.ianiterate.rupture@*/Skills~/rupture-unity* .claude/skills/
```

(On Windows without such a shell, copy the same folders in your own way.) In the skills, `Documentation~/...` means that folder in the package.

Godot, from the project folder (another folder can be named after `skills`):

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- skills
```

**Old copies.** Until 30 December 2026 the skills were called `rupture`, `rupture-breakable-object`, `rupture-buildings`, `rupture-heat`, `rupture-impact`,
`rupture-scene`, `rupture-troubleshooting` and `rupture-weapons`, the same for both engines. If folders with just these names are beside the new ones, they
are out of date. The Godot command above, and **Window > Rupture > Install AI Skills** in Unity, take them away by themselves; after the `cp` above do it
yourself. Delete such a folder only if the `name:` in its `SKILL.md` is the folder's own, its description is about Rupture, and nothing else is in it. Leave
every other folder alone, also one that begins with `rupture-`.

Then read the first skill: `rupture-unity/SKILL.md` in Unity, `rupture-godot/SKILL.md` in Godot. Read it again before you write any code with Rupture, and
with it the one that fits the task:

| Skill (in Godot `rupture-godot...`) | Read it when |
| --- | --- |
| `rupture-unity` | Always, and first. It says which component or node fits a task, and the rules for all of them. |
| `rupture-unity-breakable-object` | One thing has to break: a crate, a pane, a column, a statue, a character. |
| `rupture-unity-buildings` | A building, bridge or wall of many parts has to stand on its supports and come down. |
| `rupture-unity-weapons` | Something has to do the breaking: a ball, a vehicle, bullets, an explosion, a saw, a laser. |
| `rupture-unity-heat` | Fire, melting, or steel that bends in the heat. |
| `rupture-unity-scene` | Dust, sound, wind, a shockwave, an earthquake, replay, a level that starts again, limits. |
| `rupture-unity-impact` | Before you add buildings or cut them finer: what it will cost the game. |
| `rupture-unity-troubleshooting` | It does not break, breaks wrongly or late, or is slow. |

## 4. Check that it worked

- **Unity:** `Library/ScriptAssemblies/Rupture.dll` is there, and the log (`rupture-install.log`, or the Editor's) has no line with `error CS`. Lines about
  licensing or the sandbox are harmless. Then delete `rupture-install.log`. This shows that it compiles; it runs the first time something breaks.
- **Godot:** `dotnet build` ended without errors, and the command in step 3 said `8 skills installed.` That line comes from Rupture itself, so it
  runs.
  The import in step 2 showed no errors either.
- **Both:** all eight folders are where you put them, each with its `SKILL.md`.

If one of these is not so, fix it before you go on, or say what is wrong.

## 5. Tell the person

Keep it short:

1. What you added, which version (Unity: `package.json` of the package; Godot: `addons/rupture/plugin.cfg`), and which files of theirs changed. Say what you could not check,
   and how to undo it: take out what you added, or go back to the copy.
2. The licence, once:
   - It is free for anything that earns no money.
   - To earn money with what they make, each person who works with it needs a licence, bought once: https://ianthedev.itch.io/rupture
     They can build and test first, and pay when they release.
   - A company that earned EUR 500,000 or more last year needs a company licence: $249, once, for everyone in the company, on the same page.
   - It is not open source: Rupture itself may not be sold or passed on as a library or an asset.
3. What they can ask you for now, with two or three examples that fit their project, such as "make this crate break when it is hit", "let this building
   come down when its columns go" or "what would ten of these cost?" In an empty project: "make a wooden crate that breaks when a ball hits it". An agent that reads its skills only at the start has to be started again first.

4. How to update later: in Unity the Package Manager's **Update**, in Godot the download again. The skills have to be copied again after it.

Then stop. Do not buy anything for them. [LICENSE.md](LICENSE.md) is what counts.

## Where to read on

- Unity: [the manual](unity/Documentation~/index.md), [getting started](unity/Documentation~/getting-started.md)
- Godot: [the manual](godot/docs/manual.md)

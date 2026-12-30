# Skills for AI coding agents

These folders tell an AI agent (Claude Code and others that read `SKILL.md` files) how to work with Rupture
in a Unity project: which component does what, the calls to make, the rules that keep a break working, and
how to check the result.

Install them into a project with **Window > Rupture > Install AI Skills**, or from code with
`Rupture.Editor.RuptureSkills.Install()`. They are copied to `.claude/skills` in the project folder; pass
another folder to `Install` for an agent that reads skills from somewhere else.

| Skill | Use it for |
| --- | --- |
| `rupture-unity` | Start here: what Rupture is, which skill and which component fits a task, the rules for all of them. |
| `rupture-unity-breakable-object` | One mesh that breaks: patterns, Hold Together, saved cuts, damage, animated meshes. |
| `rupture-unity-buildings` | A building of many meshes: marking, materials, baking, breaking and bringing it down. |
| `rupture-unity-weapons` | What breaks things: projectiles, blasts, blades, cutters, activators, a game's own targets. |
| `rupture-unity-heat` | Heat: fire that weakens a building, steel that bows, meshes that sag and melt. |
| `rupture-unity-impact` | What a change will cost the game (frame time, stutter, memory, file size), said before it is made. |
| `rupture-unity-scene` | Dust, sound, wind, vortex, replay, restoring a level, limits and layers. |
| `rupture-unity-troubleshooting` | Something does not break, breaks wrongly, breaks late or is slow. |

Unity skips folders ending in `~`, so nothing here is imported into a project.

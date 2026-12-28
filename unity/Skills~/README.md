# Skills for AI coding agents

These folders tell an AI agent (Claude Code and others that read `SKILL.md` files) how to work with Rupture
in a Unity project: which component does what, the calls to make, the rules that keep a break working, and
how to check the result.

Install them into a project with **Window > Rupture > Install AI Skills**, or from code with
`Rupture.Editor.RuptureSkills.Install()`. They are copied to `.claude/skills` in the project folder; pass
another folder to `Install` for an agent that reads skills from somewhere else.

| Skill | Use it for |
| --- | --- |
| `rupture` | Start here: what Rupture is, which skill and which component fits a task, the rules for all of them. |
| `rupture-breakable-object` | One mesh that breaks: patterns, Hold Together, saved cuts, damage, animated meshes. |
| `rupture-buildings` | A building of many meshes: marking, materials, baking, breaking and bringing it down. |
| `rupture-weapons` | What breaks things: projectiles, blasts, blades, cutters, activators, a game's own targets. |
| `rupture-heat` | Heat: fire that weakens a building, steel that bows, meshes that sag and melt. |
| `rupture-impact` | What a change will cost the game (frame time, stutter, memory, file size), said before it is made. |
| `rupture-scene` | Dust, sound, wind, vortex, replay, restoring a level, limits and layers. |
| `rupture-troubleshooting` | Something does not break, breaks wrongly, breaks late or is slow. |

Unity skips folders ending in `~`, so nothing here is imported into a project.

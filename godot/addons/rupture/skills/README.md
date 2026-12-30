# Skills for AI coding agents

These folders tell an AI agent (Claude Code and others that read `SKILL.md` files) how to work with Rupture in a Godot project: which node does what, the calls to make, how to
bake and check without the editor's buttons, the rules that keep a break working, and how to check the result.

Install them with **Rupture > Install AI Skills** above the 3D view, or from a command line:

```bash
godot --headless --path . res://addons/rupture/command/command.tscn -- skills
```

They are copied to `.claude/skills` in the project folder; name another folder after `skills` for an agent that reads them from somewhere else. Do it again after updating
Rupture.

| Skill | Use it for |
| --- | --- |
| `rupture-godot` | Start here: which node and which skill fit a task, the names, working from a command line, the rules for all of them. |
| `rupture-godot-breakable-object` | One mesh that breaks: patterns, holding together, saved cuts, damage, animated meshes. |
| `rupture-godot-buildings` | A building of many meshes: marking, matters, baking, loads, breaking it and how it falls. |
| `rupture-godot-weapons` | What breaks things: strikers, blasts, blades, cutters, shots. |
| `rupture-godot-heat` | Heat: fire that weakens a building, steel that bows, meshes that sag and melt. |
| `rupture-godot-impact` | What a change will cost the game (frame time, stutter, memory, file size), said before it is made. |
| `rupture-godot-scene` | Dust, sound, score, wind, fields and earthquakes, replay, restarting a level, limits and layers. |
| `rupture-godot-troubleshooting` | Something does not break, breaks wrongly, breaks late or is slow. |

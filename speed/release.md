One fix for Godot, and a price in the licence. The Unity version works the same as 0.4.0.

**What's new**

- **The company licence has a price.** A company that earned EUR 500,000 or more in revenue last year needs one: $249, once, for everyone in the company and all its projects, [on itch.io](https://ianthedev.itch.io/rupture). Before, the licence only said to write for it. Nothing changes for anyone else: free for what earns no money, $15 once when you earn money with it.
- **Godot: a rare error is gone.** Now and then, when a baked building or a matter was loaded again, Godot said "Handle is not initialized" or "gchandle.is_released()". Rupture now keeps hold of its own resources for as long as the game uses them.
- **Godot: the addon comes with its README,** next to the licence, in `addons/rupture`.

**How to update**

In Unity only the licence text is new, so you don't have to.

- Unity: Package Manager, Rupture, **Update**.
- Godot: [download the addon](https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip), put its `addons/rupture` in the place of yours, and build again.

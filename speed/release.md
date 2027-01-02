The first hit on a wall takes less than half as long in Unity, and web games made with the Unity version stutter less.

**What's new in both versions**

- **Less work in the frame of a hit.** The cracks round a hole are drawn over a few frames instead of all in one, and rubble that only touches a wall no longer makes Rupture weigh every brick in it.
- **The scene check tells you more.** It says when a scene has more pieces than are made ahead, and when a foundation box reaches into more than one object.
- **How long a frame works on making pieces ahead** is a setting now: Pieces Ahead Time in Unity, `pieces_ahead_time` in Godot.

**What's new in the Unity version**

- **The pieces of a wall wait ready for the first hit.** They are made while it stands, and come in all at once. What a hit breaks off is the same; where the rubble comes to rest can differ a little from 0.4.1. The setting is **Ready For First Blow** on the Rupture Manager.
- **Two causes of stutter in web games are gone.** In a browser on Windows a game could freeze for a moment when a building broke, on strong computers too. The browser was building shader programs in the middle of the game, and it waited for the graphics card whenever loose pieces moved. Rupture no longer causes either. You don't have to change anything. The first hit on a wall is shorter in a browser too, but you can still feel it when several walls are hit at once: with four walls the longest frame went from 230 to about 60 ms in Chrome on a Mac. One wall alone no longer makes a long frame there.
- **Your own shader can do more of the work.** Add a few lines to a shader you wrote for the Universal Render Pipeline, and a browser sends the shapes of loose pieces to the graphics card only once. [How to add them](https://github.com/ianiterate/rupture-destruction/blob/main/unity/Documentation~/performance.md#in-a-browser-your-own-shader-can-place-the-pieces).
- **Objects that burst wait ready too.** With 3,000 pieces bursting at once, the slowest frame goes from 25 to 20 ms. Until then, each frame pays about 0.1 ms for the waiting pieces. What breaks is the same; where the rubble comes to rest can differ a little. The setting is **Ready To Burst** on the Rupture Manager, and it is on in scenes you already have too.
- **If your own code goes through every Rigidbody in the scene**, it now finds the waiting pieces, 10 km up. Leave out what is above 9 km. [The line to add](https://github.com/ianiterate/rupture-destruction/blob/main/unity/Documentation~/performance.md#ready-to-burst).
- **Loose pieces are drawn together.** With 3,000 pieces of broken objects, the average frame goes from 4.9 to 3.3 ms, and from 4.3 to 0.6 ms once they lie still. The slowest 1% of frames, just after a hit, take 0.4 to 1.5 ms longer. It needs compute shaders, so nothing changes in WebGL; with WebGPU it works too. The setting is **Merge Loose Pieces** on the Rupture Manager, and it is on in scenes you already have too.
- **If your own code recolours or hides a loose piece**, call `RuptureManager.DrawAlone(piece)` just before. Without it, the change shows a second or two late. Pieces drawn together also leave no motion blur; untick the setting if you miss it. [All about it](https://github.com/ianiterate/rupture-destruction/blob/main/unity/Documentation~/performance.md#many-pieces-in-few-draws).

**Good to know**

- In Unity, the pieces of a wall are made just after a level starts. Until they wait ready, about a second a wall, each frame takes 0.1 to 0.4 ms longer.
- The speed was measured on a Mac with an M5 Pro: the Unity version with the Universal Render Pipeline, in a Mac program and in a browser. It was not measured on Windows, nor with HDRP or the built-in pipeline.

**How to update**

- Unity: Package Manager, Rupture, **Update**.
- Godot: [download the addon](https://github.com/ianiterate/rupture-destruction/archive/refs/heads/godot-addon.zip), put its `addons/rupture` in the place of yours, and build again.

# Rupture Recorder

Records a break and plays it back, forwards or backwards: a collapse replayed for a killcam, from the standing building to the last piece at rest, or run in reverse so the rubble flies back together. Put one in the scene, call `Record` before the destruction and `Stop` after, then `Play` or `Rewind`.

It shows breakable objects whole until the moment they broke and their pieces from then on, baked buildings piece by piece, every other loose body (a wrecking ball, props), and, forwards, the dust and the small debris. Pieces that are taken away while it records are kept out of sight for the playback, until a new recording is begun or `Forget` is called. A playback only shows: when it ends the game goes on from where it was.

![Rubble flying back together during a rewind](../images/replay.jpg)

**Add it:** GameObject > Rupture > Recorder, once in a scene. Demo scene: `6 Replay`. In Play mode its
Inspector has Record, Stop, Play and Rewind buttons.

```csharp
recorder.Record();
bomb.Explode();
// ... later
recorder.Stop();
recorder.Rewind();          // runs backwards, then puts everything back whole (Restore After Rewind)
recorder.Play(0.5f);        // or forwards at half speed, from the whole building on
recorder.Speed = 1f;        // full speed from here
```

For a killcam that is always ready, switch on **Record At Start** and **Keep Last**: only the last **Longest**
seconds are kept.

- Playing forwards throws the same dust, chips and small debris again at their moments. Backwards there are none.
- Pieces removed during the recording (Piece Life) are kept out of sight for it, until the next `Record` or
  `Forget`, and take memory until then.
- When a playback has run forwards or a building's is stopped, the game goes on from where it was. Loose bodies
  of other objects stay where a stopped playback showed them.
- It shows what Rupture breaks and what has a rigid body. Your own effects and sounds are not in it:
  `Time` and `Finished` tell you where it is.

## Settings

As they are named in the Inspector. The name in code is the same in camelCase (`Hold Together` is `holdTogether`).

| Setting | Default | What it does |
| --- | --- | --- |
| Rate | `30` | Samples a second. |
| Longest | `20` | The longest recording, seconds: recording stops by itself then, or with `keepLast` on goes on and drops what is older. |
| Keep Last | `off` | Go on recording past `longest` and keep only that many of the last seconds: always ready for a killcam. |
| Records | `Everything` | Only bodies and pieces on these layers are recorded. |
| Record Dust | `on` | Record the dust and the small debris too (RuptureDust, RuptureDebris). They are thrown again as the recording plays forwards; backwards there are none. |
| Record At Start | `off` | Start recording as the scene starts. |
| Restore After Rewind | `on` | When a rewind reaches the start, put every broken object and building back whole. |
| Ignore Time Scale | `off` | Play back in real time even when the game is paused or slowed (Time Scale): for a replay shown while the game stands still. |

## Properties

| Property | Type | What it gives |
| --- | --- | --- |
| `IsRecording` | `bool` | Whether it is recording. |
| `IsPlaying` | `bool` | Whether it is playing back (forwards or backwards). |
| `Duration` | `float` | How long the recording is, seconds. |
| `Bodies` | `int` | How many bodies and pieces are in the recording, loose parts of baked buildings included. |
| `Time` | `float` | Where the playback is, seconds from the start of the recording. |
| `Speed` | `float` | How fast it plays: 1 as it happened, 0.25 quarter speed, below zero backwards. Set it while it plays to go into slow motion and out of it. |

## Methods

| Method | Returns | What it does |
| --- | --- | --- |
| `Record()` | `void` | Start recording, from nothing (an earlier recording is dropped). |
| `Stop()` | `void` | Stop recording, or stop a playback where it is and hand the bodies back to physics (a baked building goes back to how it was when the playback began). |
| `Forget()` | `void` | Drop the recording and free the pieces that were kept for it. |
| `Play(float playSpeed = 1f)` | `void` | Play the recording forwards from its start: everything stands, and breaks as it did. |
| `Rewind(float playSpeed = 1f)` | `void` | Play the recording backwards from its end. |
| `Seek(float seconds)` | `void` | Show the recording at a moment (while playing, or after Play or Rewind was called once). |

## Events

| Event | Type | When it is raised |
| --- | --- | --- |
| `Finished` | `System.Action<RuptureRecorder, bool>` | Raised when a playback reaches its end: true if it ran backwards. |

[Back to the manual](../index.md)

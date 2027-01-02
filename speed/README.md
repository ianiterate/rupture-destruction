# How fast is it, and what stops a slower version

Every version of Rupture is measured against the one before it, on the same Mac, in turns, five times or more. `unity.json` and `godot.json` hold the raw
numbers of every run. `tools/gate.py` judges from those: nobody writes a verdict down.

- **Nothing got slower:** it says so.
- **Something got slower, or the check itself was changed:** that stands at the top of the page on which the release is approved, with the old and the new numbers.
- **It cannot tell** (a scene that was not measured, numbers of other code, too few runs, numbers no real run gives, or an error): the release stops there.

A setting that is on when nobody touches it, or whose number changed, must have been measured with and without it (`tools/speed-switches.txt`). The gate reads the settings
from the code of both versions, so it finds one that nobody mentioned.

**Every release has to be approved by hand**, also when nothing got slower. A branch `release/0.4.0` starts the job Publish on GitHub: it checks, waits for the approval, and
then publishes that commit and no other. The approval is for that commit alone: a change after it starts a new job and a new approval. An approval of the release approves
the slowdowns that the page shows, and nothing else does.

## When does a time count as slower

When it grew by more than two measurements of one and the same program differ by. `python3 tools/gate.py noise unity` shows those differences. On 2026-12-31 nine of ten lay
within 1.4 % for the average frame, 6 % (0.7 ms) for the slowest 1 % and 8.4 % (1.8 ms) for the slowest frame.

| | by more than | and at least |
| --- | --- | --- |
| average frame | 5 % | 0.1 ms |
| slowest 1 % of frames | 10 % | 0.8 ms |
| slowest frame | 15 % | 1.8 ms |
| standing still | 10 % | 0.1 ms |

## A scene that is new

GitHub judges a release with the lock of the release before it, which does not know a new scene. So a new scene goes into `SCENES` at once, where the older lock passes over it, and into
`tools/speed-switches.txt` one release later: an older lock that finds it there stops the release. `tools/public.py` tries the copy with the lock of `origin/main`, as GitHub does.
In 0.5.0 the scenes `first` and `firstlayers` are new. What they take with Ready For First Blow off is in `unity.json`, under `off_in_scenes_new_in_0.5.0`.

## What it cannot stop

- A slowest frame is one frame, and in Godot it jumps by more than the limit: "towers with strain, bending and large to small" gave 13.8 to 20.4 ms in ten runs of 0.3.0 and
  13.0 to 20.1 ms in ten of 0.4.0. So now and then the gate names a Godot scene that is no slower. The limit stays as tight as it is: a false alarm costs a look, a missed one costs users.
- The numbers are measured on the machine the code is written on. Somebody who wants to deceive can write down numbers that were never measured. The raw runs are kept here so
  that it can be seen, and measured again by others.
- Which program was measured is on the word of who records it: the gate ties the numbers to the code that is published, not to the program that ran.
- It knows the scenes it has. What is slow only in a scene that nobody thought of is not found.
- The branch `release/0.4.0` is in a public repository: who looks for it can read it before it is approved. Nobody gets it as an update.
- Who can change the settings of the repository on GitHub can switch the lock off.

## Do it

```sh
zsh tools/bench-build.sh unity .bench/unity/Benchmark.app
zsh tools/bench.sh unity --app .bench/unity/Benchmark.app --against .bench/unity/Before.app --record    # Before.app: the published version, with the same scenes
python3 tools/gate.py record unity --before COMMIT
python3 tools/gate.py check
```

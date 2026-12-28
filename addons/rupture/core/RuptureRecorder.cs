// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>
    /// Records a break and plays it back, forwards or backwards: a collapse replayed for a killcam, from the
    /// standing building to the last piece at rest, or run in reverse so the rubble flies back together. Put one
    /// in the scene, call <see cref="Record"/> before the destruction and <see cref="Stop"/> after, then
    /// <see cref="Play"/> or <see cref="Rewind"/>.
    /// <para>It shows breakable objects whole until the moment they broke and their pieces from then on, baked
    /// buildings piece by piece, every other loose body (a wrecking ball, props), and, forwards, the dust and the
    /// small debris. Pieces that are taken away while it records are kept out of sight for the playback, until a
    /// new recording is begun or <see cref="Forget"/> is called. A playback only shows: when it ends the game goes
    /// on from where it was.</para>
    /// </summary>
    [AddComponentMenu("Rupture/Rupture Recorder")]
    [DefaultExecutionOrder(-100)]   // what it shows is in place before the buildings draw
    [HelpURL(Manual.Components + "RuptureRecorder.md")]
    [DisallowMultipleComponent]
    public partial class RuptureRecorder : RuptureComponent
    {
        /// <inheritdoc />
        public override string Hint => "In play: Record, break something, Stop, then Rewind or Play. For a killcam, switch on Record At Start and Keep Last, and Play when it is needed.";

        /// <inheritdoc />
        public override string Status
        {
            get
            {
                string doing = IsRecording ? "Recording" : IsPlaying ? "Playing" : Duration > 0f ? "Recorded" : "Nothing recorded";
                return $"{doing}: {Time:0.0} of {Duration:0.0} s, {Bodies} bodies";
            }
        }

        /// <summary>Samples a second.</summary>
        [Range(5, 120), Tooltip("Samples a second.")]
        public int rate = 30;
        /// <summary>The longest recording, seconds: recording stops by itself then, or with <see cref="keepLast"/> on goes on and drops what is older.</summary>
        [Min(0.1f), Tooltip("The longest recording, seconds: recording stops by itself then, or with Keep Last on goes on and drops what is older.")]
        public float longest = 20f;
        /// <summary>Go on recording past <see cref="longest"/> and keep only that many of the last seconds: always ready for a killcam.</summary>
        [Tooltip("Go on recording past Longest and keep only that many of the last seconds: always ready for a killcam.")]
        public bool keepLast;
        /// <summary>Only bodies and pieces on these layers are recorded.</summary>
        [Tooltip("Only bodies and pieces on these layers are recorded.")]
        public LayerMask records = ~0;
        /// <summary>Record the dust and the small debris too (RuptureDust, RuptureDebris). They are thrown again as the recording plays forwards; backwards there are none.</summary>
        [Tooltip("Record the dust and the small debris too (RuptureDust, RuptureDebris). They are thrown again as the recording plays forwards; backwards there are none.")]
        public bool recordDust = true;
        /// <summary>Start recording as the scene starts.</summary>
        [Tooltip("Start recording as the scene starts.")]
        public bool recordAtStart;
        /// <summary>When a rewind reaches the start, put every broken object and building back whole.</summary>
        [Tooltip("When a rewind reaches the start, put every broken object and building back whole.")]
        public bool restoreAfterRewind = true;
        /// <summary>Play back in real time even when the game is paused or slowed (Time Scale): for a replay shown while the game stands still.</summary>
        [Tooltip("Play back in real time even when the game is paused or slowed (Time Scale): for a replay shown while the game stands still.")]
        public bool ignoreTimeScale;

        /// <summary>Whether it is recording.</summary>
        public bool IsRecording { get; private set; }
        /// <summary>Whether it is playing back (forwards or backwards).</summary>
        public bool IsPlaying { get; private set; }
        /// <summary>How long the recording is, seconds.</summary>
        public float Duration => Mathf.Max(0f, end - start);
        /// <summary>How many bodies and pieces are in the recording, loose parts of baked buildings included.</summary>
        public int Bodies
        {
            get
            {
                int n = 0;
                foreach (var t in tracks) if (!t.carrier) n++;
                foreach (var tape in tapes) n += tape.Rides;
                return n;
            }
        }
        /// <summary>Where the playback is, seconds from the start of the recording.</summary>
        public float Time { get; private set; }
        /// <summary>How fast it plays: 1 as it happened, 0.25 quarter speed, below zero backwards. Set it while it plays to go into slow motion and out of it.</summary>
        public float Speed { get; set; }

        /// <summary>Raised when a playback reaches its end: true if it ran backwards.</summary>
        public event System.Action<RuptureRecorder, bool> Finished;

        float start, end;   // of what is kept, in game time

        void Start() { if (recordAtStart && !IsRecording) Record(); }

        void OnDisable()
        {
            Stop();
            Forget();
        }

        /// <summary>Start recording, from nothing (an earlier recording is dropped).</summary>
        public void Record()
        {
            if (IsPlaying) End(false);
            Forget();
            IsRecording = true;
            start = end = nextSample = UnityEngine.Time.time;
            holding.Add(this);
            // Now, so that what is broken in this very frame is seen whole first.
            nextLook = start + 0.1f;
            Look(start, true);
        }

        /// <summary>Stop recording, or stop a playback where it is and hand the bodies back to physics (a baked building goes back to how it was when the playback began).</summary>
        public void Stop()
        {
            IsRecording = false;
            if (IsPlaying) End(false);
        }

        /// <summary>Drop the recording and free the pieces that were kept for it.</summary>
        public void Forget()
        {
            if (IsPlaying) End(false);
            IsRecording = false;
            holding.Remove(this);
            ForgetTracks();
            events.Clear();
            start = end = 0f;
            Time = 0f;
        }

        /// <summary>Play the recording forwards from its start: everything stands, and breaks as it did.</summary>
        /// <param name="playSpeed">1: as it happened; 0.25: quarter speed.</param>
        public void Play(float playSpeed = 1f) => Begin(0f, Mathf.Abs(playSpeed));

        /// <summary>Play the recording backwards from its end.</summary>
        /// <param name="playSpeed">1: as fast as it happened; 2: twice as fast.</param>
        public void Rewind(float playSpeed = 1f) => Begin(Duration, -Mathf.Abs(playSpeed));

        void Begin(float from, float withSpeed)
        {
            IsRecording = false;
            if (Duration <= 0f) return;
            if (!IsPlaying) Remember();
            IsPlaying = true;
            Speed = withSpeed;
            StartEffects(withSpeed > 0f);
            Show(from);
        }

        /// <summary>Show the recording at a moment (while playing, or after Play or Rewind was called once).</summary>
        /// <param name="seconds">Seconds from the start of the recording.</param>
        public void Seek(float seconds)
        {
            if (!IsPlaying) return;
            // (Dust cannot be shown at any moment, only blown from one on: a jump leaves it behind.)
            StartEffects(Speed > 0f);
            Show(seconds);
        }

        void Show(float seconds)
        {
            Time = Mathf.Clamp(seconds, 0f, Duration);
            float at = start + Time;
            foreach (var t in tracks) t.Show(at);
            foreach (var s in switches) s.Show(at);
            foreach (var tape in tapes) tape.Show(at);
        }

        // back: everything as it was before the playback; else the bodies go on from where it shows them.
        void End(bool back)
        {
            IsPlaying = false;
            StopEffects();
            GiveBack(back);
        }

        // (After the animations: some pieces ride bones, and what is shown must have the last word.)
        void LateUpdate()
        {
            if (!IsPlaying) return;
            float step = (ignoreTimeScale ? UnityEngine.Time.unscaledDeltaTime : UnityEngine.Time.deltaTime) * Speed;
            float to = Time + step;
            Show(to);
            Throw(step);
            bool back = Speed < 0f;
            if ((back && to > 0f) || (!back && to < Duration)) return;
            End(!back);
            if (back && restoreAfterRewind)
            {
                BreakableObject.RestoreAll();
                Baked.BakedBuilding.RestoreAll();
            }
            Finished?.Invoke(this, back);
        }

        void FixedUpdate()
        {
            if (!IsRecording) return;
            float now = UnityEngine.Time.time;
            if (now < nextSample) return;
            nextSample += 1f / rate;
            if (nextSample < now) nextSample = now + 1f / rate;
            // New bodies are looked for a few times a second (pieces tell of themselves, see Made).
            if (now >= nextLook) { nextLook = now + 0.1f; Look(now, false); }
            foreach (var t in tracks) t.Sample(now);
            foreach (var tape in tapes) tape.Sample(now);
            end = now;
            if (Duration < longest) return;
            if (keepLast) DropBefore(now - longest);
            else IsRecording = false;
        }
    }
}

using System.Collections.Generic;
using Godot;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Records a collapse and plays it back, forwards or backwards: buildings piece by piece, every loose body and the small debris.
/// A playback only shows; when it ends the game goes on from where it was.
/// </summary>
[Tool]
[GlobalClass]
[Icon("res://addons/rupture/icon.svg")]
public partial class RuptureReplay : RuptureTool
{
    /// <summary>Initializes a new instance of the <see cref="RuptureReplay"/> class.</summary>
    public RuptureReplay() : base(new RuptureRecorder()) { }

    private protected override MonoBehaviour AddTo(GameObject host) => host.AddComponent<RuptureRecorder>();

    RuptureRecorder Recorder => Component as RuptureRecorder;

    /// <summary>A playback reached its end.</summary>
    /// <param name="backwards">Whether it ran backwards.</param>
    [Signal] public delegate void FinishedEventHandler(bool backwards);

    private protected override void Prepare() => Recorder.Finished += (_, back) => EmitSignal(SignalName.Finished, back);

    /// <inheritdoc />
    private protected override IReadOnlyList<PlayButton> Buttons { get; } = [
        new("Record", nameof(Record), "Start a new recording; the old one is dropped."), new("Stop", nameof(Stop), "End the recording."),
        new("Rewind", nameof(Rewind), "Play it backwards to the start."), new("Play", nameof(Play), "Play it from the start.")];

    /// <summary>Whether it is recording.</summary>
    public bool IsRecording => Recorder is { IsRecording: true };

    /// <summary>Whether it is playing back.</summary>
    public bool IsPlaying => Recorder is { IsPlaying: true };

    /// <summary>How long the recording is, seconds.</summary>
    public float Duration => Recorder?.Duration ?? 0f;

    /// <summary>How many bodies it has recorded.</summary>
    public int Bodies => Recorder?.Bodies ?? 0;

    /// <summary>Where the playback is, seconds from the start. Set it to jump there.</summary>
    public float Moment { get => Recorder?.Time ?? 0f; set => Recorder?.Seek(value); }

    /// <summary>How fast it plays: 1 as it happened, 0.25 quarter speed, below zero backwards.</summary>
    public float PlaySpeed { get => Recorder?.Speed ?? 0f; set { if (Recorder is { } r) r.Speed = value; } }

    /// <summary>Starts recording, from nothing.</summary>
    public void Record() => Recorder?.Record();

    /// <summary>Stops recording, or stops a playback where it is.</summary>
    public void Stop() => Recorder?.Stop();

    /// <summary>Plays the recording from its start.</summary>
    /// <param name="speed">1: as it happened; 0.25: quarter speed.</param>
    public void Play(float speed) => Recorder?.Play(speed);

    /// <summary>Plays the recording from its start, as fast as it happened.</summary>
    public void Play() => Play(1f);

    /// <summary>Plays the recording backwards from its end, as fast as it happened.</summary>
    public void Rewind() => Rewind(1f);

    /// <summary>Plays the recording backwards from its end.</summary>
    /// <param name="speed">1: as fast as it happened.</param>
    public void Rewind(float speed) => Recorder?.Rewind(speed);

    /// <summary>Drops the recording.</summary>
    public void Forget() => Recorder?.Forget();
}

using System.Collections;
using System.Collections.Generic;

namespace UnityEngine;

public class MonoBehaviour : Behaviour
{
    internal ScriptCalls calls;
    internal bool awake, wasOn, begun;
    List<Coroutine> running;

    public Coroutine StartCoroutine(IEnumerator steps)
    {
        var one = new Coroutine(steps);
        if (steps.MoveNext()) (running ??= new()).Add(one);
        return one;
    }

    public void StopCoroutine(Coroutine one) => running?.Remove(one);
    public void StopAllCoroutines() => running?.Clear();

    /// <summary>Whether any of its work goes on after the next physics step, rather than in the next frame.</summary>
    internal bool WaitsForStep => running is { Count: > 0 } && running.Exists(one => one.WaitsForStep);

    /// <summary>Its work goes on to the next pause: what waits for a physics step, or what waits for a frame.</summary>
    internal void GoOn(bool stepped)
    {
        if (running is not { Count: > 0 }) return;
        foreach (var one in running.ToArray()) if (one.WaitsForStep == stepped && running.Contains(one) && !one.steps.MoveNext()) running.Remove(one);
    }

    internal override void OnMade() { calls = ScriptCalls.Of(GetType()); Loop.all.Add(this); if (!Loop.Holding) OnShown(); }
    internal override void OnShown()
    {
        if (isGone) return;
        bool now = isActiveAndEnabled;
        if (!awake && gameObject.activeInHierarchy) { awake = true; calls.awake?.Invoke(this); now = isActiveAndEnabled; }
        if (!gameObject.activeInHierarchy) StopAllCoroutines();
        if (now == wasOn) return;
        wasOn = now;
        (now ? calls.enable : calls.disable)?.Invoke(this);
    }
    internal override void OnGone()
    {
        if (isGone) return;
        StopAllCoroutines();
        if (wasOn) { wasOn = false; calls.disable?.Invoke(this); }
        if (awake) calls.destroy?.Invoke(this);
        Loop.all.Remove(this);
        base.OnGone();
    }
}

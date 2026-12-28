using System.Collections;

namespace UnityEngine;

/// <summary>Work that is spread over frames: it goes on to its next pause once a frame, or after a physics step if it asked for that.</summary>
public sealed class Coroutine
{
    internal readonly IEnumerator steps;
    internal Coroutine(IEnumerator steps) => this.steps = steps;
    internal bool WaitsForStep => steps.Current is WaitForFixedUpdate;
}

/// <summary>What such work gives back to go on after the next physics step.</summary>
public sealed class WaitForFixedUpdate { }

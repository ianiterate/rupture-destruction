using System;

namespace Unity.Burst;

/// <summary>Has Unity compile a job to faster code. .NET compiles all of it.</summary>
[AttributeUsage(AttributeTargets.All)]
public sealed class BurstCompileAttribute : Attribute { }

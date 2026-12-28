using System;

namespace Rupture.Tests;

/// <summary>What a test asked for is not so.</summary>
public sealed class UnmetException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="UnmetException"/> class.</summary>
    public UnmetException() { }

    /// <summary>Initializes a new instance of the <see cref="UnmetException"/> class.</summary>
    /// <param name="message">What was not so.</param>
    public UnmetException(string message) : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="UnmetException"/> class.</summary>
    /// <param name="message">What was not so.</param>
    /// <param name="innerException">What came of it.</param>
    public UnmetException(string message, Exception innerException) : base(message, innerException) { }
}

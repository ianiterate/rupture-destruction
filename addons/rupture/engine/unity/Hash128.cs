using System;
using System.Security.Cryptography;
using System.Text;

namespace UnityEngine;

/// <summary>A short text that another text gives, the same every time.</summary>
static class Hash128
{
    internal static string Compute(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 16);
}

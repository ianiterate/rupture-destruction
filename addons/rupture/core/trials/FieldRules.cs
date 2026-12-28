// Shared with Rupture for Unity: change it there.
#pragma warning disable
namespace Rupture.Editor
{
    /// <summary>Which settings of a field do something as the others are, so that an inspector shows only those, and what they mean at 0.</summary>
    static class FieldRules
    {
        /// <summary>Whether a setting changes anything.</summary>
        /// <param name="setting">Its name in <see cref="RuptureField"/>.</param>
        /// <param name="field">The field, with its other settings.</param>
        internal static bool Shows(string setting, RuptureField field) => setting switch
        {
            nameof(RuptureField.radius) => field.shape != FieldShape.Box,
            nameof(RuptureField.size) => field.shape == FieldShape.Box,
            nameof(RuptureField.height) => field.shape == FieldShape.Column,
            nameof(RuptureField.core) => field.falloff != BlastFalloff.None,
            nameof(RuptureField.noiseSize) or nameof(RuptureField.noiseSpeed) => field.noise > 0f,
            nameof(RuptureField.waveLength) => field.waveSpeed > 0f,
            nameof(RuptureField.shakeRate) => field.shake > 0f,
            _ => true,
        };

        /// <summary>What a setting means at 0, for one that has no number to show then. Null: 0 is a number like any other.</summary>
        /// <param name="setting">Its name in <see cref="RuptureField"/>.</param>
        /// <param name="field">The field, with its other settings.</param>
        internal static string AtZero(string setting, RuptureField field) => setting switch
        {
            nameof(RuptureField.outward) or nameof(RuptureField.forward) or nameof(RuptureField.spin) or nameof(RuptureField.lift) or nameof(RuptureField.damage)
                or nameof(RuptureField.load) or nameof(RuptureField.temperature) or nameof(RuptureField.shake) => "off",
            nameof(RuptureField.lasts) => field.waveSpeed > 0f ? "until it has passed" : "until stopped",
            nameof(RuptureField.waveSpeed) => "no wave",
            nameof(RuptureField.waveLength) => "all behind it",
            nameof(RuptureField.heaviest) => "no limit",
            _ => null,
        };
    }
}

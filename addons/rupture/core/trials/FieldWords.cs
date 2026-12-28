// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;

namespace Rupture.Editor
{
    /// <summary>What a field does as it is set, in plain words: on top of its inspector, so that nobody has to work it out from the numbers.</summary>
    static class FieldWords
    {
        /// <summary>What breaks a cubic metre of each ready-made material, kJ.</summary>
        internal static readonly (string name, float breaks)[] Materials = { ("glass", 2f), ("brick", 40f), ("concrete", 150f), ("timber", 200f), ("steel", 2000f) };

        /// <summary>All of it, in a few sentences.</summary>
        internal static string Of(RuptureField field)
        {
            var does = new List<string>();
            Add(does, Loose(field));
            Add(does, Damage(field));
            Add(does, field.weaken > 0f ? $"What stands loses {field.weaken * 100f:0}% of its strength for good." : null);
            Add(does, field.load > 0f ? $"What stands weighs {1f + field.load:0.##} times as much." : null);
            Add(does, field.temperature > 0f ? $"It heats things up to {field.temperature:0} \u00b0C." : null);
            Add(does, field.shake > 0f ? $"It shakes the ground, as {Quake(field.shake)} earthquake does." : null);
            return does.Count > 0 ? $"{Goes(field)} {string.Join(" ", does)}" : "It does nothing yet: give one of its effects a number.";
        }

        static void Add(List<string> to, string sentence) { if (sentence != null) to.Add(sentence); }

        // When it acts, and on what place.
        static string Goes(RuptureField field)
        {
            string begins = field.fromStart ? "From the start" : "Once fired";
            if (field.delay > 0f) begins += $", after {field.delay:0.##} s";
            if (field.waveSpeed > 0f) return $"{begins}, a wave goes {Way(field)} at {field.waveSpeed:0.#} m/s.";
            return $"{begins}, it acts {Place(field)} {(field.lasts > 0f ? $"for {field.lasts:0.##} s" : "until it is stopped")}.";
        }

        static string Way(RuptureField field) => field.shape switch
        {
            FieldShape.Box => "through its box",
            FieldShape.Plane => $"forward, {Far(field.radius)} far",
            FieldShape.Path => "along its path",
            _ => $"out from its middle, {Far(field.radius)} far",
        };

        static string Place(RuptureField field) => field.shape switch
        {
            FieldShape.Box => "in its box",
            FieldShape.Column => "in its column",
            FieldShape.Plane => $"on all up to {Far(field.radius)} in front of it",
            FieldShape.Path => $"on all within {Far(field.radius)} of its path",
            _ => $"on all within {Far(field.radius)}",
        };

        // (A small one is on a part of a window: "within 0.1 m" would hide the half of it.)
        static string Far(float metres) => metres < 1f ? $"{metres * 100f:0.#} cm" : $"{metres:0.#} m";

        static string Loose(RuptureField field)
        {
            if (field.hold) return "Loose things stop in mid-air.";
            var ways = new List<string>();
            if (field.outward != 0f) ways.Add(field.outward > 0f ? "outward" : "inward");
            if (field.forward != 0f) ways.Add(field.forward > 0f ? "forward" : "backward");
            if (field.lift != 0f) ways.Add(field.lift > 0f ? "up" : "down");
            if (field.spin != 0f) ways.Add("round");
            return ways.Count > 0 ? $"It pushes loose things {Listed(ways)}." : null;
        }

        static string Damage(RuptureField field)
        {
            if (field.damage <= 0f) return null;
            List<string> broken = new(), apart = new();
            foreach (var (name, breaks) in Materials)
            {
                if (field.damage >= breaks) broken.Add(name);
                else if (field.damage >= breaks * 0.5f) apart.Add(name);
            }

            string does = broken.Count > 0 ? $"breaks {Listed(broken)}" : "";
            if (apart.Count > 0) does += $"{(does.Length > 0 ? " and " : "")}knocks {Listed(apart)} parts loose";
            // (One that stays gives its damage every second.)
            bool stays = field.waveSpeed <= 0f && field.lasts <= 0f;
            if (does.Length == 0) return stays ? "Its damage adds up until things break." : "Its damage is too little to break anything by itself.";
            return $"{(stays ? "In a second its" : "Its")} damage {does}.";
        }

        static string Quake(float shake) => shake < 0.15f ? "a light" : shake < 0.25f ? "a moderate" : shake < 0.5f ? "a strong" : "a very strong";

        static string Listed(List<string> all) => all.Count == 1 ? all[0] : $"{string.Join(", ", all.GetRange(0, all.Count - 1))} and {all[^1]}";
    }
}

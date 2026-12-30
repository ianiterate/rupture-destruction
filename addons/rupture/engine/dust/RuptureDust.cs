using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

/// <summary>
/// Dust for everything that breaks: every break puffs dust where it happens, more the more broke, with a shower of chips,
/// and every blast a larger cloud.
/// </summary>
public class RuptureDust : RuptureComponent
{
    const int MostChips = 6000;         // in the air and on the ground at once
    const float Sunk = 0.2f;            // the share of its size a puff starts above the ground at least

    static readonly List<RuptureDust> all = new();
    static float pace = 1f;             // how fast a recording plays, and the dust with it
    static bool realTime;

    /// <summary>The dust's colour.</summary>
    [Tooltip("The dust's colour, and how thick it is (its alpha).")]
    public Color colour = new(0.82f, 0.79f, 0.74f, 0.55f);
    /// <summary>Puffs for each cubic metre that breaks.</summary>
    [Min(0f), Tooltip("Puffs for each cubic metre that breaks.")]
    public float perCubicMetre = 60f;
    /// <summary>The most puffs one break gives off.</summary>
    [Range(1, 500), Tooltip("The most puffs one break gives off.")]
    public int mostPerBreak = 60;
    /// <summary>Puffs a blast gives off.</summary>
    [Range(0, 500), Tooltip("Puffs a blast gives off.")]
    public int perBlast = 80;
    /// <summary>Breaks smaller than this (m3) give off no dust.</summary>
    [Min(0f), Tooltip("Breaks smaller than this (m3) give off no dust.")]
    public float noneBelow = 0.001f;
    /// <summary>The most puffs in the air at once.</summary>
    [Range(0, 10000), Tooltip("The most puffs in the air at once. Past it a new one takes the place of the oldest. Fewer cost the graphics card less: a cloud close to the camera fills the screen many times over.")]
    public int mostInTheAir = 1500;
    /// <summary>Chips thrown for each cubic metre that breaks (0: none).</summary>
    [Header("Chips"), Min(0f), Tooltip("Chips thrown for each cubic metre that breaks (0: none).")]
    public float chipsPerCubicMetre = 40f;
    /// <summary>The most chips one break throws.</summary>
    [Range(0, 200), Tooltip("The most chips one break throws.")]
    public int mostChipsPerBreak = 30;
    /// <summary>The chips' colour; each is drawn a little lighter or darker.</summary>
    [Tooltip("The chips' colour; each is drawn a little lighter or darker.")]
    public Color chipColour = new(0.62f, 0.60f, 0.57f, 1f);

    readonly Dice dice = new(0x2545F491);
    Specks puffs, chips;

    /// <inheritdoc />
    public override string Hint => "One in a scene is enough: it gives off dust for every break and blast.";

    /// <inheritdoc />
    public override string Status => $"{InTheAir} puffs in the air";

    /// <summary>How many puffs are in the air.</summary>
    public int InTheAir => puffs?.Count ?? 0;

    void OnEnable()
    {
        all.Add(this);
        // (Now, and not at the first break: the graphics card needs time to get their looks ready, a second and a half on a Mac that never drew them.)
        puffs ??= new Specks(DustLook.Puff, false);
        chips ??= new Specks(DustLook.Chip, true);
        RuptureEvents.Fractured += OnFractured;
        RuptureEvents.Exploded += OnExploded;
    }

    void OnDisable()
    {
        all.Remove(this);
        RuptureEvents.Fractured -= OnFractured;
        RuptureEvents.Exploded -= OnExploded;
    }

    void OnDestroy()
    {
        puffs?.Free();
        chips?.Free();
    }

    void OnFractured(Vector3 at, float energy, RuptureMaterial material, float brokenVolume)
    {
        if (brokenVolume < noneBelow) return;
        float spread = Mathf.Pow(Mathf.Max(brokenVolume, 1e-4f), 1f / 3f);
        Puff(at, Mathf.Clamp(Mathf.CeilToInt(brokenVolume * perCubicMetre), 1, mostPerBreak), spread);
        Chips(at, Mathf.Min(Mathf.CeilToInt(brokenVolume * chipsPerCubicMetre), mostChipsPerBreak), spread);
    }

    void OnExploded(Vector3 at, float energy, float radius) => Puff(at, perBlast, radius * 0.5f);

    void Puff(Vector3 at, int count, float spread)
    {
        if (count <= 0) return;
        Note(() => Puff(at, count, spread));
        float ground = GroundRay.Under(at + Vector3.up * 0.5f, 100f);
        for (int i = 0; i < count; i++)
        {
            var one = new Speck
            {
                at = at + dice.InBall() * spread,
                velocity = Outward(dice.InBall()) * (0.8f + 2f * spread),
                size = dice.Between(0.6f, 1.6f) * Mathf.Max(0.4f, spread),
                life = dice.Between(1.6f, 3.2f),
                seed = dice.Next(),
                ground = ground,
                colour = colour,
            };
            // (None starts in the ground: it would only be cut off by it.)
            float least = ground + one.size * Sunk;
            if (one.at.y < least) one.at.y = least;
            puffs.Add(one, mostInTheAir);
        }
    }

    // (Air that is pressed out goes along the ground more than up.)
    static Vector3 Outward(Vector3 way) => new(way.x * 1.3f, way.y * 0.5f + 0.25f, way.z * 1.3f);

    void Chips(Vector3 at, int count, float spread)
    {
        if (count <= 0) return;
        Note(() => Chips(at, count, spread));
        float ground = GroundRay.Under(at + Vector3.up * 0.5f, 100f);
        for (int i = 0; i < count; i++)
        {
            var one = new Speck
            {
                at = at + dice.InBall() * spread,
                velocity = dice.InBall() * 3f + Vector3.up,
                size = dice.Between(0.04f, 0.14f),
                life = dice.Between(1.5f, 3f),
                axis = dice.Direction(),
                spin = dice.Between(-8f, 8f),
                ground = ground,
                colour = chipColour * dice.Between(0.75f, 1.15f),
            };
            if (one.at.y < ground) one.at.y = ground;
            chips.Add(one, MostChips);
        }
    }

    // (After a playback has set how fast the dust goes.)
    void LateUpdate()
    {
        float dt = Mathf.Min((realTime ? Time.unscaledDeltaTime : Time.deltaTime) * pace, 0.1f);
        puffs?.Step(dt);
        chips?.Step(dt);
    }

    // Tells a recorder of a puff, with the chances it was scattered by.
    void Note(System.Action again)
    {
        if (!RuptureRecorder.AnyHolding) return;
        uint chance = dice.State;
        RuptureRecorder.Threw(() =>
        {
            if (!this) return;
            uint now = dice.State;
            dice.State = chance;
            again();
            dice.State = now;
        });
    }

    /// <summary>Takes all dust and chips out of the air at once.</summary>
    internal static void Clear() { foreach (var dust in all) { dust.puffs?.Clear(); dust.chips?.Clear(); } }

    /// <summary>How fast the recording plays, and with it the dust: in real seconds, whatever the time scale.</summary>
    internal static void ReplaySpeed(float speed, bool inRealTime) { pace = speed; realTime = inRealTime; }

    /// <summary>The playback is over: its dust settles at the pace of the game.</summary>
    internal static void EndReplay() { pace = 1f; realTime = false; }
}

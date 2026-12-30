using System.Collections.Generic;
using UnityEngine;

namespace Rupture;

/// <summary>One puff or chip.</summary>
struct Speck
{
    internal Vector3 at, velocity, axis;
    internal float size, age, life, spin, seed, ground;
    internal Color colour;
}

/// <summary>A lot of puffs, or of chips: moves them and draws them in one draw.</summary>
sealed class Specks
{
    const float Drifts = 0.3f;          // m/s: a puff is slowed down to this
    const float Slides = 0.4f, Bounces = 0.2f, Lies = 0.3f;     // the share of its speed a chip keeps as it lands, and of its size it lies above the ground

    readonly List<Speck> alive = new();
    readonly Many drawn;
    readonly bool solid;                // chips fall, turn and lie down; puffs hang, grow and fade
    int oldest;

    internal Specks((Godot.ArrayMesh mesh, Material look) of, bool solid)
    {
        this.solid = solid;
        drawn = new Many(of.mesh, of.look, false, true);
        if (!solid) drawn.Plain();
    }

    internal int Count => alive.Count;

    internal void Add(Speck one, int most)
    {
        if (most <= 0) return;
        if (alive.Count < most) { alive.Add(one); return; }
        // (Round and round: near enough the oldest, without looking for it.)
        oldest = (oldest + 1) % alive.Count;
        alive[oldest] = one;
    }

    internal void Clear() => alive.Clear();

    internal void Free() => drawn.Free();

    internal void Step(float dt)
    {
        if (alive.Count == 0 && drawn.Count == 0) return;
        drawn.Clear();
        bool wind = Airflow.Any;
        float slower = Mathf.Exp(-1.6f * dt);
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            var one = alive[i];
            one.age += dt;
            if (one.age >= one.life || one.age < 0f)
            {
                alive[i] = alive[^1];
                alive.RemoveAt(alive.Count - 1);
                continue;
            }
            if (wind && Airflow.At(one.at, one.velocity, out var push)) one.velocity += push * dt;
            if (solid) Fall(ref one, dt); else Hang(ref one, dt, slower);
            alive[i] = one;
            Draw(one);
        }
        drawn.Send();
    }

    static void Fall(ref Speck one, float dt)
    {
        one.velocity += Physics.gravity * dt;
        one.at += one.velocity * dt;
        float lies = one.ground + one.size * Lies;
        if (one.at.y >= lies || float.IsNaN(one.ground)) return;
        one.at.y = lies;
        one.velocity = new Vector3(one.velocity.x * Slides, -one.velocity.y * Bounces, one.velocity.z * Slides);
        one.spin *= Slides;
    }

    static void Hang(ref Speck one, float dt, float slower)
    {
        float speed = one.velocity.magnitude;
        if (speed > Drifts) one.velocity *= (Drifts + (speed - Drifts) * slower) / speed;
        one.velocity.y += 0.1f * dt;
        one.at += one.velocity * dt;
    }

    void Draw(Speck one)
    {
        float part = one.age / one.life;
        if (solid)
        {
            // (It shrinks away at the end of its time.)
            float size = one.size * Mathf.Clamp01((1f - part) * 6f);
            drawn.Add(Matrix4x4.TRS(one.at, Quaternion.AngleAxis(one.spin * one.age * Mathf.Rad2Deg, one.axis), Vector3.one * size), one.colour);
            return;
        }
        float there = part < 0.12f ? part / 0.12f : (1f - part) / 0.88f;
        var place = Matrix4x4.TRS(one.at, Quaternion.identity, Vector3.one * (one.size * Mathf.Lerp(0.4f, 1.6f, part)));
        place.m01 = one.seed;           // (the shader turns it to the eye by itself, and reads here which puff it is)
        drawn.Add(place, new Color(one.colour.r, one.colour.g, one.colour.b, one.colour.a * there));
    }
}

// Shared with Rupture for Unity: change it there.
#pragma warning disable
using UnityEngine;

namespace Rupture
{
    /// <summary>Where a <see cref="RuptureField"/> works: its shape as it stands in this physics step.</summary>
    sealed class FieldZone
    {
        const float Endless = 1e4f;             // m: as far as a plane looks for things sideways
        const float Middle = 1e-4f;             // m: nearer than this to the middle there is no way out of it

        readonly FieldPath path = new();
        FieldShape shape;
        float radius, height;
        Vector3 at, half, up, forward;
        Quaternion turn;

        /// <summary>Reads it from the field.</summary>
        /// <param name="field">The field. Its scale does not count: all its measures are in metres.</param>
        internal void Take(RuptureField field)
        {
            var t = field.transform;
            (shape, at, turn, up, forward) = (field.shape, t.position, t.rotation, t.up, t.forward);
            radius = Mathf.Max(0.01f, field.radius);
            height = Mathf.Max(0.01f, field.height);
            half = Vector3.Max(Geometry.Abs(field.size) * 0.5f, Vector3.one * 0.005f);
            if (shape == FieldShape.Path) path.Take(t);
        }

        /// <summary>Whether it is anywhere: a path without a point is not.</summary>
        internal bool Exists => shape != FieldShape.Path || path.Points.Count > 0;

        /// <summary>The path it follows, if that is its shape.</summary>
        internal FieldPath Path => path;

        /// <summary>The furthest a wave goes in it, m.</summary>
        internal float Length => shape switch
        {
            FieldShape.Box => half.z * 2f,
            FieldShape.Path => path.Length,
            _ => radius,
        };

        /// <summary>Half of what it measures where it is thinnest, m.</summary>
        internal float Thin => shape switch
        {
            FieldShape.Box => Mathf.Min(half.x, half.y, half.z),
            FieldShape.Column => Mathf.Min(radius, height * 0.5f),
            FieldShape.Plane => radius * 0.5f,
            _ => radius,
        };

        /// <summary>The box round it: its middle, half its size and how it is turned.</summary>
        internal (Vector3 centre, Vector3 half, Quaternion turn) Round()
        {
            switch (shape)
            {
                case FieldShape.Box: return (at, half, turn);
                case FieldShape.Column: return (at + up * (height * 0.5f), new Vector3(radius, height * 0.5f, radius), turn);
                case FieldShape.Plane: return (at + forward * (radius * 0.5f), new Vector3(Endless, Endless, radius * 0.5f), turn);
                case FieldShape.Path:
                    var box = path.Round();
                    return (box.center, box.extents + Vector3.one * radius, Quaternion.identity);
                default: return (at, Vector3.one * radius, turn);
            }
        }

        /// <summary>What a place is in it.</summary>
        /// <param name="p">The place, world space.</param>
        /// <param name="place">How the field sees it.</param>
        /// <returns>Whether it is in the zone.</returns>
        internal bool Find(Vector3 p, out FieldPlace place)
        {
            place = default;
            return shape switch
            {
                FieldShape.Box => InBox(p, ref place),
                FieldShape.Column => InColumn(p, ref place),
                FieldShape.Plane => InPlane(p, ref place),
                FieldShape.Path => InPath(p, ref place),
                _ => InBall(p, ref place),
            };
        }

        /// <summary>Whether any of a ball may be in it. Never no where some of it is.</summary>
        /// <param name="p">Its middle, world space.</param>
        /// <param name="round">How large it is, m.</param>
        /// <param name="way">How far a wave has come at its middle, m: anywhere in the ball that is no more than its size off. NaN: that cannot be said.</param>
        internal bool Nears(Vector3 p, float round, out float way)
        {
            Vector3 from = p - at;
            switch (shape)
            {
                case FieldShape.Box:
                    Vector3 local = Quaternion.Inverse(turn) * from;
                    way = local.z + half.z;
                    return Mathf.Abs(local.x) <= half.x + round && Mathf.Abs(local.y) <= half.y + round && Mathf.Abs(local.z) <= half.z + round;
                case FieldShape.Column:
                    float above = Vector3.Dot(from, up);
                    way = (from - up * above).magnitude;
                    return way <= radius + round && above >= -round && above <= height + round;
                case FieldShape.Plane:
                    way = Vector3.Dot(from, forward);
                    return way >= -round && way <= radius + round;
                case FieldShape.Path:
                    way = float.NaN;
                    return path.Points.Count > 0 && (p - path.Nearest(p, out _, out _)).sqrMagnitude <= (radius + round) * (radius + round);
                default:
                    way = from.magnitude;
                    return way <= radius + round;
            }
        }

        /// <summary>Where what it does at a place comes from, also for a place that is not in it.</summary>
        /// <param name="p">World space.</param>
        internal Vector3 SourceOf(Vector3 p) => shape switch
        {
            FieldShape.Column => at + up * Mathf.Clamp(Vector3.Dot(p - at, up), 0f, height),
            FieldShape.Plane => p - forward * Vector3.Dot(p - at, forward),
            FieldShape.Box => p - forward * (Vector3.Dot(p - at, forward) + half.z),
            FieldShape.Path => path.Points.Count > 0 ? path.Nearest(p, out _, out _) : at,
            _ => at,
        };

        /// <summary>
        /// The place in its inmost part that is nearest to a place: the middle of a ball, the axis of a column, the line of a path.
        /// What of a thing is nearest to that is where the field does most to it, and is in the zone if any of it is.
        /// </summary>
        /// <param name="p">World space.</param>
        internal Vector3 CoreAt(Vector3 p)
        {
            switch (shape)
            {
                case FieldShape.Column: return at + up * Within(Vector3.Dot(p - at, up), Thin, height - Thin);
                // (Just before the plane, so that what is on it is not behind it by rounding.)
                case FieldShape.Plane: return p - forward * (Vector3.Dot(p - at, forward) - radius * 0.01f);
                case FieldShape.Box:
                    Vector3 local = Quaternion.Inverse(turn) * (p - at), room = half - Vector3.one * Thin;
                    return at + turn * new Vector3(Within(local.x, -room.x, room.x), Within(local.y, -room.y, room.y), Within(local.z, -room.z, room.z));
                case FieldShape.Path: return path.Points.Count > 0 ? path.Nearest(p, out _, out _) : at;
                default: return at;
            }
        }

        static float Within(float value, float least, float most) => Mathf.Max(least, Mathf.Min(value, most));

        bool InBall(Vector3 p, ref FieldPlace place)
        {
            float far = (p - at).magnitude;
            if (far > radius) return false;
            place = new FieldPlace(far / radius, far, at, Out(p - at, up), forward, Round(p - at, up));
            return true;
        }

        bool InBox(Vector3 p, ref FieldPlace place)
        {
            Vector3 local = Quaternion.Inverse(turn) * (p - at);
            float off = Mathf.Max(Mathf.Abs(local.x) / half.x, Mathf.Abs(local.y) / half.y, Mathf.Abs(local.z) / half.z);
            if (off > 1f) return false;
            float way = local.z + half.z;
            place = new FieldPlace(off, way, p - forward * way, Out(p - at, up), forward, Round(p - at, up));
            return true;
        }

        bool InColumn(Vector3 p, ref FieldPlace place)
        {
            float above = Vector3.Dot(p - at, up);
            Vector3 axis = at + up * above;
            float far = (p - axis).magnitude;
            if (far > radius || above < 0f || above > height) return false;
            place = new FieldPlace(far / radius, far, axis, Out(p - axis, forward), forward, Round(p - axis, up));
            return true;
        }

        bool InPlane(Vector3 p, ref FieldPlace place)
        {
            float way = Vector3.Dot(p - at, forward);
            if (way < 0f || way > radius) return false;
            place = new FieldPlace(way / radius, way, p - forward * way, forward, forward, Round(p - at, up));
            return true;
        }

        bool InPath(Vector3 p, ref FieldPlace place)
        {
            if (path.Points.Count == 0) return false;
            Vector3 nearest = path.Nearest(p, out var along, out float way);
            float far = (p - nearest).magnitude;
            if (far > radius) return false;
            place = new FieldPlace(far / radius, way, nearest, Out(p - nearest, up), along, Round(p - nearest, along));
            return true;
        }

        // The way out from the middle. (In the middle itself any way is as good: the one given.)
        static Vector3 Out(Vector3 from, Vector3 otherwise)
        {
            float far = from.magnitude;
            return far > Middle ? from / far : otherwise;
        }

        static Vector3 Round(Vector3 from, Vector3 axis)
        {
            Vector3 round = Vector3.Cross(axis, from);
            float far = round.magnitude;
            return far > Middle ? round / far : Vector3.zero;
        }
    }
}

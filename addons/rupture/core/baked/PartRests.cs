// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>Where a loose part of a baked building rests on something, and on what.</summary>
    sealed class PartRests
    {
        /// <summary>Where the part last looked at rests on something, in the world.</summary>
        internal readonly List<Vector3> restPoints = new();
        /// <summary>And how much of its underside does, as a share.</summary>
        internal float restShare;
        static RaycastHit[] under = new RaycastHit[16];
        static Collider[] around = new Collider[64];
        static readonly List<Bounds> boxes = new();     // round each collider of the part looked at, the boxes first
        const float TouchesWithin = 0.3f;       // m
        const float Above = 0.15f;              // m, where a ray down from a place on it starts
        /// <summary>The share of its underside that must lie on something for a tilted slab to lie firmly.</summary>
        internal const float RestsAlong = 0.5f;
        const int Samples = 9;                  // rays each way under a part
        const float NearTheEdge = 0.08f;        // of what it rests on, how near its edge a part's middle may lie
        const float AsGoodAsGround = 0.5f;    // m

        /// <summary>Feels under a part, on a grid, where it touches what it lies on.</summary>
        internal void FindRests(BakedBody body)
        {
            var (low, high) = Outline(body);
            Feel(body, low, high, onGround: false);
        }

        /// <summary>Whether a part's middle is over what stays: the ground, or rubble that lies flat on it.</summary>
        internal bool LiesOnGround(BakedBody body)
        {
            var (low, high) = Outline(body);
            // (High in a heap there is none about: one look says so, where feeling for it takes a hundred.)
            if (!GroundIn(low + Vector3.down * AsGoodAsGround, high + Vector3.up * Above)) return false;
            Feel(body, low, high, onGround: true);
            return restPoints.Count >= 3 && Encloses(restPoints, body.rb.worldCenterOfMass);
        }

        static (Vector3 low, Vector3 high) Outline(BakedBody body)
        {
            Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
            boxes.Clear();
            void Round(Collider c) { Bounds box = c.bounds; boxes.Add(box); low = Vector3.Min(low, box.min); high = Vector3.Max(high, box.max); }
            for (int i = 0; i < body.boxesUsed; i++) Round(body.boxes[i]);
            for (int i = 0; i < body.hullsUsed; i++) Round(body.hulls[i]);
            return (low, high);
        }

        // Where it rests, or where it does with the ground close under that, into `restPoints`.
        void Feel(BakedBody body, Vector3 low, Vector3 high, bool onGround)
        {
            restPoints.Clear();
            int hits = 0;
            for (int x = 0; x < Samples; x++)
                for (int z = 0; z < Samples; z++)
                {
                    var from = new Vector3(Mathf.Lerp(low.x, high.x, (x + 0.5f) / Samples), low.y - 0.5f, Mathf.Lerp(low.z, high.z, (z + 0.5f) / Samples));
                    if (!Bottom(body, from, high.y - low.y + 1f, out var at)) continue;
                    hits++;
                    if (RestsAt(body, at, onGround)) restPoints.Add(at);
                }
            restShare = hits > 0 ? restPoints.Count / (float)hits : 0f;
            for (int i = 0; i < body.boxesUsed; i++) FindBoxAtRest(body, body.boxes[i], onGround);
        }

        // (One that leans touches with an edge, and one on a few narrow feet between two rays: the grid may miss both.)
        void FindBoxAtRest(BakedBody body, BoxCollider box, bool onGround)
        {
            Vector3 down = body.transform.InverseTransformDirection(Vector3.down), side = Vector3.zero;
            int axis = PartShapes.LongestAxis(Geometry.Abs(down));
            side[axis] = Mathf.Sign(down[axis]) * 0.5f;
            Vector3 middle = body.transform.TransformPoint(box.center + Vector3.Scale(box.size, side));
            if (RestsAt(body, middle, onGround)) restPoints.Add(middle);
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = body.transform.TransformPoint(box.center + Vector3.Scale(box.size * 0.5f, Geometry.Corner(c)));
                if (RestsAt(body, corner, onGround)) restPoints.Add(corner);
            }
        }

        static bool Bottom(BakedBody body, Vector3 from, float far, out Vector3 at)
        {
            var ray = new Ray(from, Vector3.up);
            float nearest = far;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (!IsUnder(boxes[i], from)) continue;
                Collider one = i < body.boxesUsed ? body.boxes[i] : body.hulls[i - body.boxesUsed];
                if (one.Raycast(ray, out var hit, nearest)) nearest = hit.distance;
            }

            at = from + Vector3.up * nearest;
            return nearest < far;
        }

        // Whether a line straight up from there goes through a box, seen from above.
        static bool IsUnder(Bounds box, Vector3 from)
        {
            Vector3 low = box.min, high = box.max;
            return from.x >= low.x && from.x <= high.x && from.z >= low.z && from.z <= high.z;
        }

        // Whether something bears it there. With `onGround`: and the ground is close under that.
        static bool RestsAt(BakedBody body, Vector3 at, bool onGround)
        {
            int n = RuptureWorld.Physics.AllAlong(at + Vector3.up * Above, Vector3.down, Above + (onGround ? AsGoodAsGround : TouchesWithin), ref under);
            bool rests = false, ground = !onGround;
            for (int i = 0; i < n && !(rests && ground); i++)
            {
                if (under[i].collider.attachedRigidbody == body.rb) continue;
                if (under[i].distance <= Above + TouchesWithin) rests = true;
                if (!ground) ground = IsGround(under[i].collider);
            }
            return rests && ground;
        }

        static bool GroundIn(Vector3 low, Vector3 high)
        {
            int n = RuptureWorld.Physics.AllInBox((low + high) * 0.5f, (high - low) * 0.5f, Quaternion.identity, ref around);
            for (int i = 0; i < n; i++) if (IsGround(around[i])) return true;
            return false;
        }

        // No building, and no loose part of one.
        static bool IsGround(Collider c) => !(c.attachedRigidbody && c.attachedRigidbody.GetComponent<BakedBody>()) && !BakedBuilding.Of(c);

        /// <summary>Whether a point lies over what those places enclose, seen from above, and not too near its edge.</summary>
        internal bool OverItsRests(Vector3 point) => Encloses(restPoints, point);

        /// <summary>Whether a point lies over the outline of some places, seen from above, and not too near its edge.</summary>
        internal static bool Encloses(List<Vector3> places, Vector3 point)
        {
            const int Ways = 24;
            for (int i = 0; i < Ways; i++)
            {
                float turn = i * Mathf.PI * 2f / Ways;
                var way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                float least = float.MaxValue, most = float.MinValue;
                foreach (var at in places) { float along = Vector3.Dot(at, way); least = Mathf.Min(least, along); most = Mathf.Max(most, along); }
                if (Vector3.Dot(point, way) > most - (most - least) * NearTheEdge) return false;
            }
            return true;
        }

        /// <summary>
        /// What a settled part rests on: 1 something that stays (ground, merged rubble, anything static that cannot break), 0
        /// something that can still go (another loose part, a standing piece of a building), -1 nothing.
        /// </summary>
        internal static int RestsOn(BakedBody body)
        {
            Vector3 from = body.Centre;
            int n = RuptureWorld.Physics.AllAlong(from + Vector3.up * 0.05f, Vector3.down, body.radius + 1.5f, ref under);
            float nearest = float.MaxValue; int what = -1;
            for (int i = 0; i < n; i++)
            {
                var c = under[i].collider;
                if (c.attachedRigidbody == body.rb || under[i].distance >= nearest) continue;
                nearest = under[i].distance;
                what = c.attachedRigidbody || c.GetComponentInParent<IRuptureTarget>() != null ? 0 : 1;
            }
            return what;
        }

        /// <summary>
        /// How far down a part that hangs held in mid-fall is put when it is merged into the rubble: until it touches what stays
        /// there. False: there is nothing under it, or something that may still go. (Nobody sees it, or it would not be held.)
        /// </summary>
        internal static bool FindFloor(BakedBody body, out float down)
        {
            down = 0f;
            Vector3 from = body.Centre;
            int n = RuptureWorld.Physics.AllAlong(from, Vector3.down, 1000f, ref under);
            float nearest = float.MaxValue;
            bool stays = false;
            for (int i = 0; i < n; i++)
            {
                var c = under[i].collider;
                if (under[i].distance >= nearest || c.attachedRigidbody == body.rb) continue;
                // (What hangs there as well comes down in its turn.)
                if (c.attachedRigidbody && c.attachedRigidbody.TryGetComponent<BakedBody>(out var other) && other.left.held) continue;
                nearest = under[i].distance;
                stays = !c.attachedRigidbody && c.GetComponentInParent<IRuptureTarget>() == null;
            }
            if (!stays) return false;
            float foot = float.MaxValue;
            for (int i = 0; i < body.boxesUsed; i++) foot = Mathf.Min(foot, body.boxes[i].bounds.min.y);
            for (int i = 0; i < body.hullsUsed; i++) foot = Mathf.Min(foot, body.hulls[i].bounds.min.y);
            down = Mathf.Max(0f, foot - (from.y - nearest));
            return true;
        }
    }
}

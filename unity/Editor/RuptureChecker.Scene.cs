using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Editor
{
    // The checks of the scene as a whole, and of the components that help the others.
    public static partial class RuptureChecker
    {
        static void CheckScene(List<RuptureFinding> found)
        {
            CheckManagers(found);
            CheckEffects(found);
            foreach (var one in All<BreakableDecoration>()) CheckDecoration(one, found);
            var objects = All<BreakableObject>();
            var buildings = All<BreakableBuilding>();
            foreach (var one in All<RuptureFoundation>())
                if (!HoldsAnything(one, objects, buildings))
                    found.Doubtful(one, $"{one.name}: this Rupture Foundation box holds nothing: no breakable object reaches into it and no building piece has its middle in it.");
                else CheckReach(one, objects, found);
            if (Time.fixedDeltaTime > 0.034f && (objects.Length > 0 || buildings.Length > 0))
                found.Doubtful(null, $"The physics step is {Time.fixedDeltaTime * 1000f:0} ms (Project Settings, Time). With steps this long, fast strikers pass through thin pieces and stacks of rubble jitter. 20 ms or less works well.");
            CheckLoosePieces(objects, found);
            CheckPiecesAhead(objects, found);
        }

        static void CheckManagers(List<RuptureFinding> found)
        {
            var managers = All<RuptureManager>();
            if (managers.Length > 1)
                found.Doubtful(managers[1], $"There are {managers.Length} Rupture Managers in the scene. Only one is used: remove the others.");
            foreach (var one in managers)
            {
                if (one.rubbleMass > 0f && one.rubbleLayer < 0 && !IsLayer(RuptureManager.RubbleLayerName))
                    found.Doubtful(one, $"Rupture Manager: Rubble Mass is set but the project has no layer named {RuptureManager.RubbleLayerName}, so light rubble still collides with itself. Add the layer in Tags and Layers.");
                if (one.vehicleIgnoresBelow > 0f && one.debrisLayer < 0 && !IsLayer(RuptureManager.DebrisLayerName) && All<RuptureProjectile>().Length > 0)
                    found.Doubtful(one, $"Rupture Manager: vehicles are meant to drive through light rubble, but the project has no layer named {RuptureManager.DebrisLayerName}, so they do not. Add the layer in Tags and Layers, and one named {RuptureManager.VehicleLayerName} for the vehicles.");
            }
        }

        static bool IsLayer(string name) => LayerMask.NameToLayer(name) >= 0;

        static void CheckEffects(List<RuptureFinding> found)
        {
            var sounds = All<RuptureSound>();
            if (sounds.Length > 1) found.Doubtful(sounds[1], $"There are {sounds.Length} Rupture Sounds in the scene, so every break is heard {sounds.Length} times.");
            foreach (var one in sounds)
                if (one.breaking.Length + one.striking.Length + one.blasting.Length == 0)
                    found.Doubtful(one, $"{one.name}: this Rupture Sound has no clips, so it plays nothing.");
            var dusts = All<RuptureDust>();
            if (dusts.Length > 1) found.Doubtful(dusts[1], $"There are {dusts.Length} Rupture Dusts in the scene, so every break puffs {dusts.Length} times.");
        }

        static void CheckDecoration(BreakableDecoration one, List<RuptureFinding> found)
        {
            // (In a building it belongs to that, also when a piece of it has a Breakable Object of its own.)
            bool inBuilding = one.GetComponentInParent<BreakableBuilding>();
            var on = inBuilding ? null : one.GetComponentInParent<BreakableObject>();
            if (!on && !inBuilding)
                found.Doubtful(one, $"{one.name}: Breakable Decoration does something only inside a Breakable Building or below a Breakable Object.");
            else if (on && !on.TryGetComponent<MeshFilter>(out _))
                found.Doubtful(one, $"{one.name}: {on.name} has a skinned mesh, and decoration does not break along with one.");
            else if (!Array.Exists(one.GetComponentsInChildren<MeshRenderer>(), r => !on || r.gameObject != on.gameObject))
                found.Doubtful(one, $"{one.name}: this Breakable Decoration has no mesh on it or below it.");
            else if (one.TryGetComponent<BreakableElement>(out var piece) && !piece.ignore)
                found.Wrong(one, $"{one.name}: it is marked both as a Breakable Piece and as decoration, so it holds nothing up. Put its decoration in a mesh object of its own, below it.");
        }

        static bool HoldsAnything(RuptureFoundation box, BreakableObject[] objects, BreakableBuilding[] buildings) =>
            Array.Exists(objects, one => one.TryGetComponent<Renderer>(out var seen) && ReachesInto(box, seen.bounds)) ||
            Array.Exists(buildings, one => Array.Exists(one.GetComponentsInChildren<Renderer>(), piece => box.Contains(piece.bounds.center)));

        static bool ReachesInto(RuptureFoundation box, Bounds b)
        {
            var corners = new Vector3[8];
            for (int i = 0; i < corners.Length; i++) corners[i] = Geometry.Corner(b, i);
            return box.Meets(corners, Vector3.zero, Quaternion.identity);
        }

        // It holds all it reaches into, which is seldom meant: one for the hinges of a door also holds bricks of the wall.
        static void CheckReach(RuptureFoundation box, BreakableObject[] objects, List<RuptureFinding> found)
        {
            var held = Array.FindAll(objects, one => one.holdTogether && one.TryGetComponent<Renderer>(out var seen) && ReachesInto(box, Inside(seen.bounds)));
            if (held.Length < 2) return;
            found.Doubtful(box, $"{box.name}: this Rupture Foundation box reaches into {held.Length} breakable objects: {string.Join(", ", Array.ConvertAll(held, one => one.name))}. "
                + "In each of them it holds the pieces that lie in it for good, and the object no longer stands on its base. If it is meant for one of them, keep it out of the others.");
        }

        // (A box that only touches the face of a wall has the middle of no piece in it.)
        static Bounds Inside(Bounds b)
        {
            int thin = b.size.x <= b.size.y && b.size.x <= b.size.z ? 0 : b.size.y <= b.size.z ? 1 : 2;
            var size = b.size;
            size[thin] *= 0.2f;
            return new Bounds(b.center, size);
        }

        // (A few objects beyond the limit are soon made when others broke. It is said where a good part of them never fits.)
        static void CheckPiecesAhead(BreakableObject[] objects, List<RuptureFinding> found)
        {
            var manager = Array.Find(All<RuptureManager>(), one => one.isActiveAndEnabled);
            int most = manager ? manager.piecesAhead : RuptureManager.MostPiecesAhead, all = 0;
            foreach (var one in objects) if (one.cutAhead && one.holdTogether && one.Pattern.PiecesInAll is >= 50 and var its) all += its;
            if (most > 0 && all > most)
                found.Doubtful(manager, $"Breakable objects that hold together have about {all} pieces, and only {most} are made before something strikes them. The first blow on one of the others has to make its pieces, which can be seen as a hitch. Raise Pieces Ahead on {(manager ? "the" : "a")} Rupture Manager, or give them fewer pieces.");
        }

        static void CheckLoosePieces(BreakableObject[] objects, List<RuptureFinding> found)
        {
            const int Many = 2000;
            int loose = 0;
            foreach (var one in objects) if (one.pieceLife <= 0f && one.pieces >= 50) loose += one.pieces;
            if (loose <= Many || Array.Exists(All<RuptureManager>(), one => one.maxLoosePieces > 0)) return;
            found.Doubtful(null, $"Breakable objects in the scene can leave about {loose} loose pieces that never go away. Give them a Piece Life, or set Max Loose Pieces on a Rupture Manager.");
        }
    }
}

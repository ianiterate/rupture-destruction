// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture
{
    /// <summary>The pieces of an object that can break again: each is a breakable object of its own, and what it makes is put back with the first.</summary>
    sealed class BreakingAgain
    {
        readonly BreakableObject target;
        readonly ObjectSolid solid;
        readonly PieceLooks looks;
        readonly CutPattern pattern;
        readonly ObjectCutting cutting;
        readonly PieceMaker maker;

        /// <summary>The object this one is a piece of. Null: it is no piece.</summary>
        internal BreakableObject pieceOf;
        // The pieces that can break again, to be put back with it; and the object this one is a piece of.
        readonly List<BreakableObject> pieces = new();

        /// <summary>Initializes a new instance of the <see cref="BreakingAgain"/> class.</summary>
        /// <param name="target">The object it is of.</param>
        internal BreakingAgain(BreakableObject target)
        {
            this.target = target;
            solid = target.Solid;
            looks = target.Looks;
            pattern = target.Pattern;
            cutting = target.Cutting;
            maker = target.Maker;
        }

        /// <summary>A loose piece becomes a breakable object of its own, one level down.</summary>
        internal void Let(GameObject go, int i)
        {
            if (target.breakAgain <= 0 || cutting.meshes[i].bounds.size.magnitude < target.againMinSize) return;
            var child = AddCopy(go, cutting.arrays[i].volume);
            child.pieces = Mathf.Max(2, Mathf.RoundToInt(target.pieces * target.againPieces));
            child.cutAhead = false; child.holdTogether = false;
            // (Cells of a set size would leave a piece, which is one such cell, whole.)
            if (pattern.StyleInUse.SizedByCell) { child.ownStyle = true; child.style = pattern.StyleInUse.SizedByCount(); }
            child.seed = target.seed + i + 1;
            child.breakAgain = target.breakAgain - 1;
            HandDown(child, cutting.arrays[i], cutting.bodies != null && i < cutting.bodies.Count ? cutting.bodies[i] : null);
            go.SetActive(true);
        }

        /// <summary>
        /// A Breakable Object with this one's settings on something cut from it (left inactive, for the caller to finish setting up
        /// and then wake). It is solid and at its real size, and nothing breaks along with it.
        /// </summary>
        internal BreakableObject AddCopy(GameObject go, float volume)
        {
            go.SetActive(false);
            var child = go.AddComponent<BreakableObject>();
            child.material = target.material; child.inside = target.inside;
            child.pieces = target.pieces; child.cutAhead = target.cutAhead; child.holdTogether = target.holdTogether;
            child.looseBricksFall = target.looseBricksFall; child.bricksStickOut = target.bricksStickOut;
            child.toughness = target.toughness; child.breakOnCollision = target.breakOnCollision;
            child.pieceLife = target.pieceLife; child.pieceEnd = target.pieceEnd; child.endTime = target.endTime; child.lifeFromRest = target.lifeFromRest;
            child.seed = target.seed;
            child.ownStyle = target.ownStyle; child.style = target.style;
            child.bricks = target.bricks; child.openSpeed = target.openSpeed;
            child.unevenness = target.unevenness; child.crackWidth = target.crackWidth;
            child.focusStrength = 0f; child.focusSize = target.focusSize;
            child.insideScale = target.insideScale;
            child.useInsideRegion = target.useInsideRegion;
            child.insideRegion = target.insideRegion;
            child.smoothInside = target.smoothInside;
            child.separateIslands = target.separateIslands; child.islandSize = target.islandSize; child.combineIslands = target.combineIslands; child.closeHoles = false;
            child.dropSmallerThan = target.dropSmallerThan;
            child.useBreakRegion = target.useBreakRegion; child.breakRegion = Geometry.Scaled(target.breakRegion, solid.Scale);
            child.damageAddsUp = target.damageAddsUp; child.ignoreBelow = target.ignoreBelow; child.brokenBy = target.brokenBy; child.showCracks = target.showCracks; child.showDents = target.showDents; child.blowsBreakSteel = target.blowsBreakSteel;
            child.breakAgain = target.breakAgain; child.againPieces = target.againPieces; child.againMinSize = target.againMinSize;
            child.Again.pieceOf = pieceOf ? pieceOf : target;
            child.Solid.presetVolume = volume;
            // Not in the moment it is made: what broke its parent is still passing through.
            child.quietUntil = Time.time + 0.25f;
            pieces.Add(child);
            return child;
        }

        /// <summary>What a piece needs to break again looking as it does.</summary>
        internal void HandDown(BreakableObject child, MeshSlicer.Part.Arrays a, CutBody body)
        {
            if (a.layers == null) return;
            child.keepSurface = true;
            child.insides = a.layers.ConvertAll(l => looks.wornInsides[Mathf.Min(l.material, looks.wornInsides.Count - 1)]);
            if (body == null) return;   // (a saved cut keeps no solids: the piece is then cut from its mesh)
            body.again = child.breakAgain > 0;
            child.Sources.inherited = body;
            child.Looks.wornFaces = looks.wornFaces; child.Looks.wornInsides = looks.wornInsides;
        }

        /// <summary>A piece that broke again hands what it made to the object it all came from, which puts it all back, and leaves the scene.</summary>
        internal void HandOver()
        {
            if (!pieceOf || target.holdTogether) return;
            pieceOf.Maker.made.AddRange(maker.made);
            pieceOf.Again.pieces.AddRange(pieces);
            maker.made.Clear(); pieces.Clear();
            RuptureRecorder.Remove(target.gameObject);
        }

        /// <summary>Those of its pieces that broke again are put back themselves, for all they made to go with them.</summary>
        internal void Forget()
        {
            foreach (var piece in pieces) if (piece && piece.gameObject.activeSelf) piece.Restore();   // (one that is not lies kept for a recording)
            pieces.Clear();
        }
    }
}

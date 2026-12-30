// Shared with Rupture for Unity: change it there.
#pragma warning disable
using System.Collections.Generic;
using UnityEngine;

namespace Rupture.Baked
{
    /// <summary>The sections of a baked building that stand as they were baked: one renderer each, and a collider for every element or piece.</summary>
    sealed class BuildingSections
    {
        readonly BakedBuilding building;
        readonly Transform transform;
        readonly BakedStructure structure;
        readonly BuildingPieces pieces;

        /// <summary>Per element: the collider it stands with.</summary>
        internal BoxCollider[] elementBox;
        /// <summary>Per piece of a broken element that still stands: its own collider.</summary>
        internal Collider[] pieceCollider;
        /// <summary>Per section: whether it is drawn piece by piece, because something of it is broken or gone.</summary>
        internal bool[] sectionOpen;
        MeshRenderer[] sectionRenderer;
        /// <summary>Per section: the object its colliders are on.</summary>
        internal GameObject[] sectionColliders;
        // A standing piece of a broken element gets its own collider, on its section's object.
        readonly Dictionary<GameObject, Stack<BoxCollider>> spareBoxes = new();
        readonly Stack<MeshCollider> spareHulls = new();
        readonly Dictionary<int, MeshCollider[]> sawnColliders = new();     // of a standing piece that was sawn: one for each bit
        Bounds around;          // the whole building...
        Matrix4x4 boxedAt;      // ...where it stood then

        /// <summary>Initializes a new instance of the <see cref="BuildingSections"/> class.</summary>
        /// <param name="building">The building it is of.</param>
        internal BuildingSections(BakedBuilding building)
        {
            this.building = building;
            transform = building.transform;
            structure = building.structure;
            pieces = building.pieces;
        }

        /// <summary>Every section stands as baked.</summary>
        internal void Stand()
        {
            var s = structure;
            // Standing: one mesh per section, one box per element (all on one object per section).
            sectionOpen = new bool[s.sections.Length];
            sectionRenderer = new MeshRenderer[s.sections.Length];
            sectionColliders = new GameObject[s.sections.Length];
            elementBox = new BoxCollider[s.elements.Length];
            pieceCollider = new Collider[s.pieceCount];
            for (int k = 0; k < s.sections.Length; k++)
            {
                var sec = s.sections[k];
                var go = new GameObject(sec.name) { layer = building.layer };
                go.transform.SetParent(transform, false);
                if (sec.mesh)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = sec.mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    var mats = new Material[sec.meshMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = s.materials[sec.meshMaterials[i]];
                    mr.sharedMaterials = mats;
                    sectionRenderer[k] = mr;
                }
                sectionColliders[k] = go;
                foreach (int m in sec.elements) elementBox[m] = PieceColliders.StandingBox(go, s.elements[m], s.shapes[s.elements[m].shape]);
            }
        }

        /// <summary>The box round the whole building as baked, where it stands now: a game may move it.</summary>
        internal Bounds Box()
        {
            var now = transform.localToWorldMatrix;
            if (now == boxedAt) return around;
            boxedAt = now;
            around = new Bounds(transform.TransformPoint(structure.bounds.center), Vector3.zero);
            for (int i = 0; i < 8; i++) around.Encapsulate(transform.TransformPoint(Geometry.Corner(structure.bounds, i)));
            return around;
        }

        /// <summary>What stood goes: the sections' objects, with every collider on them.</summary>
        internal void Forget()
        {
            foreach (var go in sectionColliders)
            {
                if (!go) continue;
                go.SetActive(false);
                Object.Destroy(go);
            }
            spareBoxes.Clear(); spareHulls.Clear(); sawnColliders.Clear();
        }

        /// <summary>A standing piece of a broken element gets a collider of its own, on its section's object.</summary>
        internal Collider AddCollider(GameObject host, int m, int k)
        {
            var e = structure.elements[m];
            var p = structure.shapes[e.shape].pieces[k];
            if (p.hull == HullKind.Box || !building.common.HullOf(e.shape, k))
            {
                var b = PieceColliders.BoxOf(p, e.toStructure);
                BoxCollider box = spareBoxes.TryGetValue(host, out var stack) && stack.Count > 0 ? stack.Pop() : host.AddComponent<BoxCollider>();
                box.center = b.center; box.size = b.size; box.enabled = true;
                return box;
            }
            if (!spareHulls.TryPop(out var own)) own = PieceColliders.NewHull(host.transform, building.layer);
            own.transform.SetParent(host.transform, false);
            PieceColliders.Fit(own, building.common.HullOf(e.shape, k), e.toStructure);
            return own;
        }

        /// <summary>A standing piece that was sawn collides as its bits from now on.</summary>
        internal void Collide(int piece, List<SawnBit> bits)
        {
            ReleaseCollider(piece);
            var host = sectionColliders[structure.elements[pieces.elementOf[piece]].section];
            var made = new MeshCollider[bits.Count];
            for (int i = 0; i < made.Length; i++)
            {
                if (!spareHulls.TryPop(out made[i])) made[i] = PieceColliders.NewHull(host.transform, building.layer);
                made[i].transform.SetParent(host.transform, false);
                PieceColliders.Fit(made[i], bits[i].Hull, Matrix4x4.identity);
            }

            pieceCollider[piece] = made[0];
            sawnColliders[piece] = made;
        }

        /// <summary>A piece that no longer stands gives its own collider back, if it had one.</summary>
        internal void ReleaseCollider(int piece)
        {
            if (sawnColliders.Remove(piece, out var bits))
                for (int i = 1; i < bits.Length; i++) { bits[i].gameObject.SetActive(false); spareHulls.Push(bits[i]); }
            var c = pieceCollider[piece];
            if (!c) return;
            pieceCollider[piece] = null;
            if (c is BoxCollider box)
            {
                box.enabled = false;
                if (!spareBoxes.TryGetValue(box.gameObject, out var stack)) spareBoxes[box.gameObject] = stack = new Stack<BoxCollider>();
                stack.Push(box);
            }
            else if (c is MeshCollider mc) { mc.gameObject.SetActive(false); spareHulls.Push(mc); }
        }

        /// <summary>From now on a section is drawn piece by piece.</summary>
        internal void Open(int section)
        {
            if (sectionOpen[section]) return;
            sectionOpen[section] = true;
            pieces.changes++;
            if (sectionRenderer[section]) sectionRenderer[section].enabled = false;
        }

        /// <summary>An element does not stand in its place any more.</summary>
        internal void Vacate(int m)
        {
            if (elementBox[m]) elementBox[m].enabled = false;
            Open(structure.elements[m].section);
        }

        /// <summary>Shows a section as one mesh, or not.</summary>
        internal void Show(int k, bool whole)
        {
            if (sectionRenderer[k] && sectionRenderer[k].enabled != whole) sectionRenderer[k].enabled = whole;
        }

        /// <summary>How many are drawn as one mesh (for the tests).</summary>
        internal int Shown
        {
            get
            {
                int shown = 0;
                foreach (var r in sectionRenderer) if (r && r.enabled) shown++;
                return shown;
            }
        }
    }
}

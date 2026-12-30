using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <content>What is on the stands: concrete, brick, timber, glass and steel.</content>
    public sealed partial class RangeChapter
    {
        static readonly (string Name, string Says)[] stands =
        {
            ("Concrete", "chips, cracks, breaks into lumps"), ("Brick", "crumbles, and parts along its mortar"), ("Timber", "splinters along the grain"),
            ("Glass", "stars, and falls out part by part"), ("Steel", "takes holes and dents, and bends"),
        };

        static readonly float[] turned = { 8f, -13f, 31f };

        readonly BrickJoints joints = new();

        void Furnish(int which, Transform on)
        {
            switch (which)
            {
                case 0: Concrete(on); break;
                case 1: Brick(on); break;
                case 2: Timber(on); break;
                case 3: Glass(on); break;
                default: Steel(on); break;
            }
        }

        void Concrete(Transform on) => BreaksOn(on, "Concrete", which => which == 1 ? Stock.Column(0.54f) : Stock.Block(new Vector3(2.6f, 2.1f, 0.22f), "Concrete", "Concrete", "Broken", one => (one.pieces, one.seed) = (160, 1)),
            new Vector3[] { new(-0.55f, 0f, 0.3f), new(1.5f, 0f, 0.1f) }, "toughness", "damageAddsUp", "pieces", "showCracks", "holdTogether");

        void Brick(Transform on)
        {
            var layout = joints.Make();
            BreaksOn(on, "Brick", which => Stock.Block(which == 0 ? new Vector3(2.76f, 1.98f, 0.22f) : new Vector3(0.52f, 1.15f, 0.52f), "Brick", "Brick", "BrickInside", one =>
            {
                (one.pieces, one.seed, one.ownStyle, one.bricks) = (260, which + 1, true, layout);
                one.style.pattern = FracturePattern.Bricks;
            }), new Vector3[] { new(-0.45f, 0f, 0.3f), new(1.6f, 0f, 0f) }, "toughness", "damageAddsUp", "pieces", "showCracks", "holdTogether");
        }

        void Timber(Transform on)
        {
            BreaksOn(on, "Boards", _ => Stock.Block(new Vector3(2.6f, 1.92f, 0.07f), "Timber", "Timber", "Timber", one =>
            {
                (one.pieces, one.ownStyle) = (150, true);
                (one.style.pattern, one.style.axis, one.style.strength) = (FracturePattern.Splinters, FractureAxis.X, 0.2f);
            }), new Vector3[] { new(-0.55f, 0f, 0.3f) }, "toughness", "pieces", "style.strength", "damageAddsUp", "holdTogether");
            BreaksOn(on, "Crates", which =>
            {
                var made = Stock.Crate(0.7f, which + 1);
                made.transform.localRotation = Quaternion.Euler(0f, turned[which], 0f);
                return made;
            }, new Vector3[] { new(1.35f, 0f, 0.35f), new(1.45f, 0.7f, 0.4f), new(1f, 0f, -0.75f) }, "toughness", "pieces", "pieceLife", "holdTogether", "pieceEnd");
        }

        // Three panes in a frame of steel, which holds what is left of them; before them seven bottles on a board.
        void Glass(Transform on)
        {
            const float wide = 0.92f, high = 1.95f, bar = 0.07f, pitch = wide + bar, z = 0.45f;
            for (int i = 0; i <= 3; i++) Stock.Solid(on, new Vector3((i - 1.5f) * pitch, bar + high / 2f, z), new Vector3(bar, high, 0.1f), "Steel");
            foreach (float y in new[] { bar / 2f, bar * 1.5f + high }) Stock.Solid(on, new Vector3(0f, y, z), new Vector3(3f * pitch + bar, bar, 0.1f), "Steel");
            BreaksOn(on, "Panes", which => Pane(new Vector3(wide, high, 0.01f), which + 1), Enumerable.Range(-1, 3).Select(i => new Vector3(i * pitch, bar, z)).ToArray(), "style.rings", "style.rays", "toughness", "holdTogether", "damageAddsUp");
            Stock.Solid(on, new Vector3(0f, 0.8f, -0.95f), new Vector3(2.5f, 0.05f, 0.3f), "Timber");
            foreach (float x in new[] { -0.95f, 0.95f }) Stock.Solid(on, new Vector3(x, 0.3875f, -0.95f), new Vector3(0.09f, 0.775f, 0.24f), "Timber");
            BreaksOn(on, "Bottles", which => Bottles.One(which, 30, 0.62f, 28), Enumerable.Range(0, Bottles.InARow).Select(i => new Vector3(-0.99f + i * 0.33f, 0.825f, -0.95f)).ToArray(), "openSpeed", "toughness", "holdTogether", "pieceLife", "pieceEnd", "pieces");
        }

        // Tougher than a pane really is, so that a bullet shoots a part out of it.
        static BreakableObject Pane(Vector3 size, int seed)
        {
            var made = Stock.Block(size, "Glass", "Glass", "Glass", one =>
            {
                (one.pieces, one.seed, one.toughness, one.damageAddsUp, one.ownStyle) = (90, seed, 150f, false, true);
                (one.style.pattern, one.style.axisMode, one.style.rings, one.style.rays) = (FracturePattern.Radial, AxisMode.Thinnest, 7, 18);
            });
            // (It is held along all four sides.)
            const float grip = 0.22f;
            for (int side = -1; side <= 1; side += 2)
            {
                Made.Of<RuptureFoundation>(made.transform, "Held", new Vector3(side * size.x / 2f, size.y / 2f, 0f)).size = new Vector3(grip, size.y + 0.02f, 0.1f);
                Made.Of<RuptureFoundation>(made.transform, "Held", new Vector3(0f, (1 + side) * size.y / 2f, 0f)).size = new Vector3(size.x + 0.02f, grip, 0.1f);
            }

            return made;
        }

        // A plate in a frame, a post, and three drums.
        void Steel(Transform on)
        {
            var plate = Stock.Solid(on, new Vector3(-0.95f, 1.12f, 0.45f), new Vector3(1.5f, 1.6f, 0.012f), "Worn");
            plate.GetComponent<MeshFilter>().sharedMesh = Fine(new Vector3(1.5f, 1.6f, 0.012f), 30, 32);
            plate.GetComponent<MeshRenderer>().sharedMaterial = Paints.Steel(Style.Hex("9aa0a5"), 0.42f);
            foreach (float x in new[] { -1.76f, -0.14f }) Stock.Solid(on, new Vector3(x, 1.03f, 0.47f), new Vector3(0.08f, 2.06f, 0.1f), "Orange");
            Stock.Solid(on, new Vector3(-0.95f, 1.99f, 0.47f), new Vector3(1.54f, 0.08f, 0.1f), "Orange");
            Offer("Steel plate", Steelwork.Dents(plate, 1f), Steelwork.First);
            Offer("Steel post", Steelwork.Post(on, new Vector3(0.3f, 0f, 0.4f), 2.1f, 0.2f, Paints.Steel(Style.Hex("8f2f20"), 0.55f)), Steelwork.First);
            Material red = Paints.Steel(Style.Hex("8f2f20"), 0.45f), blue = Paints.Steel(Style.Hex("2a4a63"), 0.45f);
            Offer("Drums", new List<DentableObject> { Steelwork.Drum(on, new Vector3(1.3f, 0f, 0.15f), red), Steelwork.Drum(on, new Vector3(1.95f, 0f, 0.45f), blue), Steelwork.Drum(on, new Vector3(1.63f, 0.885f, 0.3f), red) }, Steelwork.First);
        }

        // A plate of many squares: it dents where it has corners.
        static Mesh Fine(Vector3 size, int across, int up)
        {
            var made = new MeshMaker();
            for (int side = -1; side <= 1; side += 2)
            {
                int first = made.Count;
                for (int j = 0; j <= up; j++) for (int i = 0; i <= across; i++) made.Put(Vector3.Scale(size, new Vector3((float)i / across - 0.5f, (float)j / up - 0.5f, side * 0.5f)), Vector3.forward * side);
                for (int j = 0; j < up; j++)
                    for (int i = 0; i < across; i++)
                    {
                        int low = first + j * (across + 1) + i, high = low + across + 1;
                        if (side > 0) made.Quad(low, low + 1, high + 1, high);
                        else made.Quad(low, high, high + 1, low + 1);
                    }
            }

            foreach (var (at, wide) in new (Vector3, Vector3)[] { (Vector3.right * size.x / 2f, new(0.0005f, size.y, size.z)), (Vector3.left * size.x / 2f, new(0.0005f, size.y, size.z)), (Vector3.up * size.y / 2f, new(size.x, 0.0005f, size.z)), (Vector3.down * size.y / 2f, new(size.x, 0.0005f, size.z)) }) made.Box(new Pose(at, Quaternion.identity), wide);
            return made.Make("Plate");
        }
    }
}

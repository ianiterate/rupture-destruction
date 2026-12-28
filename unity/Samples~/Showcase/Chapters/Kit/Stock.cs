using System;
using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>What chapters are furnished with: shapes, things that break and things that never do.</summary>
    static class Stock
    {
        const float Square = 1f, Fluted = 2f;    // outlines

        /// <summary>A vase as tall as a child, hollow.</summary>
        internal static readonly Vector3[] Vase = Scaled(1.5f,
            new(0f, 0f), new(0f, 0.10f), new(0.02f, 0.11f), new(0.05f, 0.10f), new(0.12f, 0.14f), new(0.22f, 0.19f), new(0.32f, 0.205f), new(0.42f, 0.185f),
            new(0.50f, 0.135f), new(0.56f, 0.095f), new(0.62f, 0.09f), new(0.67f, 0.115f), new(0.685f, 0.13f), new(0.69f, 0.12f), new(0.67f, 0.10f), new(0.62f, 0.073f),
            new(0.56f, 0.078f), new(0.50f, 0.118f), new(0.42f, 0.167f), new(0.32f, 0.187f), new(0.22f, 0.172f), new(0.12f, 0.12f), new(0.06f, 0.06f), new(0.05f, 0f));

        /// <summary>A large bottle with a long neck, hollow.</summary>
        internal static readonly Vector3[] Bottle =
        {
            new(0f, 0f), new(0f, 0.105f), new(0.015f, 0.12f), new(0.28f, 0.12f), new(0.34f, 0.105f), new(0.39f, 0.065f), new(0.43f, 0.04f), new(0.55f, 0.034f), new(0.552f, 0.044f),
            new(0.58f, 0.044f), new(0.582f, 0.026f), new(0.43f, 0.03f), new(0.385f, 0.055f), new(0.335f, 0.094f), new(0.28f, 0.109f), new(0.03f, 0.109f), new(0.022f, 0f),
        };

        /// <summary>A steel drum with two rolled hoops and a rim, closed.</summary>
        internal static readonly Vector3[] Drum =
        {
            new(0.02f, 0f), new(0.02f, 0.285f), new(0f, 0.29f), new(0f, 0.302f), new(0.03f, 0.302f), new(0.035f, 0.29f), new(0.12f, 0.29f), new(0.2f, 0.29f), new(0.28f, 0.29f), new(0.295f, 0.303f), new(0.31f, 0.29f),
            new(0.38f, 0.29f), new(0.45f, 0.29f), new(0.52f, 0.29f), new(0.58f, 0.29f), new(0.595f, 0.303f), new(0.61f, 0.29f), new(0.69f, 0.29f), new(0.77f, 0.29f), new(0.845f, 0.29f), new(0.85f, 0.302f), new(0.88f, 0.302f), new(0.88f, 0.29f), new(0.86f, 0.285f), new(0.86f, 0f),
        };

        /// <summary>The fluted column: its plinth, rings, a shaft that narrows, and the capital.</summary>
        internal static readonly Vector3[] Pillar =
        {
            new(0f, 0f, Square), new(0f, 0.55f, Square), new(0.22f, 0.55f, Square), new(0.22f, 0.5f), new(0.27f, 0.52f), new(0.32f, 0.5f), new(0.32f, 0.46f), new(0.4f, 0.46f),
            new(0.4f, 0.42f, Fluted), new(1.5f, 0.415f, Fluted), new(2.5f, 0.395f, Fluted), new(3.45f, 0.36f, Fluted),
            new(3.45f, 0.38f), new(3.52f, 0.4f), new(3.6f, 0.46f), new(3.68f, 0.52f), new(3.68f, 0.58f, Square), new(3.85f, 0.58f, Square), new(3.85f, 0f, Square),
        };

        /// <summary>Something that breaks. It waits, switched off, to be put in its place.</summary>
        /// <param name="name">What it is called.</param>
        /// <param name="shape">Its shape.</param>
        /// <param name="material">What it is made of.</param>
        /// <param name="inside">The look of its broken faces; none: that of its outside.</param>
        /// <param name="set">Its settings.</param>
        internal static BreakableObject Breaks(string name, Shape shape, string material, Material inside, Action<BreakableObject> set = null)
        {
            var place = new GameObject(name);
            place.SetActive(false);
            shape.On(place);
            var made = place.AddComponent<BreakableObject>();
            (made.material, made.inside, made.keepSurface) = (Matters.Named(material), inside, true);
            set?.Invoke(made);
            return made;
        }

        /// <summary>The same as a box that stands on its foot.</summary>
        /// <param name="size">m.</param>
        /// <param name="look">Its look.</param>
        /// <param name="material">What it is made of.</param>
        /// <param name="inside">The look of its broken faces.</param>
        /// <param name="set">Its settings.</param>
        internal static BreakableObject Block(Vector3 size, string look, string material, string inside, Action<BreakableObject> set = null)
        {
            var middle = Vector3.up * (size.y / 2f);
            var made = Breaks("Block", new Shape().Box(Stores.Look(look), middle, size), material, Stores.Look(inside), set);
            Box(made, middle, size);
            return made;
        }

        static void Box(Component of, Vector3 at, Vector3 size)
        {
            var box = of.gameObject.AddComponent<BoxCollider>();
            (box.center, box.size) = (at, size);
        }

        /// <summary>Has something that is turned from a profile be struck.</summary>
        /// <param name="of">It.</param>
        /// <param name="profile">The profile.</param>
        /// <param name="around">How many sides are struck.</param>
        internal static void Hull(Component of, Vector3[] profile, int around = 14)
        {
            var hull = of.gameObject.AddComponent<MeshCollider>();
            hull.convex = true;
            hull.sharedMesh = Turned.Hull(profile, around);
        }

        /// <summary>It is not fixed: it falls and rolls. Its weight follows when it stands.</summary>
        /// <param name="of">It.</param>
        internal static void Loosen(BreakableObject of) => of.gameObject.AddComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;

        /// <summary>The fluted stone column of Rupture's samples: small pieces in its slender shaft, large ones in its foot and capital.</summary>
        /// <param name="size">How large, as a share of the one that is 3.85 m high.</param>
        internal static BreakableObject Column(float size = 1f)
        {
            var outline = Array.ConvertAll(Pillar, one => new Vector3(one.x * size, one.y * size, one.z));
            var made = Breaks("Column", new Shape().Turn(Stores.Look("Stone"), outline, 80), "Concrete", Stores.Look("StoneInside"), one =>
            {
                (one.pieces, one.ownStyle, one.focus, one.focusSize) = (150, true, new Vector3(0f, 2.6f, -0.3f) * size, 0.35f * size);
                one.style.pattern = FracturePattern.Thickness;
            });
            Hull(made, outline, 16);
            return made;
        }

        /// <summary>A crate of boards with a frame on each side, hollow.</summary>
        /// <param name="wide">How large it is, m.</param>
        /// <param name="seed">For its cut.</param>
        internal static BreakableObject Crate(float wide, int seed)
        {
            const float board = 0.025f, batten = 0.1f;
            float box = wide - 2f * board, side = (box - board) / 2f, inner = box - 2f * board, edge = (wide - board) / 2f, end = (wide - batten) / 2f;
            Material timber = Stores.Look("Timber"), pine = Stores.Look("Pine");
            var shape = new Shape();
            void Board(int body, float x, float y, float z, float across, float high, float deep) => shape.Of(body < 3 ? timber : pine, body).Box(new Pose(new Vector3(x, y + wide / 2f, z), Quaternion.identity), new Vector3(across, high, deep));
            for (int way = -1; way <= 1; way += 2)
            {
                Board(0, 0f, 0f, way * side, box, box, board);
                Board(1, way * side, 0f, 0f, board, box, inner);
                Board(2, 0f, way * side, 0f, inner, board, inner);
                // (The frames of front and back reach round the corners, those of the sides fit between them.)
                for (int up = -1; up <= 1; up += 2)
                {
                    Board(3, 0f, up * end, way * edge, wide, batten, board);
                    Board(4, way * edge, up * end, 0f, board, batten, box);
                    Board(5, up * end, 0f, way * edge, batten, wide - 2f * batten, board);
                    Board(6, way * edge, 0f, up * (box - batten) / 2f, board, wide - 2f * batten, batten);
                }
            }

            var made = Breaks("Crate", shape, "Timber", timber, one =>
            {
                (one.pieces, one.seed, one.ownStyle) = (110, seed, true);
                one.style.pattern = FracturePattern.Splinters;
                one.insides.AddRange(shape.Looks());
            });
            Box(made, Vector3.up * (wide / 2f), Vector3.one * wide);
            Loosen(made);
            return made;
        }

        /// <summary>A rolled steel beam that stands on its end.</summary>
        /// <param name="high">m.</param>
        /// <param name="wide">Its flanges, m.</param>
        internal static BreakableObject Beam(float high, float wide)
        {
            const float flange = 0.05f, web = 0.035f;
            var iron = Stores.Look("Iron");
            var parts = new (Vector3 at, Vector3 size)[]
            {
                (new(0f, high / 2f, (flange - wide) / 2f), new(wide, high, flange)), (new(0f, high / 2f, (wide - flange) / 2f), new(wide, high, flange)), (new(0f, high / 2f, 0f), new(web, high, wide - 2f * flange)),
            };
            var shape = new Shape();
            foreach (var (at, size) in parts) shape.Box(iron, at, size);
            var made = Breaks("Beam", shape, "Steel", iron, one => one.pieces = 30);
            foreach (var (at, size) in parts) Box(made, at, size);
            return made;
        }

        /// <summary>Something that never breaks.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="at">Its middle.</param>
        /// <param name="size">m.</param>
        /// <param name="look">Its look.</param>
        internal static GameObject Solid(Transform under, Vector3 at, Vector3 size, string look) => Solid(under, new Pose(at, Quaternion.identity), size, look);

        /// <summary>The same, turned.</summary>
        internal static GameObject Solid(Transform under, Pose at, Vector3 size, string look)
        {
            var made = Shown(under, at, size, look);
            made.AddComponent<BoxCollider>().size = size;
            return made;
        }

        /// <summary>A box to be seen only.</summary>
        internal static GameObject Shown(Transform under, Pose at, Vector3 size, string look)
        {
            var made = Made.Place(under, look, at.position).gameObject;
            made.transform.localRotation = at.rotation;
            new Shape().Box(Stores.Look(look), Vector3.zero, size).On(made);
            return made;
        }

        /// <summary>A block of concrete to stand things on, with an orange line round its top and its name on its front.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="foot">The middle of its foot.</param>
        /// <param name="size">m.</param>
        /// <param name="name">What is on it; empty for nothing.</param>
        internal static void Plinth(Transform under, Vector3 foot, Vector3 size, string name = "")
        {
            Solid(under, foot + Vector3.up * (size.y / 2f), size, "Block");
            float line = Mathf.Min(0.05f, size.y * 0.16f), high = foot.y + size.y - line * 1.4f;
            Shown(under, new Pose(new Vector3(foot.x, high, foot.z), Quaternion.identity), new Vector3(size.x + 0.012f, line, size.z + 0.012f), "Orange");
            if (name.Length > 0) Name(under, name, new Vector3(foot.x, foot.y + (size.y - line * 2f) / 2f, foot.z - size.z / 2f - 0.01f), Mathf.Min(0.2f, size.y * 0.42f), Style.Ink);
        }

        /// <summary>Paints a name on something, facing the aisle.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="text">The name.</param>
        /// <param name="at">Its middle.</param>
        /// <param name="high">How tall its capitals are, m.</param>
        /// <param name="colour">The paint.</param>
        internal static void Name(Transform under, string text, Vector3 at, float high, Color colour) => Words.Say(under, text.ToUpperInvariant(), new Pose(at, Quaternion.identity), high, colour);

        /// <summary>The outline of a round bar.</summary>
        /// <param name="radius">Half its width, m.</param>
        /// <param name="length">How long it is, m.</param>
        internal static Vector3[] Bar(float radius, float length) => new Vector3[] { new(0f, 0f), new(0f, radius), new(length, radius), new(length, 0f) };

        /// <summary>The outline of a ball round its middle.</summary>
        /// <param name="radius">m.</param>
        /// <param name="rings">How many rings it is made of.</param>
        internal static Vector3[] Ball(float radius, int rings)
        {
            var made = new Vector3[rings + 1];
            for (int i = 0; i <= rings; i++) made[i] = new Vector3(-Mathf.Cos(i * Mathf.PI / rings) * radius, i == 0 || i == rings ? 0f : Mathf.Sin(i * Mathf.PI / rings) * radius);
            return made;
        }

        static Vector3[] Scaled(float by, params Vector2[] profile) => Array.ConvertAll(profile, one => new Vector3(one.x * by, one.y * by));
    }
}

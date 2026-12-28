using UnityEngine;

namespace Rupture.Showcase
{
    /// <summary>Things of steel that nothing breaks: they dent and bend.</summary>
    static class Steelwork
    {
        /// <summary>The options that come first of what dents.</summary>
        internal static readonly string[] First = { "softness", "leastSpeed", "mostDents", "material" };

        /// <summary>A container as they are shipped, m.</summary>
        internal static readonly Vector3 Short = new(4.2f, 2.59f, 2.44f), Long = new(6.06f, 2.59f, 2.44f);

        /// <summary>Has something dent.</summary>
        /// <param name="of">It.</param>
        /// <param name="softness">How easily.</param>
        internal static DentableObject Dents(GameObject of, float softness)
        {
            var made = of.AddComponent<DentableObject>();
            made.softness = softness;
            return made;
        }

        /// <summary>A drum that stands on its foot and falls over when it is pushed.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="at">Where its foot is.</param>
        /// <param name="paint">Its colour.</param>
        internal static DentableObject Drum(Transform under, Vector3 at, Material paint)
        {
            var drum = Loose.Put(under, "Drum", at, 24f);
            Stock.Hull(drum, Stock.Drum, 24);
            new Shape().Turn(paint, Stock.Drum, 40).On(drum.gameObject);
            return Dents(drum.gameObject, 3f);
        }

        /// <summary>A shipping container.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="at">The middle of its foot.</param>
        /// <param name="shape">Its mesh.</param>
        /// <param name="size">m.</param>
        /// <param name="paint">Its colour.</param>
        internal static DentableObject Container(Transform under, Pose at, Mesh shape, Vector3 size, Material paint)
        {
            var box = Made.Of<BoxCollider>(under, "Container", at.position);
            box.transform.localRotation = at.rotation;
            (box.center, box.size) = (Vector3.up * (size.y / 2f), size);
            box.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
            box.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
            return Dents(box.gameObject, 3f);
        }

        /// <summary>A loose post of I section. It stands on its end, bends where it is hit, and goes over in one piece.</summary>
        /// <param name="under">What it is put under.</param>
        /// <param name="at">Where its foot is.</param>
        /// <param name="high">m.</param>
        /// <param name="wide">Its flanges, m.</param>
        /// <param name="paint">Its colour.</param>
        internal static DentableObject Post(Transform under, Vector3 at, float high, float wide, Material paint)
        {
            const float rings = 20f;
            float flange = wide * 0.09f, web = wide * 0.06f, w = wide / 2f, f = w - flange, b = web / 2f;
            var line = new Vector2[] { new(-w, -w), new(-w, -f), new(-b, -f), new(-b, f), new(-w, f), new(-w, w), new(w, w), new(w, f), new(b, f), new(b, -f), new(w, -f), new(w, -w) };
            var made = new MeshMaker();
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 a = line[i], c = line[(i + 1) % line.Length], out_ = Vector2.Perpendicular(c - a);
                var way = new Vector3(out_.x, 0f, out_.y);
                // (Rings all the way up, or there would be nothing to bend.)
                for (int ring = 0; ring < rings; ring++)
                {
                    float low = high * ring / rings, top = high * (ring + 1) / rings;
                    int first = made.Put(new Vector3(a.x, low, a.y), way);
                    made.Put(new Vector3(a.x, top, a.y), way);
                    made.Put(new Vector3(c.x, top, c.y), way);
                    made.Put(new Vector3(c.x, low, c.y), way);
                    made.Quad(first, first + 3, first + 2, first + 1);
                }
            }

            foreach (float end in new[] { 0f, high })
            {
                var way = end > 0f ? Vector3.up : Vector3.down;
                foreach (var (from, to) in new (Vector2, Vector2)[] { (new(-w, -w), new(w, -f)), (new(-b, -f), new(b, f)), (new(-w, f), new(w, w)) })
                {
                    int first = made.Put(new Vector3(from.x, end, from.y), way);
                    made.Put(new Vector3(from.x, end, to.y), way);
                    made.Put(new Vector3(to.x, end, to.y), way);
                    made.Put(new Vector3(to.x, end, from.y), way);
                    if (end > 0f) made.Quad(first, first + 1, first + 2, first + 3);
                    else made.Quad(first, first + 3, first + 2, first + 1);
                }
            }

            var post = Loose.Put(under, "Post", at, high * wide * 330f);
            post.gameObject.AddComponent<MeshFilter>().sharedMesh = made.Make("Post");
            post.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
            var solid = post.gameObject.AddComponent<MeshCollider>();
            solid.convex = true;
            solid.sharedMesh = post.GetComponent<MeshFilter>().sharedMesh;
            var dents = Dents(post.gameObject, 1.6f);
            dents.leastSpeed = 12f;     // (shots bend it, its own fall does not)
            post.gameObject.AddComponent<Bent>();
            return dents;
        }
    }
}

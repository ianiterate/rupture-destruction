using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The shockwave scene: a wave runs through a street. A light one breaks the glass it passes, a strong one takes the walls
    /// along with it, and what comes down then does so by its own weight. A second field holds everything loose still in the air.
    /// The scene holds one baked building and this script stands copies of it along the street, which share its shapes.
    /// </summary>
    [DefaultExecutionOrder(-100)]   // the copies are made before the building itself wakes up
    public class ShockwaveDemo : DemoStage
    {
        /// <summary>How many buildings stand on each side of the street.</summary>
        [Header("The street")]
        [Tooltip("How many buildings stand on each side of the street.")]
        public int count = 3;
        /// <summary>From the middle of one building to the middle of the next, m.</summary>
        [Tooltip("From the middle of one building to the middle of the next, m.")]
        public float apart = 12f;

        /// <summary>The wave: a <see cref="RuptureField"/> that waits until it is fired.</summary>
        [Header("The fields (1, 2, 3)")]
        [Tooltip("The wave: a Rupture Field that waits until it is fired.")]
        public RuptureField wave;
        /// <summary>Holds what flies: another field, over the whole street.</summary>
        [Tooltip("Holds what flies: another field, over the whole street.")]
        public RuptureField hold;
        /// <summary>What the light wave does to parts, kJ for each m³: enough for glass.</summary>
        [Tooltip("What the light wave does to parts, kJ for each m³: enough for glass.")]
        public float light = 20f;
        /// <summary>What the strong one does, kJ for each m³: enough for brick too.</summary>
        [Tooltip("What the strong one does, kJ for each m³: enough for brick too.")]
        public float strong = 160f;

        /// <inheritdoc />
        protected override string Keys => "1  A light shockwave: the glass goes\n2  A strong one: the walls go too\n3  Hold everything loose in the air, and let go\n4  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status
        {
            get
            {
                if (BakedBuilding.All.Count == 0) return "Not baked: press Bake on the Breakable Buildings";
                float stands = 0f;
                foreach (var building in BakedBuilding.All) stands += building.StandingShare / BakedBuilding.All.Count;
                return $"Standing: {stands * 100f:0}% of the street";
            }
        }

        // (The first stands at the near end of the left side. Those across the street look at it.)
        void Awake()
        {
            var first = FindAnyObjectByType<BakedBuilding>();
            if (!first) return;
            Vector3 at = first.transform.position;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) Instantiate(first, at + Vector3.forward * (i * apart), first.transform.rotation);
                Instantiate(first, new Vector3(-at.x, at.y, at.z + i * apart), first.transform.rotation * Quaternion.Euler(0f, 180f, 0f));
            }
        }

        /// <summary>Sends a wave through the street.</summary>
        /// <param name="damage">What it does to parts, kJ for each m³.</param>
        public void Send(float damage)
        {
            if (!wave) return;
            wave.damage = damage;
            wave.Fire();
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1) Send(light);
            else if (key == 2) Send(strong);
            else if (key == 3 && hold)
            {
                if (hold.Acting) hold.Stop();
                else hold.Fire();
            }
            else if (key == 4)
            {
                if (wave) wave.Stop();
                if (hold) hold.Stop();
                RuptureManager.RestoreAll();
            }
        }
    }
}

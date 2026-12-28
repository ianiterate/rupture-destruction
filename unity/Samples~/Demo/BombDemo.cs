using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Explosions. Key 1 sets off the <see cref="RuptureBomb"/> in the scene, whose options say how far it
    /// reaches and that the wall shields what stands behind it. Key 2 is the same from code, at the mouse, with
    /// <see cref="RuptureBlast.At(Vector3, float)"/>.
    /// </summary>
    public class BombDemo : DemoStage
    {
        /// <summary>The bomb key 1 sets off.</summary>
        [Header("Bomb")]
        [Tooltip("The bomb key 1 sets off.")]
        public RuptureBomb bomb;
        /// <summary>Energy of the blast at the mouse, J (a rocket is a few MJ).</summary>
        [Tooltip("Energy of the blast at the mouse, J (a rocket is a few MJ).")]
        public float blastEnergy = 3e6f;

        float freed;

        /// <inheritdoc />
        protected override string Keys => "1  Set off the bomb (the wall shields the column behind it)\n2  Explosion at the mouse\n3  Put everything back\nClick  Fire a slug at the mouse";

        /// <inheritdoc />
        protected override string Status => freed > 0f ? $"The last blast broke {freed:0} kg free" : string.Empty;

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            if (bomb) bomb.Exploded += (_, mass) => freed = mass;
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key == 1 && bomb) bomb.Explode();
            else if (key == 2) freed = RuptureBlast.At(UnderMouse() + Vector3.up * 0.3f, blastEnergy);
            else if (key == 3) RuptureManager.RestoreAll();
        }
    }
}
